using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace LetecielDesk.Dac;

/// <summary>Preset in the JSON format shared with the Android app (schema 1 and 2).</summary>
public sealed record DacPreset(
    string Name, int VolumeIndex, int BalanceBaseValue, bool IsHighGain,
    int DigitalFilterPos, int LedPos, int? RawVolumeReg, int SchemaVersion = 2)
{
    public int VolumeRegister => RawVolumeReg ?? DacVolume.Registers[VolumeIndex];
}

public static class PresetCodec
{
    const int MaxFileBytes = 64 * 1024;

    public static DacPreset Validate(DacPreset p)
    {
        Require(!string.IsNullOrWhiteSpace(p.Name) && p.Name.Length <= 80, L.PvName);
        Require(!p.Name.Any(c => c is '/' or '\\' || char.IsControl(c)) && p.Name is not ("." or ".."), L.PvNameInvalid);
        Require(p.SchemaVersion is 1 or 2, L.PvVersion);
        Require(p.VolumeIndex is >= 0 and <= 60, L.PvVolume);
        Require(p.BalanceBaseValue is >= -10 and <= 10, L.PvBalance);
        Require(p.DigitalFilterPos is >= 0 and <= 4, L.PvFilter);
        Require(p.LedPos is >= 0 and <= 2, L.PvLed);
        Require(p.RawVolumeReg is null or (>= 0 and <= 255), L.PvRegister);
        Require(p.RawVolumeReg is null || DacVolume.ClosestIndex(p.RawVolumeReg.Value) == p.VolumeIndex,
            L.PvMismatch);
        Require(p.SchemaVersion != 2 || p.RawVolumeReg != null, L.PvRegisterMissing);
        return p;
    }

    public static DacPreset Decode(byte[] json)
    {
        Require(json.Length <= MaxFileBytes, L.PvTooLarge);
        using var doc = JsonDocument.Parse(json);
        var root = doc.RootElement;
        Require(root.ValueKind == JsonValueKind.Object, L.PvNotObject);

        int Int(string key)
        {
            Require(root.TryGetProperty(key, out var v) && v.ValueKind == JsonValueKind.Number && v.TryGetInt32(out _),
                L.F(L.PvField, key));
            return root.GetProperty(key).GetInt32();
        }

        Require(root.TryGetProperty("name", out var name) && name.ValueKind == JsonValueKind.String, L.PvNameMissing);
        Require(root.TryGetProperty("isHighGain", out var gain) && gain.ValueKind is JsonValueKind.True or JsonValueKind.False,
            L.PvGainBool);

        return Validate(new DacPreset(
            name.GetString()!.Trim(),
            Int("volumeIndex"),
            Int("balanceBaseValue"),
            gain.GetBoolean(),
            Int("digitalFilterPos"),
            Int("ledPos"),
            root.TryGetProperty("rawVolumeReg", out _) ? Int("rawVolumeReg") : null,
            root.TryGetProperty("schemaVersion", out _) ? Int("schemaVersion") : 1));
    }

    public static byte[] Encode(DacPreset p)
    {
        Validate(p);
        using var stream = new MemoryStream();
        using (var w = new Utf8JsonWriter(stream, new JsonWriterOptions { Indented = true }))
        {
            w.WriteStartObject();
            w.WriteNumber("schemaVersion", p.SchemaVersion);
            if (p.RawVolumeReg is int raw) w.WriteNumber("rawVolumeReg", raw);
            w.WriteNumber("balanceBaseValue", p.BalanceBaseValue);
            w.WriteNumber("digitalFilterPos", p.DigitalFilterPos);
            w.WriteBoolean("isHighGain", p.IsHighGain);
            w.WriteNumber("ledPos", p.LedPos);
            w.WriteString("name", p.Name);
            w.WriteNumber("volumeIndex", p.VolumeIndex);
            w.WriteEndObject();
        }
        return stream.ToArray();
    }

    public static DacPreset ReadFile(string path)
    {
        using var file = File.OpenRead(path);
        Require(file.Length <= MaxFileBytes, L.PvTooLarge);
        var bytes = new byte[file.Length];
        file.ReadExactly(bytes);
        return Decode(bytes);
    }

    static void Require(bool condition, string message)
    {
        if (!condition) throw new InvalidDataException(message);
    }
}

/// <summary>Stores one JSON file per preset, named by a hash of the display name, written atomically.</summary>
public sealed class PresetStore(string folder)
{
    public IReadOnlyList<DacPreset> LoadAll()
    {
        Directory.CreateDirectory(folder);
        var presets = new List<DacPreset>();
        foreach (var file in Directory.EnumerateFiles(folder, "*.json"))
        {
            try { presets.Add(PresetCodec.ReadFile(file)); }
            catch (Exception e) when (e is IOException or InvalidDataException or JsonException) { /* skip unreadable file */ }
        }
        return presets.OrderBy(p => p.Name, StringComparer.CurrentCultureIgnoreCase).ToList();
    }

    public void Save(DacPreset preset)
    {
        var bytes = PresetCodec.Encode(preset);
        Directory.CreateDirectory(folder);
        var target = PathFor(preset.Name);
        var temp = Path.Combine(folder, $"preset_{Guid.NewGuid():N}.tmp");
        try
        {
            File.WriteAllBytes(temp, bytes);
            File.Move(temp, target, overwrite: true);
        }
        finally { if (File.Exists(temp)) File.Delete(temp); }
    }

    public void Delete(string name)
    {
        var path = PathFor(name);
        if (File.Exists(path)) File.Delete(path);
    }

    public static void Export(string path, DacPreset preset) => File.WriteAllBytes(path, PresetCodec.Encode(preset));

    string PathFor(string name) =>
        Path.Combine(folder, Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(name))) + ".json");
}
