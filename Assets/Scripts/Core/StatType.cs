using System;

namespace DepressionDefense
{
    /// <summary>주인공의 6가지 스탯.</summary>
    public enum StatType
    {
        Depression = 0, // 우울도 (높을수록 나쁨, 100 도달 시 게임오버)
        Motivation = 1, // 의욕도 (성장 효율에 영향)
        Fullness = 2,   // 포만도 (매 행동마다 감소, 낮으면 우울도 증가)
        Stamina = 3,    // 체력 (0이 되면 쓰러짐)
        Money = 4,      // 재력 (원 단위, 상한 없음)
        Growth = 5,     // 성장도 (취업 성공의 핵심)
    }

    public static class StatTypeExtensions
    {
        public static readonly StatType[] All = (StatType[])Enum.GetValues(typeof(StatType));
        public static int Count => All.Length;

        public static string DisplayName(this StatType t)
        {
            switch (t)
            {
                case StatType.Depression: return "우울도";
                case StatType.Motivation: return "의욕도";
                case StatType.Fullness: return "포만도";
                case StatType.Stamina: return "체력";
                case StatType.Money: return "재력";
                case StatType.Growth: return "성장도";
                default: return t.ToString();
            }
        }

        /// <summary>0~100 범위로 제한되는 스탯인지 (재력만 상한 없음).</summary>
        public static bool IsCapped(this StatType t) => t != StatType.Money;

        /// <summary>값이 오를수록 나쁜 스탯인지.</summary>
        public static bool HigherIsBad(this StatType t) => t == StatType.Depression;

        public static string FormatValue(this StatType t, int value)
        {
            return t == StatType.Money ? $"{value:N0}원" : value.ToString();
        }

        public static string FormatDelta(this StatType t, int delta)
        {
            string sign = delta > 0 ? "+" : "";
            return t == StatType.Money ? $"{sign}{delta:N0}원" : $"{sign}{delta}";
        }
    }
}
