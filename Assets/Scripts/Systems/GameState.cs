using System.Collections.Generic;
using UnityEngine;

namespace DepressionDefense
{
    /// <summary>시간표에 놓인 행동 하나, 또는 이벤트 블록 하나 (이벤트 블록은 고정이라 취소할 수 없다).</summary>
    public class ScheduledAction
    {
        public ActionData Action { get; }
        public GameEventData Event { get; }
        public int StartHour { get; }
        public int Duration => Event != null ? Event.durationHours : Action.durationHours;
        public int EndHour => StartHour + Duration;

        /// <summary>이벤트 블록인지.</summary>
        public bool IsEvent => Event != null;
        /// <summary>플레이어가 옮기거나 취소할 수 없는 블록인지.</summary>
        public bool IsFixed => IsEvent;
        public string Id => IsEvent ? "event_" + Event.id : Action.id;
        public string DisplayName => IsEvent ? Event.title : Action.displayName;
        public Color PlaceholderColor => IsEvent ? Event.placeholderColor : Action.category.PlaceholderColor();

        public ScheduledAction(ActionData action, int startHour)
        {
            Action = action;
            StartHour = startHour;
        }

        public ScheduledAction(GameEventData ev)
        {
            Event = ev;
            StartHour = ev.startHour;
        }

        public bool Contains(int hour) => hour >= StartHour && hour < EndHour;
    }

    /// <summary>지나간 이벤트 기록 (달력 회고용).</summary>
    public class EventRecord
    {
        public int Day;
        public GameEventData Event;
        public bool Success;
        /// <summary>결시 등 결과 대신 적을 말 (비우면 성공/실패 이름)</summary>
        public string ResultNote;

        public string ResultLabel => !string.IsNullOrEmpty(ResultNote) ? ResultNote : Success ? Event.successLabel : Event.failLabel;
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
        /// <summary>기상 이벤트가 없을 때의 기상 시각 (09시). 이보다 늦게 일어나면 늦잠이다.</summary>
        public int NormalWakeHour { get; set; }
        /// <summary>오늘 늦잠의 이유 (예: 몸살, 불면, 감기). 새 아침마다 다시 정해진다.</summary>
        public List<string> WakeReasons { get; } = new List<string>();

        /// <summary>오늘 아침의 늦잠 설명 (예: "늦잠 (몸살 · 감기)"). 시간표의 막힌 칸에 표시된다. 늦잠이 아니면 빈 문자열.</summary>
        public string WakeNote => WakeReasons.Count == 0 ? "" : GameText.Get("wake.lateNote", ("reasons", string.Join(" · ", WakeReasons)));

        /// <summary>오늘 상쾌한 아침 조건이 되는 행동(운동, 일기)을 했는지. 다음 날 아침 판정 후 초기화된다.</summary>
        public bool FreshMorningActionDone { get; set; }

        readonly List<ScheduledAction> _schedule = new List<ScheduledAction>();
        /// <summary>오늘 시간표 (시작 시각 순).</summary>
        public IReadOnlyList<ScheduledAction> Schedule => _schedule;

        /// <summary>오늘 밤 수면 시 추가 체력 회복량 (운동 등).</summary>
        public int PendingSleepBonus { get; set; }

        /// <summary>오늘 취업 준비 행동을 한 시간. 0이면 밤에 자존감이 줄어든다.</summary>
        public int CareerHoursToday { get; set; }

        /// <summary>오늘 밤 수면 체력 회복 배율 (감기 몸살이면 0.5). 밤 처리 후 1로 돌아간다.</summary>
        public float SleepRecoveryMultiplier { get; set; } = 1f;

        /// <summary>오늘 끝까지 한 행동의 id (한 순서대로). 꿈 미니게임의 칭찬 카드에 쓰고, 새 아침에 비운다.</summary>
        public List<string> ActionsToday { get; } = new List<string>();

        readonly Dictionary<string, int> _actionCounts = new Dictionary<string, int>();
        public IReadOnlyDictionary<string, int> ActionCounts => _actionCounts;

        // ───────── 이벤트 ─────────

        readonly Dictionary<string, int> _eventCounts = new Dictionary<string, int>();
        readonly List<EventRecord> _eventHistory = new List<EventRecord>();
        /// <summary>RandomDayOnce 이벤트가 생길 날 (새 게임 시작 때 미리 정함). 플레이어에게는 보여주지 않는다.</summary>
        public Dictionary<string, int> PlannedEventDays { get; } = new Dictionary<string, int>();
        public IReadOnlyList<EventRecord> EventHistory => _eventHistory;

        public int GetEventCount(string id) => _eventCounts.TryGetValue(id, out var c) ? c : 0;

        public void RecordEvent(EventRecord record)
        {
            _eventHistory.Add(record);
        }

        public void IncrementEventCount(string id)
        {
            _eventCounts[id] = GetEventCount(id) + 1;
            _eventLastDays[id] = Day;
        }

        readonly Dictionary<string, int> _eventLastDays = new Dictionary<string, int>();

        /// <summary>그 이벤트가 마지막으로 생긴 날. 한 번도 안 생겼으면 0.</summary>
        public int GetEventLastDay(string id) => _eventLastDays.TryGetValue(id, out var d) ? d : 0;

        /// <summary>
        /// 기상을 늦춘다 (감기 몸살 등). 기상 이벤트와 누적되고, latestHour 를 넘지 않는다.
        /// 상쾌한 아침으로 일찍 일어난 날이면 평소 기상 시각부터 센다. 실제로 늦어진 시간을 반환한다.
        /// </summary>
        public int DelayWake(int hours, int latestHour, string reason)
        {
            if (hours <= 0) return 0;
            int from = Mathf.Max(WakeHour, NormalWakeHour);
            int target = Mathf.Min(from + hours, Mathf.Max(NormalWakeHour, latestHour));
            if (target <= WakeHour) return 0;
            int delayed = target - WakeHour;
            WakeHour = target;

            if (!string.IsNullOrEmpty(reason)) WakeReasons.Add(reason);

            // 새 기상 시각보다 이른 칸에 놓인 행동은 뺀다 (이벤트 블록은 그대로)
            _schedule.RemoveAll(s => !s.IsFixed && s.StartHour < WakeHour);
            return delayed;
        }

        public List<EventRecord> GetEventRecords(int day) => _eventHistory.FindAll(r => r.Day == day);

        public GameState(GameConfig config)
        {
            WakeHour = config.wakeHour;
            NormalWakeHour = config.wakeHour;
            SleepHour = config.sleepHour;
            foreach (var t in StatTypeExtensions.All)
                Stats.Set(t, config.GetStartValue(t));
        }

        // ───────── 행동 횟수 (엔딩 조건용) ─────────

        public int GetActionCount(string id) => _actionCounts.TryGetValue(id, out var c) ? c : 0;

        public void IncrementActionCount(string id)
        {
            _actionCounts[id] = GetActionCount(id) + 1;
            ActionsToday.Add(id);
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

        /// <summary>이벤트 블록이 차지한 시간.</summary>
        public int EventHours
        {
            get
            {
                int sum = 0;
                foreach (var s in _schedule)
                    if (s.IsEvent) sum += s.Duration;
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

        /// <summary>이벤트 블록을 놓는다. 그 시간이 비어 있지 않거나 하루 범위를 벗어나면 null.</summary>
        public ScheduledAction PlaceEvent(GameEventData ev)
        {
            if (ev == null || !ev.HasTime) return null;
            if (ev.startHour < WakeHour || ev.EndHour > SleepHour) return null;
            for (int h = ev.startHour; h < ev.EndHour; h++)
                if (GetAt(h) != null) return null;
            var item = new ScheduledAction(ev);
            _schedule.Add(item);
            _schedule.Sort((a, b) => a.StartHour.CompareTo(b.StartHour));
            return item;
        }

        /// <summary>이벤트 블록을 뺀다 (늦잠으로 결시한 시험 등). 그 시간은 다시 비게 된다.</summary>
        public bool RemoveEvent(ScheduledAction item) => item != null && item.IsEvent && _schedule.Remove(item);

        /// <summary>플레이어가 놓은 행동을 뺀다. 이벤트 블록(고정)은 뺄 수 없다.</summary>
        public bool Remove(ScheduledAction item) => item != null && !item.IsFixed && _schedule.Remove(item);

        /// <summary>플레이어가 놓은 행동을 모두 뺀다. 이벤트 블록은 남는다.</summary>
        public void ClearSchedule() => _schedule.RemoveAll(s => !s.IsFixed);

        /// <summary>이벤트 블록까지 모두 지운다 (새 아침).</summary>
        public void ClearAll() => _schedule.Clear();

        /// <summary>이벤트 블록만 지운다 (디버그로 날짜를 바꿀 때).</summary>
        public void ClearEvents() => _schedule.RemoveAll(s => s.IsEvent);
    }
}
