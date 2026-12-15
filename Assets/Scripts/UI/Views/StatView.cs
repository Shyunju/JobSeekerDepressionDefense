using UnityEngine;
using UnityEngine.UI;

namespace DepressionDefense
{
    /// <summary>스탯 하나의 표시 (이름/값 텍스트 + 채움 막대).</summary>
    public class StatView : MonoBehaviour
    {
        public StatType stat;
        public Text label;
        [Tooltip("채움 막대. anchorMax.x 를 값/100 으로 바꿔 비율을 표시한다. 재력처럼 막대가 없으면 비워둔다.")]
        public RectTransform fill;
        [Tooltip("끄면 라벨에 숫자만 표시 (스탯 이름을 아이콘 스프라이트로 바꿀 때)")]
        public bool showStatName = true;

        public void SetValue(int value)
        {
            if (label != null)
                label.text = showStatName
                    ? $"{stat.DisplayName()}  <b>{stat.FormatValue(value)}</b>"
                    : $"<b>{stat.FormatValue(value)}</b>";

            if (fill != null)
                fill.anchorMax = new Vector2(Mathf.Clamp01(value / (float)StatBlock.Max), fill.anchorMax.y);
        }
    }
}
