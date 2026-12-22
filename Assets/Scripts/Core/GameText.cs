using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

namespace DepressionDefense
{
    /// <summary>
    /// 로그, 휴대폰 알림, 안내 문구 모음 (Resources/DepressionDefense/Data/texts.json).
    ///
    /// 파일은 묶음별로 나눠 적는다. { "night": { "broke": "..." } } 는 "night.broke" 로 찾는다.
    ///  - 문구 안의 {이름} 은 코드가 넘겨준 값으로 바뀐다. 예: "(우울 +{amount})"
    ///  - 값을 [ "문장1", "문장2" ] 배열로 적으면 그중 하나를 무작위로 고른다.
    ///  - 을(를), 이(가), 은(는), 과(와), 으로(로) 는 앞 글자에 맞춰 자동으로 골라진다. 예: "{action}을(를) 하지 못했다"
    /// 없는 문구를 찾으면 [이름] 을 보여주고 콘솔에 한 번 경고한다.
    /// </summary>
    public static class GameText
    {
        public const string FileName = "texts";
        static Dictionary<string, string[]> _texts;
        static readonly HashSet<string> _warned = new HashSet<string>();

        public static void Load()
        {
            _texts = new Dictionary<string, string[]>();
            _warned.Clear();
            var asset = Resources.Load<TextAsset>(ContentLoader.DataFolder + FileName);
            if (asset == null)
            {
                Debug.LogError($"[DepressionDefense] Resources/{ContentLoader.DataFolder}{FileName}.json 파일이 없어요. 문구가 [이름] 으로 표시됩니다.");
                return;
            }
            try
            {
                if (MiniJson.Parse(asset.text) is Dictionary<string, object> root) Flatten("", root);
                else Debug.LogError($"[DepressionDefense] {FileName}.json: 전체가 {{ }} 로 감싸져 있어야 해요.");
            }
            catch (JsonParseException e)
            {
                Debug.LogError($"[DepressionDefense] {FileName}.json 문법 오류 · {e.Message}");
            }
        }

        static void Flatten(string prefix, Dictionary<string, object> dict)
        {
            foreach (var kv in dict)
            {
                string key = prefix.Length == 0 ? kv.Key : $"{prefix}.{kv.Key}";
                switch (kv.Value)
                {
                    case Dictionary<string, object> child:
                        Flatten(key, child);
                        break;
                    case string s:
                        _texts[key] = new[] { s };
                        break;
                    case List<object> list:
                        var arr = new List<string>();
                        foreach (var item in list)
                            if (item is string str) arr.Add(str);
                        if (arr.Count != list.Count)
                            Debug.LogWarning($"[DepressionDefense] {FileName}.json \"{key}\": 배열 안에는 글자만 넣을 수 있어요.");
                        _texts[key] = arr.ToArray();
                        break;
                    default:
                        Debug.LogWarning($"[DepressionDefense] {FileName}.json \"{key}\": 글자나 글자 배열이어야 해요.");
                        break;
                }
            }
        }

        static bool TryGetAll(string key, out string[] values)
        {
            if (_texts == null) Load();
            if (_texts.TryGetValue(key, out values) && values.Length > 0) return true;
            if (_warned.Add(key)) Debug.LogWarning($"[DepressionDefense] {FileName}.json 에 \"{key}\" 문구가 없어요.");
            return false;
        }

        public static bool Has(string key)
        {
            if (_texts == null) Load();
            return _texts.ContainsKey(key);
        }

        /// <summary>문구를 찾아 {이름} 을 채운다. 배열이면 무작위로 하나.</summary>
        public static string Get(string key, params (string name, object value)[] args)
        {
            if (!TryGetAll(key, out var values)) return $"[{key}]";
            string text = values.Length == 1 ? values[0] : values[Random.Range(0, values.Length)];
            return Format(text, args);
        }

        /// <summary>배열 문구 전체 (예: 엄마 메시지 목록).</summary>
        public static string[] GetAll(string key) => TryGetAll(key, out var values) ? values : new[] { $"[{key}]" };

        public static string Format(string text, params (string name, object value)[] args)
        {
            if (string.IsNullOrEmpty(text)) return text;
            if (args != null)
                foreach (var (name, value) in args)
                    text = text.Replace("{" + name + "}", value is System.IFormattable f
                        ? f.ToString(null, CultureInfo.InvariantCulture)
                        : value?.ToString() ?? "");
            return Josa.Apply(text);
        }

        /// <summary>금액 표시용 (50000 → "50,000").</summary>
        public static string Won(int amount) => amount.ToString("N0", CultureInfo.InvariantCulture);
    }
}
