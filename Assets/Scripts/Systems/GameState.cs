using System.Collections.Generic;

namespace DepressionDefense
{
    /// <summary>시간표에 놓인 행동 하나.</summary>
    public class ScheduledAction
    {
        public ActionData Action { get; }
        public int StartHour { get; }
        public int Duration => Action.durationHours;
        public int EndHour => StartHour + Duration;

        public ScheduledAction(ActionData action, int startHour)
        {
            Action = action;
            StartHour = startHour;
        }

        public bool Contains(int hour) => hour >= StartHour && hour < EndHour;
    }

    /// <summary>한 판의 진행 상황 (저장/불러오기 대상).</summary>
    public class GameState
    {
        public int Day { get; set; } = 1;
        public StatBlock Stats { get; } = new StatBlock();

        /// <summary>오늘 기상 시각. 이보다 이른 시간에는 행동을 놓을 수 없다.</summary>
        public int WakeHour { get; set; }
        /// <summary>취침 시각 (24 고정).</summary>
        public int SleepHour { get; set; }

        readonly List<ScheduledAction> _schedule = new List<ScheduledAction>();
        /// <summary>오늘 시간표 (시작 시각 순).</summary>
        public IReadOnlyList<ScheduledAction> Schedule => _schedule;

        /// <summary>오늘 밤 수면 시 추가 체력 회복량 (운동 등).</summary>
        public int PendingSleepBonus { get; set; }

        readonly Dictionary<string, int> _actionCounts = new Dictionary<string, int>();
        public IReadOnlyDictionary<string, int> ActionCounts => _actionCounts;

        public GameState(GameConfig config)
        {
            WakeHour = config.wakeHour;
            SleepHour = config.sleepHour;
            Stats.Set(StatType.Depression, config.startDepression);
            Stats.Set(StatType.Motivation, config.startMotivation);
            Stats.Set(StatType.Fullness, config.startFullness);
            Stats.Set(StatType.Stamina, config.startStamina);
            Stats.Set(StatType.Money, config.startMoney);
            Stats.Set(StatType.Growth, config.startGrowth);
        }

        // ───────── 행동 횟수 (엔딩 조건용) ─────────

        public int GetActionCount(string id) => _actionCounts.TryGetValue(id, out var c) ? c : 0;

        public void IncrementActionCount(string id)
        {
            _actionCounts[id] = GetActionCount(id) + 1;
        }

        // ───────── 시간표 ─────────

        public int AvailableHours => SleepHour - WakeHour;

        public int UsedHours
        {
            get
            {
                int sum = 0;
                foreach (var s in _schedule) sum += s.Duration;
                return sum;
            }
        }

        public int FreeHours => AvailableHours - UsedHours;

        public ScheduledAction GetAt(int hour)
        {
            foreach (var s in _schedule)
                if (s.Contains(hour)) return s;
            return null;
        }

        public ScheduledAction GetStartingAt(int hour)
        {
            foreach (var s in _schedule)
                if (s.StartHour == hour) return s;
            return null;
        }

        /// <summary>startHour 부터 action 의 소요 시간만큼 이어서 비어 있는지.</summary>
        public bool CanPlace(ActionData action, int startHour)
        {
            if (action == null) return false;
            int end = startHour + action.durationHours;
            if (startHour < WakeHour || end > SleepHour) return false;
            for (int h = startHour; h < end; h++)
                if (GetAt(h) != null) return false;
            return true;
        }

        public ScheduledAction Place(ActionData action, int startHour)
        {
            if (!CanPlace(action, startHour)) return null;
            var item = new ScheduledAction(action, startHour);
            _schedule.Add(item);
            _schedule.Sort((a, b) => a.StartHour.CompareTo(b.StartHour));
            return item;
        }

        /// <summary>들어갈 수 있는 가장 이른 시각. 없으면 -1.</summary>
        public int FindFirstFit(ActionData action)
        {
            for (int h = WakeHour; h + action.durationHours <= SleepHour; h++)
                if (CanPlace(action, h)) return h;
            return -1;
        }

        public bool Remove(ScheduledAction item) => _schedule.Remove(item);

        public void ClearSchedule() => _schedule.Clear();
    }
}
