using System.Collections.Generic;
using UnityEngine;

namespace DepressionDefense
{
    /// <summary>
    /// 이벤트가 언제 생기는지 정하는 규칙 (기획서 8-2). MonoBehaviour 와 분리된 순수 로직.
    ///  - 날짜가 정해진 이벤트(시즌, 필수)는 그날 반드시 생긴다.
    ///  - 돌발 이벤트는 하루 최대 1개. 시간을 쓰는 돌발 이벤트는 같은 시간대를 쓰는 이벤트가 있는 날에는 생기지 않는다.
    ///  - RandomDayOnce 이벤트가 정해진 날에 못 생기면(조건 미달, 다른 돌발 이벤트) 다음 날로 미뤄진다.
    /// </summary>
    public class EventResolver
    {
        readonly IList<GameEventData> _events;
        readonly GameConfig _cfg;

        public EventResolver(IList<GameEventData> events, GameConfig cfg)
        {
            _events = events ?? new List<GameEventData>();
            _cfg = cfg;
        }

        public IList<GameEventData> All => _events;

        /// <summary>새 게임: 무작위 날짜 이벤트의 날을 미리 정한다.</summary>
        public void PlanNewGame(GameState state)
        {
            state.PlannedEventDays.Clear();
            foreach (var ev in _events)
            {
                if (ev == null || ev.occurrence != EventOccurrence.RandomDayOnce) continue;
                int min = Mathf.Clamp(ev.earliestDay, 1, _cfg.totalDays);
                int max = Mathf.Clamp(ev.latestDay, min, _cfg.totalDays);
                state.PlannedEventDays[ev.id] = Random.Range(min, max + 1);
            }
        }

        /// <summary>오늘 아침 예고할 이벤트 (예: 내일은 자격증 시험).</summary>
        public List<GameEventData> GetNotices(GameState state)
        {
            var list = new List<GameEventData>();
            foreach (var ev in _events)
            {
                if (ev == null || ev.noticeDaysBefore <= 0 || ev.occurrence != EventOccurrence.FixedDays) continue;
                if (ev.OccursOnFixedDay(state.Day + ev.noticeDaysBefore)) list.Add(ev);
            }
            return list;
        }

        /// <summary>그날 달력에 미리 표시되는 이벤트 (시즌, 필수).</summary>
        public List<GameEventData> GetAnnouncedOn(int day)
        {
            var list = new List<GameEventData>();
            foreach (var ev in _events)
                if (ev != null && ev.IsAnnounced && ev.OccursOnFixedDay(day)) list.Add(ev);
            return list;
        }

        /// <summary>오늘 생기는 이벤트를 정한다 (날짜 이벤트 + 돌발 이벤트 최대 1개).</summary>
        public List<GameEventData> RollTodayEvents(GameState state)
        {
            var today = new List<GameEventData>();
            foreach (var ev in _events)
                if (ev != null && ev.OccursOnFixedDay(state.Day)) today.Add(ev);

            var candidates = new List<GameEventData>();
            var postponed = new List<GameEventData>();
            foreach (var ev in _events)
            {
                if (ev == null || ev.occurrence == EventOccurrence.FixedDays) continue;
                if (state.GetEventCount(ev.id) >= ev.maxOccurrences) continue;
                if (InCooldown(ev, state)) continue;

                // 시간을 쓰는 이벤트인데 오늘 기상이 시작 시각보다 늦으면 오늘은 생기지 않는다 (결시 처리하는 시험 제외)
                bool tooLate = ev.HasTime && !ev.failIfLateForStart && ev.startHour < state.WakeHour;

                if (ev.occurrence == EventOccurrence.RandomDayOnce)
                {
                    if (tooLate)
                    {
                        if (state.PlannedEventDays.TryGetValue(ev.id, out int plannedDay) && plannedDay == state.Day) postponed.Add(ev);
                        continue;
                    }
                    if (!state.PlannedEventDays.TryGetValue(ev.id, out int planned) || planned != state.Day) continue;
                    if (ev.TriggerConditionsMet(state)) candidates.Add(ev);
                    else postponed.Add(ev);
                }
                else // DailyChance
                {
                    if (state.Day < ev.earliestDay || state.Day > ev.latestDay || tooLate) continue;
                    if (!ev.TriggerConditionsMet(state)) continue;
                    if (Random.value < ev.dailyChance) candidates.Add(ev);
                }
            }

            // 돌발 이벤트는 하루 최대 1개.
            // 확률 이벤트를 먼저 고른다 (무작위 날짜 이벤트는 못 생겨도 다음 날로 미뤄지므로).
            var daily = candidates.FindAll(e => e.occurrence == EventOccurrence.DailyChance);
            var once = candidates.FindAll(e => e.occurrence == EventOccurrence.RandomDayOnce);
            Shuffle(daily);
            Shuffle(once);
            candidates.Clear();
            candidates.AddRange(daily);
            candidates.AddRange(once);
            GameEventData picked = null;
            foreach (var ev in candidates)
            {
                if (picked == null && !OverlapsTime(ev, today)) picked = ev;
                else if (ev.occurrence == EventOccurrence.RandomDayOnce) postponed.Add(ev);
            }
            if (picked != null) today.Add(picked);

            // 못 생긴 무작위 날짜 이벤트는 다음 날로 미룬다
            foreach (var ev in postponed)
                if (state.Day + 1 <= _cfg.totalDays) state.PlannedEventDays[ev.id] = state.Day + 1;

            return today;
        }

        static bool InCooldown(GameEventData ev, GameState state)
        {
            if (ev.cooldownDays <= 0 || state.GetEventCount(ev.id) == 0) return false;
            return state.Day - state.GetEventLastDay(ev.id) <= ev.cooldownDays;
        }

        static bool OverlapsTime(GameEventData ev, List<GameEventData> others)
        {
            if (!ev.HasTime) return false;
            foreach (var o in others)
                if (o.HasTime && ev.startHour < o.EndHour && o.startHour < ev.EndHour) return true;
            return false;
        }

        static void Shuffle<T>(List<T> list)
        {
            for (int i = list.Count - 1; i > 0; i--)
            {
                int j = Random.Range(0, i + 1);
                (list[i], list[j]) = (list[j], list[i]);
            }
        }
    }
}
