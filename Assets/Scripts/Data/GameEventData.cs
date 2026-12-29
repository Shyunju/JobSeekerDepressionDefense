using System.Collections.Generic;
using UnityEngine;

namespace DepressionDefense
{
    /// <summary>이벤트 종류 (기획서 8-1).</summary>
    public enum GameEventKind
    {
        Random,   // 돌발: 예고 없음, 당일 아침 알림
        Season,   // 시즌: 달력에 표시, 정해진 날짜
        Required, // 필수: 달력에 표시, 정해진 날짜에 반드시 발생, 스탯으로 성공/실패 판정
    }

    /// <summary>이벤트가 생기는 방식.</summary>
    public enum EventOccurrence
    {
        FixedDays,     // fixedDays 에 적힌 날
        DailyChance,   // 매일 아침 dailyChance 확률 (최대 maxOccurrences 회)
        RandomDayOnce, // 새 게임 시작 때 earliestDay~latestDay 중 하루를 미리 정해 둠
    }

    /// <summary>시간을 쓰는 이벤트의 조건 판정 시점.</summary>
    public enum EventCheckTiming
    {
        AtStart, // 이벤트 블록이 시작할 때 (예: 파티 참석에 필요한 돈)
        AtEnd,   // 이벤트 블록이 끝날 때 (예: 시험 점수)
        OnOccur, // 이벤트가 생길 때 (아침). 못 채우면 바로 실패하고 시간표 블록을 놓지 않는다 (예: 안경 수리)
    }

    public static class GameEventKindExtensions
    {
        public static string DisplayName(this GameEventKind k)
        {
            switch (k)
            {
                case GameEventKind.Random: return "돌발 이벤트";
                case GameEventKind.Season: return "시즌 이벤트";
                case GameEventKind.Required: return "필수 이벤트";
                default: return k.ToString();
            }
        }
    }

    /// <summary>
    /// 이벤트 하나 (기획서 8장). 스탯 조건을 만족하면 성공 효과, 아니면 실패 효과를 받는다.
    /// 시간을 쓰는 이벤트는 시간표에 고정 블록으로 들어가고, 효과는 블록이 끝날 때 적용된다.
    /// 시간을 쓰지 않는 이벤트는 아침 알림 직후 바로 적용된다.
    /// </summary>
    [CreateAssetMenu(menuName = "취준생 우울증 디펜스/이벤트 (Event)", fileName = "Event_")]
    public class GameEventData : ScriptableObject
    {
        public string id;
        public string title;
        [TextArea] public string description;
        public GameEventKind kind;
        [Tooltip("달력 칸에 표시할 짧은 이름 (예: 시험, 파티)")]
        public string calendarLabel;
        [Tooltip("임시 그래픽 색 (시간표 블록, 달력, 알림 창)")]
        public Color placeholderColor = new Color(0.8f, 0.45f, 0.7f);

        [Header("발생")]
        public EventOccurrence occurrence = EventOccurrence.FixedDays;
        [Tooltip("FixedDays: 발생하는 날 (일차. 1 = 12월 1일)")]
        public int[] fixedDays = new int[0];
        [Tooltip("DailyChance: 매일 아침 발생 확률 (0~1)")]
        [Range(0, 1)] public float dailyChance;
        [Tooltip("DailyChance / RandomDayOnce: 최대 발생 횟수")]
        [Min(1)] public int maxOccurrences = 1;
        [Tooltip("무작위 발생 범위 (일차)")]
        public int earliestDay = 2;
        public int latestDay = 30;
        [Tooltip("이 조건을 만족할 때만 발생한다 (예: 포트폴리오 50 이상)")]
        public List<StatCondition> triggerConditions = new List<StatCondition>();
        [Tooltip("한 번 생긴 뒤 이 일수 동안은 다시 생기지 않는다 (예: 감기 몸살 3일). 0이면 제한 없음")]
        [Min(0)] public int cooldownDays;

        [Header("발생 알림 (돌발 이벤트)")]
        [Tooltip("이벤트가 생길 때 휴대폰 메시지를 보내는 사람 (비우면 메시지 없음). 예: 사장님")]
        public string startSender;
        [Tooltip("발생 알림을 보내는 앱 이름 (비우면 메시지). 예: 포트폴리오 사이트")]
        public string startApp;
        [TextArea] public string startMessage;

        [Header("예고 (달력 이벤트)")]
        [Tooltip("며칠 전 아침에 미리 알릴지. 0이면 예고 없음")]
        [Min(0)] public int noticeDaysBefore;
        [Tooltip("예고 알림을 보내는 사람 (비우면 캘린더 앱 알림)")]
        public string noticeSender;
        [TextArea] public string noticeMessage;

        [Header("시간 (0이면 시간을 쓰지 않음)")]
        public int startHour = 18;
        [Min(0)] public int durationHours;
        [Tooltip("켜면 기상 시각이 시작 시각보다 늦을 때 결시(실패)로 처리한다 (예: 시험)")]
        public bool failIfLateForStart;
        [Tooltip("늦잠으로 결시했을 때 알림 창에 보여줄 말. 결시 페널티는 로그에만 표시된다")]
        [TextArea] public string missedMessage;

        [Header("판정")]
        [Tooltip("모두 만족하면 성공. 비우면 항상 성공")]
        public List<StatCondition> conditions = new List<StatCondition>();
        public EventCheckTiming checkTiming = EventCheckTiming.AtStart;

        [Header("결과")]
        public List<StatDelta> successEffects = new List<StatDelta>();
        public List<StatDelta> failEffects = new List<StatDelta>();
        [Tooltip("성공 결과 이름 (예: 합격, 참석)")]
        public string successLabel = "성공";
        [Tooltip("실패 결과 이름 (예: 불합격, 불참)")]
        public string failLabel = "실패";
        [TextArea] public string successMessage;
        [TextArea] public string failMessage;
        [Tooltip("결과를 휴대폰으로 알려주는 곳 (비우면 휴대폰 알림 없음). 예: 자격시험 센터")]
        public string resultSender;

        [Header("거절 (기획서 8-2의 4번)")]
        [Tooltip("켜면 이벤트가 생길 때 알림 창에서 받아들일지 거절할지 고른다. 자격증 시험처럼 거절할 수 없는 이벤트는 끈다.")]
        public bool declinable;
        [Tooltip("받아들이는 버튼 글자 (비우면 기본 문구)")]
        public string acceptButton;
        [Tooltip("거절하는 버튼 글자 (비우면 기본 문구)")]
        public string declineButton;
        [Tooltip("거절했을 때 결과 이름 (비우면 '거절')")]
        public string declineLabel;
        [Tooltip("거절했을 때 효과를 따로 정할지. 끄면 실패 효과를 받는다.")]
        public bool hasDeclineEffects;
        public List<StatDelta> declineEffects = new List<StatDelta>();
        [Tooltip("거절했을 때 메시지 (비우면 실패 메시지)")]
        [TextArea] public string declineMessage;

        public List<StatDelta> DeclineEffects => hasDeclineEffects ? declineEffects : failEffects;
        public string DeclineMessage => !string.IsNullOrEmpty(declineMessage) ? declineMessage : failMessage;

        [Header("특수 효과 (성공했을 때)")]
        [Tooltip("그날 기상이 이만큼 늦어진다 (기상 이벤트와 누적, 최대 기상 시각까지). 예: 감기 몸살 1")]
        [Min(0)] public int lateWakeHours;
        [Tooltip("그날 밤 수면 체력 회복 배율. 1이면 그대로, 0.5면 절반 (예: 감기 몸살)")]
        [Range(0, 1)] public float sleepRecoveryMultiplier = 1f;

        public bool HasTime => durationHours > 0;
        public int EndHour => startHour + durationHours;
        /// <summary>달력에 미리 표시되는 이벤트인지 (시즌, 필수).</summary>
        public bool IsAnnounced => kind != GameEventKind.Random;
        public bool HasConditions => conditions != null && conditions.Count > 0;
        public bool HasSpecialEffects => lateWakeHours > 0 || sleepRecoveryMultiplier < 1f;

        /// <summary>예: "기상 +1시간, 오늘 밤 수면 회복 50%". 특수 효과가 없으면 빈 문자열.</summary>
        public string SpecialEffectLabel
        {
            get
            {
                var parts = new List<string>();
                if (lateWakeHours > 0) parts.Add($"기상 +{lateWakeHours}시간");
                if (sleepRecoveryMultiplier < 1f) parts.Add($"오늘 밤 수면 회복 {Mathf.RoundToInt(sleepRecoveryMultiplier * 100)}%");
                return string.Join(", ", parts);
            }
        }

        /// <summary>성공 효과 + 특수 효과 (알림 창, 달력용).</summary>
        public string BuildSuccessEffectLabel()
        {
            string label = BuildEffectLabel(successEffects);
            if (!HasSpecialEffects) return label;
            return label == "없음" ? SpecialEffectLabel : $"{label}, {SpecialEffectLabel}";
        }

        /// <summary>"제목 · 결과 이름". 결과 이름이 비어 있으면 제목만.</summary>
        public static string TitleWithResult(string title, string resultLabel) =>
            string.IsNullOrEmpty(resultLabel) ? title : $"{title} · {resultLabel}";

        public string TimeLabel => HasTime
            ? $"{GameConfig.FormatHour(startHour)}~{GameConfig.FormatHour(EndHour)} ({durationHours}시간)"
            : "시간 쓰지 않음";

        public bool OccursOnFixedDay(int day)
        {
            if (occurrence != EventOccurrence.FixedDays || fixedDays == null) return false;
            foreach (int d in fixedDays)
                if (d == day) return true;
            return false;
        }

        public bool TriggerConditionsMet(GameState s) => AllMet(triggerConditions, s);

        public bool ConditionsMet(GameState s) => AllMet(conditions, s);

        static bool AllMet(List<StatCondition> list, GameState s)
        {
            if (list == null) return true;
            foreach (var c in list)
                if (!c.IsMet(s)) return false;
            return true;
        }

        /// <summary>예: "지식 30 이상 (지금 42 ✓)". rich 면 만족 여부를 색으로 표시.</summary>
        public string BuildConditionLabel(StatBlock current, bool rich = true)
        {
            if (!HasConditions) return "조건 없음";
            var parts = new List<string>();
            foreach (var c in conditions)
            {
                string text = c.Describe();
                if (current != null)
                {
                    bool met = c.IsMet(current);
                    string now = $"지금 {c.stat.FormatValue(current[c.stat])}";
                    text = rich
                        ? $"{text} <color={(met ? "#9BE59B" : "#FF9C9C")}>({now})</color>"
                        : $"{text} ({now})";
                }
                parts.Add(text);
            }
            return string.Join(", ", parts);
        }

        /// <summary>예: "재력 -50,000원, 유대감 +25"</summary>
        public static string BuildEffectLabel(List<StatDelta> effects)
        {
            if (effects == null || effects.Count == 0) return "없음";
            var parts = new List<string>();
            foreach (var e in effects)
                if (e.amount != 0) parts.Add($"{e.stat.ShortName()} {e.stat.FormatDelta(e.amount)}");
            return parts.Count == 0 ? "없음" : string.Join(", ", parts);
        }
    }
}
