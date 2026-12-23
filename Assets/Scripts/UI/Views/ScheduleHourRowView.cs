using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace DepressionDefense
{
    /// <summary>시간표의 1시간 줄 (시각 라벨 + 배경).</summary>
    public class ScheduleHourRowView : MonoBehaviour
    {
        public int hour;
        public Image background;
        public TMP_Text hourLabel;
        [Tooltip("사용할 수 없는 시간에 표시할 안내 (예: 기상 전)")]
        public TMP_Text note;
        [Tooltip("켜면 사용 가능 여부에 따라 배경색을 바꾼다.")]
        public bool autoColor = true;
        public Color freeColor = new Color(0.24f, 0.25f, 0.3f);
        public Color blockedColor = new Color(0.13f, 0.13f, 0.16f);

        public void SetState(bool available, string blockedReason)
        {
            if (autoColor && background != null) background.color = available ? freeColor : blockedColor;
            if (note != null) note.text = available ? "" : blockedReason;
            if (hourLabel != null) hourLabel.color = available ? Color.white : new Color(0.5f, 0.5f, 0.55f);
        }
    }
}
