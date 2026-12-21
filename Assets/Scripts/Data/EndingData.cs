using System;
using System.Collections.Generic;
using UnityEngine;

namespace DepressionDefense
{
    public enum EndingTiming
    {
        Immediate, // 조건을 만족하는 순간 즉시 엔딩 (예: 우울도 100)
        Final,     // 마지막 날이 끝났을 때 판정
    }

    [Serializable]
    public class StatCondition
    {
        public StatType stat;
        public int min = 0;
        public int max = int.MaxValue;

        public StatCondition() { }
        public StatCondition(StatType stat, int min, int max = int.MaxValue)
        {
            this.stat = stat;
            this.min = min;
            this.max = max;
        }

        public bool IsMet(GameState s) => IsMet(s.Stats);

        public bool IsMet(StatBlock stats)
        {
            int v = stats.Get(stat);
            return v >= min && v <= max;
        }

        /// <summary>예: "지식 30 이상", "재력 50,000원 이상", "우울도 40 이하"</summary>
        public string Describe()
        {
            bool hasMin = min > 0;
            bool hasMax = max != int.MaxValue;
            string name = stat.DisplayName();
            if (hasMin && hasMax) return $"{name} {stat.FormatValue(min)}~{stat.FormatValue(max)}";
            if (hasMax) return $"{name} {stat.FormatValue(max)} 이하";
            return $"{name} {stat.FormatValue(min)} 이상";
        }
    }

    [Serializable]
    public class ActionCountCondition
    {
        public string actionId;
        public int minCount;

        public ActionCountCondition() { }
        public ActionCountCondition(string actionId, int minCount)
        {
            this.actionId = actionId;
            this.minCount = minCount;
        }

        public bool IsMet(GameState s) => s.GetActionCount(actionId) >= minCount;
    }

    [CreateAssetMenu(menuName = "취준생 우울증 디펜스/엔딩 (Ending)", fileName = "Ending_")]
    public class EndingData : ScriptableObject
    {
        public string id;
        public string title;
        [TextArea(3, 10)] public string body;
        public EndingTiming timing = EndingTiming.Final;
        [Tooltip("같은 타이밍의 엔딩 중 높은 값부터 판정한다. 조건 없는 엔딩은 가장 낮게 두어 기본 엔딩으로 사용.")]
        public int priority;
        public bool isGood;
        [Tooltip("임시 그래픽 배경색")]
        public Color placeholderColor = Color.gray;

        public List<StatCondition> statConditions = new List<StatCondition>();
        public List<ActionCountCondition> actionConditions = new List<ActionCountCondition>();

        public bool IsMet(GameState s)
        {
            foreach (var c in statConditions)
                if (!c.IsMet(s)) return false;
            foreach (var c in actionConditions)
                if (!c.IsMet(s)) return false;
            return true;
        }
    }
}
