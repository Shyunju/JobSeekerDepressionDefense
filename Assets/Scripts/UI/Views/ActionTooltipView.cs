using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using System.Collections.Generic;

namespace DepressionDefense
{
    /// <summary>
    /// 마우스 오른쪽 아래를 따라다니는 작은 설명 팝업 (행동 버튼에 마우스를 올리거나 이벤트 블록을 클릭했을 때).
    /// 폭은 고정이고 높이는 내용에 맞춰 늘어난다. 화면 밖으로 나가면 마우스의 왼쪽/위쪽으로 뒤집힌다.
    /// 마우스를 가로채지 않으며(CanvasGroup), 마우스가 대상에서 벗어나거나 다른 창에 가려지면 스스로 숨는다.
    /// 모양은 프리팹(Assets/Prefabs/UI/ActionTooltip)에서 바꾼다.
    /// </summary>
    public class ActionTooltipView : MonoBehaviour
    {
        public const string PrefabPath = "Assets/Prefabs/UI/ActionTooltip.prefab";

        [SerializeField] internal TMP_Text titleText;
        [SerializeField] internal TMP_Text bodyText;
        [SerializeField] internal TMP_Text effectText;
        [Tooltip("해금 조건")]
        [SerializeField] internal TMP_Text conditionText;
        [Tooltip("마우스에서 떨어진 거리 (오른쪽, 아래)")]
        [SerializeField] internal Vector2 offset = new Vector2(22, 26);
        [Tooltip("화면 가장자리에서 띄우는 간격")]
        [SerializeField] internal float screenMargin = 8f;

        readonly List<RaycastResult> _hits = new List<RaycastResult>();
        Transform _source;

        public bool IsOpen => gameObject.activeSelf;

        /// <summary>source: 마우스가 올라가 있는 대상. 벗어나면 숨는다.</summary>
        public void Show(Transform source, string title, string body, string effects, string condition)
        {
            _source = source;
            Set(titleText, title);
            Set(bodyText, body);
            Set(effectText, effects);
            Set(conditionText, condition);
            gameObject.SetActive(true);
            transform.SetAsLastSibling();
            LayoutRebuilder.ForceRebuildLayoutImmediate((RectTransform)transform);
            Follow();
        }

        public void Hide()
        {
            _source = null;
            gameObject.SetActive(false);
        }

        static void Set(TMP_Text label, string text)
        {
            if (label == null) return;
            label.text = text;
            label.gameObject.SetActive(!string.IsNullOrEmpty(text));
        }

        void LateUpdate()
        {
            if (_source == null || !_source.gameObject.activeInHierarchy || !PointerOnSource()) Hide();
            else Follow();
        }

        /// <summary>마우스 아래 맨 위에 있는 것이 대상인지 (스크롤, 탭 전환, 창이 열리는 경우까지 확인).</summary>
        bool PointerOnSource()
        {
            var es = EventSystem.current;
            if (es == null || !TryGetPointer(out var position)) return false;
            _hits.Clear();
            es.RaycastAll(new PointerEventData(es) { position = position }, _hits);
            return _hits.Count > 0 && _hits[0].gameObject.transform.IsChildOf(_source);
        }

        void Follow()
        {
            var rt = (RectTransform)transform;
            if (!(rt.parent is RectTransform parent) || !TryGetPointer(out var screen)) return;
            var canvas = GetComponentInParent<Canvas>().rootCanvas;
            var cam = canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera;
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(parent, screen, cam, out var mouse)) return;

            Vector2 size = rt.rect.size;
            Rect area = parent.rect;
            float x = mouse.x + offset.x;
            float y = mouse.y - offset.y;
            if (x + size.x > area.xMax - screenMargin) x = mouse.x - offset.x - size.x;
            if (y - size.y < area.yMin + screenMargin) y = mouse.y + offset.y * 0.5f + size.y;
            x = Mathf.Max(area.xMin + screenMargin, x);
            y = Mathf.Min(area.yMax - screenMargin, y);
            rt.pivot = new Vector2(0, 1);
            rt.localPosition = new Vector3(x, y, 0);
        }

        static bool TryGetPointer(out Vector2 position)
        {
#if ENABLE_INPUT_SYSTEM
            var mouse = UnityEngine.InputSystem.Mouse.current;
            position = mouse != null ? mouse.position.ReadValue() : default;
            return mouse != null;
#else
            position = Input.mousePosition;
            return true;
#endif
        }
    }
}
