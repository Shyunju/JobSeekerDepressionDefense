using System.Collections.Generic;
using UnityEngine;

namespace DepressionDefense
{
    public class ActionResult
    {
        public bool Performed;
        /// <summary>체력이 0이 되어 쓰러졌다. 남은 일정은 취소된다.</summary>
        public bool Collapsed;
        public readonly List<string> Logs = new List<string>();
    }

    /// <summary>행동 실행과 하루 마무리 규칙. MonoBehaviour 와 분리된 순수 로직.</summary>
    public class ActionResolver
    {
        readonly GameConfig _cfg;

        public ActionResolver(GameConfig cfg)
        {
            _cfg = cfg;
        }

        public ActionResult Execute(GameState state, ActionData action)
        {
            var result = new ActionResult();
            var stats = state.Stats;
            var before = stats.Clone();

            if (stats[StatType.Money] < action.MoneyCost)
            {
                stats.Add(StatType.Depression, 3);
                result.Logs.Add($"돈이 부족해서 {Josa.EulReul(action.displayName)} 하지 못했다… ({stats.DiffFrom(before)})");
                ApplyPerSlotUpkeep(state, result);
                CheckCollapse(state, result);
                return result;
            }

            // 성장 효율은 행동 직전의 의욕/우울로 결정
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

            string flavor = action.RandomFlavor();
            result.Logs.Add($"[{action.displayName}] {(flavor ?? action.description)}  ({stats.DiffFrom(before)})");

            ApplyPerSlotUpkeep(state, result);
            CheckCollapse(state, result);
            return result;
        }

        void ApplyPerSlotUpkeep(GameState state, ActionResult result)
        {
            var stats = state.Stats;
            stats.Add(StatType.Fullness, -_cfg.fullnessDecayPerSlot);

            if (stats[StatType.Fullness] < _cfg.hungryThreshold)
            {
                stats.Add(StatType.Depression, _cfg.hungryDepressionPenalty);
                result.Logs.Add($"  배가 고파서 기분이 가라앉는다. (우울도 +{_cfg.hungryDepressionPenalty})");
            }
            if (stats[StatType.Fullness] <= 0)
            {
                stats.Add(StatType.Stamina, -_cfg.starvingStaminaPenalty);
                result.Logs.Add($"  너무 굶었다. 몸에 힘이 없다. (체력 -{_cfg.starvingStaminaPenalty})");
            }
        }

        void CheckCollapse(GameState state, ActionResult result)
        {
            if (state.Stats[StatType.Stamina] > 0) return;
            state.Stats.Add(StatType.Depression, _cfg.collapseDepressionPenalty);
            result.Collapsed = true;
            result.Logs.Add($"  체력이 바닥나 쓰러졌다. 남은 일정은 취소된다. (우울도 +{_cfg.collapseDepressionPenalty})");
        }

        /// <summary>밤: 생활비 지불, 수면 회복, 의욕 변화.</summary>
        public List<string> EndDay(GameState state)
        {
            var logs = new List<string>();
            var stats = state.Stats;
            var before = stats.Clone();

            if (stats[StatType.Money] >= _cfg.dailyLivingCost)
            {
                stats.Add(StatType.Money, -_cfg.dailyLivingCost);
            }
            else
            {
                stats.Set(StatType.Money, 0);
                stats.Add(StatType.Depression, _cfg.brokeDepressionPenalty);
                logs.Add("생활비가 부족하다. 통장 잔고를 보니 한숨이 나온다.");
            }

            stats.Add(StatType.Stamina, _cfg.sleepStaminaRecovery + state.PendingSleepBonus);
            if (state.PendingSleepBonus > 0) logs.Add("몸이 적당히 피곤해서 푹 잤다.");
            state.PendingSleepBonus = 0;

            int motivationDelta = Mathf.RoundToInt((_cfg.nightMotivationPivot - stats[StatType.Depression]) / (float)_cfg.nightMotivationDivisor);
            stats.Add(StatType.Motivation, motivationDelta);

            logs.Add($"── {state.Day}일차 밤: 잠자리에 들었다. ({stats.DiffFrom(before)})");
            return logs;
        }
    }
}
