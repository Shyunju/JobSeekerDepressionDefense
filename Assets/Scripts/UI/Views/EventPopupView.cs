using System.Collections.Generic;
using System.Text.RegularExpressions;
using UnityEngine;
using UnityEngine.UI;

namespace DepressionDefense
{
    /// <summary>
    /// 이벤트 알림 창 (기획서 8-2). 아침에 생긴 이벤트와 이벤트 결과를 보여준다.
    /// 여러 개가 한꺼번에 오면 차례대로 보여준다. 떠 있는 동안 뒤 화면은 조작할 수 없다.
    /// 선택이 필요한 알림(거절할 수 있는 이벤트, 걸려 온 전화)은 확인 버튼 대신 두 버튼(choiceGroup)을 보여준다.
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
        [Tooltip("본문 속 <size=N> 글자 크기에 곱하는 값 (작은 창에 맞추기 위해). 1이면 그대로.")]
        public float sizeTagScale = 1f;

        /// <summary>씬 자동 업데이트용: 이 값보다 낮으면 알림 창을 새 레이아웃(작은 창)으로 다시 만든다.</summary>
        public const int CurrentLayoutVersion = 2;
        [HideInInspector] public int layoutVersion;

        [Header("선택 (받기 / 거절)")]
        [Tooltip("두 버튼을 묶은 오브젝트. 선택이 필요한 알림에서만 켜지고, 그때는 확인 버튼이 꺼진다.")]
        public GameObject choiceGroup;
        public Button acceptButton;
        public Text acceptLabel;
        public Button declineButton;
        public Text declineLabel;

        readonly Queue<EventPopupInfo> _queue = new Queue<EventPopupInfo>();
        EventPopupInfo _current;
        bool _bound;

        public bool IsShowing => gameObject.activeSelf;

        void Bind()
        {
            if (_bound) return;
            _bound = true;
            if (confirmButton != null) confirmButton.onClick.AddListener(OnConfirm);
            if (acceptButton != null) acceptButton.onClick.AddListener(() => Choose(true));
            if (declineButton != null) declineButton.onClick.AddListener(() => Choose(false));
        }

        void OnConfirm()
        {
            if (_current != null && _current.HasChoice) Choose(true);
            else ShowNext();
        }

        /// <summary>선택 버튼을 눌렀다: 고른 쪽의 처리를 하고 다음 알림으로.</summary>
        void Choose(bool accept)
        {
            var info = _current;
            _current = null;
            if (info != null) (accept ? info.OnAccept : info.OnDecline)?.Invoke();
            ShowNext();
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
                _current = null;
                gameObject.SetActive(false);
                return;
            }

            var info = _queue.Dequeue();
            _current = info;
            gameObject.SetActive(true);
            transform.SetAsLastSibling();
            if (titleText != null) titleText.text = $"<b>{info.Title}</b>";
            if (subtitleText != null) subtitleText.text = info.Subtitle;
            if (bodyText != null) bodyText.text = ScaleSizeTags(info.Body);
            if (autoColor && colorBar != null) colorBar.color = info.Color;

            // 선택이 필요한 알림: 확인 버튼 대신 두 버튼 (선택 버튼이 씬에 없으면 확인 = 받아들이기)
            bool choice = info.HasChoice && choiceGroup != null;
            if (choiceGroup != null) choiceGroup.SetActive(choice);
            if (confirmButton != null) confirmButton.gameObject.SetActive(!choice);
            if (choice)
            {
                if (acceptLabel != null) acceptLabel.text = string.IsNullOrEmpty(info.AcceptLabel) ? GameText.Get("event.popup.accept") : info.AcceptLabel;
                if (declineLabel != null) declineLabel.text = string.IsNullOrEmpty(info.DeclineLabel) ? GameText.Get("event.popup.decline") : info.DeclineLabel;
            }
            UpdateConfirmLabel();
        }

        void UpdateConfirmLabel()
        {
            // 확인 버튼만 있는 창에서 선택 알림을 받으면 확인 = 받아들이기
            if (_current != null && _current.HasChoice && choiceGroup == null)
            {
                if (confirmLabel != null) confirmLabel.text = string.IsNullOrEmpty(_current.AcceptLabel) ? GameText.Get("event.popup.accept") : _current.AcceptLabel;
                return;
            }
            if (confirmLabel != null) confirmLabel.text = _queue.Count > 0 ? $"다음 ({_queue.Count})" : "확인";
        }

        static readonly Regex SizeTag = new Regex(@"<size=(\d+)>");

        /// <summary>문구 속 &lt;size=N&gt; 을 sizeTagScale 만큼 줄인다.</summary>
        string ScaleSizeTags(string text)
        {
            if (string.IsNullOrEmpty(text) || Mathf.Approximately(sizeTagScale, 1f)) return text;
            return SizeTag.Replace(text, m => $"<size={Mathf.Max(8, Mathf.RoundToInt(int.Parse(m.Groups[1].Value) * sizeTagScale))}>");
        }

        public void Clear()
        {
            _queue.Clear();
            _current = null;
            gameObject.SetActive(false);
        }

        public void Hide() => Clear();
    }
}
