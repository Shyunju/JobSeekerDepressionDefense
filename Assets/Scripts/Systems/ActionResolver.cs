using System.Collections.Generic;
using UnityEngine;

namespace DepressionDefense
{
    public class ActionResult
    {
        public bool Performed;
        /// <summary>체력이 0이 되어 쓰러졌다. 남은 일정은 취소된다.</summary>
        public bool Collapsed;
        /// <summary>재력 변화량 (휴대폰 은행 알림용).</summary>
        public int MoneyDelta;
        public readonly List<string> Logs = new List<string>();
    }

    /// <summary>
    /// 시간제 하루 규칙. MonoBehaviour 와 분리된 순수 로직.
    ///  - 1시간마다: 포만도 감소, 배고픔/굶주림 페널티
    ///  - 행동이 끝날 때: 행동의 스탯 변화를 한 번에 적용 (중단 없음)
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
        int AddStat(GameState state, StatType t, int amount, float abilityMult)
        {
            if (amount == 0) return 0;
            if (amount > 0)
            {
                if (t == StatType.Depression)
                    amount = Mathf.Max(1, Mathf.RoundToInt(amount * _cfg.GetDepressionGainMultiplier(state.Stats[StatType.SelfEsteem])));
                else if (t.IsAbility())
                    amount = Mathf.Max(1, Mathf.RoundToInt(amount * abilityMult));
            }
            else if (t.NeverDecreases())
            {
                return 0;
            }
            return state.Stats.Add(t, amount);
        }

        /// <summary>돈이 부족해 행동을 시작하지 못했을 때.</summary>
        public ActionResult FailToAfford(GameState state, ActionData action)
        {
            var result = new ActionResult();
            var before = state.Stats.Clone();
            AddDepression(state, _cfg.cannotAffordDepressionPenalty);
            result.Logs.Add($"돈이 부족해서 {Josa.EulReul(action.displayName)} 하지 못했다… ({state.Stats.DiffFrom(before)})");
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
                result.Logs.Add($"배가 고파서 기분이 가라앉는다. (우울 +{d})");
            }
            if (stats[StatType.Fullness] <= 0)
            {
                stats.Add(StatType.Stamina, -_cfg.starvingStaminaPerHour);
                result.Logs.Add($"너무 굶었다. 몸에 힘이 없다. (체력 -{_cfg.starvingStaminaPerHour})");
            }

            CheckCollapse(state, result);
            return result;
        }

        /// <summary>행동이 끝났을 때 스탯 변화를 한 번에 적용한다. 비용은 CanAfford 로 미리 확인할 것.</summary>
        public ActionResult Complete(GameState state, ActionData action)
        {
            var result = new ActionResult();
            var stats = state.Stats;
            var before = stats.Clone();

            // 역량 성장 효율은 행동이 끝나는 시점의 의욕/우울로 결정
            float abilityMult = _cfg.GetGrowthMultiplier(stats[StatType.Motivation], stats[StatType.Depression]);

            foreach (var e in action.effects)
                AddStat(state, e.stat, e.amount, abilityMult);

            state.PendingSleepBonus += action.sleepStaminaBonus;
            if (action.category == ActionCategory.Career)
                state.CareerHoursToday += action.durationHours;
            if (action.enablesFreshMorning)
                state.FreshMorningActionDone = true;
            if (action.id != DefaultContent.IdleActionId)
                state.IncrementActionCount(action.id);

            result.Performed = true;
            result.MoneyDelta = stats[StatType.Money] - before[StatType.Money];

            string flavor = action.RandomFlavor();
            result.Logs.Add($"[{action.displayName}] {(flavor ?? action.description)}  ({stats.DiffFrom(before)})");

            CheckCollapse(state, result);
            return result;
        }

        /// <summary>
        /// 이벤트 결과를 적용한다 (성공/실패 효과, 로그, 달력 기록).
        /// resultNote: 결시처럼 성공/실패 이름 대신 쓸 말.
        /// </summary>
        public ActionResult ApplyEventResult(GameState state, GameEventData ev, bool success, string resultNote = null)
        {
            var result = new ActionResult();
            var stats = state.Stats;
            var before = stats.Clone();
            float abilityMult = _cfg.GetGrowthMultiplier(stats[StatType.Motivation], stats[StatType.Depression]);

            var effects = success ? ev.successEffects : ev.failEffects;
            if (effects != null)
                foreach (var e in effects)
                    AddStat(state, e.stat, e.amount, abilityMult);

            var record = new EventRecord { Day = state.Day, Event = ev, Success = success, ResultNote = resultNote };
            state.RecordEvent(record);

            result.Performed = success;
            result.MoneyDelta = stats[StatType.Money] - before[StatType.Money];
            string message = success ? ev.successMessage : ev.failMessage;
            string diff = stats.DiffFrom(before);
            result.Logs.Add($"<b>[{GameEventData.TitleWithResult(ev.title, record.ResultLabel)}]</b> {message}{(string.IsNullOrEmpty(diff) ? "" : $"  ({diff})")}");

            // 특수 효과 (감기 몸살: 늦잠, 수면 회복 감소)
            if (success && ev.lateWakeHours > 0)
            {
                int delayed = state.DelayWake(ev.lateWakeHours, _cfg.latestWakeHour, ev.calendarLabel);
                if (delayed > 0)
                    result.Logs.Add($"{delayed}시간 더 누워 있었다. 오늘은 {GameConfig.FormatHour(state.WakeHour)}에 일어났다.");
            }
            if (success && ev.sleepRecoveryMultiplier < 1f)
            {
                state.SleepRecoveryMultiplier = Mathf.Min(state.SleepRecoveryMultiplier, ev.sleepRecoveryMultiplier);
                result.Logs.Add($"오늘 밤에는 푹 자지 못할 것 같다. (수면 회복 {Mathf.RoundToInt(state.SleepRecoveryMultiplier * 100)}%)");
            }

            CheckCollapse(state, result);
            return result;
        }

        void CheckCollapse(GameState state, ActionResult result)
        {
            if (state.Stats[StatType.Stamina] > 0) return;
            int d = AddDepression(state, _cfg.collapseDepressionPenalty);
            result.Collapsed = true;
            result.Logs.Add($"체력이 바닥나 쓰러졌다. 남은 일정은 취소된다. (우울 +{d})");
        }

        public class WakeResult
        {
            public int WakeHour;
            /// <summary>늦잠 시간 (0이면 늦잠 아님)</summary>
            public int LateHours;
            public bool FreshMorning;
            /// <summary>시간표 막힌 칸에 표시할 설명 (예: "늦잠 (몸살 · 불면)")</summary>
            public string Note = "";
            public readonly List<string> Logs = new List<string>();
        }

        /// <summary>
        /// 아침 기상 시각 판정 (기획서 4장). 전날 밤 처리 후의 스탯으로 판정한다.
        ///  - 늦잠: 몸살(체력 낮음), 불면(우울 높음). 겹치면 누적, 최대 latestWakeHour 까지.
        ///  - 상쾌한 아침: 늦잠 조건이 없고, 전날 운동/일기를 했고, 우울도가 낮으면 일찍 일어난다.
        /// </summary>
        public WakeResult DetermineWake(GameState state)
        {
            var result = new WakeResult();
            var stats = state.Stats;
            var reasons = new List<string>();

            if (stats[StatType.Stamina] <= _cfg.sickLateStaminaThreshold)
            {
                result.LateHours += _cfg.sickLateHours;
                reasons.Add("몸살");
                result.Logs.Add("몸이 무거워 일어나지 못했다…");
            }

            int dep = stats[StatType.Depression];
            if (_cfg.severeInsomniaEnabled && dep >= _cfg.severeInsomniaDepressionThreshold)
            {
                result.LateHours += _cfg.severeInsomniaLateHours;
                reasons.Add("심한 불면");
                result.Logs.Add("새벽 4시까지 천장만 봤다.");
            }
            else if (dep >= _cfg.insomniaDepressionThreshold)
            {
                result.LateHours += _cfg.insomniaLateHours;
                reasons.Add("불면");
                result.Logs.Add("밤새 뒤척이다 늦게 잠들었다.");
            }

            if (result.LateHours > 0)
            {
                result.WakeHour = Mathf.Min(_cfg.wakeHour + result.LateHours, Mathf.Max(_cfg.wakeHour, _cfg.latestWakeHour));
                result.Note = $"늦잠 ({string.Join(" · ", reasons)})";
            }
            else if (state.FreshMorningActionDone && dep <= _cfg.freshMorningMaxDepression)
            {
                result.WakeHour = Mathf.Clamp(_cfg.freshMorningWakeHour, _cfg.timelineFirstHour, _cfg.wakeHour);
                result.FreshMorning = result.WakeHour < _cfg.wakeHour;
                if (result.FreshMorning) result.Logs.Add("알람보다 먼저 눈이 떠졌다. 개운하다!");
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
                night.Logs.Add("생활비가 부족하다. 통장 잔고를 보니 한숨이 나온다.");
            }

            int recovery = _cfg.sleepStaminaRecovery + state.PendingSleepBonus;
            if (state.SleepRecoveryMultiplier < 1f)
            {
                recovery = Mathf.RoundToInt(recovery * state.SleepRecoveryMultiplier);
                night.Logs.Add("몸이 아파서 자다 깨다를 반복했다. (수면 회복 감소)");
            }
            else if (state.PendingSleepBonus > 0)
            {
                night.Logs.Add("몸이 적당히 피곤해서 푹 잤다.");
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
                night.Logs.Add("하루 종일 아무와도 이야기하지 않았다. 세상에 혼자인 것 같다. (고립)");
            }

            // 자존감: 그날 취업 준비를 한 시간도 안 했으면 죄책감
            if (state.CareerHoursToday == 0)
            {
                stats.Add(StatType.SelfEsteem, -_cfg.noCareerSelfEsteemPenalty);
                night.Logs.Add("오늘은 취업 준비를 하나도 못 했다. 괜히 마음이 무겁다.");
            }
            state.CareerHoursToday = 0;

            night.Logs.Add($"── {_cfg.FormatDate(state.Day)} 밤: 잠자리에 들었다. ({stats.DiffFrom(before)})");
            return night;
        }
    }
}
