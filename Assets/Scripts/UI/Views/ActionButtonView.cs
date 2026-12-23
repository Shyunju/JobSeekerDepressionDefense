using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace DepressionDefense
{
    /// <summary>행동 버튼을 시간표로 끌어다 놓는 동작을 받는 쪽 (GameUI).</summary>
    public interface IActionDragReceiver
    {
        void OnActionDragBegin(ActionButtonView view, PointerEventData e);
        void OnActionDrag(ActionButtonView view, PointerEventData e);
        void OnActionDragEnd(ActionButtonView view, PointerEventData e);
    }

    /// <summary>
    /// 행동 버튼 하나. actionId 로 ActionData 와 연결된다.
    /// - 옆으로 끌면 시간표에 놓을 수 있다 (드래그 앤 드롭).
    /// - 위아래로 끌면 행동 목록이 스크롤된다.
    /// - 클릭하면 들어갈 수 있는 가장 이른 빈 시간에 놓인다.
    /// - 해금 조건(재력)을 만족하지 못하면 흐리게 보이고 잠김 표시와 조건이 나온다. 클릭·드래그는 안 된다.
    /// 프리팹으로 만들어 GameUI.actionButtonPrefab 에 넣으면 행동 데이터 수만큼 자동 생성할 수도 있다.
    /// </summary>
    public class ActionButtonView : MonoBehaviour,
        IPointerEnterHandler, IPointerExitHandler, IPointerDownHandler,
        IInitializePotentialDragHandler, IBeginDragHandler, IDragHandler, IEndDragHandler, IScrollHandler
    {
        [Tooltip("연결할 행동 ID (예: study, project, eat). ActionData.id 와 같아야 한다.")]
        public string actionId;
        public Button button;
        public Image background;
        public TMP_Text label;
        [Tooltip("켜면 실행 시 라벨을 행동 이름과 효과로 자동 갱신한다.")]
        public bool autoLabel = true;
        [Tooltip("켜면 실행 시 배경색을 카테고리 색으로 바꾼다. 스프라이트를 넣었다면 끄는 것을 추천.")]
        public bool autoColor = true;

        [Header("잠김 표시 (해금 조건 미달)")]
        [Tooltip("잠겼을 때 켜지는 표시 (예: 자물쇠 아이콘). 비워두면 흐림과 라벨의 조건 문구로만 표시한다.")]
        public GameObject lockMark;
        [Tooltip("잠김 표시가 없을 때 씬 UI 자동 업데이트가 기본 잠김 표시를 만들어 줄지")]
        public bool useLockMark = true;
        [Tooltip("잠겼을 때 버튼 전체의 불투명도")]
        [Range(0, 1)] public float lockedAlpha = 0.5f;

        public ActionData Action { get; private set; }
        public bool Locked { get; private set; }

        System.Action<ActionData> _onHoverEnter;
        System.Action _onHoverExit;
        IActionDragReceiver _dragReceiver;
        ScrollRect _parentScroll;
        bool _draggingItem;    // 시간표로 끄는 중
        bool _forwardingDrag;  // 목록 스크롤로 넘기는 중
        bool _suppressClick;   // 드래그 직후 클릭 무시
        CanvasGroup _canvasGroup;
        bool _stateApplied;

        public void Bind(ActionData action, System.Action<ActionData> onClick,
            System.Action<ActionData> onHoverEnter, System.Action onHoverExit, IActionDragReceiver dragReceiver)
        {
            Action = action;
            _onHoverEnter = onHoverEnter;
            _onHoverExit = onHoverExit;
            _dragReceiver = dragReceiver;
            _parentScroll = GetComponentInParent<ScrollRect>();

            if (button == null) button = GetComponent<Button>();
            if (label == null) label = FindLabel();
            if (background == null) background = GetComponent<Image>();
            if (action == null)
            {
                Debug.LogWarning($"[DepressionDefense] '{name}': actionId '{actionId}' 에 해당하는 행동 데이터가 없어 숨깁니다. " +
                                 "(행동 목록이 바뀌었다면 메뉴 '행동 패널만 다시 만들기'를 실행하세요)", this);
                if (button != null) button.interactable = false;
                gameObject.SetActive(false);
                return;
            }

            _stateApplied = false;
            SetState(false, true);
            if (autoColor && background != null) background.color = action.category.PlaceholderColor();
            if (button != null)
                button.onClick.AddListener(() =>
                {
                    if (_suppressClick) { _suppressClick = false; return; }
                    onClick?.Invoke(Action);
                });
        }

        /// <summary>
        /// 라벨 연결이 끊겼을 때(예: Text → TMP 변환) 자식에서 라벨 글자를 찾는다. 잠김 표시 안의 글자는 제외.
        /// </summary>
        public TMP_Text FindLabel()
        {
            foreach (var t in GetComponentsInChildren<TMP_Text>(true))
            {
                if (lockMark != null && t.transform.IsChildOf(lockMark.transform)) continue;
                return t;
            }
            return null;
        }

        public static string BuildLabel(ActionData action, bool locked = false)
        {
            string text = $"<b>{action.displayName}</b>  <size=17>{action.DurationLabel}</size>\n<size=15>{action.BuildEffectSummary()}</size>";
            if (locked) text += $"\n<size=15><color=#FFD27A>잠김 · {action.UnlockConditionLabel}</color></size>";
            return text;
        }

        /// <summary>
        /// 버튼 상태 갱신. interactable: 지금 행동을 고를 수 있는 단계인지 (계획 중),
        /// unlocked: 해금 조건을 만족하는지. 잠기면 흐려지고 잠김 표시와 조건이 나온다.
        /// </summary>
        public void SetState(bool interactable, bool unlocked)
        {
            if (Action == null) return;
            bool locked = !unlocked;
            if (button != null) button.interactable = interactable && unlocked;
            if (_stateApplied && locked == Locked) return;

            Locked = locked;
            _stateApplied = true;
            if (autoLabel && label != null) label.text = BuildLabel(Action, locked);
            if (lockMark != null) lockMark.SetActive(locked);
            if (_canvasGroup == null) _canvasGroup = GetComponent<CanvasGroup>();
            if (_canvasGroup == null && locked) _canvasGroup = gameObject.AddComponent<CanvasGroup>();
            if (_canvasGroup != null) _canvasGroup.alpha = locked ? lockedAlpha : 1f;
        }

        public void SetInteractable(bool value) => SetState(value, !Locked);

        bool CanDragItem => Action != null && button != null && button.interactable && _dragReceiver != null;

        // ───────── 포인터 ─────────

        public void OnPointerEnter(PointerEventData eventData)
        {
            if (Action != null) _onHoverEnter?.Invoke(Action);
        }

        public void OnPointerExit(PointerEventData eventData)
        {
            _onHoverExit?.Invoke();
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            _suppressClick = false;
        }

        // ───────── 드래그: 가로 = 시간표로 끌기, 세로 = 목록 스크롤 ─────────

        public void OnInitializePotentialDrag(PointerEventData eventData)
        {
            if (_parentScroll != null) _parentScroll.OnInitializePotentialDrag(eventData);
        }

        public void OnBeginDrag(PointerEventData eventData)
        {
            _suppressClick = true;
            bool mostlyVertical = Mathf.Abs(eventData.delta.y) > Mathf.Abs(eventData.delta.x);
            if (!CanDragItem || mostlyVertical)
            {
                _forwardingDrag = _parentScroll != null;
                if (_forwardingDrag) _parentScroll.OnBeginDrag(eventData);
                return;
            }
            _draggingItem = true;
            _dragReceiver.OnActionDragBegin(this, eventData);
        }

        public void OnDrag(PointerEventData eventData)
        {
            if (_draggingItem) _dragReceiver.OnActionDrag(this, eventData);
            else if (_forwardingDrag) _parentScroll.OnDrag(eventData);
        }

        public void OnEndDrag(PointerEventData eventData)
        {
            if (_draggingItem) _dragReceiver.OnActionDragEnd(this, eventData);
            else if (_forwardingDrag) _parentScroll.OnEndDrag(eventData);
            _draggingItem = false;
            _forwardingDrag = false;
        }

        public void OnScroll(PointerEventData eventData)
        {
            // 마우스 휠은 목록 스크롤로 넘긴다
            if (_parentScroll != null) _parentScroll.OnScroll(eventData);
        }
    }
}
