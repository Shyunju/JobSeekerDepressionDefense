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

        [Header("기상 이벤트 - 늦잠 (전날 밤 처리 후 스탯으로 판정, 지연 시간은 누적)")]
        [Tooltip("늦잠이 쌓여도 이 시각보다 늦게 일어나지는 않는다")]
        public int latestWakeHour = 12;
        [Tooltip("몸살 늦잠: 체력이 이 값 이하면")]
        public int sickLateStaminaThreshold = 20;
        public int sickLateHours = 1;
        [Tooltip("불면 늦잠: 우울도가 이 값 이상이면")]
        public int insomniaDepressionThreshold = 70;
        public int insomniaLateHours = 1;
        [Tooltip("(미확정) 심한 불면: 켜면 우울도가 높을 때 불면 늦잠 대신 더 늦게 일어난다")]
        public bool severeInsomniaEnabled = false;
        public int severeInsomniaDepressionThreshold = 90;
        public int severeInsomniaLateHours = 2;

        [Header("기상 이벤트 - 상쾌한 아침")]
        [Tooltip("전날 운동/일기 같은 행동을 했고 늦잠 조건이 없을 때 이 시각에 일어난다")]
        public int freshMorningWakeHour = 8;
        [Tooltip("상쾌한 아침이 되려면 우울도가 이 값 이하여야 한다")]
        public int freshMorningMaxDepression = 30;

        [Header("시작 스탯 - 상태")]
        public int startDepression = 30;
        public int startMotivation = 60;
        public int startFullness = 70;
        public int startStamina = 100;
        public int startMoney = 100000;

        [Header("시작 스탯 - 역량")]
        public int startDevSkill = 10;
        public int startPortfolio = 0;
        public int startDocuments = 0;
        public int startKnowledge = 10;

        [Header("시작 스탯 - 마음")]
        public int startSelfEsteem = 50;
        public int startBond = 50;

        [Header("1시간마다 자동 적용")]
        [Tooltip("1시간마다 감소하는 포만도")]
        public int fullnessDecayPerHour = 3;
        [Tooltip("포만도가 이 값 미만이면 배고픔 페널티")]
        public int hungryThreshold = 20;
        public int hungryDepressionPerHour = 2;
        [Tooltip("포만도 0일 때 1시간마다 체력 감소")]
        public int starvingStaminaPerHour = 2;

        [Header("역량 성장 효율 (개발력, 포트폴리오, 서류, 지식)")]
        [Tooltip("의욕도 0일 때 역량 성장 배율")]
        public float growthMultAtZeroMotivation = 0.5f;
        [Tooltip("의욕도 100일 때 역량 성장 배율")]
        public float growthMultAtFullMotivation = 1.5f;
        [Tooltip("우울도가 이 값 이상이면 역량 성장 효율 감소")]
        public int highDepressionThreshold = 70;
        public float highDepressionGrowthMult = 0.6f;

        [Header("자존감 (우울도 증가량 보정)")]
        [Tooltip("자존감이 이 값 이하면 우울도 증가량이 커진다")]
        public int lowSelfEsteemThreshold = 30;
        public float lowSelfEsteemDepressionMult = 1.5f;
        [Tooltip("자존감이 이 값 이상이면 우울도 증가량이 작아진다")]
        public int highSelfEsteemThreshold = 70;
        public float highSelfEsteemDepressionMult = 0.8f;
        [Tooltip("그날 취업 준비를 한 시간도 안 했으면 밤에 줄어드는 자존감 (죄책감)")]
        public int noCareerSelfEsteemPenalty = 3;

        [Header("유대감 (고립)")]
        [Tooltip("매일 밤 줄어드는 유대감")]
        public int nightBondDecay = 3;
        [Tooltip("유대감이 이 값 이하면 고립 상태")]
        public int isolationThreshold = 20;
        [Tooltip("고립 상태일 때 매일 밤 오르는 우울도")]
        public int isolationDepression = 3;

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
        [Tooltip("하루 진행 시 일정 하나에 걸리는 시간(초). 3시간짜리 행동도, 이어진 빈 시간(멍때리기)도 한 일정으로 친다.")]
        public float secondsPerScheduleItem = 6f;
        [Tooltip("하루가 끝나고 밤 처리 전에 잠깐 쉬는 시간(초)")]
        public float nightSeconds = 1.5f;
        [Tooltip("엔딩이 정해진 뒤 엔딩 화면이 뜨기까지 멈추는 시간(초). 마지막 로그를 읽는 시간이라 속도 2배의 영향을 받지 않는다.")]
        public float endingDelaySeconds = 2f;
        [Tooltip("하루 진행 중 '속도 2배' 버튼을 켰을 때의 배속")]
        public float fastForwardMultiplier = 2f;

        [Header("꿈 미니게임 (마음 지키기)")]
        [Tooltip("밤 처리가 끝난 뒤 우울도가 이 값 이상이면 꿈을 꾼다")]
        public int dreamDepressionThreshold = 50;
        [Tooltip("난이도: 우울도가 이 값 이상이면 가장 어렵다 (우울도 100은 게임 오버라 그 전에 최고 난이도가 된다)")]
        public int dreamHardestDepression = 70;
        [Tooltip("한 판 시간(초)")]
        public float dreamSeconds = 60f;
        [Tooltip("불안한 말 하나가 보호막에 닿았을 때 줄어드는 내구도 (보호막 내구도 = 잠들기 직전, 밤 회복 전의 체력)")]
        public int dreamHitDamage = 15;
        [Tooltip("성공했을 때 우울도 변화")]
        public int dreamSuccessDepression = -5;
        [Tooltip("실패했을 때 우울도 변화 (자존감 보정을 받는다)")]
        public int dreamFailDepression = 3;
        [Tooltip("유대감이 이 값 이상이면 친구가 해 준 말 카드가 섞여 나온다")]
        public int dreamFriendBondThreshold = 60;
        [Tooltip("난이도: 불안한 말이 나오는 간격(초). X = 우울도가 발생 기준일 때, Y = 가장 어려울 때")]
        public Vector2 dreamSpawnSeconds = new Vector2(4.5f, 2.8f);
        [Tooltip("난이도: 불안한 말이 화면 위에서 보호막까지 내려오는 시간(초). X = 우울도가 발생 기준일 때, Y = 가장 어려울 때")]
        public Vector2 dreamFallSeconds = new Vector2(15f, 9f);

        public int TimelineHourCount => sleepHour - timelineFirstHour;

        public int GetStartValue(StatType t)
        {
            switch (t)
            {
                case StatType.Depression: return startDepression;
                case StatType.Motivation: return startMotivation;
                case StatType.Fullness: return startFullness;
                case StatType.Stamina: return startStamina;
                case StatType.Money: return startMoney;
                case StatType.DevSkill: return startDevSkill;
                case StatType.Portfolio: return startPortfolio;
                case StatType.Documents: return startDocuments;
                case StatType.Knowledge: return startKnowledge;
                case StatType.SelfEsteem: return startSelfEsteem;
                case StatType.Bond: return startBond;
                default: return 0;
            }
        }

        /// <summary>자존감에 따른 우울도 증가량 배율.</summary>
        public float GetDepressionGainMultiplier(int selfEsteem)
        {
            if (selfEsteem <= lowSelfEsteemThreshold) return lowSelfEsteemDepressionMult;
            if (selfEsteem >= highSelfEsteemThreshold) return highSelfEsteemDepressionMult;
            return 1f;
        }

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
