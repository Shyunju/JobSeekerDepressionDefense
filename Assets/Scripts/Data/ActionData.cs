using System.Collections.Generic;
using UnityEngine;

namespace DepressionDefense
{
    public enum ActionCategory
    {
        Career, // 취업 준비: 역량↑ 우울도↑
        Rest,   // 휴식/여가: 우울도↓ 의욕도↑
        Life,   // 생활: 포만도, 재력, 체력 관리
    }

    public static class ActionCategoryExtensions
    {
        public static string DisplayName(this ActionCategory c)
        {
            switch (c)
            {
                case ActionCategory.Career: return "취업 준비";
                case ActionCategory.Rest: return "휴식";
                case ActionCategory.Life: return "생활";
                default: return c.ToString();
            }
        }

        /// <summary>임시 그래픽용 카테고리 색상.</summary>
        public static Color PlaceholderColor(this ActionCategory c)
        {
            switch (c)
            {
                case ActionCategory.Career: return new Color(0.27f, 0.45f, 0.80f);
                case ActionCategory.Rest: return new Color(0.30f, 0.65f, 0.42f);
                case ActionCategory.Life: return new Color(0.85f, 0.55f, 0.25f);
                default: return Color.gray;
            }
        }
    }

    /// <summary>하루 스케줄 한 칸에 넣을 수 있는 행동 1개.</summary>
    [CreateAssetMenu(menuName = "취준생 우울증 디펜스/행동 (Action)", fileName = "Action_")]
    public class ActionData : ScriptableObject
    {
        [Tooltip("엔딩 조건 등에서 참조하는 고유 ID (예: study)")]
        public string id;
        public string displayName;
        [TextArea] public string description;
        public ActionCategory category;
        [Tooltip("행동 버튼 정렬 순서")]
        public int sortOrder;

        [Tooltip("시간표에서 차지하는 시간 (1시간 단위)")]
        [Min(1)] public int durationHours = 1;

        [Tooltip("행동이 끝날 때 적용되는 스탯 변화량. 역량(개발력, 포트폴리오, 서류, 지식) 증가분은 의욕도/우울도에 따라, " +
                 "우울도 증가분은 자존감에 따라 보정된다. 재력이 음수면 비용, 양수면 수입.")]
        public List<StatDelta> effects = new List<StatDelta>();

        [Tooltip("해금 조건: 재력이 이 값 이상이어야 시간표에 놓을 수 있다 (비용과 별개). 0이면 조건 없음.")]
        [Min(0)] public int requiredMoney;

        [Tooltip("돈을 쓰거나 벌 때 휴대폰 은행 알림에 표시할 상호/내용 (비우면 행동 이름)")]
        public string merchantName;

        [Tooltip("이 행동을 한 날 밤, 수면 시 체력 추가 회복량")]
        public int sleepStaminaBonus;

        [Tooltip("이 행동을 한 다음 날 아침 '상쾌한 아침'(일찍 일어나기)이 될 수 있다 (예: 운동, 일기)")]
        public bool enablesFreshMorning;

        [Tooltip("실행 시 로그에 무작위로 출력되는 문장 (확률 행동이면 성공했을 때)")]
        [TextArea] public string[] flavorTexts;

        [Tooltip("이 행동을 한 날 밤 꿈 미니게임의 응원 카드에 나오는 칭찬 (여러 개면 무작위, 비우면 안 나옴)")]
        public string[] praises;

        [Header("확률 결과 (예: 공고 찾아보기)")]
        [Tooltip("성공 확률. 1이면 항상 effects 를 받는다. 1보다 작으면 실패했을 때 failEffects 를 받는다.")]
        [Range(0, 1)] public float successChance = 1f;
        [Tooltip("로그에 붙는 결과 이름 (예: 지원 완료)")]
        public string successLabel;
        public string failLabel;
        [Tooltip("실패했을 때의 스탯 변화")]
        public List<StatDelta> failEffects = new List<StatDelta>();
        [Tooltip("실패했을 때 로그 문장")]
        [TextArea] public string[] failFlavorTexts;
        [Tooltip("성공했을 때 휴대폰 알림을 보내는 곳 (비우면 알림 없음). 예: 채용 포털")]
        public string successAlertSender;
        [TextArea] public string successAlertMessage;

        public int GetEffect(StatType t)
        {
            int sum = 0;
            foreach (var e in effects)
                if (e.stat == t) sum += e.amount;
            return sum;
        }

        public int MoneyCost => Mathf.Max(0, -GetEffect(StatType.Money));

        /// <summary>결과가 확률로 갈리는 행동인지.</summary>
        public bool HasChance => successChance < 1f;

        public string MerchantLabel => string.IsNullOrEmpty(merchantName) ? displayName : merchantName;

        public string DurationLabel => $"{durationHours}시간";

        public bool HasUnlockCondition => requiredMoney > 0;

        /// <summary>해금 조건을 만족하는지.</summary>
        public bool IsUnlocked(StatBlock stats) => stats[StatType.Money] >= requiredMoney;

        /// <summary>예: "재력 100,000원 이상"</summary>
        public string UnlockConditionLabel => HasUnlockCondition ? $"재력 {requiredMoney:N0}원 이상" : "";

        public string RandomFlavor(bool success = true)
        {
            var texts = success || failFlavorTexts == null || failFlavorTexts.Length == 0 ? flavorTexts : failFlavorTexts;
            if (texts == null || texts.Length == 0) return null;
            return texts[Random.Range(0, texts.Length)];
        }

        static int Sum(List<StatDelta> list, StatType t)
        {
            int sum = 0;
            if (list != null)
                foreach (var e in list)
                    if (e.stat == t) sum += e.amount;
            return sum;
        }

        /// <summary>버튼/툴팁용 효과 요약 문자열. 확률 행동이면 "성공 50%: … / 실패: …".</summary>
        public string BuildEffectSummary(bool richText = true)
        {
            string success = Summarize(effects, richText);
            if (sleepStaminaBonus > 0) success += (success.Length > 0 ? " " : "") + (richText ? $"<color=#9BE59B>숙면+{sleepStaminaBonus}</color>" : $"숙면+{sleepStaminaBonus}");
            if (!HasChance) return success;
            int percent = Mathf.RoundToInt(successChance * 100);
            return $"성공 {percent}%: {success} / 실패: {Summarize(failEffects, richText)}";
        }

        static string Summarize(List<StatDelta> list, bool richText)
        {
            var parts = new List<string>();
            foreach (var t in StatTypeExtensions.All)
            {
                int v = Sum(list, t);
                if (v == 0) continue;
                string s = $"{t.ShortName()}{t.FormatDelta(v)}";
                if (richText)
                {
                    bool good = t.HigherIsBad() ? v < 0 : v > 0;
                    s = $"<nobr><color={(good ? "#9BE59B" : "#FF9C9C")}>{s}</color></nobr>"; // 이름과 숫자 사이에서 줄이 갈라지지 않게
                }
                parts.Add(s);
            }
            return string.Join(" ", parts);
        }
    }
}
