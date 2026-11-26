using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using LetecielDesk.Dac;
using LetecielDesk.Shell;
using Microsoft.Win32;

namespace LetecielDesk;

/// <summary>Per-model presentation, from leteciel.com product pages.</summary>
/// <param name="Focus">Part of the artwork to frame (relative 0–1), keeping the face clear of the title.</param>
public sealed record ModelLook(string Title, string Cover, string Specs, string VrmsNote, Rect Focus);

public sealed record PresetRow(DacPreset Preset, string Name, string Summary, string StarGlyph, Brush StarBrush, Brush NameBrush);

public partial class MainWindow : Window
{
    static readonly string[] FilterShort = ["Fast LL", "Fast PC", "Slow LL", "Slow PC", "NOS"];

    static readonly Dictionary<string, ModelLook> Looks = new()
    {
        ["Magivant"] = new("MAGIVANT", "shima-cover.jpg", "CS43198 · 32bit/384kHz · DSD256 · 3.5 mm", "",
            new Rect(0, 0, 1, 1)),
        ["Magic Flute"] = new("MAGIC FLUTE", "flute-cover.jpg",
            "2× CS43198 · 32bit/768kHz · DSD256 · 4.4 + 3.5 mm", L.VrmsNote35,
            new Rect(0.04, 0.30, 0.92, 0.70)),
    };

    string? _shownModel;
    readonly System.Windows.Media.Effects.BlurEffect KeyVisualBlur = new() { Radius = 0 };

    readonly DacController _dac = new();
    readonly SliderCommit _volume, _balance, _limit;
    bool _updating, _renderQueued, _deviceStarted, _exiting;
    object? _presetKey;
    TrayIcon? _tray;
    VolumeHotkeys? _hotkeys;

    public MainWindow()
    {
        Language = System.Windows.Markup.XmlLanguage.GetLanguage(L.Ietf);
        InitializeComponent();
        LangCode.Text = L.Code.ToUpperInvariant();
        _volume =new SliderCommit(VolumeSlider, () => _updating, v => _dac.SetVolume(v));
        _balance = new SliderCommit(BalanceSlider, () => _updating, v => _dac.SetBalance(v));
        _limit = new SliderCommit(LimitSlider, () => _updating, v => _dac.SetMaxVolumeLimit(v));

        VolumeSlider.ValueChanged += (_, _) =>
        {
            if (_updating) return;
            double max = _dac.State.MaxVolumeIndex;
            if (VolumeSlider.Value > max) VolumeSlider.Value = max;
            ShowVolume(DacVolume.Registers[(int)VolumeSlider.Value], (int)VolumeSlider.Value, _dac.State.HighGain);
        };
        BalanceSlider.ValueChanged += (_, _) => BalanceText.Text = Cs43198.FormatBalance((int)BalanceSlider.Value);
        LimitSlider.ValueChanged += (_, _) => LimitText.Text = LimitLabel((int)LimitSlider.Value);

        _dac.Changed += QueueRender;
        SourceInitialized += (_, _) => { UseDarkTitleBar(); SetUpShell(); };
        StateChanged += (_, _) => UpdateChromeState();
        Activated += (_, _) => TitleContent.Opacity = 1;
        Deactivated += (_, _) => TitleContent.Opacity = 0.5;
        Loaded += (_, _) => { Render(); Reveal(); StartAmbientMotion(); StartDevice(); };
        Closing += (_, e) =>
        {
            if (_exiting || !_dac.CloseToTray) return;
            e.Cancel = true;
            Hide();
        };
        Closed += (_, _) =>
        {
            _hotkeys?.Dispose();
            _tray?.Dispose();
            _dac.Dispose();
        };
    }

    /// <summary>Runs with only the notification-area icon until the user opens the window.</summary>
    public void StartInTray()
    {
        new WindowInteropHelper(this).EnsureHandle(); // raises SourceInitialized: icon and hotkeys
        StartDevice();
    }

    void StartDevice()
    {
        if (_deviceStarted) return;
        _deviceStarted = true;
        _dac.Start();
    }

    void QueueRender()
    {
        if (_renderQueued) return;
        _renderQueued = true;
        Dispatcher.BeginInvoke(DispatcherPriority.Background, () => { _renderQueued = false; Render(); });
    }

    void Render()
    {
        var s = _dac.State;
        _updating = true;
        try
        {
            StatusDot.Fill = Brush(s.HasDeviceState ? "Ok" : s.Connected ? "Accent" : "Muted");
            StatusText.Text = s.HasDeviceState ? L.Connected : s.Status;
            ShowModel(s.Connected ? s.DeviceName : null);
            SampleRateText.Text = s.HasDeviceState ? s.SampleRate : "—";
            FirmwareText.Text = s.Firmware.Length > 0 ? s.Firmware : "—";
            AmpText.Text = s.AmpClass.Length > 0 ? s.AmpClass : "—";

            Controls.IsEnabled = s.HasDeviceState;
            Controls.Opacity = s.HasDeviceState ? 1 : 0.45;
            SaveButton.IsEnabled = s.HasDeviceState;

            VolumeSlider.Tag = (double)s.MaxVolumeIndex;
            LimitBadge.Text = s.MaxVolumeIndex < 60 ? L.F(L.LimitBadge, s.MaxVolumeIndex) : "";
            if (!_volume.IsBusy)
            {
                VolumeSlider.Value = s.VolumeIndex;
                ShowVolume(s.RawVolume, s.VolumeIndex, s.HighGain);
            }
            if (!_balance.IsBusy) BalanceSlider.Value = s.Balance;
            BalanceText.Text = Cs43198.FormatBalance((int)BalanceSlider.Value);
            if (!_limit.IsBusy) LimitSlider.Value = s.MaxVolumeIndex;
            LimitText.Text = LimitLabel((int)LimitSlider.Value);

            GainHigh.IsChecked = s.HighGain;
            GainLow.IsChecked = !s.HighGain;
            Check(FilterGroup, s.Filter);
            Check(LedGroup, s.Led);

            ErrorBanner.Visibility = s.Error is null ? Visibility.Collapsed : Visibility.Visible;
            ErrorText.Text = s.Error ?? "";

            RenderPresets(s);
            if (_tray != null) _tray.Tooltip = TrayTooltip(s);
        }
        finally { _updating = false; }
    }

    static string TrayTooltip(DacState s)
    {
        if (!s.HasDeviceState) return "Leteciel Desk\n" + (s.Status.Length > 0 ? s.Status : L.ConnectDac);
        var db = Cs43198.FormatDb(s.RawVolume);
        return $"Leteciel Desk\n{s.DeviceName} · {(s.RawVolume == 0xFF ? db : db + " dB")}";
    }

    void RenderPresets(DacState s)
    {
        var key = (_dac.Presets, s.ActivePreset, s.StartupPreset);
        if (Equals(key, _presetKey)) return;
        _presetKey = key;
        PresetList.ItemsSource = _dac.Presets.Select(p => new PresetRow(
            p, p.Name,
            $"{Cs43198.FormatDb(p.VolumeRegister)} dB · {(p.IsHighGain ? L.GainHigh : L.GainLow)} · {FilterShort[p.DigitalFilterPos]}",
            p.Name == s.StartupPreset ? "★" : "☆",
            Brush(p.Name == s.StartupPreset ? "Accent" : "Muted"),
            Brush(p.Name == s.ActivePreset ? "Accent" : "Text"))).ToList();
        EmptyPresets.Visibility = _dac.Presets.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
    }

    void ShowVolume(int raw, int index, bool highGain)
    {
        DbText.Text = Cs43198.FormatDb(raw);
        DbUnit.Visibility = raw == 0xFF ? Visibility.Collapsed : Visibility.Visible;
        StepText.Text = $"step {index:00}/60";
        var note = _shownModel != null && Looks.TryGetValue(_shownModel, out var look) ? look.VrmsNote : "";
        VrmsText.Text = "≈ " + Cs43198.FormatVrms(raw, highGain) + note;
    }

    // ---- personality: key visual + motion ---------------------------------------------------------

    void ShowModel(string? deviceName)
    {
        if (deviceName == _shownModel) return;
        _shownModel = deviceName;
        if (deviceName != null && Looks.TryGetValue(deviceName, out var look))
        {
            var image = new BitmapImage();
            image.BeginInit();
            image.UriSource = new Uri($"pack://application:,,,/Assets/{look.Cover}");
            image.DecodePixelWidth = 720;
            image.CacheOption = BitmapCacheOption.OnLoad;
            image.EndInit();
            KeyVisualBrush.ImageSource = image;
            KeyVisualBrush.Viewbox = look.Focus;
            ModelTitle.Text = look.Title;
            SpecsText.Text = look.Specs;
            KeyVisualIntro();
        }
        else
        {
            KeyVisualBrush.ImageSource = null;
            ModelTitle.Text = deviceName?.ToUpperInvariant() ?? "LETECIEL";
            SpecsText.Text = deviceName == null ? L.WaitingForDac : L.UnknownModel;
        }
    }

    /// <summary>kv-intro from the site: blurred, slightly zoomed and dim, settling into focus.</summary>
    void KeyVisualIntro()
    {
        if (!SystemParameters.ClientAreaAnimation) return;
        var ease = new CubicEase { EasingMode = EasingMode.EaseOut };
        var duration = TimeSpan.FromSeconds(1.2);
        KeyVisual.BeginAnimation(OpacityProperty, new DoubleAnimation(0.5, 1, duration) { EasingFunction = ease });
        // The blur shader costs a full re-render per frame even at radius 0, so it only exists during the intro.
        KeyVisual.Effect = KeyVisualBlur;
        var unblur = new DoubleAnimation(14, 0, duration) { EasingFunction = ease };
        unblur.Completed += (_, _) => KeyVisual.Effect = null;
        KeyVisualBlur.BeginAnimation(System.Windows.Media.Effects.BlurEffect.RadiusProperty, unblur);
        KeyVisualScale.BeginAnimation(ScaleTransform.ScaleXProperty, new DoubleAnimation(1.08, 1, duration) { EasingFunction = ease });
        KeyVisualScale.BeginAnimation(ScaleTransform.ScaleYProperty, new DoubleAnimation(1.08, 1, duration) { EasingFunction = ease });
    }

    /// <summary>kv-breathe and title-breathe: slow loops that keep the rail alive without drawing attention.</summary>
    void StartAmbientMotion()
    {
        if (!SystemParameters.ClientAreaAnimation) return;
        DoubleAnimation Loop(double from, double to, double seconds)
        {
            var a = new DoubleAnimation(from, to, TimeSpan.FromSeconds(seconds))
            {
                AutoReverse = true, RepeatBehavior = RepeatBehavior.Forever,
                EasingFunction = new SineEase { EasingMode = EasingMode.EaseInOut }
            };
            Timeline.SetDesiredFrameRate(a, 20);
            return a;
        }
        KeyVisualBreath.BeginAnimation(ScaleTransform.ScaleXProperty, Loop(1, 1.045, 9));
        KeyVisualBreath.BeginAnimation(ScaleTransform.ScaleYProperty, Loop(1, 1.045, 9));
        TitleGlow.BeginAnimation(System.Windows.Media.Effects.DropShadowEffect.OpacityProperty, Loop(0.25, 0.7, 3.5));
    }

    /// <summary>Scroll-reveal from the site: cards rise and fade in with a short stagger.</summary>
    void Reveal()
    {
        if (!SystemParameters.ClientAreaAnimation) return;
        var card = (Style)FindResource("Card");
        int index = 0;
        foreach (var border in Descendants(this).OfType<Border>().Where(b => b.Style == card))
        {
            var begin = TimeSpan.FromSeconds(0.05 * index++);
            var ease = new CubicEase { EasingMode = EasingMode.EaseOut };
            var lift = new TranslateTransform(0, 18);
            border.RenderTransform = lift;
            border.Opacity = 0;
            border.BeginAnimation(OpacityProperty, new DoubleAnimation(0, 1, TimeSpan.FromSeconds(0.7)) { BeginTime = begin, EasingFunction = ease });
            lift.BeginAnimation(TranslateTransform.YProperty, new DoubleAnimation(18, 0, TimeSpan.FromSeconds(0.7)) { BeginTime = begin, EasingFunction = ease });
        }
    }

    static IEnumerable<DependencyObject> Descendants(DependencyObject root)
    {
        foreach (var child in LogicalTreeHelper.GetChildren(root).OfType<DependencyObject>())
        {
            yield return child;
            foreach (var d in Descendants(child)) yield return d;
        }
    }

    static string LimitLabel(int index) => $"{index}/60 · {Cs43198.FormatDb(DacVolume.Registers[index])} dB";

    static void Check(Panel group, int value)
    {
        foreach (var rb in group.Children.OfType<RadioButton>())
            rb.IsChecked = (string)rb.Tag == value.ToString();
    }

    Brush Brush(string key) => (Brush)FindResource(key);

    // ---- control events ---------------------------------------------------------------------------

    void Gain_Checked(object sender, RoutedEventArgs e)
    {
        if (!_updating) _dac.SetGain(sender == GainHigh);
    }

    void Filter_Checked(object sender, RoutedEventArgs e)
    {
        if (!_updating) _dac.SetFilter(int.Parse((string)((RadioButton)sender).Tag));
    }

    void Led_Checked(object sender, RoutedEventArgs e)
    {
        if (!_updating) _dac.SetLed(int.Parse((string)((RadioButton)sender).Tag));
    }

    void VolumeUp_Click(object sender, RoutedEventArgs e) => _dac.NudgeVolume(+1);
    void VolumeDown_Click(object sender, RoutedEventArgs e) => _dac.NudgeVolume(-1);
    void DismissError_Click(object sender, RoutedEventArgs e) => _dac.ClearError();

    // ---- presets ----------------------------------------------------------------------------------

    void Save_Click(object sender, RoutedEventArgs e)
    {
        var name = PresetName.Text.Trim();
        if (name.Length == 0) { PresetName.Focus(); return; }
        _dac.SavePreset(name);
        PresetName.Clear();
    }

    void PresetName_KeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Enter) Save_Click(sender, e);
    }

    static PresetRow Row(object sender) => (PresetRow)((FrameworkElement)sender).DataContext;

    void Apply_Click(object sender, RoutedEventArgs e) => _dac.ApplyPreset(Row(sender).Preset);

    void Startup_Click(object sender, RoutedEventArgs e)
    {
        var row = Row(sender);
        _dac.SetStartupPreset(_dac.State.StartupPreset == row.Name ? "" : row.Name);
    }

    void Delete_Click(object sender, RoutedEventArgs e)
    {
        var row = Row(sender);
        if (MessageBox.Show(this, L.F(L.DeleteConfirm, row.Name), "Leteciel Desk",
                MessageBoxButton.OKCancel, MessageBoxImage.Warning) == MessageBoxResult.OK)
            _dac.DeletePreset(row.Preset);
    }

    void Export_Click(object sender, RoutedEventArgs e)
    {
        var row = Row(sender);
        var dialog = new SaveFileDialog { Filter = L.PresetFileFilter, FileName = row.Name + ".json" };
        if (dialog.ShowDialog(this) == true) _dac.ExportPreset(dialog.FileName, row.Preset);
    }

    void Import_Click(object sender, RoutedEventArgs e)
    {
        var dialog = new OpenFileDialog { Filter = L.PresetFileFilter };
        if (dialog.ShowDialog(this) == true) _dac.ImportPreset(dialog.FileName);
    }

    // ---- integrated title bar ---------------------------------------------------------------------

    void UseDarkTitleBar()
    {
        var hwnd = new WindowInteropHelper(this).Handle;
        int dark = 1, round = 2; // DWMWA_USE_IMMERSIVE_DARK_MODE, DWMWA_WINDOW_CORNER_PREFERENCE = DWMWCP_ROUND
        DwmSetWindowAttribute(hwnd, 20, ref dark, sizeof(int));
        DwmSetWindowAttribute(hwnd, 33, ref round, sizeof(int));
    }

    // ---- notification area, hotkeys, settings menu ------------------------------------------------

    void SetUpShell()
    {
        var hwnd = new WindowInteropHelper(this).Handle;
        _tray = new TrayIcon(hwnd, "Leteciel Desk");
        _tray.Activated += ShowFromTray;
        _tray.MenuRequested += ShowTrayMenu;
        if (_dac.VolumeHotkeys) _hotkeys = VolumeHotkeys.TryRegister(hwnd, OnHotkey);
        WindowsStartup.RefreshPath();
    }

    void OnHotkey(int direction) => _dac.NudgeVolume(direction * 2); // 1 dB per press

    void ShowFromTray()
    {
        Show();
        if (WindowState == WindowState.Minimized) SystemCommands.RestoreWindow(this);
        Activate();
    }

    void ExitApp()
    {
        _exiting = true;
        Close();
    }

    void ShowTrayMenu()
    {
        var s = _dac.State;
        var menu = new ContextMenu { Placement = System.Windows.Controls.Primitives.PlacementMode.MousePoint };
        menu.Items.Add(MenuEntry(L.TrayOpen, false, ShowFromTray));
        if (_dac.Presets.Count > 0)
        {
            menu.Items.Add(new Separator());
            foreach (var preset in _dac.Presets)
            {
                // TextBlock header: a plain string would turn "_" in preset names into an access key.
                var item = MenuEntry(new TextBlock { Text = preset.Name }, preset.Name == s.ActivePreset, () => _dac.ApplyPreset(preset));
                item.IsEnabled = s.HasDeviceState;
                menu.Items.Add(item);
            }
        }
        menu.Items.Add(new Separator());
        menu.Items.Add(MenuEntry(L.TrayExit, false, ExitApp));
        // The menu only closes on an outside click when this app owns the foreground.
        SetForegroundWindow(new WindowInteropHelper(this).Handle);
        menu.IsOpen = true;
    }

    void Settings_Click(object sender, RoutedEventArgs e)
    {
        var menu = new ContextMenu { PlacementTarget = SettingsButton, Placement = System.Windows.Controls.Primitives.PlacementMode.Bottom };
        menu.Items.Add(MenuEntry(L.CloseToTray, _dac.CloseToTray,
            () => _dac.ChangeSettings(s => s.CloseToTray = !s.CloseToTray)));
        menu.Items.Add(MenuEntry(L.StartWithWindows, WindowsStartup.IsEnabled, ToggleStartup));
        menu.Items.Add(MenuEntry(L.VolumeHotkeys, _hotkeys != null, ToggleHotkeys));
        menu.IsOpen = true;
    }

    void ToggleStartup()
    {
        try { WindowsStartup.SetEnabled(!WindowsStartup.IsEnabled); }
        catch (Exception e) { _dac.ReportError(L.F(L.ErrSaveSettings, e.Message)); }
    }

    void ToggleHotkeys()
    {
        if (_hotkeys != null)
        {
            _hotkeys.Dispose();
            _hotkeys = null;
        }
        else
        {
            _hotkeys = VolumeHotkeys.TryRegister(new WindowInteropHelper(this).Handle, OnHotkey);
            if (_hotkeys == null) { _dac.ReportError(L.ErrHotkeysTaken); return; }
        }
        _dac.ChangeSettings(s => s.VolumeHotkeys = _hotkeys != null);
    }

    static MenuItem MenuEntry(object header, bool isChecked, Action onClick)
    {
        var item = new MenuItem { Header = header, IsChecked = isChecked };
        item.Click += (_, _) => onClick();
        return item;
    }

    [DllImport("user32.dll")]
    static extern bool SetForegroundWindow(IntPtr hwnd);

    void Minimize_Click(object sender, RoutedEventArgs e) => SystemCommands.MinimizeWindow(this);
    void Close_Click(object sender, RoutedEventArgs e) => SystemCommands.CloseWindow(this);

    // Language names are shown in their own language, so they stay readable whatever is selected.
    static readonly (string Code, string Name)[] LanguageNames =
        [("en", "English"), ("fr", "Français"), ("de", "Deutsch"), ("it", "Italiano"),
         ("pt", "Português (Brasil)"), ("es", "Español"), ("zh", "简体中文"), ("ja", "日本語")];

    void Language_Click(object sender, RoutedEventArgs e)
    {
        var menu = new ContextMenu { PlacementTarget = LangButton, Placement = System.Windows.Controls.Primitives.PlacementMode.Bottom };
        void Add(string code, object header) => menu.Items.Add(MenuEntry(header, _dac.Language == code, () => ChangeLanguage(code)));
        Add("", L.SystemLanguage);
        menu.Items.Add(new Separator());
        foreach (var (code, name) in LanguageNames)
            Add(code, new TextBlock { Text = name, Language = System.Windows.Markup.XmlLanguage.GetLanguage(code) });
        menu.IsOpen = true;
    }

    /// <summary>Strings are resolved once at startup, so a new language takes effect by restarting the app.</summary>
    void ChangeLanguage(string code)
    {
        if (code == _dac.Language || !_dac.SetLanguage(code)) return;
        var start = new System.Diagnostics.ProcessStartInfo(Environment.ProcessPath!) { UseShellExecute = false };
        // Drop a forced --lang so the new choice wins.
        foreach (var arg in Environment.GetCommandLineArgs().Skip(1))
            if (!arg.StartsWith("--lang=", StringComparison.OrdinalIgnoreCase)) start.ArgumentList.Add(arg);
        System.Diagnostics.Process.Start(start);
        Application.Current.Shutdown();
    }

    void Maximize_Click(object sender, RoutedEventArgs e)
    {
        if (WindowState == WindowState.Maximized) SystemCommands.RestoreWindow(this);
        else SystemCommands.MaximizeWindow(this);
    }

    void UpdateChromeState()
    {
        bool maximized = WindowState == WindowState.Maximized;
        // A maximized custom-chrome window overhangs the screen by its resize frame; pad it back in.
        // WindowNonClientFrameThickness.Left is the side frame (resize border + padding); the top includes the
        // native caption height, which this window does not have, so the side value is used on every edge.
        double frame = SystemParameters.WindowNonClientFrameThickness.Left;
        Root.Margin = maximized ? new Thickness(frame) : new Thickness(0);
        MaxButton.Content = maximized ? "" : "";
        MaxButton.ToolTip = maximized ? L.Restore : L.Maximize;
        System.Windows.Automation.AutomationProperties.SetName(MaxButton, (string)MaxButton.ToolTip);
    }

    [DllImport("dwmapi.dll")]
    static extern int DwmSetWindowAttribute(IntPtr hwnd, int attribute, ref int value, int size);
}

/// <summary>
/// Sends a slider's value once the user settles (debounced, and never mid-drag), and reports when the
/// slider must not be overwritten by device polling.
/// </summary>
sealed class SliderCommit
{
    readonly Slider _slider;
    readonly Action<int> _commit;
    readonly DispatcherTimer _timer = new() { Interval = TimeSpan.FromMilliseconds(150) };
    DateTime _holdUntil;
    bool _armed;

    public SliderCommit(Slider slider, Func<bool> isProgrammatic, Action<int> commit)
    {
        _slider = slider;
        _commit = commit;
        _timer.Tick += (_, _) =>
        {
            if (_slider.IsMouseCaptureWithin) return; // still dragging
            _timer.Stop();
            _armed = false;
            _holdUntil = DateTime.UtcNow.AddMilliseconds(700); // let the device read-back catch up
            _commit((int)Math.Round(_slider.Value));
        };
        slider.ValueChanged += (_, _) =>
        {
            if (isProgrammatic()) return;
            _armed = true;
            _timer.Stop();
            _timer.Start();
        };
        slider.PreviewMouseWheel += (_, e) =>
        {
            _slider.Value += Math.Sign(e.Delta) * _slider.SmallChange;
            e.Handled = true;
        };
    }

    public bool IsBusy => _armed || _slider.IsMouseCaptureWithin || DateTime.UtcNow < _holdUntil;
}
