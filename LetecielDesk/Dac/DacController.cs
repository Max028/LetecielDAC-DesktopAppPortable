using System.IO;

namespace LetecielDesk.Dac;

public sealed record DacState
{
    public bool Connected { get; init; }
    public bool HasDeviceState { get; init; }
    public string DeviceName { get; init; } = "";
    public string Firmware { get; init; } = "";
    public string AmpClass { get; init; } = "";
    public string SampleRate { get; init; } = L.Standby;
    public int VolumeIndex { get; init; } = 36;
    public int RawVolume { get; init; } = 0x30;
    public int Balance { get; init; }
    public bool HighGain { get; init; }
    public int Filter { get; init; }
    public int Led { get; init; }
    public int MaxVolumeIndex { get; init; } = 60;
    public string StartupPreset { get; init; } = "";
    public string ActivePreset { get; init; } = "";
    public string Status { get; init; } = L.Searching;
    public string? Error { get; init; }
}

/// <summary>
/// Owns the DAC session. Every USB exchange runs on a background thread under one lock; the device is
/// polled once per second and reconnected automatically. Settings are only reported after being read back.
/// </summary>
public sealed class DacController : IDisposable
{
    readonly HidDacTransport _transport = new();
    readonly PresetStore _store = new(Path.Combine(AppSettings.DataFolder, "presets"));
    readonly AppSettings _settings = AppSettings.Load();
    readonly SemaphoreSlim _lock = new(1, 1);
    readonly CancellationTokenSource _cts = new();
    readonly object _stateGate = new();
    DacState _state;
    string? _lastOpenError;

    public event Action? Changed;
    public DacState State { get { lock (_stateGate) return _state; } }
    public IReadOnlyList<DacPreset> Presets { get; private set; } = [];

    public DacController()
    {
        _state = new DacState { MaxVolumeIndex = _settings.MaxVolumeIndex, StartupPreset = _settings.StartupPreset };
    }

    public void Start()
    {
        try { Presets = _store.LoadAll(); }
        catch (Exception e) { ShowError(L.F(L.ErrReadPresets, e.Message)); }
        _ = Task.Run(() => PollLoop(_cts.Token));
    }

    async Task PollLoop(CancellationToken ct)
    {
        while (!ct.IsCancellationRequested)
        {
            try { await _lock.WaitAsync(ct); }
            catch (OperationCanceledException) { return; }
            try
            {
                if (_transport.IsOpen) SyncHardware(includeFirmware: false);
                else Connect();
            }
            catch (Exception e) { LoseDevice(e); }
            finally { _lock.Release(); }

            try { await Task.Delay(1000, ct); }
            catch (OperationCanceledException) { return; }
        }
    }

    void Connect()
    {
        string? name;
        try { name = _transport.TryOpen(); }
        catch (IOException e)
        {
            if (e.Message != _lastOpenError) ShowError(e.Message);
            _lastOpenError = e.Message;
            return;
        }
        if (name == null)
        {
            Update(s => s with { Status = L.ConnectDac });
            return;
        }
        _lastOpenError = null;
        Update(s => s with { Connected = true, DeviceName = name, Status = L.ReadingSettings, Error = null });
        SyncHardware(includeFirmware: true);
        Update(s => s with { HasDeviceState = true, Status = "" });

        var startup = Presets.FirstOrDefault(p => p.Name == State.StartupPreset);
        if (startup != null) ApplyPresetLocked(startup);
    }

    void LoseDevice(Exception e)
    {
        bool wasReady = State.HasDeviceState;
        _transport.Close();
        Update(s => new DacState
        {
            MaxVolumeIndex = s.MaxVolumeIndex,
            StartupPreset = s.StartupPreset,
            Status = L.ConnectDac,
            Error = wasReady ? L.F(L.ErrConnectionLost, e.Message) : e.Message
        });
    }

    void SyncHardware(bool includeFirmware)
    {
        if (includeFirmware)
        {
            var fw = _transport.Read(DacProtocol.ReadFirmware);
            // 0xA4 reply: [3] amplifier mode (0 = Class AB, 1 = Class H), [4] HVC switch. The official app hides both.
            int amp = _transport.Read(DacProtocol.ReadAmpMode)[3];
            Update(s => s with
            {
                Firmware = $"{fw[3]}.{fw[4]}.{fw[5]}",
                AmpClass = amp switch { 0 => "Class AB", 1 => "Class H", _ => L.F(L.AmpMode, amp) }
            });
        }

        int rate = _transport.Read(DacProtocol.ReadSampleRate)[3];
        Update(s => s with { SampleRate = Cs43198.DecodeSampleRate(rate) });
        SyncVolume();

        var settings = _transport.Read(DacProtocol.ReadSettings);
        int filter = settings[3], gain = settings[4], led = settings[5];
        if (filter > 4 || gain > 1 || led > 2) throw new IOException(L.ErrBadSettings);
        Update(s => s with { Filter = filter, HighGain = gain == 1, Led = led });
        ClearStaleActivePreset();
    }

    /// <summary>Reads volume and balance, pulling the volume back under the user's limit if needed.</summary>
    void SyncVolume()
    {
        var response = _transport.Read(DacProtocol.ReadVolume);
        int raw = response[4];
        int limited = DacVolume.Limit(raw, State.MaxVolumeIndex);
        if (raw != limited)
        {
            Send(DacProtocol.CmdVolume, (byte)limited);
            response = _transport.Read(DacProtocol.ReadVolume);
            raw = response[4];
            if (raw < limited) throw new IOException(L.ErrLimitRejected);
        }
        int left = response[5], right = response[6];
        Update(s => s with
        {
            RawVolume = raw,
            VolumeIndex = DacVolume.ClosestIndex(raw),
            Balance = left > 0 ? left : -right
        });
    }

    void Send(byte command, byte value1, byte value2 = 0)
    {
        _transport.Send(command, value1, value2);
        Thread.Sleep(60);
    }

    void SendBalance(int balance)
    {
        balance = Math.Clamp(balance, -10, 10);
        byte amount = (byte)Math.Abs(balance);
        Send(DacProtocol.CmdBalance, balance > 0 ? amount : (byte)0, balance < 0 ? amount : (byte)0);
    }

    // ---- user operations -------------------------------------------------------------------------

    public void SetVolume(int index) => RunOnDevice(() =>
    {
        int clamped = Math.Clamp(index, 0, State.MaxVolumeIndex);
        Send(DacProtocol.CmdVolume, (byte)DacVolume.Registers[clamped]);
        SyncVolume();
        ClearStaleActivePreset();
    });

    /// <summary>Changes the volume by half-decibel steps: +1 = 0.5 dB louder, -2 = 1 dB quieter.</summary>
    public void NudgeVolume(int halfDbSteps) => RunOnDevice(() =>
    {
        int raw = DacVolume.Limit(State.RawVolume - Math.Clamp(halfDbSteps, -20, 20), State.MaxVolumeIndex);
        Send(DacProtocol.CmdVolume, (byte)raw);
        SyncVolume();
        ClearStaleActivePreset();
    });

    public void SetBalance(int balance) => RunOnDevice(() =>
    {
        SendBalance(balance);
        SyncVolume();
        ClearStaleActivePreset();
    });

    public void SetGain(bool high) => RunOnDevice(() =>
    {
        Send(DacProtocol.CmdGain, high ? (byte)1 : (byte)0);
        SyncHardware(false);
    });

    public void SetFilter(int position) => RunOnDevice(() =>
    {
        Send(DacProtocol.CmdFilter, (byte)Math.Clamp(position, 0, 4));
        SyncHardware(false);
    });

    public void SetLed(int position) => RunOnDevice(() =>
    {
        Send(DacProtocol.CmdLed, (byte)Math.Clamp(position, 0, 2));
        SyncHardware(false);
    });

    public void SetMaxVolumeLimit(int index)
    {
        index = Math.Clamp(index, 10, 60);
        _settings.MaxVolumeIndex = index;
        SaveSettings();
        Update(s => s with { MaxVolumeIndex = index });
        if (State.HasDeviceState) RunOnDevice(() => { SyncVolume(); ClearStaleActivePreset(); });
    }

    public void SetStartupPreset(string name)
    {
        if (name.Length > 0 && Presets.All(p => p.Name != name)) return;
        _settings.StartupPreset = name;
        SaveSettings();
        Update(s => s with { StartupPreset = name });
    }

    public bool CloseToTray => _settings.CloseToTray;
    public bool VolumeHotkeys => _settings.VolumeHotkeys;

    /// <summary>Changes app-level settings and saves them. Returns false if they could not be saved.</summary>
    public bool ChangeSettings(Action<AppSettings> change)
    {
        change(_settings);
        try { _settings.Save(); return true; }
        catch (Exception e) { ShowError(L.F(L.ErrSaveSettings, e.Message)); return false; }
    }

    /// <summary>The UI language chosen in the app ("" = system).</summary>
    public string Language => _settings.Language;

    /// <summary>Stores the UI language ("" = system). Returns false if the setting could not be saved.</summary>
    public bool SetLanguage(string code) =>
        ChangeSettings(s => s.Language = AppSettings.Languages.Contains(code) ? code : "");

    public void ApplyPreset(DacPreset preset) => RunOnDevice(() => ApplyPresetLocked(preset));

    void ApplyPresetLocked(DacPreset preset)
    {
        Update(s => s with { ActivePreset = "" });
        Send(DacProtocol.CmdVolume, 0xFF); // mute while switching
        SendBalance(preset.BalanceBaseValue);
        Send(DacProtocol.CmdGain, preset.IsHighGain ? (byte)1 : (byte)0);
        Send(DacProtocol.CmdFilter, (byte)Math.Clamp(preset.DigitalFilterPos, 0, 4));
        Send(DacProtocol.CmdLed, (byte)Math.Clamp(preset.LedPos, 0, 2));
        int volume = DacVolume.Limit(preset.VolumeRegister, State.MaxVolumeIndex);
        Send(DacProtocol.CmdVolume, (byte)volume);
        SyncHardware(false);
        var expected = preset with { VolumeIndex = DacVolume.ClosestIndex(volume), RawVolumeReg = volume };
        if (!Matches(expected)) throw new IOException(L.ErrPresetNotConfirmed);
        Update(s => s with { ActivePreset = preset.Name });
    }

    public void SavePreset(string name)
    {
        var s = State;
        if (!s.HasDeviceState) { ShowError(L.ErrConnectBeforeSave); return; }
        var preset = new DacPreset(name.Trim(), s.VolumeIndex, s.Balance, s.HighGain, s.Filter, s.Led, s.RawVolume, 2);
        RunPresetOperation(() =>
        {
            _store.Save(preset);
            Presets = _store.LoadAll();
            Update(st => st with { ActivePreset = preset.Name });
        });
    }

    public void DeletePreset(DacPreset preset) => RunPresetOperation(() =>
    {
        _store.Delete(preset.Name);
        Presets = _store.LoadAll();
        Update(s => s with { ActivePreset = s.ActivePreset == preset.Name ? "" : s.ActivePreset });
        if (State.StartupPreset == preset.Name) SetStartupPreset("");
    });

    public void ImportPreset(string path) => RunPresetOperation(() =>
    {
        _store.Save(PresetCodec.ReadFile(path));
        Presets = _store.LoadAll();
        Changed?.Invoke();
    });

    public void ExportPreset(string path, DacPreset preset) => RunPresetOperation(() => PresetStore.Export(path, preset));

    public void ClearError() => Update(s => s with { Error = null });

    public void ReportError(string message) => ShowError(message);

    // ---- helpers ---------------------------------------------------------------------------------

    void RunOnDevice(Action operation) => Task.Run(async () =>
    {
        if (!State.HasDeviceState) { ShowError(L.ErrConnectFirst); return; }
        await _lock.WaitAsync();
        try
        {
            if (_transport.IsOpen) operation();
        }
        catch (Exception e) { Update(s => s with { ActivePreset = "", Error = e.Message }); }
        finally { _lock.Release(); }
    });

    void RunPresetOperation(Action operation) => Task.Run(() =>
    {
        try { operation(); }
        catch (Exception e) { ShowError(e.Message); }
    });

    void SaveSettings()
    {
        try { _settings.Save(); }
        catch (Exception e) { ShowError(L.F(L.ErrSaveSettings, e.Message)); }
    }

    bool Matches(DacPreset p)
    {
        var s = State;
        return s.RawVolume == p.VolumeRegister && s.Balance == p.BalanceBaseValue && s.HighGain == p.IsHighGain
            && s.Filter == p.DigitalFilterPos && s.Led == p.LedPos;
    }

    void ClearStaleActivePreset()
    {
        var active = Presets.FirstOrDefault(p => p.Name == State.ActivePreset);
        if (active != null && !Matches(active)) Update(s => s with { ActivePreset = "" });
    }

    void ShowError(string message) => Update(s => s with { Error = message });

    void Update(Func<DacState, DacState> change)
    {
        lock (_stateGate) _state = change(_state);
        Changed?.Invoke();
    }

    public void Dispose()
    {
        _cts.Cancel();
        if (_lock.Wait(2000))
        {
            _transport.Dispose();
            _lock.Release();
        }
    }
}
