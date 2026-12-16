using System.Buffers.Binary;

namespace KMLabs.ZakaInsights.Agents.Services;

/// <summary>Validates the exact bounded WAV format produced by the Financial Chat clients.</summary>
public static class ChatDictationWav
{
    /// <summary>Gets the maximum recording duration in seconds.</summary>
    public const int MaximumSeconds = 60;

    /// <summary>Gets the maximum permitted request size including the WAV header.</summary>
    public const int MaximumBytes = 6 * 1024 * 1024;

    /// <summary>Checks media structure, byte count and duration before provider upload.</summary>
    /// <param name="wave">The complete submitted recording.</param>
    /// <returns>Whether it is a supported 16-bit mono PCM WAV clip between 0.25 and 60 seconds.</returns>
    public static bool IsValid(ReadOnlySpan<byte> wave)
    {
        if (wave.Length <= 44 || wave.Length > MaximumBytes ||
            !wave[..4].SequenceEqual("RIFF"u8) || !wave.Slice(8, 8).SequenceEqual("WAVEfmt "u8) ||
            !wave.Slice(36, 4).SequenceEqual("data"u8))
        {
            return false;
        }

        var size = BinaryPrimitives.ReadUInt32LittleEndian(wave.Slice(4, 4));
        var formatSize = BinaryPrimitives.ReadUInt32LittleEndian(wave.Slice(16, 4));
        var format = BinaryPrimitives.ReadUInt16LittleEndian(wave.Slice(20, 2));
        var channels = BinaryPrimitives.ReadUInt16LittleEndian(wave.Slice(22, 2));
        var rate = BinaryPrimitives.ReadUInt32LittleEndian(wave.Slice(24, 4));
        var byteRate = BinaryPrimitives.ReadUInt32LittleEndian(wave.Slice(28, 4));
        var blockAlign = BinaryPrimitives.ReadUInt16LittleEndian(wave.Slice(32, 2));
        var bits = BinaryPrimitives.ReadUInt16LittleEndian(wave.Slice(34, 2));
        var data = BinaryPrimitives.ReadUInt32LittleEndian(wave.Slice(40, 4));
        return size == wave.Length - 8 && formatSize == 16 && format == 1 && channels == 1 &&
            rate is >= 8000 and <= 48000 && byteRate == rate * 2 && blockAlign == 2 && bits == 16 &&
            data == wave.Length - 44 && data % 2 == 0 && data >= rate / 2 && data <= rate * 2 * MaximumSeconds;
    }
}
