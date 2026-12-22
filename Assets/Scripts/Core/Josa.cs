using System.Text;

namespace DepressionDefense
{
    /// <summary>한국어 조사 자동 선택 (을/를, 이/가, 은/는, 과/와, 으로/로).</summary>
    public static class Josa
    {
        static bool HasFinalConsonant(string word)
        {
            if (string.IsNullOrEmpty(word)) return false;
            return Final(word[word.Length - 1]) > 0;
        }

        /// <summary>받침 번호 (0 = 받침 없음, 8 = ㄹ). 숫자는 읽는 소리로 판단한다.</summary>
        static int Final(char c)
        {
            if (c >= 0xAC00 && c <= 0xD7A3) return (c - 0xAC00) % 28;
            switch (c)
            {
                case '0': case '3': case '6': return 1; // 영, 삼, 육
                case '1': case '7': case '8': return 8; // 일, 칠, 팔 (ㄹ)
                default: return 0;
            }
        }

        public static string EulReul(string word) => word + (HasFinalConsonant(word) ? "을" : "를");
        public static string IGa(string word) => word + (HasFinalConsonant(word) ? "이" : "가");
        public static string EunNeun(string word) => word + (HasFinalConsonant(word) ? "은" : "는");

        // (받침 있을 때, 받침 없을 때) 형태로 적는 표기들
        static readonly (string token, string withFinal, string without)[] Tokens =
        {
            ("을(를)", "을", "를"), ("를(을)", "을", "를"),
            ("이(가)", "이", "가"), ("가(이)", "이", "가"),
            ("은(는)", "은", "는"), ("는(은)", "은", "는"),
            ("과(와)", "과", "와"), ("와(과)", "과", "와"),
            ("으로(로)", "으로", "로"), ("로(으로)", "으로", "로"),
        };

        /// <summary>문장 속 "을(를)" 같은 표기를 바로 앞 글자에 맞는 조사로 바꾼다. 서식 태그와 따옴표는 건너뛰고 본다.</summary>
        public static string Apply(string text)
        {
            if (string.IsNullOrEmpty(text) || text.IndexOf('(') < 0) return text;
            var sb = new StringBuilder(text.Length);
            int i = 0;
            while (i < text.Length)
            {
                bool replaced = false;
                foreach (var t in Tokens)
                {
                    if (string.CompareOrdinal(text, i, t.token, 0, t.token.Length) != 0) continue;
                    int final = PreviousFinal(sb);
                    bool useFinal = t.withFinal == "으로" ? final > 0 && final != 8 : final > 0;
                    sb.Append(useFinal ? t.withFinal : t.without);
                    i += t.token.Length;
                    replaced = true;
                    break;
                }
                if (!replaced) sb.Append(text[i++]);
            }
            return sb.ToString();
        }

        static int PreviousFinal(StringBuilder sb)
        {
            int j = sb.Length - 1;
            while (j >= 0)
            {
                char c = sb[j];
                if (c == '>')
                {
                    // <b>, </color> 같은 서식 태그는 건너뛴다
                    while (j >= 0 && sb[j] != '<') j--;
                    j--;
                    continue;
                }
                if (c == '"' || c == '\'' || c == ')' || c == ']' || c == '’' || c == '”' || c == ' ') { j--; continue; }
                return Final(c);
            }
            return 0;
        }
    }
}
