using System.Globalization;
using System.Text;

namespace RealHoliday.Core;

/// <summary>
/// Минимальный JSON для settings.json: объект верхнего уровня с простыми значениями.
/// System.Text.Json под .NET Framework — это ещё ~1,5 МБ библиотек рядом с exe, поэтому разбор свой.
/// Вложенные объекты и массивы допускаются, но пропускаются. Некорректный JSON — <see cref="FormatException"/>.
/// </summary>
internal static class FlatJson
{
    /// <summary>Значение свойства: <see cref="string"/>, <see cref="bool"/>, <see cref="JsonNumber"/> или null (null, объект, массив).</summary>
    public static Dictionary<string, object?>? ParseObject(string json)
    {
        var reader = new Reader(json);
        reader.SkipWhitespace();
        if (reader.Peek() != '{')
        {
            // Корректный JSON, но не объект: настроек в нём нет.
            reader.ReadValue();
            reader.ExpectEnd();
            return null;
        }
        var result = reader.ReadObject();
        reader.ExpectEnd();
        return result;
    }

    /// <summary>Число в исходной записи: целое оно или нет, решает тот, кто читает.</summary>
    public readonly record struct JsonNumber(string Text)
    {
        public int? AsInt() =>
            Text.IndexOfAny(['.', 'e', 'E']) < 0 && int.TryParse(Text, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out var i) ? i : null;

        public double? AsDouble() =>
            double.TryParse(Text, NumberStyles.Float, CultureInfo.InvariantCulture, out var d) ? d : null;
    }

    private sealed class Reader(string text)
    {
        private int _pos;

        public char Peek() => _pos < text.Length ? text[_pos] : '\0';

        public void SkipWhitespace()
        {
            while (_pos < text.Length && text[_pos] is ' ' or '\t' or '\r' or '\n')
                _pos++;
        }

        public void ExpectEnd()
        {
            SkipWhitespace();
            if (_pos != text.Length)
                throw Error("unexpected text after the value");
        }

        public Dictionary<string, object?> ReadObject()
        {
            Expect('{');
            var result = new Dictionary<string, object?>(StringComparer.Ordinal);
            SkipWhitespace();
            if (Peek() == '}')
            {
                _pos++;
                return result;
            }
            while (true)
            {
                SkipWhitespace();
                var name = ReadString();
                SkipWhitespace();
                Expect(':');
                result[name] = ReadValue();
                SkipWhitespace();
                if (Peek() == ',')
                {
                    _pos++;
                    continue;
                }
                Expect('}');
                return result;
            }
        }

        public object? ReadValue()
        {
            SkipWhitespace();
            switch (Peek())
            {
                case '{':
                    ReadObject();
                    return null;
                case '[':
                    ReadArray();
                    return null;
                case '"':
                    return ReadString();
                case 't':
                    ExpectWord("true");
                    return true;
                case 'f':
                    ExpectWord("false");
                    return false;
                case 'n':
                    ExpectWord("null");
                    return null;
                default:
                    return ReadNumber();
            }
        }

        private void ReadArray()
        {
            Expect('[');
            SkipWhitespace();
            if (Peek() == ']')
            {
                _pos++;
                return;
            }
            while (true)
            {
                ReadValue();
                SkipWhitespace();
                if (Peek() == ',')
                {
                    _pos++;
                    continue;
                }
                Expect(']');
                return;
            }
        }

        private string ReadString()
        {
            Expect('"');
            var sb = new StringBuilder();
            while (true)
            {
                if (_pos >= text.Length)
                    throw Error("unterminated string");
                var c = text[_pos++];
                if (c == '"')
                    return sb.ToString();
                if (c < ' ')
                    throw Error("control character in string");
                if (c != '\\')
                {
                    sb.Append(c);
                    continue;
                }
                if (_pos >= text.Length)
                    throw Error("unterminated escape");
                var e = text[_pos++];
                switch (e)
                {
                    case '"': sb.Append('"'); break;
                    case '\\': sb.Append('\\'); break;
                    case '/': sb.Append('/'); break;
                    case 'b': sb.Append('\b'); break;
                    case 'f': sb.Append('\f'); break;
                    case 'n': sb.Append('\n'); break;
                    case 'r': sb.Append('\r'); break;
                    case 't': sb.Append('\t'); break;
                    case 'u':
                        if (_pos + 4 > text.Length
                            || !int.TryParse(text.Substring(_pos, 4), NumberStyles.AllowHexSpecifier, CultureInfo.InvariantCulture, out var code))
                            throw Error("bad \\u escape");
                        sb.Append((char)code);
                        _pos += 4;
                        break;
                    default:
                        throw Error("bad escape");
                }
            }
        }

        // JSON: -?(0|[1-9]\d*)(\.\d+)?([eE][+-]?\d+)?
        private JsonNumber ReadNumber()
        {
            var start = _pos;
            if (Peek() == '-')
                _pos++;
            if (Peek() == '0')
                _pos++;
            else if (Peek() is >= '1' and <= '9')
                SkipDigits();
            else
                throw Error("value expected");
            if (Peek() == '.')
            {
                _pos++;
                if (!IsDigit(Peek()))
                    throw Error("digit expected");
                SkipDigits();
            }
            if (Peek() is 'e' or 'E')
            {
                _pos++;
                if (Peek() is '+' or '-')
                    _pos++;
                if (!IsDigit(Peek()))
                    throw Error("digit expected");
                SkipDigits();
            }
            return new JsonNumber(text.Substring(start, _pos - start));
        }

        private void SkipDigits()
        {
            while (IsDigit(Peek()))
                _pos++;
        }

        private static bool IsDigit(char c) => c is >= '0' and <= '9';

        private void Expect(char c)
        {
            if (Peek() != c)
                throw Error($"'{c}' expected");
            _pos++;
        }

        private void ExpectWord(string word)
        {
            if (string.CompareOrdinal(text, _pos, word, 0, word.Length) != 0)
                throw Error($"'{word}' expected");
            _pos += word.Length;
        }

        private FormatException Error(string message) => new($"JSON: {message} at position {_pos}.");
    }

    /// <summary>Строит объект с отступами, как в прежнем settings.json.</summary>
    public sealed class Writer
    {
        private readonly StringBuilder _sb = new("{");
        private bool _first = true;

        public Writer Number(string name, double value) =>
            Raw(name, value.ToString("R", CultureInfo.InvariantCulture));

        public Writer Number(string name, int value) => Raw(name, value.ToString(CultureInfo.InvariantCulture));

        public Writer Bool(string name, bool value) => Raw(name, value ? "true" : "false");

        public Writer String(string name, string value) => Raw(name, Quote(value));

        public override string ToString() => _sb + (_first ? "}" : "\n}");

        private Writer Raw(string name, string value)
        {
            _sb.Append(_first ? "\n  " : ",\n  ").Append(Quote(name)).Append(": ").Append(value);
            _first = false;
            return this;
        }

        private static string Quote(string s)
        {
            var sb = new StringBuilder("\"");
            foreach (var c in s)
            {
                switch (c)
                {
                    case '"': sb.Append("\\\""); break;
                    case '\\': sb.Append("\\\\"); break;
                    case '\n': sb.Append("\\n"); break;
                    case '\r': sb.Append("\\r"); break;
                    case '\t': sb.Append("\\t"); break;
                    default:
                        if (c < ' ')
                            sb.Append("\\u").Append(((int)c).ToString("x4", CultureInfo.InvariantCulture));
                        else
                            sb.Append(c);
                        break;
                }
            }
            return sb.Append('"').ToString();
        }
    }
}
