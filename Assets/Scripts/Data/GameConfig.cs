using UnityEngine;

namespace DepressionDefense
{
    /// <summary>밸런스 수치 모음. 에셋으로 만들어 인스펙터에서 조정할 수 있다.</summary>
    [CreateAssetMenu(menuName = "취준생 우울증 디펜스/게임 설정 (GameConfig)", fileName = "GameConfig")]
    public class GameConfig : ScriptableObject
    {
        [Header("기간")]
        public int totalDays = 60;
        public string[] slotNames = { "오전", "오후", "저녁", "밤" };

        [Header("시작 스탯")]
        public int startDepression = 30;
        public int startMotivation = 60;
        public int startFullness = 70;
        public int startStamina = 100;
        public int startMoney = 300000;
        public int startGrowth = 0;

        [Header("행동마다 자동 적용")]
        [Tooltip("행동 1회마다 감소하는 포만도")]
        public int fullnessDecayPerSlot = 6;
        [Tooltip("포만도가 이 값 미만이면 배고픔 페널티")]
        public int hungryThreshold = 20;
        public int hungryDepressionPenalty = 4;
        [Tooltip("포만도 0일 때 추가 체력 감소")]
        public int starvingStaminaPenalty = 5;

        [Header("성장 효율")]
        [Tooltip("의욕도 0일 때 성장 배율")]
        public float growthMultAtZeroMotivation = 0.5f;
        [Tooltip("의욕도 100일 때 성장 배율")]
        public float growthMultAtFullMotivation = 1.5f;
        [Tooltip("우울도가 이 값 이상이면 성장 효율 감소")]
        public int highDepressionThreshold = 70;
        public float highDepressionGrowthMult = 0.6f;

        [Header("체력 소진")]
        [Tooltip("체력이 0이 되어 쓰러지면 오르는 우울도. 그날 남은 일정은 취소된다.")]
        public int collapseDepressionPenalty = 10;

        [Header("밤 (하루 종료)")]
        public int sleepStaminaRecovery = 40;
        public int dailyLivingCost = 10000;
        [Tooltip("생활비를 못 내면 오르는 우울도")]
        public int brokeDepressionPenalty = 8;
        [Tooltip("의욕도 변화 = (기준값 - 우울도) / 나눔값")]
        public int nightMotivationPivot = 50;
        public int nightMotivationDivisor = 10;

        [Header("연출")]
        public float secondsPerSlot = 0.6f;

        public float GetGrowthMultiplier(int motivation, int depression)
        {
            float m = Mathf.Lerp(growthMultAtZeroMotivation, growthMultAtFullMotivation, motivation / 100f);
            if (depression >= highDepressionThreshold) m *= highDepressionGrowthMult;
            return m;
        }

        public static GameConfig CreateDefault()
        {
            var c = CreateInstance<GameConfig>();
            c.name = "GameConfig(Default)";
            return c;
        }
    }
}
