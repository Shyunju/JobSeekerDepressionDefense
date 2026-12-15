namespace DepressionDefense
{
    /// <summary>한국어 조사 자동 선택 (을/를, 이/가, 은/는).</summary>
    public static class Josa
    {
        static bool HasFinalConsonant(string word)
        {
            if (string.IsNullOrEmpty(word)) return false;
            char c = word[word.Length - 1];
            if (c < 0xAC00 || c > 0xD7A3) return false;
            return (c - 0xAC00) % 28 != 0;
        }

        public static string EulReul(string word) => word + (HasFinalConsonant(word) ? "을" : "를");
        public static string IGa(string word) => word + (HasFinalConsonant(word) ? "이" : "가");
        public static string EunNeun(string word) => word + (HasFinalConsonant(word) ? "은" : "는");
    }
}
