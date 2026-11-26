using System.Globalization;

namespace LetecielDesk.Dac;

/// <summary>Wire format of the LETECIEL DAC vendor commands (Comtrue CT7601 + CS43198: Magivant, Magic Flute).</summary>
public static class DacProtocol
{
    public const ushort VendorId = 0x2FC6;

    public const byte CmdFilter = 1, CmdGain = 2, CmdVolume = 4, CmdBalance = 5, CmdLed = 6;
    public const byte ReadFirmware = 0xA0, ReadSampleRate = 0xA1, ReadVolume = 0xA2, ReadSettings = 0xA3, ReadAmpMode = 0xA4;

    public static bool IsSupported(ushort vendorId, ushort productId) =>
        vendorId == VendorId && productId is 0xF13A or 0xF13B;

    public static byte[] CreatePayload(byte commandId, byte value1 = 0, byte value2 = 0, byte value3 = 0)
    {
        var payload = new byte[] { 0xC1, 0xA7, commandId, value1, value2, value3, 0 };
        int sum = 0;
        for (int i = 0; i < 6; i++) sum += payload[i];
        payload[6] = (byte)(sum & 0xFF);
        return payload;
    }
}

public static class DacVolume
{
    /// <summary>Attenuation register for each of the 61 volume steps (index 0 = mute, 60 = 0 dBFS).</summary>
    public static readonly int[] Registers =
    {
        0xFF, 0xC8, 0xB4, 0xAA, 0xA0, 0x96, 0x8C, 0x82, 0x7A, 0x74,
        0x6E, 0x6A, 0x66, 0x62, 0x5E, 0x5A, 0x58, 0x56, 0x54, 0x52,
        0x50, 0x4E, 0x4C, 0x4A, 0x48, 0x46, 0x44, 0x42, 0x40, 0x3E,
        0x3C, 0x3A, 0x38, 0x36, 0x34, 0x32, 0x30, 0x2E, 0x2C, 0x2A,
        0x28, 0x26, 0x24, 0x22, 0x20, 0x1E, 0x1C, 0x1A, 0x18, 0x16,
        0x14, 0x12, 0x10, 0x0E, 0x0C, 0x0A, 0x08, 0x06, 0x04, 0x02, 0x00
    };

    public const int MaxIndex = 60;

    public static int ClosestIndex(int raw)
    {
        int best = 0;
        for (int i = 1; i < Registers.Length; i++)
            if (Math.Abs(Registers[i] - raw) < Math.Abs(Registers[best] - raw)) best = i;
        return best;
    }

    /// <summary>Clamps a register so it never exceeds the user's maximum volume step.</summary>
    public static int Limit(int raw, int maxVolumeIndex) =>
        Math.Clamp(raw, Registers[Math.Clamp(maxVolumeIndex, 10, MaxIndex)], 0xFF);
}

public static class Cs43198
{
    static readonly CultureInfo Inv = CultureInfo.InvariantCulture;

    public static string FormatDb(int raw)
    {
        raw = Math.Clamp(raw, 0, 0xFF);
        if (raw == 0xFF) return "MUTE";
        return raw == 0 ? "0.0" : (-(raw * 0.5)).ToString("0.0", Inv);
    }

    public static string FormatVrms(int raw, bool highGain)
    {
        raw = Math.Clamp(raw, 0, 0xFF);
        if (raw == 0xFF) return "0.00 Vrms";
        double vrms = (highGain ? 2.0 : 1.0) * Math.Pow(10, -(raw * 0.5) / 20.0);
        return vrms < 0.01 ? (vrms * 1000).ToString("0.0", Inv) + " mVrms" : vrms.ToString("0.00", Inv) + " Vrms";
    }

    public static string FormatBalance(int step)
    {
        if (step == 0) return L.Center;
        // Positive steps attenuate the left channel, so the image leans right.
        string bias = step > 0 ? L.Right : L.Left;
        string cut = step > 0 ? L.Left : L.Right;
        return L.F(L.BalanceBias, bias, cut, Math.Abs(step) * 0.5);
    }

    public static string DecodeSampleRate(int code) => (code & 0xFF) switch
    {
        0x00 => L.Standby,
        0x01 or 0x10 => "PCM 44.1 kHz",
        0x02 or 0x11 => "PCM 48.0 kHz",
        0x03 or 0x12 => "PCM 88.2 kHz",
        0x04 or 0x13 => "PCM 96.0 kHz",
        0x05 or 0x14 => "PCM 176.4 kHz",
        0x06 or 0x15 => "PCM 192.0 kHz",
        0x07 or 0x16 => "PCM 352.8 kHz",
        0x08 or 0x17 => "PCM 384.0 kHz",
        0x20 => "DSD64",
        0x21 => "DSD128",
        0x22 => "DSD256",
        var c => string.Format(Inv, "PCM/DSD (0x{0:X2})", c)
    };
}
