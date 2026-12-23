using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace DepressionDefense
{
    /// <summary>
    /// 세로 시간표 (스크롤 뷰). 1시간 줄(ScheduleHourRowView) 위에 행동 블록(ScheduleBlockView)을 겹쳐 그린다.
    ///
    /// ScrollView (ScrollRect)
    ///  └─ Viewport ─ Content
    ///                 ├─ Rows ─ Hour08 … Hour23
    ///                 └─ BlockLayer ─ DropPreview, NowLine, BlockTemplate(비활성), (실행 중 생성되는 블록들)
    /// </summary>
    public class ScheduleTimelineView : MonoBehaviour
    {
        public ScrollRect scrollRect;
        public RectTransform content;
        [Tooltip("블록이 그려지는 층 (Content 를 꽉 채움)")]
        public RectTransform blockLayer;
        public ScheduleHourRowView[] rows;
        [Tooltip("블록 복제 원본 (비활성)")]
        public ScheduleBlockView blockTemplate;
        [Tooltip("드래그 중 놓일 자리 미리보기")]
        public Image dropPreview;
        public TMP_Text dropPreviewLabel;
        [Tooltip("진행 중 현재 시각 표시 선")]
        public RectTransform nowLine;

        [Header("배치")]
        public int firstHour = 8;
        public float rowHeight = 56f;
        [Tooltip("블록 왼쪽 여백 (시각 라벨 자리)")]
        public float blockLeftInset = 86f;
        public float blockRightInset = 6f;

        [Header("늦잠 블록")]
        [Tooltip("늦잠으로 못 쓰는 시간을 블록으로 표시한다 (예: 늦잠 (감기))")]
        public bool showLateWakeBlock = true;
        public Color lateWakeBlockColor = new Color(0.36f, 0.33f, 0.42f);

        [Header("미리보기 색")]
        public Color validColor = new Color(0.3f, 0.85f, 0.4f, 0.45f);
        public Color invalidColor = new Color(0.95f, 0.3f, 0.3f, 0.45f);

        readonly List<ScheduleBlockView> _blocks = new List<ScheduleBlockView>();
        public IReadOnlyList<ScheduleBlockView> Blocks => _blocks;

        int HourCount => rows != null && rows.Length > 0 ? rows.Length : 16;

        void Awake()
        {
            if (blockTemplate != null) blockTemplate.gameObject.SetActive(false);
            HidePreview();
            if (nowLine != null) nowLine.gameObject.SetActive(false);
        }

        // ───────── 좌표 변환 ─────────

        float HourToTop(int hour) => (hour - firstHour) * rowHeight;

        void PlaceInLayer(RectTransform rt, int startHour, int hours, float vPad = 2f)
        {
            float top = HourToTop(startHour) + vPad;
            float height = hours * rowHeight - vPad * 2;
            rt.anchorMin = new Vector2(0, 1);
            rt.anchorMax = new Vector2(1, 1);
            rt.offsetMin = new Vector2(blockLeftInset, -(top + height));
            rt.offsetMax = new Vector2(-blockRightInset, -top);
        }

        /// <summary>화면 좌표가 시간표 위에 있으면 그 시각을 돌려준다.</summary>
        public bool TryGetHourAt(Vector2 screenPos, Camera cam, out int hour)
        {
            hour = -1;
            var viewport = scrollRect != null && scrollRect.viewport != null ? scrollRect.viewport : (RectTransform)transform;
            if (!RectTransformUtility.RectangleContainsScreenPoint(viewport, screenPos, cam)) return false;
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(blockLayer, screenPos, cam, out var local)) return false;

            // blockLayer 의 위쪽 가장자리로부터의 거리
            float fromTop = blockLayer.rect.yMax - local.y;
            int index = Mathf.FloorToInt(fromTop / rowHeight);
            if (index < 0 || index >= HourCount) return false;
            hour = firstHour + index;
            return true;
        }

        // ───────── 그리기 ─────────

        /// <summary>시간표 전체를 다시 그린다. 블록은 매번 새로 만든다.</summary>
        public void Render(GameState state, ScheduledAction executing, bool interactable,
            System.Action<ScheduleBlockView> onBlockClick, System.Action<ScheduledAction> onRemove)
        {
            EnsureContentHeight();

            if (rows != null)
                foreach (var row in rows)
                {
                    if (row == null) continue;
                    bool available = row.hour >= state.WakeHour && row.hour < state.SleepHour;
                    // 원래 기상 시각 이후인데 막힌 칸은 늦잠 때문 → 이유 표시
                    bool lateBlocked = row.hour >= state.NormalWakeHour && row.hour < state.WakeHour;
                    string reason = lateBlocked && !string.IsNullOrEmpty(state.WakeNote) ? state.WakeNote : GameText.Get("ui.timeline.beforeWake");
                    row.SetState(available, row.hour < state.WakeHour ? reason : "");
                }

            foreach (var b in _blocks)
                if (b != null) Destroy(b.gameObject);
            _blocks.Clear();

            if (blockTemplate == null) return;
            foreach (var item in state.Schedule)
            {
                var block = Instantiate(blockTemplate, blockLayer);
                block.name = $"Block_{item.Id}_{item.StartHour:00}";
                block.gameObject.SetActive(true);
                PlaceInLayer((RectTransform)block.transform, item.StartHour, item.Duration);
                block.Setup(item, onBlockClick, onRemove);
                block.SetInteractable(interactable);
                block.SetExecuting(item == executing);
                _blocks.Add(block);
            }

            // 늦잠으로 못 쓰는 시간 (평소 기상 시각 ~ 오늘 기상 시각)
            int lateHours = state.WakeHour - state.NormalWakeHour;
            if (showLateWakeBlock && lateHours > 0 && !string.IsNullOrEmpty(state.WakeNote))
            {
                var late = Instantiate(blockTemplate, blockLayer);
                late.name = "Block_LateWake";
                late.gameObject.SetActive(true);
                PlaceInLayer((RectTransform)late.transform, state.NormalWakeHour, lateHours);
                late.SetupNote(state.NormalWakeHour, lateHours, state.WakeNote, lateWakeBlockColor);
                _blocks.Add(late);
            }

            if (dropPreview != null) dropPreview.transform.SetAsLastSibling();
            if (nowLine != null) nowLine.SetAsLastSibling();
        }

        void EnsureContentHeight()
        {
            if (content == null) return;
            float h = HourCount * rowHeight;
            if (!Mathf.Approximately(content.sizeDelta.y, h))
                content.sizeDelta = new Vector2(content.sizeDelta.x, h);
        }

        public void ShowPreview(int startHour, int hours, bool valid, string text)
        {
            if (dropPreview == null) return;
            dropPreview.gameObject.SetActive(true);
            dropPreview.transform.SetAsLastSibling();
            int clamped = Mathf.Min(hours, firstHour + HourCount - startHour);
            PlaceInLayer(dropPreview.rectTransform, startHour, Mathf.Max(1, clamped));
            dropPreview.color = valid ? validColor : invalidColor;
            if (dropPreviewLabel != null) dropPreviewLabel.text = text;
        }

        public void HidePreview()
        {
            if (dropPreview != null) dropPreview.gameObject.SetActive(false);
        }

        /// <summary>진행 중 현재 시각 선을 표시하고 그 위치로 스크롤한다. hour &lt; 0 이면 숨긴다.</summary>
        public void ShowNow(int hour)
        {
            if (nowLine == null) return;
            bool on = hour >= firstHour && hour < firstHour + HourCount;
            nowLine.gameObject.SetActive(on);
            if (!on) return;
            float top = HourToTop(hour);
            nowLine.anchorMin = new Vector2(0, 1);
            nowLine.anchorMax = new Vector2(1, 1);
            nowLine.offsetMin = new Vector2(0, -(top + 3));
            nowLine.offsetMax = new Vector2(0, -top + 1);
            ScrollToHour(hour);
        }

        public void ScrollToHour(int hour)
        {
            if (scrollRect == null || content == null || scrollRect.viewport == null) return;
            float viewH = scrollRect.viewport.rect.height;
            float contentH = content.rect.height;
            if (contentH <= viewH) return;
            float target = Mathf.Clamp(HourToTop(hour) - viewH * 0.3f, 0, contentH - viewH);
            scrollRect.verticalNormalizedPosition = 1f - target / (contentH - viewH);
        }

        /// <summary>드래그 중 포인터가 위/아래 가장자리에 있으면 자동 스크롤.</summary>
        public void AutoScroll(Vector2 screenPos, Camera cam, float speed = 1.2f)
        {
            if (scrollRect == null || scrollRect.viewport == null) return;
            var vp = scrollRect.viewport;
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(vp, screenPos, cam, out var local)) return;
            var r = vp.rect;
            if (local.x < r.xMin || local.x > r.xMax) return;
            const float edge = 50f;
            float dt = Time.unscaledDeltaTime;
            if (local.y > r.yMax - edge && local.y < r.yMax + edge)
                scrollRect.verticalNormalizedPosition = Mathf.Clamp01(scrollRect.verticalNormalizedPosition + speed * dt);
            else if (local.y < r.yMin + edge && local.y > r.yMin - edge)
                scrollRect.verticalNormalizedPosition = Mathf.Clamp01(scrollRect.verticalNormalizedPosition - speed * dt);
        }
    }
}
