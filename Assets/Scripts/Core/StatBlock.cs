using System;
using System.Collections.Generic;
using System.Text;
using UnityEngine;

namespace DepressionDefense
{
    [Serializable]
    public struct StatDelta
    {
        public StatType stat;
        public int amount;

        public StatDelta(StatType stat, int amount)
        {
            this.stat = stat;
            this.amount = amount;
        }
    }

    /// <summary>11가지 스탯 값을 보관하고 범위를 제한한다.</summary>
    [Serializable]
    public class StatBlock
    {
        public const int Min = 0;
        public const int Max = 100;

        [SerializeField] private int[] values = new int[StatTypeExtensions.Count];

        /// <summary>(스탯, 이전 값, 새 값)</summary>
        public event Action<StatType, int, int> OnChanged;

        public int this[StatType t]
        {
            get => Get(t);
            set => Set(t, value);
        }

        public int Get(StatType t)
        {
            EnsureSize();
            return values[(int)t];
        }

        /// <summary>스탯이 추가되기 전에 저장된 데이터도 읽을 수 있게 배열 크기를 맞춘다.</summary>
        void EnsureSize()
        {
            if (values == null) values = new int[StatTypeExtensions.Count];
            else if (values.Length < StatTypeExtensions.Count) Array.Resize(ref values, StatTypeExtensions.Count);
        }

        public void Set(StatType t, int value)
        {
            EnsureSize();
            int clamped = t.IsCapped() ? Mathf.Clamp(value, Min, Max) : Mathf.Max(value, 0);
            int old = values[(int)t];
            if (old == clamped) return;
            values[(int)t] = clamped;
            OnChanged?.Invoke(t, old, clamped);
        }

        /// <summary>값을 더하고 실제로 적용된 변화량을 반환한다.</summary>
        public int Add(StatType t, int delta)
        {
            int before = Get(t);
            Set(t, before + delta);
            return Get(t) - before;
        }

        public StatBlock Clone()
        {
            EnsureSize();
            var copy = new StatBlock();
            Array.Copy(values, copy.values, values.Length);
            return copy;
        }

        /// <summary>before → this 사이의 변화를 "우울 +3, 체력 -10" 형태로 만든다.</summary>
        public string DiffFrom(StatBlock before)
        {
            var parts = new List<string>();
            foreach (var t in StatTypeExtensions.All)
            {
                int d = Get(t) - before.Get(t);
                if (d != 0) parts.Add($"{t.ShortName()} {t.FormatDelta(d)}");
            }
            return parts.Count == 0 ? "변화 없음" : string.Join(", ", parts);
        }

        public override string ToString()
        {
            var sb = new StringBuilder();
            foreach (var t in StatTypeExtensions.All)
                sb.Append(t.ShortName()).Append(' ').Append(t.FormatValue(Get(t))).Append("  ");
            return sb.ToString().TrimEnd();
        }

        /// <summary>한 분류의 스탯만 "개발력 40 · 포폴 30%" 형태로 만든다.</summary>
        public string ToString(StatGroup group)
        {
            var parts = new List<string>();
            foreach (var t in StatTypeExtensions.All)
                if (t.Group() == group) parts.Add($"{t.ShortName()} {t.FormatValue(Get(t))}");
            return string.Join(" · ", parts);
        }
    }
}
