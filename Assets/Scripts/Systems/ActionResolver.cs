using System.Collections.Generic;
using UnityEngine;

namespace DepressionDefense
{
    public class ActionResult
    {
        public bool Performed;
        /// <summary>확률 행동이 성공했는지 (확률 행동이 아니면 항상 true).</summary>
        public bool Succeeded = true;
        /// <summary>체력이 0이 되어 쓰러졌다. 남은 일정은 취소된다.</summary>
        public bool Collapsed;
        /// <summary>재력 변화량 (휴대폰 은행 알림용).</summary>
        public int MoneyDelta;
        public readonly List<string> Logs = new List<string>();
    }

    /// <summary>
    /// 시작할 때 정해 둔 행동의 결과. 로그는 시작할 때 보여주고, 스탯 변화는 끝날 때 적용한다.
    /// </summary>
    public class ActionPlan
    {
        public ActionData Action;
        /// <summary>확률 행동이 성공했는지 (확률 행동이 아니면 항상 true).</summary>
        public bool Succeeded = true;
        /// <summary>보정(자존감, 의욕·우울 배율)까지 계산한 스탯 변화량.</summary>
        public readonly List<StatDelta> Deltas = new List<StatDelta>();
        public string Log;
    }

    /// <summary>
    /// 시간제 하루 규칙. MonoBehaviour 와 분리된 순수 로직.
    ///  - 1시간마다: 포만도 감소, 배고픔/굶주림 페널티
    ///  - 행동을 시작할 때: 성공/실패와 변화량을 정하고 결과 로그를 만든다
    ///  - 행동이 끝날 때: 정해 둔 스탯 변화를 한 번에 적용 (중단 없음)
    ///  - 밤: 생활비, 수면 회복, 의욕 변화, 유대감 감소(고립), 죄책감(자존감)
    /// 공통 보정:
    ///  - 우울도가 오를 때는 자존감에 따라 증가량이 달라진다 (낮으면 ×1.5, 높으면 ×0.8)
    ///  - 역량(개발력, 포트폴리오, 서류, 지식)이 오를 때는 의욕·우울 배율이 곱해진다
    ///  - 지식은 줄어들지 않는다
    /// </summary>
    public class ActionResolver
    {
        readonly GameConfig _cfg;

        public ActionResolver(GameConfig cfg)
        {
            _cfg = cfg;
        }

        public bool CanAfford(GameState state, ActionData action) => state.Stats[StatType.Money] >= action.MoneyCost;

        /// <summary>우울도를 올린다 (자존감 보정 적용). 실제로 오른 양을 반환한다.</summary>
        public int AddDepression(GameState state, int amount)
        {
            return AddStat(state, StatType.Depression, amount, 1f);
        }

        /// <summary>스탯 변화 적용의 공통 규칙. 실제 변화량을 반환한다.</summary>
        int AddStat(GameState state, StatType t, int amount, float abilityMult) => AddStat(state.Stats, t, amount, abilityMult);

        int AddStat(StatBlock stats, StatType t, int amount, float abilityMult)
        {
            if (amount == 0) return 0;
            if (amount > 0)
            {
                if (t == StatType.Depression)
                    amount = Mathf.Max(1, Mathf.RoundToInt(amount * _cfg.GetDepressionGainMultiplier(stats[StatType.SelfEsteem])));
                else if (t.IsAbility())
                    amount = Mathf.Max(1, Mathf.RoundToInt(amount * abilityMult));
            }
            else if (t.NeverDecreases())
            {
                return 0;
            }
            return stats.Add(t, amount);
        }

        /// <summary>돈이 부족해 행동을 시작하지 못했을 때.</summary>
        public ActionResult FailToAfford(GameState state, ActionData action)
        {
            var result = new ActionResult();
            var before = state.Stats.Clone();
            AddDepression(state, _cfg.cannotAffordDepressionPenalty);
            result.Logs.Add(GameText.Get("action.cannotAfford", ("action", action.displayName), ("diff", state.Stats.DiffFrom(before))));
            return result;
        }

        /// <summary>1시간이 지날 때마다 적용되는 자동 변화.</summary>
        public ActionResult ApplyHourlyUpkeep(GameState state)
        {
            var result = new ActionResult();
            var stats = state.Stats;
            stats.Add(StatType.Fullness, -_cfg.fullnessDecayPerHour);

            if (stats[StatType.Fullness] < _cfg.hungryThreshold)
            {
                int d = AddDepression(state, _cfg.hungryDepressionPerHour);
                result.Logs.Add(GameText.Get("hourly.hungry", ("amount", d)));
            }
            if (stats[StatType.Fullness] <= 0)
            {
                stats.Add(StatType.Stamina, -_cfg.starvingStaminaPerHour);
                result.Logs.Add(GameText.Get("hourly.starving", ("amount", _cfg.starvingStaminaPerHour)));
            }

            CheckCollapse(state, result);
            return result;
        }

        /// <summary>
        /// 행동을 시작할 때 결과(성공/실패, 변화량)를 정하고 로그를 만든다. 스탯은 아직 바꾸지 않는다.
        /// 비용은 CanAfford 로 미리 확인할 것.
        /// </summary>
        public ActionPlan Begin(GameState state, ActionData action)
        {
            var plan = new ActionPlan { Action = action };
            var stats = state.Stats.Clone(); // 미리 계산해 보는 사본
            var before = state.Stats;

            // 역량 성장 효율은 행동을 시작하는 시점의 의욕/우울로 결정
            float abilityMult = _cfg.GetGrowthMultiplier(stats[StatType.Motivation], stats[StatType.Depression]);

            // 확률 행동(공고 찾아보기 등)은 여기서 성공/실패를 정한다
            bool success = !action.HasChance || Random.value < action.successChance;
            foreach (var e in success ? action.effects : action.failEffects)
            {
                int delta = AddStat(stats, e.stat, e.amount, abilityMult);
                if (delta != 0) plan.Deltas.Add(new StatDelta(e.stat, delta));
            }
            plan.Succeeded = success;

            string flavor = action.RandomFlavor(success);
            string name = action.HasChance ? GameEventData.TitleWithResult(action.displayName, success ? action.successLabel : action.failLabel) : action.displayName;
            plan.Log = GameText.Get("action.done", ("action", name), ("text", flavor ?? action.description), ("diff", stats.DiffFrom(before)));
            return plan;
        }

        /// <summary>행동이 끝났을 때, 시작할 때 정해 둔 스탯 변화를 한 번에 적용한다.</summary>
        public ActionResult Complete(GameState state, ActionPlan plan)
        {
            var result = new ActionResult { Succeeded = plan.Succeeded };
            var action = plan.Action;
            var stats = state.Stats;
            int moneyBefore = stats[StatType.Money];
            foreach (var d in plan.Deltas) stats.Add(d.stat, d.amount);

            state.PendingSleepBonus += action.sleepStaminaBonus;
            if (action.category == ActionCategory.Career)
                state.CareerHoursToday += action.durationHours;
            if (action.enablesFreshMorning)
                state.FreshMorningActionDone = true;
            if (action.id != GameDatabase.IdleActionId)
                state.IncrementActionCount(action.id);

            result.Performed = true;
            result.MoneyDelta = stats[StatType.Money] - moneyBefore;

            CheckCollapse(state, result);
            return result;
        }

        /// <summary>
        /// 이벤트 결과를 적용한다 (성공/실패 효과, 로그, 달력 기록).
        /// resultNote: 결시처럼 성공/실패 이름 대신 쓸 말.
        /// </summary>
        /// <param name="declined">플레이어가 거절했다 (실패로 기록, 거절 효과와 메시지를 쓴다)</param>
        public ActionResult ApplyEventResult(GameState state, GameEventData ev, bool success, string resultNote = null, bool declined = false)
        {
            var result = new ActionResult();
            var stats = state.Stats;
            var before = stats.Clone();
            float abilityMult = _cfg.GetGrowthMultiplier(stats[StatType.Motivation], stats[StatType.Depression]);

            if (declined) success = false;
            var effects = declined ? ev.DeclineEffects : success ? ev.successEffects : ev.failEffects;
            if (effects != null)
                foreach (var e in effects)
                    AddStat(state, e.stat, e.amount, abilityMult);

            var record = new EventRecord { Day = state.Day, Event = ev, Success = success, ResultNote = resultNote };
            state.RecordEvent(record);

            result.Performed = success;
            result.MoneyDelta = stats[StatType.Money] - before[StatType.Money];
            string message = declined ? ev.DeclineMessage : success ? ev.successMessage : ev.failMessage;
            result.Logs.Add(GameText.Get("event.result", ("title", GameEventData.TitleWithResult(ev.title, record.ResultLabel)),
                ("message", message), ("diff", stats.DiffFrom(before))));

            // 특수 효과 (감기 몸살: 늦잠, 수면 회복 감소)
            if (success && ev.lateWakeHours > 0)
            {
                int delayed = state.DelayWake(ev.lateWakeHours, _cfg.latestWakeHour, string.IsNullOrEmpty(ev.calendarLabel) ? ev.title : ev.calendarLabel);
                if (delayed > 0)
                    result.Logs.Add(GameText.Get("event.lateWake", ("hours", delayed), ("time", GameConfig.FormatHour(state.WakeHour))));
            }
            if (success && ev.sleepRecoveryMultiplier < 1f)
            {
                state.SleepRecoveryMultiplier = Mathf.Min(state.SleepRecoveryMultiplier, ev.sleepRecoveryMultiplier);
                result.Logs.Add(GameText.Get("event.poorSleepAhead", ("percent", Mathf.RoundToInt(state.SleepRecoveryMultiplier * 100))));
            }

            CheckCollapse(state, result);
            return result;
        }

        /// <summary>
        /// 통화 결과를 조용히 적용한다 (기획: 전화의 결과는 플레이어가 알 수 없다). 로그에 스탯 변화를 적지 않는다.
        /// 쓰러지면 Collapsed.
        /// </summary>
        public ActionResult ApplyHiddenEffects(GameState state, List<StatDelta> effects)
        {
            var result = new ActionResult { Performed = true };
            if (effects == null || effects.Count == 0) return result;
            var stats = state.Stats;
            int moneyBefore = stats[StatType.Money];
            float abilityMult = _cfg.GetGrowthMultiplier(stats[StatType.Motivation], stats[StatType.Depression]);
            foreach (var e in effects)
                AddStat(state, e.stat, e.amount, abilityMult);
            result.MoneyDelta = stats[StatType.Money] - moneyBefore;
            CheckCollapse(state, result);
            return result;
        }

        void CheckCollapse(GameState state, ActionResult result)
        {
            if (state.Stats[StatType.Stamina] > 0) return;
            int d = AddDepression(state, _cfg.collapseDepressionPenalty);
            result.Collapsed = true;
            result.Logs.Add(GameText.Get("collapse", ("amount", d)));
        }

        public class WakeResult
        {
            public int WakeHour;
            /// <summary>늦잠 시간 (0이면 늦잠 아님)</summary>
            public int LateHours;
            public bool FreshMorning;
            /// <summary>늦잠 이유 (예: 몸살, 불면). 시간표에는 "늦잠 (몸살 · 불면)" 처럼 표시된다.</summary>
            public readonly List<string> Reasons = new List<string>();
            public readonly List<string> Logs = new List<string>();
        }

        /// <summary>
        /// 아침 기상 시각 판정 (기획서 4장). 전날 밤 처리 후의 스탯으로 판정한다.
        ///  - 늦잠: 몸살(체력 낮음), 불면(우울 높음). 겹치면 누적, 최대 latestWakeHour 까지.
        ///  - 상쾌한 아침: 늦잠 조건이 없고, 전날 운동/일기를 했고, 우울도가 낮으면 일찍 일어난다.
        /// </summary>
        /// <param name="noInsomnia">꿈 미니게임에 성공한 밤: 우울도가 높아도 불면 늦잠이 생기지 않는다.</param>
        public WakeResult DetermineWake(GameState state, bool noInsomnia = false)
        {
            var result = new WakeResult();
            var stats = state.Stats;

            if (stats[StatType.Stamina] <= _cfg.sickLateStaminaThreshold)
            {
                result.LateHours += _cfg.sickLateHours;
                result.Reasons.Add(GameText.Get("wake.sickReason"));
                result.Logs.Add(GameText.Get("wake.sickLog"));
            }

            int dep = stats[StatType.Depression];
            if (noInsomnia)
            {
                // 응원을 받으며 푹 잤다
            }
            else if (_cfg.severeInsomniaEnabled && dep >= _cfg.severeInsomniaDepressionThreshold)
            {
                result.LateHours += _cfg.severeInsomniaLateHours;
                result.Reasons.Add(GameText.Get("wake.severeInsomniaReason"));
                result.Logs.Add(GameText.Get("wake.severeInsomniaLog"));
            }
            else if (dep >= _cfg.insomniaDepressionThreshold)
            {
                result.LateHours += _cfg.insomniaLateHours;
                result.Reasons.Add(GameText.Get("wake.insomniaReason"));
                result.Logs.Add(GameText.Get("wake.insomniaLog"));
            }

            if (result.LateHours > 0)
            {
                result.WakeHour = Mathf.Min(_cfg.wakeHour + result.LateHours, Mathf.Max(_cfg.wakeHour, _cfg.latestWakeHour));
            }
            else if (state.FreshMorningActionDone && dep <= _cfg.freshMorningMaxDepression)
            {
                result.WakeHour = Mathf.Clamp(_cfg.freshMorningWakeHour, _cfg.timelineFirstHour, _cfg.wakeHour);
                result.FreshMorning = result.WakeHour < _cfg.wakeHour;
                if (result.FreshMorning) result.Logs.Add(GameText.Get("wake.freshLog"));
            }
            else
            {
                result.WakeHour = _cfg.wakeHour;
            }

            state.FreshMorningActionDone = false;
            return result;
        }

        public class NightResult
        {
            public readonly List<string> Logs = new List<string>();
            public int LivingCostPaid;
            public bool Broke;
            public bool Isolated;
        }

        /// <summary>밤 (24:00): 생활비 지불, 수면 회복, 의욕 변화, 유대감 감소(고립), 죄책감.</summary>
        public NightResult EndDay(GameState state)
        {
            var night = new NightResult();
            var stats = state.Stats;
            var before = stats.Clone();

            if (stats[StatType.Money] >= _cfg.dailyLivingCost)
            {
                stats.Add(StatType.Money, -_cfg.dailyLivingCost);
                night.LivingCostPaid = _cfg.dailyLivingCost;
            }
            else
            {
                night.LivingCostPaid = stats[StatType.Money];
                stats.Set(StatType.Money, 0);
                AddDepression(state, _cfg.brokeDepressionPenalty);
                night.Broke = true;
                night.Logs.Add(GameText.Get("night.broke"));
            }

            int recovery = _cfg.sleepStaminaRecovery + state.PendingSleepBonus;
            if (state.SleepRecoveryMultiplier < 1f)
            {
                recovery = Mathf.RoundToInt(recovery * state.SleepRecoveryMultiplier);
                night.Logs.Add(GameText.Get("night.poorSleep"));
            }
            else if (state.PendingSleepBonus > 0)
            {
                night.Logs.Add(GameText.Get("night.goodSleep"));
            }
            stats.Add(StatType.Stamina, recovery);
            state.PendingSleepBonus = 0;
            state.SleepRecoveryMultiplier = 1f;

            int motivationDelta = Mathf.RoundToInt((_cfg.nightMotivationPivot - stats[StatType.Depression]) / (float)_cfg.nightMotivationDivisor);
            stats.Add(StatType.Motivation, motivationDelta);

            // 유대감: 매일 밤 감소. 너무 낮으면 고립되어 우울이 오른다.
            stats.Add(StatType.Bond, -_cfg.nightBondDecay);
            if (stats[StatType.Bond] <= _cfg.isolationThreshold)
            {
                AddDepression(state, _cfg.isolationDepression);
                night.Isolated = true;
                night.Logs.Add(GameText.Get("night.isolated"));
            }

            // 자존감: 그날 취업 준비를 한 시간도 안 했으면 죄책감
            if (state.CareerHoursToday == 0)
            {
                stats.Add(StatType.SelfEsteem, -_cfg.noCareerSelfEsteemPenalty);
                night.Logs.Add(GameText.Get("night.noCareer"));
            }
            state.CareerHoursToday = 0;

            night.Logs.Add(GameText.Get("night.summary", ("date", _cfg.FormatDate(state.Day)), ("diff", stats.DiffFrom(before))));
            return night;
        }
    }
}
