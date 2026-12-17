using System.Text;

namespace RealHoliday.Core;

/// <summary>Чтение текста: сначала UTF-8 (BOM отбрасывается), при некорректных байтах — CP1251.</summary>
public static class TextFileDecoder
{
    private static readonly UTF8Encoding StrictUtf8 = new(encoderShouldEmitUTF8Identifier: false, throwOnInvalidBytes: true);
    private static readonly Lazy<Encoding> Cp1251 = new(() =>
    {
#if NET
        // В .NET Framework CP1251 встроена, в современном .NET её нужно подключить.
        Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);
#endif
        return Encoding.GetEncoding(1251);
    });

    /// <summary>CP1251, которая не подменяет непредставимые символы вопросами, а бросает EncoderFallbackException.</summary>
    internal static Encoding Cp1251Strict => Encoding.GetEncoding(Cp1251.Value.CodePage, EncoderFallback.ExceptionFallback, DecoderFallback.ReplacementFallback);

    /// <summary>Байты — корректный UTF-8 (с BOM или без); иначе файл читается как CP1251.</summary>
    public static bool IsUtf8(byte[] bytes)
    {
        var offset = bytes.Length >= 3 && bytes[0] == 0xEF && bytes[1] == 0xBB && bytes[2] == 0xBF ? 3 : 0;
        try
        {
            StrictUtf8.GetString(bytes, offset, bytes.Length - offset);
            return true;
        }
        catch (DecoderFallbackException)
        {
            return false;
        }
    }

    public static string Decode(byte[] bytes)
    {
        var offset = bytes.Length >= 3 && bytes[0] == 0xEF && bytes[1] == 0xBB && bytes[2] == 0xBF ? 3 : 0;
        try
        {
            return StrictUtf8.GetString(bytes, offset, bytes.Length - offset);
        }
        catch (DecoderFallbackException)
        {
            return Cp1251.Value.GetString(bytes, offset, bytes.Length - offset);
        }
    }
}
