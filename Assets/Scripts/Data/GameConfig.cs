using System;
using UnityEngine;

namespace DepressionDefense
{
    /// <summary>밸런스 수치 모음. 에셋으로 만들어 인스펙터에서 조정할 수 있다.</summary>
    [CreateAssetMenu(menuName = "취준생 우울증 디펜스/게임 설정 (GameConfig)", fileName = "GameConfig")]
    public class GameConfig : ScriptableObject
    {
        [Header("기간 (12월 1일 ~ 12월 31일)")]
        public int totalDays = 31;
        public int startYear = 2026;
        public int startMonth = 12;
        public int startDay = 1;

        [Header("하루 시간 (1시간 단위)")]
        [Tooltip("기본 기상 시각")]
        public int wakeHour = 9;
        [Tooltip("취침 시각 (고정)")]
        public int sleepHour = 24;
        [Tooltip("시간표에 표시하는 첫 시각 (일찍 일어나기 이벤트용으로 기상보다 이르게)")]
        public int timelineFirstHour = 8;

        [Header("시작 스탯")]
        public int startDepression = 30;
        public int startMotivation = 60;
        public int startFullness = 70;
        public int startStamina = 100;
        public int startMoney = 300000;
        public int startGrowth = 0;

        [Header("1시간마다 자동 적용")]
        [Tooltip("1시간마다 감소하는 포만도")]
        public int fullnessDecayPerHour = 3;
        [Tooltip("포만도가 이 값 미만이면 배고픔 페널티")]
        public int hungryThreshold = 20;
        public int hungryDepressionPerHour = 2;
        [Tooltip("포만도 0일 때 1시간마다 체력 감소")]
        public int starvingStaminaPerHour = 2;

        [Header("성장 효율")]
        [Tooltip("의욕도 0일 때 성장 배율")]
        public float growthMultAtZeroMotivation = 0.5f;
        [Tooltip("의욕도 100일 때 성장 배율")]
        public float growthMultAtFullMotivation = 1.5f;
        [Tooltip("우울도가 이 값 이상이면 성장 효율 감소")]
        public int highDepressionThreshold = 70;
        public float highDepressionGrowthMult = 0.6f;

        [Header("실패 / 쓰러짐")]
        [Tooltip("체력이 0이 되어 쓰러지면 오르는 우울도. 그날 남은 일정은 취소된다.")]
        public int collapseDepressionPenalty = 10;
        [Tooltip("돈이 부족해 행동에 실패하면 오르는 우울도")]
        public int cannotAffordDepressionPenalty = 3;

        [Header("밤 (하루 종료)")]
        public int sleepStaminaRecovery = 40;
        public int dailyLivingCost = 10000;
        [Tooltip("생활비를 못 내면 오르는 우울도")]
        public int brokeDepressionPenalty = 8;
        [Tooltip("의욕도 변화 = (기준값 - 우울도) / 나눔값")]
        public int nightMotivationPivot = 50;
        public int nightMotivationDivisor = 10;

        [Header("휴대폰 알림")]
        [Tooltip("매일 아침 부모님 응원 메시지가 올 확률 (0~1)")]
        [Range(0, 1)] public float parentMessageChance = 0.15f;

        [Header("연출")]
        [Tooltip("하루 진행 시 1시간당 연출 시간(초)")]
        public float secondsPerHour = 0.35f;

        public int TimelineHourCount => sleepHour - timelineFirstHour;

        public float GetGrowthMultiplier(int motivation, int depression)
        {
            float m = Mathf.Lerp(growthMultAtZeroMotivation, growthMultAtFullMotivation, motivation / 100f);
            if (depression >= highDepressionThreshold) m *= highDepressionGrowthMult;
            return m;
        }

        public DateTime GetDate(int day)
        {
            return new DateTime(startYear, startMonth, startDay).AddDays(day - 1);
        }

        static readonly string[] WeekdayNames = { "일", "월", "화", "수", "목", "금", "토" };

        /// <summary>예: "12월 1일 (화)"</summary>
        public string FormatDate(int day)
        {
            var d = GetDate(day);
            return $"{d.Month}월 {d.Day}일 ({WeekdayNames[(int)d.DayOfWeek]})";
        }

        /// <summary>예: 9 → "09:00", 24 → "24:00"</summary>
        public static string FormatHour(int hour) => $"{hour:00}:00";

        public static GameConfig CreateDefault()
        {
            var c = CreateInstance<GameConfig>();
            c.name = "GameConfig(Default)";
            return c;
        }
    }
}
