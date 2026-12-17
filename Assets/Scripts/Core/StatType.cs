using System;

namespace DepressionDefense
{
    /// <summary>
    /// 주인공의 11가지 스탯 (기획서 v0.2 5장).
    /// 숫자 값은 에셋/씬에 저장되므로 순서를 바꾸지 말고 뒤에 추가할 것.
    /// </summary>
    public enum StatType
    {
        // 상태
        Depression = 0, // 우울도 (높을수록 나쁨, 100 도달 시 게임오버)
        Motivation = 1, // 의욕도 (역량 성장 효율에 영향)
        Fullness = 2,   // 포만도 (1시간마다 감소, 낮으면 우울도 증가)
        Stamina = 3,    // 체력 (0이 되면 쓰러짐)
        Money = 4,      // 재력 (원 단위, 상한 없음)

        // 역량
        DevSkill = 5,   // 개발력 (v0.1 의 성장도를 대체)
        Portfolio = 6,  // 포트폴리오 완성도 (%)
        Documents = 7,  // 서류 완성도 (%)
        Knowledge = 8,  // 지식 (줄어들지 않음)

        // 마음
        SelfEsteem = 9, // 자존감 (우울도 증가 속도에 영향)
        Bond = 10,      // 유대감 (매일 밤 감소, 낮으면 고립)
    }

    public enum StatGroup
    {
        State,   // 상태: 상단 바에 표시
        Ability, // 역량: 주인공 패널에 표시
        Mind,    // 마음: 주인공 패널에 표시
    }

    public static class StatTypeExtensions
    {
        public static readonly StatType[] All = (StatType[])Enum.GetValues(typeof(StatType));
        public static int Count => All.Length;

        public static StatGroup Group(this StatType t)
        {
            switch (t)
            {
                case StatType.DevSkill:
                case StatType.Portfolio:
                case StatType.Documents:
                case StatType.Knowledge:
                    return StatGroup.Ability;
                case StatType.SelfEsteem:
                case StatType.Bond:
                    return StatGroup.Mind;
                default:
                    return StatGroup.State;
            }
        }

        public static string DisplayName(this StatGroup g)
        {
            switch (g)
            {
                case StatGroup.State: return "상태";
                case StatGroup.Ability: return "역량";
                case StatGroup.Mind: return "마음";
                default: return g.ToString();
            }
        }

        public static string DisplayName(this StatType t)
        {
            switch (t)
            {
                case StatType.Depression: return "우울도";
                case StatType.Motivation: return "의욕도";
                case StatType.Fullness: return "포만도";
                case StatType.Stamina: return "체력";
                case StatType.Money: return "재력";
                case StatType.DevSkill: return "개발력";
                case StatType.Portfolio: return "포트폴리오 완성도";
                case StatType.Documents: return "서류 완성도";
                case StatType.Knowledge: return "지식";
                case StatType.SelfEsteem: return "자존감";
                case StatType.Bond: return "유대감";
                default: return t.ToString();
            }
        }

        /// <summary>로그, 버튼처럼 좁은 곳에 쓰는 짧은 이름.</summary>
        public static string ShortName(this StatType t)
        {
            switch (t)
            {
                case StatType.Depression: return "우울";
                case StatType.Motivation: return "의욕";
                case StatType.Fullness: return "포만";
                case StatType.Portfolio: return "포폴";
                case StatType.Documents: return "서류";
                default: return t.DisplayName();
            }
        }

        /// <summary>0~100 범위로 제한되는 스탯인지 (재력만 상한 없음).</summary>
        public static bool IsCapped(this StatType t) => t != StatType.Money;

        /// <summary>값이 오를수록 나쁜 스탯인지.</summary>
        public static bool HigherIsBad(this StatType t) => t == StatType.Depression;

        /// <summary>% 로 표시하는 스탯인지 (포트폴리오, 서류).</summary>
        public static bool IsPercent(this StatType t) => t == StatType.Portfolio || t == StatType.Documents;

        /// <summary>역량 스탯인지. 오를 때 의욕·우울 보정이 곱해진다.</summary>
        public static bool IsAbility(this StatType t) => t.Group() == StatGroup.Ability;

        /// <summary>줄어들지 않는 스탯인지 (지식).</summary>
        public static bool NeverDecreases(this StatType t) => t == StatType.Knowledge;

        public static string FormatValue(this StatType t, int value)
        {
            if (t == StatType.Money) return $"{value:N0}원";
            if (t.IsPercent()) return $"{value}%";
            return value.ToString();
        }

        public static string FormatDelta(this StatType t, int delta)
        {
            string sign = delta > 0 ? "+" : "";
            if (t == StatType.Money) return $"{sign}{delta:N0}원";
            if (t.IsPercent()) return $"{sign}{delta}%";
            return $"{sign}{delta}";
        }
    }
}
