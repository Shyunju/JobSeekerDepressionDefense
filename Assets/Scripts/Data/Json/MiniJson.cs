using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace DepressionDefense
{
    /// <summary>JSON 문법 오류. Line 은 1부터 센 줄 번호.</summary>
    public class JsonParseException : Exception
    {
        public int Line { get; }
        public JsonParseException(string message, int line) : base($"{line}번째 줄: {message}") { Line = line; }
    }

    /// <summary>
    /// 작은 JSON 파서. 객체는 Dictionary&lt;string, object&gt;, 배열은 List&lt;object&gt;,
    /// 숫자는 double, 그 밖에 string / bool / null 로 읽는다.
    /// 사람이 직접 고치는 파일이라 너그럽게 읽는다: 배열·객체 끝의 쉼표와 // 주석을 허용한다.
    /// 오류가 나면 몇 번째 줄인지 알려준다.
    /// </summary>
    public static class MiniJson
    {
        public static object Parse(string text)
        {
            var p = new Parser(text ?? "");
            p.SkipSpace();
            var value = p.ReadValue();
            p.SkipSpace();
            if (!p.End) throw p.Error("JSON 이 끝난 뒤에 글자가 더 있어요");
            return value;
        }

        class Parser
        {
            readonly string _s;
            int _i;
            int _line = 1;

            public Parser(string s)
            {
                _s = s;
                if (_s.Length > 0 && _s[0] == '\uFEFF') _i = 1; // BOM
            }

            public bool End => _i >= _s.Length;
            char Peek => _i < _s.Length ? _s[_i] : '\0';

            public JsonParseException Error(string message) => new JsonParseException(message, _line);

            char Next()
            {
                char c = _s[_i++];
                if (c == '\n') _line++;
                return c;
            }

            public void SkipSpace()
            {
                while (!End)
                {
                    char c = Peek;
                    if (c == ' ' || c == '\t' || c == '\r' || c == '\n') { Next(); continue; }
                    if (c == '/' && _i + 1 < _s.Length && _s[_i + 1] == '/')
                    {
                        while (!End && Peek != '\n') Next();
                        continue;
                    }
                    break;
                }
            }

            public object ReadValue()
            {
                if (End) throw Error("값이 있어야 할 자리에서 파일이 끝났어요");
                char c = Peek;
                if (c == '{') return ReadObject();
                if (c == '[') return ReadArray();
                if (c == '"') return ReadString();
                if (c == '-' || (c >= '0' && c <= '9')) return ReadNumber();
                if (Match("true")) return true;
                if (Match("false")) return false;
                if (Match("null")) return null;
                throw Error($"알 수 없는 값이에요 ('{c}'). 글자는 \"큰따옴표\"로 감싸야 해요");
            }

            bool Match(string word)
            {
                if (string.CompareOrdinal(_s, _i, word, 0, word.Length) != 0) return false;
                _i += word.Length;
                return true;
            }

            Dictionary<string, object> ReadObject()
            {
                var dict = new Dictionary<string, object>();
                Next(); // {
                while (true)
                {
                    SkipSpace();
                    if (End) throw Error("'}' 로 닫히지 않았어요");
                    if (Peek == '}') { Next(); return dict; }
                    if (Peek != '"') throw Error($"항목 이름은 \"큰따옴표\"로 감싸야 해요 ('{Peek}')");
                    int keyLine = _line;
                    string key = ReadString();
                    SkipSpace();
                    if (Peek != ':') throw Error($"\"{key}\" 뒤에 ':' 이 없어요");
                    Next();
                    SkipSpace();
                    var value = ReadValue();
                    if (dict.ContainsKey(key)) throw new JsonParseException($"\"{key}\" 항목이 두 번 있어요", keyLine);
                    dict[key] = value;
                    SkipSpace();
                    if (Peek == ',') { Next(); continue; }
                    if (Peek == '}') { Next(); return dict; }
                    throw Error($"\"{key}\" 다음에 ',' 나 '}}' 가 와야 해요 (쉼표를 빠뜨렸나요?)");
                }
            }

            List<object> ReadArray()
            {
                var list = new List<object>();
                Next(); // [
                while (true)
                {
                    SkipSpace();
                    if (End) throw Error("']' 로 닫히지 않았어요");
                    if (Peek == ']') { Next(); return list; }
                    list.Add(ReadValue());
                    SkipSpace();
                    if (Peek == ',') { Next(); continue; }
                    if (Peek == ']') { Next(); return list; }
                    throw Error("배열 항목 사이에 ',' 가 와야 해요 (쉼표를 빠뜨렸나요?)");
                }
            }

            string ReadString()
            {
                var sb = new StringBuilder();
                Next(); // "
                while (true)
                {
                    if (End) throw Error("글자가 \" 로 닫히지 않았어요");
                    char c = Next();
                    if (c == '"') return sb.ToString();
                    if (c == '\n') throw Error("글자 안에서 줄을 바꾸려면 \\n 을 쓰세요 (닫는 \" 를 빠뜨렸나요?)");
                    if (c != '\\') { sb.Append(c); continue; }
                    if (End) throw Error("글자가 \" 로 닫히지 않았어요");
                    char e = Next();
                    switch (e)
                    {
                        case '"': sb.Append('"'); break;
                        case '\\': sb.Append('\\'); break;
                        case '/': sb.Append('/'); break;
                        case 'n': sb.Append('\n'); break;
                        case 't': sb.Append('\t'); break;
                        case 'r': sb.Append('\r'); break;
                        case 'b': sb.Append('\b'); break;
                        case 'f': sb.Append('\f'); break;
                        case 'u':
                            if (_i + 4 > _s.Length) throw Error("\\u 뒤에는 16진수 4자리가 와야 해요");
                            sb.Append((char)Convert.ToInt32(_s.Substring(_i, 4), 16));
                            _i += 4;
                            break;
                        default: throw Error($"알 수 없는 \\{e} 예요. 역슬래시를 쓰려면 \\\\ 로 쓰세요");
                    }
                }
            }

            double ReadNumber()
            {
                int start = _i;
                if (Peek == '-') _i++;
                while (!End && (char.IsDigit(Peek) || Peek == '.' || Peek == 'e' || Peek == 'E' || Peek == '+' || Peek == '-')) _i++;
                string num = _s.Substring(start, _i - start);
                if (!double.TryParse(num, NumberStyles.Float, CultureInfo.InvariantCulture, out double d))
                    throw Error($"숫자를 읽을 수 없어요 ({num}). 숫자에는 쉼표를 쓰지 마세요");
                return d;
            }
        }
    }

    /// <summary>
    /// JSON 객체 하나를 읽기 쉽게 감싼 것. 값이 없으면 기본값을 돌려주고,
    /// 형식이 틀리면 Errors 에 적는다. 읽지 않은 항목(오타 등)은 UnusedKeys 로 알 수 있다.
    /// </summary>
    public class JsonObj
    {
        readonly Dictionary<string, object> _d;
        readonly HashSet<string> _used = new HashSet<string>();
        readonly List<KeyValuePair<string, JsonObj>> _children = new List<KeyValuePair<string, JsonObj>>();
        public readonly List<string> Errors;

        public JsonObj(Dictionary<string, object> d, List<string> errors = null)
        {
            _d = d ?? new Dictionary<string, object>();
            Errors = errors ?? new List<string>();
        }

        public bool Has(string key) => _d.ContainsKey(key);

        object Raw(string key)
        {
            _used.Add(key);
            return _d.TryGetValue(key, out var v) ? v : null;
        }

        public string Str(string key, string def = "")
        {
            var v = Raw(key);
            if (v == null) return def;
            if (v is string s) return s;
            if (v is double d) return d.ToString(CultureInfo.InvariantCulture);
            if (v is bool b) return b ? "true" : "false";
            Errors.Add($"\"{key}\" 는 글자여야 해요");
            return def;
        }

        public double Number(string key, double def)
        {
            var v = Raw(key);
            if (v == null) return def;
            if (v is double d) return d;
            if (v is string s && double.TryParse(s.Replace(",", ""), NumberStyles.Float, CultureInfo.InvariantCulture, out d)) return d;
            Errors.Add($"\"{key}\" 는 숫자여야 해요");
            return def;
        }

        public int Int(string key, int def = 0) => (int)Math.Round(Number(key, def));
        public float Float(string key, float def = 0f) => (float)Number(key, def);

        public bool Bool(string key, bool def = false)
        {
            var v = Raw(key);
            if (v == null) return def;
            if (v is bool b) return b;
            Errors.Add($"\"{key}\" 는 true 나 false 여야 해요");
            return def;
        }

        /// <summary>글자 배열. 글자 하나만 적어도 배열로 읽는다.</summary>
        public string[] StrArray(string key)
        {
            var v = Raw(key);
            if (v == null) return new string[0];
            if (v is string s) return new[] { s };
            if (v is List<object> list)
            {
                var result = new List<string>();
                foreach (var item in list)
                    if (item is string str) result.Add(str);
                    else Errors.Add($"\"{key}\" 안에는 글자만 넣을 수 있어요");
                return result.ToArray();
            }
            Errors.Add($"\"{key}\" 는 글자 배열이어야 해요");
            return new string[0];
        }

        public int[] IntArray(string key)
        {
            var v = Raw(key);
            if (v == null) return new int[0];
            if (v is double one) return new[] { (int)Math.Round(one) };
            if (v is List<object> list)
            {
                var result = new List<int>();
                foreach (var item in list)
                    if (item is double d) result.Add((int)Math.Round(d));
                    else Errors.Add($"\"{key}\" 안에는 숫자만 넣을 수 있어요");
                return result.ToArray();
            }
            Errors.Add($"\"{key}\" 는 숫자 배열이어야 해요");
            return new int[0];
        }

        /// <summary>안쪽 객체. 없으면 빈 객체 (오류 목록은 공유한다).</summary>
        public JsonObj Obj(string key)
        {
            var v = Raw(key);
            if (v is Dictionary<string, object> d)
            {
                var child = new JsonObj(d, Errors);
                _children.Add(new KeyValuePair<string, JsonObj>(key, child));
                return child;
            }
            if (v != null) Errors.Add($"\"{key}\" 는 {{ }} 객체여야 해요");
            return new JsonObj(null, Errors);
        }

        /// <summary>객체 배열 (예: "actions": [ {...}, {...} ]).</summary>
        public List<Dictionary<string, object>> ObjList(string key)
        {
            var result = new List<Dictionary<string, object>>();
            var v = Raw(key);
            if (v == null) return result;
            if (v is List<object> list)
            {
                foreach (var item in list)
                    if (item is Dictionary<string, object> d) result.Add(d);
                    else Errors.Add($"\"{key}\" 안에는 {{ }} 객체만 넣을 수 있어요");
                return result;
            }
            Errors.Add($"\"{key}\" 는 [ ] 배열이어야 해요");
            return result;
        }

        public IEnumerable<string> Keys => _d.Keys;

        public IEnumerable<string> UnusedKeys
        {
            get
            {
                foreach (var k in _d.Keys)
                    if (!_used.Contains(k)) yield return k;
                foreach (var c in _children)
                    foreach (var k in c.Value.UnusedKeys)
                        yield return $"{c.Key}.{k}";
            }
        }
    }
}
