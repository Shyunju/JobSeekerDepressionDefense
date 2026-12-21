using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace DepressionDefense
{
    /// <summary>
    /// 이벤트 알림 창 (기획서 8-2). 아침에 생긴 이벤트와 이벤트 결과를 보여준다.
    /// 여러 개가 한꺼번에 오면 차례대로 보여준다. 떠 있는 동안 뒤 화면은 조작할 수 없다.
    /// </summary>
    public class EventPopupView : MonoBehaviour
    {
        [Tooltip("이벤트 색으로 칠하는 띠 (비워도 됨)")]
        public Image colorBar;
        public Text titleText;
        public Text subtitleText;
        public Text bodyText;
        public Button confirmButton;
        [Tooltip("확인 버튼 라벨. 남은 알림이 있으면 '다음 (1/3)' 처럼 바뀐다.")]
        public Text confirmLabel;
        [Tooltip("켜면 이벤트 색으로 colorBar 를 칠한다.")]
        public bool autoColor = true;

        readonly Queue<EventPopupInfo> _queue = new Queue<EventPopupInfo>();
        bool _bound;

        public bool IsShowing => gameObject.activeSelf;

        void Bind()
        {
            if (_bound) return;
            _bound = true;
            if (confirmButton != null) confirmButton.onClick.AddListener(ShowNext);
        }

        public void Enqueue(EventPopupInfo info)
        {
            Bind();
            _queue.Enqueue(info);
            if (!IsShowing) ShowNext();
            else UpdateConfirmLabel();
        }

        void ShowNext()
        {
            if (_queue.Count == 0)
            {
                gameObject.SetActive(false);
                return;
            }

            var info = _queue.Dequeue();
            gameObject.SetActive(true);
            transform.SetAsLastSibling();
            if (titleText != null) titleText.text = $"<b>{info.Title}</b>";
            if (subtitleText != null) subtitleText.text = info.Subtitle;
            if (bodyText != null) bodyText.text = info.Body;
            if (autoColor && colorBar != null) colorBar.color = info.Color;
            UpdateConfirmLabel();
        }

        void UpdateConfirmLabel()
        {
            if (confirmLabel != null) confirmLabel.text = _queue.Count > 0 ? $"다음 (남은 알림 {_queue.Count})" : "확인";
        }

        public void Clear()
        {
            _queue.Clear();
            gameObject.SetActive(false);
        }

        public void Hide() => Clear();
    }
}
