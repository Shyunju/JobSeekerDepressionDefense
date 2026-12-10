using System.Collections.Generic;

namespace DepressionDefense
{
    /// <summary>한 판의 진행 상황 (저장/불러오기 대상).</summary>
    public class GameState
    {
        public int Day { get; set; } = 1;
        public StatBlock Stats { get; } = new StatBlock();
        public ActionData[] Schedule { get; }
        /// <summary>오늘 밤 수면 시 추가 체력 회복량 (운동 등).</summary>
        public int PendingSleepBonus { get; set; }

        readonly Dictionary<string, int> _actionCounts = new Dictionary<string, int>();
        public IReadOnlyDictionary<string, int> ActionCounts => _actionCounts;

        public GameState(GameConfig config)
        {
            Schedule = new ActionData[config.slotNames.Length];
            Stats.Set(StatType.Depression, config.startDepression);
            Stats.Set(StatType.Motivation, config.startMotivation);
            Stats.Set(StatType.Fullness, config.startFullness);
            Stats.Set(StatType.Stamina, config.startStamina);
            Stats.Set(StatType.Money, config.startMoney);
            Stats.Set(StatType.Growth, config.startGrowth);
        }

        public int GetActionCount(string id) => _actionCounts.TryGetValue(id, out var c) ? c : 0;

        public void IncrementActionCount(string id)
        {
            _actionCounts[id] = GetActionCount(id) + 1;
        }

        public void ClearSchedule()
        {
            for (int i = 0; i < Schedule.Length; i++) Schedule[i] = null;
        }
    }
}
