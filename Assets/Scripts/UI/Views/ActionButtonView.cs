using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace DepressionDefense
{
    /// <summary>
    /// 행동 버튼 하나. actionId 로 ActionData 와 연결된다.
    /// 프리팹으로 만들어 GameUI.actionButtonPrefab 에 넣으면 행동 데이터 수만큼 자동 생성할 수도 있다.
    /// </summary>
    public class ActionButtonView : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
    {
        [Tooltip("연결할 행동 ID (예: study, project, eat). ActionData.id 와 같아야 한다.")]
        public string actionId;
        public Button button;
        public Image background;
        public Text label;
        [Tooltip("켜면 실행 시 라벨을 행동 이름과 효과로 자동 갱신한다.")]
        public bool autoLabel = true;
        [Tooltip("켜면 실행 시 배경색을 카테고리 색으로 바꾼다. 스프라이트를 넣었다면 끄는 것을 추천.")]
        public bool autoColor = true;

        public ActionData Action { get; private set; }

        System.Action<ActionData> _onHoverEnter;
        System.Action _onHoverExit;

        public void Bind(ActionData action, System.Action<ActionData> onClick,
            System.Action<ActionData> onHoverEnter, System.Action onHoverExit)
        {
            Action = action;
            _onHoverEnter = onHoverEnter;
            _onHoverExit = onHoverExit;

            if (button == null) button = GetComponent<Button>();
            if (action == null)
            {
                Debug.LogWarning($"[DepressionDefense] '{name}': actionId '{actionId}' 에 해당하는 행동 데이터가 없어 비활성화합니다.", this);
                if (button != null) button.interactable = false;
                return;
            }

            if (autoLabel && label != null) label.text = BuildLabel(action);
            if (autoColor && background != null) background.color = action.category.PlaceholderColor();
            if (button != null) button.onClick.AddListener(() => onClick?.Invoke(Action));
        }

        public static string BuildLabel(ActionData action)
        {
            return $"<b>{action.displayName}</b>\n<size=15>{action.BuildEffectSummary()}</size>";
        }

        public void SetInteractable(bool value)
        {
            if (button != null) button.interactable = value && Action != null;
        }

        public void OnPointerEnter(PointerEventData eventData)
        {
            if (Action != null) _onHoverEnter?.Invoke(Action);
        }

        public void OnPointerExit(PointerEventData eventData)
        {
            _onHoverExit?.Invoke();
        }
    }
}
