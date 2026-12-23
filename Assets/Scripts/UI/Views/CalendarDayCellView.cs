using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace DepressionDefense
{
    /// <summary>달력의 하루 칸. 날짜, 이벤트 이름, 오늘 표시.</summary>
    public class CalendarDayCellView : MonoBehaviour
    {
        [Tooltip("일차 (1 = 12월 1일)")]
        public int day;
        public Button button;
        public Image background;
        public TMP_Text dayLabel;
        public TMP_Text eventLabel;
        [Tooltip("오늘에만 켜지는 표시")]
        public GameObject todayMark;
        [Tooltip("선택한 날에만 켜지는 표시")]
        public GameObject selectedMark;
        [Tooltip("켜면 오늘/지난 날에 따라 배경색을 바꾼다.")]
        public bool autoColor = true;
        public Color normalColor = new Color(0.22f, 0.23f, 0.29f);
        public Color todayColor = new Color(0.32f, 0.36f, 0.5f);
        public Color pastColor = new Color(0.15f, 0.15f, 0.19f);

        public void SetContent(string events, bool isToday, bool isPast, bool selected)
        {
            if (eventLabel != null) eventLabel.text = events;
            if (todayMark != null) todayMark.SetActive(isToday);
            if (selectedMark != null) selectedMark.SetActive(selected);
            if (autoColor && background != null) background.color = isToday ? todayColor : isPast ? pastColor : normalColor;
            var textColor = isPast ? new Color(0.55f, 0.55f, 0.6f) : Color.white;
            if (dayLabel != null) dayLabel.color = textColor;
        }
    }
}
