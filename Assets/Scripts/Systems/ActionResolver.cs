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
    ///  - 밤: 생활비, 수면 회복, 의욕 변화
    /// </summary>
    public class ActionResolver
    {
        readonly GameConfig _cfg;

        public ActionResolver(GameConfig cfg)
        {
            _cfg = cfg;
        }

        public bool CanAfford(GameState state, ActionData action) => state.Stats[StatType.Money] >= action.MoneyCost;

        /// <summary>돈이 부족해 행동을 시작하지 못했을 때.</summary>
        public ActionResult FailToAfford(GameState state, ActionData action)
        {
            var result = new ActionResult();
            var before = state.Stats.Clone();
            state.Stats.Add(StatType.Depression, _cfg.cannotAffordDepressionPenalty);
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
                stats.Add(StatType.Depression, _cfg.hungryDepressionPerHour);
                result.Logs.Add($"배가 고파서 기분이 가라앉는다. (우울도 +{_cfg.hungryDepressionPerHour})");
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

            // 성장 효율은 행동이 끝나는 시점의 의욕/우울로 결정
            float growthMult = _cfg.GetGrowthMultiplier(stats[StatType.Motivation], stats[StatType.Depression]);

            foreach (var e in action.effects)
            {
                int amount = e.amount;
                if (e.stat == StatType.Growth && amount > 0)
                    amount = Mathf.Max(1, Mathf.RoundToInt(amount * growthMult));
                stats.Add(e.stat, amount);
            }

            state.PendingSleepBonus += action.sleepStaminaBonus;
            if (action.id != DefaultContent.IdleActionId)
                state.IncrementActionCount(action.id);

            result.Performed = true;
            result.MoneyDelta = stats[StatType.Money] - before[StatType.Money];

            string flavor = action.RandomFlavor();
            result.Logs.Add($"[{action.displayName}] {(flavor ?? action.description)}  ({stats.DiffFrom(before)})");

            CheckCollapse(state, result);
            return result;
        }

        void CheckCollapse(GameState state, ActionResult result)
        {
            if (state.Stats[StatType.Stamina] > 0) return;
            state.Stats.Add(StatType.Depression, _cfg.collapseDepressionPenalty);
            result.Collapsed = true;
            result.Logs.Add($"체력이 바닥나 쓰러졌다. 남은 일정은 취소된다. (우울도 +{_cfg.collapseDepressionPenalty})");
        }

        public class NightResult
        {
            public readonly List<string> Logs = new List<string>();
            public int LivingCostPaid;
            public bool Broke;
        }

        /// <summary>밤 (24:00): 생활비 지불, 수면 회복, 의욕 변화.</summary>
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
                stats.Add(StatType.Depression, _cfg.brokeDepressionPenalty);
                night.Broke = true;
                night.Logs.Add("생활비가 부족하다. 통장 잔고를 보니 한숨이 나온다.");
            }

            stats.Add(StatType.Stamina, _cfg.sleepStaminaRecovery + state.PendingSleepBonus);
            if (state.PendingSleepBonus > 0) night.Logs.Add("몸이 적당히 피곤해서 푹 잤다.");
            state.PendingSleepBonus = 0;

            int motivationDelta = Mathf.RoundToInt((_cfg.nightMotivationPivot - stats[StatType.Depression]) / (float)_cfg.nightMotivationDivisor);
            stats.Add(StatType.Motivation, motivationDelta);

            night.Logs.Add($"── {_cfg.FormatDate(state.Day)} 밤: 잠자리에 들었다. ({stats.DiffFrom(before)})");
            return night;
        }
    }
}
