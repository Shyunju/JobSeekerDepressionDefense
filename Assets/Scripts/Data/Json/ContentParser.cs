using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using UnityEngine;

namespace DepressionDefense
{
    /// <summary>
    /// JSON 에 사람이 읽기 쉬운 형태로 적은 값을 게임 데이터로 바꾼다.
    ///  - 효과: "우울 +4, 의욕 -6, 재력 -50,000"
    ///  - 조건: "지식 >= 30, 우울 <= 40", "재력 < 50000"
    ///  - 스탯 이름은 화면 이름(우울도), 짧은 이름(우울), 영어 이름(Depression) 모두 쓸 수 있다.
    ///  - 종류 값(카테고리, 이벤트 종류 등)은 한국어나 영어로 쓸 수 있다.
    /// </summary>
    public static class ContentParser
    {
        static Dictionary<string, StatType> _statNames;

        static Dictionary<string, StatType> StatNames
        {
            get
            {
                if (_statNames != null) return _statNames;
                _statNames = new Dictionary<string, StatType>(StringComparer.OrdinalIgnoreCase);
                foreach (var t in StatTypeExtensions.All)
                {
                    _statNames[t.DisplayName()] = t;
                    _statNames[t.ShortName()] = t;
                    _statNames[t.ToString()] = t;
                }
                _statNames["돈"] = StatType.Money;
                _statNames["잔고"] = StatType.Money;
                _statNames["통장 잔고"] = StatType.Money;
                _statNames["포트폴리오"] = StatType.Portfolio;
                return _statNames;
            }
        }

        public static bool TryParseStat(string name, out StatType stat) => StatNames.TryGetValue(name.Trim(), out stat);

        /// <summary>쉼표로 나눈다. 숫자 안의 쉼표(50,000)는 나누지 않는다.</summary>
        static string[] SplitList(string text) => Regex.Split(text, @",(?!\d{3}(?!\d))");

        static readonly Regex EffectPattern = new Regex(@"^(.+?)\s*([+-]\s*[\d,]+|[\d,]+)$");

        /// <summary>"우울 +4, 의욕 -6" → 스탯 변화 목록. 잘못된 부분은 errors 에 적고 건너뛴다.</summary>
        public static List<StatDelta> ParseEffects(string text, List<string> errors, string field = "effects")
        {
            var list = new List<StatDelta>();
            if (string.IsNullOrWhiteSpace(text)) return list;
            foreach (var raw in SplitList(text))
            {
                string part = raw.Trim();
                if (part.Length == 0) continue;
                var m = EffectPattern.Match(part);
                if (!m.Success)
                {
                    errors.Add($"\"{field}\" 의 '{part}' 를 읽을 수 없어요 (예: 우울 +4)");
                    continue;
                }
                if (!TryParseStat(m.Groups[1].Value, out var stat))
                {
                    errors.Add($"\"{field}\" 에 모르는 스탯 이름 '{m.Groups[1].Value.Trim()}' 이 있어요");
                    continue;
                }
                string num = m.Groups[2].Value.Replace(",", "").Replace(" ", "");
                if (!int.TryParse(num, out int amount))
                {
                    errors.Add($"\"{field}\" 의 '{part}' 숫자를 읽을 수 없어요");
                    continue;
                }
                list.Add(new StatDelta(stat, amount));
            }
            return list;
        }

        static readonly Regex ConditionPattern = new Regex(@"^(.+?)\s*(>=|<=|>|<|=)\s*(-?[\d,]+)$");

        /// <summary>"지식 >= 30, 재력 < 50000" → 조건 목록. 같은 스탯을 두 번 쓰면 범위가 된다 (예: "우울 >= 30, 우울 <= 60").</summary>
        public static List<StatCondition> ParseConditions(string text, List<string> errors, string field = "condition")
        {
            var list = new List<StatCondition>();
            if (string.IsNullOrWhiteSpace(text)) return list;
            foreach (var raw in SplitList(text))
            {
                string part = raw.Trim();
                if (part.Length == 0) continue;
                var m = ConditionPattern.Match(part);
                if (!m.Success)
                {
                    errors.Add($"\"{field}\" 의 '{part}' 를 읽을 수 없어요 (예: 지식 >= 30)");
                    continue;
                }
                if (!TryParseStat(m.Groups[1].Value, out var stat))
                {
                    errors.Add($"\"{field}\" 에 모르는 스탯 이름 '{m.Groups[1].Value.Trim()}' 이 있어요");
                    continue;
                }
                if (!int.TryParse(m.Groups[3].Value.Replace(",", ""), out int v))
                {
                    errors.Add($"\"{field}\" 의 '{part}' 숫자를 읽을 수 없어요");
                    continue;
                }

                var c = list.Find(x => x.stat == stat);
                if (c == null)
                {
                    c = new StatCondition(stat, 0);
                    list.Add(c);
                }
                switch (m.Groups[2].Value)
                {
                    case ">=": c.min = v; break;
                    case ">": c.min = v + 1; break;
                    case "<=": c.max = v; break;
                    case "<": c.max = v - 1; break;
                    case "=": c.min = v; c.max = v; break;
                }
            }
            return list;
        }

        /// <summary>"study >= 10" → 행동 횟수 조건 (행동 id 사용).</summary>
        public static List<ActionCountCondition> ParseActionConditions(string text, List<string> errors, string field = "actionCondition")
        {
            var list = new List<ActionCountCondition>();
            if (string.IsNullOrWhiteSpace(text)) return list;
            foreach (var raw in SplitList(text))
            {
                string part = raw.Trim();
                if (part.Length == 0) continue;
                var m = Regex.Match(part, @"^(\S+)\s*>=\s*(\d+)$");
                if (!m.Success)
                {
                    errors.Add($"\"{field}\" 의 '{part}' 를 읽을 수 없어요 (예: study >= 10)");
                    continue;
                }
                list.Add(new ActionCountCondition(m.Groups[1].Value, int.Parse(m.Groups[2].Value)));
            }
            return list;
        }

        /// <summary>"#D14752" → 색. 비었거나 틀리면 기본색.</summary>
        public static Color ParseColor(string hex, Color fallback, List<string> errors, string field = "color")
        {
            if (string.IsNullOrWhiteSpace(hex)) return fallback;
            if (ColorUtility.TryParseHtmlString(hex.Trim(), out var c)) return c;
            errors.Add($"\"{field}\" 의 색 '{hex}' 를 읽을 수 없어요 (예: #D14752)");
            return fallback;
        }

        /// <summary>한국어/영어 이름으로 종류 값을 찾는다. 없으면 기본값과 함께 오류를 적는다.</summary>
        public static T ParseEnum<T>(string text, T fallback, List<string> errors, string field, params (string name, T value)[] aliases)
            where T : struct
        {
            if (string.IsNullOrWhiteSpace(text)) return fallback;
            string key = text.Replace(" ", "");
            foreach (var a in aliases)
                if (string.Equals(a.name.Replace(" ", ""), key, StringComparison.OrdinalIgnoreCase)) return a.value;
            if (Enum.TryParse(text.Trim(), true, out T parsed)) return parsed;
            var names = new List<string>();
            foreach (var a in aliases) names.Add(a.name);
            errors.Add($"\"{field}\" 값 '{text}' 를 모르겠어요 ({string.Join(" / ", names)} 중 하나)");
            return fallback;
        }

        public static ActionCategory ParseCategory(string text, List<string> errors) =>
            ParseEnum(text, ActionCategory.Career, errors, "category",
                ("취업 준비", ActionCategory.Career), ("휴식", ActionCategory.Rest), ("생활", ActionCategory.Life));

        public static GameEventKind ParseEventKind(string text, List<string> errors) =>
            ParseEnum(text, GameEventKind.Random, errors, "kind",
                ("돌발", GameEventKind.Random), ("시즌", GameEventKind.Season), ("필수", GameEventKind.Required));

        public static EventOccurrence ParseOccurrence(string text, EventOccurrence fallback, List<string> errors) =>
            ParseEnum(text, fallback, errors, "occurrence",
                ("날짜 고정", EventOccurrence.FixedDays), ("매일 확률", EventOccurrence.DailyChance), ("무작위 하루", EventOccurrence.RandomDayOnce));

        public static EventCheckTiming ParseCheckTiming(string text, List<string> errors) =>
            ParseEnum(text, EventCheckTiming.AtStart, errors, "checkAt",
                ("시작", EventCheckTiming.AtStart), ("끝", EventCheckTiming.AtEnd), ("발생", EventCheckTiming.OnOccur));

        public static EndingTiming ParseEndingTiming(string text, List<string> errors) =>
            ParseEnum(text, EndingTiming.Final, errors, "timing",
                ("즉시", EndingTiming.Immediate), ("최종", EndingTiming.Final));
    }
}
