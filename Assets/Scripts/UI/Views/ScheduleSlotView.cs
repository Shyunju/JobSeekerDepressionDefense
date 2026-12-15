using UnityEngine;
using UnityEngine.UI;

namespace DepressionDefense
{
    /// <summary>오늘 일정의 한 칸. 클릭하면 비워진다.</summary>
    public class ScheduleSlotView : MonoBehaviour
    {
        [Tooltip("일정 칸 번호 (0=오전, 1=오후, 2=저녁, 3=밤)")]
        public int index;
        public Button button;
        public Image background;
        public Text label;
        [Tooltip("실행 중인 칸에만 켜지는 표시 오브젝트")]
        public GameObject highlight;
        [Tooltip("켜면 들어있는 행동의 카테고리 색으로 배경을 칠한다.")]
        public bool autoColor = true;
        public Color emptyColor = new Color(0.28f, 0.29f, 0.34f);

        public void SetContent(string slotName, ActionData action)
        {
            if (label != null)
            {
                string body = action != null ? action.displayName : "<color=#999999>(비어있음 · 멍때리기)</color>";
                label.text = $"<size=18>{slotName}</size>   <b>{body}</b>";
            }
            if (autoColor && background != null)
                background.color = action != null ? action.category.PlaceholderColor() : emptyColor;
        }

        public void SetHighlighted(bool on)
        {
            if (highlight != null && highlight.activeSelf != on) highlight.SetActive(on);
        }

        public void SetInteractable(bool value)
        {
            if (button != null) button.interactable = value;
        }
    }
}
