using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace DepressionDefense
{
    /// <summary>
    /// 시간표에 놓인 행동 블록. 높이는 소요 시간에 비례한다.
    /// 클릭하면 X 버튼이 나타나고, X 를 누르면 배치가 취소된다. 이벤트 블록은 고정이라 취소할 수 없다.
    /// 씬의 BlockTemplate 을 복제해서 만들어지므로 템플릿을 꾸미면 모든 블록에 적용된다.
    /// </summary>
    public class ScheduleBlockView : MonoBehaviour
    {
        public Button button;
        public Image background;
        public TMP_Text label;
        [Tooltip("클릭 시 나타나는 취소(X) 버튼")]
        public Button removeButton;
        [Tooltip("실행 중인 블록에만 켜지는 표시")]
        public GameObject executingMark;
        [Tooltip("켜면 카테고리 색으로 배경을 칠한다.")]
        public bool autoColor = true;

        public ScheduledAction Item { get; private set; }

        public void Setup(ScheduledAction item, System.Action<ScheduleBlockView> onClick, System.Action<ScheduledAction> onRemove)
        {
            Item = item;
            if (label != null)
            {
                string time = $"{GameConfig.FormatHour(item.StartHour)}~{GameConfig.FormatHour(item.EndHour)} · {item.Duration}시간";
                label.text = item.IsEvent
                    ? $"<b>[이벤트] {item.DisplayName}</b>  <size=16>{time} · 고정</size>"
                    : $"<b>{item.DisplayName}</b>  <size=16>{time}</size>";
            }
            if (autoColor && background != null) background.color = item.PlaceholderColor;
            if (button != null) button.onClick.AddListener(() => onClick?.Invoke(this));
            if (removeButton != null) removeButton.onClick.AddListener(() => onRemove?.Invoke(Item));
            SetRemoveVisible(false);
            SetExecuting(false);
        }

        /// <summary>행동이 아닌 안내 블록 (예: 늦잠으로 못 쓰는 시간). 클릭되지 않는다.</summary>
        public void SetupNote(int startHour, int hours, string text, Color color)
        {
            Item = null;
            if (label != null)
                label.text = $"<b>{text}</b>  <size=16>{GameConfig.FormatHour(startHour)}~{GameConfig.FormatHour(startHour + hours)} · {hours}시간 · {GameText.Get("ui.timeline.lateBlock")}</size>";
            if (autoColor && background != null) background.color = color;
            if (button != null) button.enabled = false;
            SetRemoveVisible(false);
            SetExecuting(false);
        }

        public void SetRemoveVisible(bool visible)
        {
            if (removeButton != null) removeButton.gameObject.SetActive(visible);
        }

        public bool RemoveVisible => removeButton != null && removeButton.gameObject.activeSelf;

        public void SetExecuting(bool on)
        {
            if (executingMark != null) executingMark.SetActive(on);
        }

        public void SetInteractable(bool value)
        {
            if (button != null) button.interactable = value;
        }
    }
}
