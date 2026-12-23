using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace DepressionDefense
{
    /// <summary>
    /// 주인공 패널 아래의 휴대폰 화면 윗부분.
    /// 상태 표시줄(현재 시각, 날짜)과 가장 최근 알림 하나를 보여준다.
    /// 전화가 오면 알림 구역이 어두운 수신 화면(걸어온 사람 이름만)으로 바뀌고, 받을지 고를 때까지 진동한다.
    /// </summary>
    public class PhoneView : MonoBehaviour
    {
        [Header("상태 표시줄")]
        public TMP_Text clockText;
        public TMP_Text dateText;
        public TMP_Text statusIconsText;

        [Header("알림 카드")]
        public RectTransform notificationCard;
        public Image appIcon;
        public TMP_Text appNameText;
        public TMP_Text timeText;
        public TMP_Text titleText;
        public TMP_Text bodyText;
        [Tooltip("알림이 없을 때 보이는 안내")]
        public GameObject emptyState;

        [Header("전화 수신 화면")]
        [Tooltip("전화가 오면 알림 구역을 덮는 어두운 화면")]
        public GameObject incomingCallPanel;
        [Tooltip("걸어온 사람 이름 (예: 엄마)")]
        public TMP_Text incomingCallerText;

        [Header("연출")]
        [Tooltip("새 알림이 올 때 카드가 튀어나오는 연출")]
        public bool animateNewNotification = true;
        public float popDuration = 0.25f;

        [Header("진동")]
        [Tooltip("떨리는 오브젝트 (비우면 이 휴대폰 자신)")]
        public RectTransform vibrateTarget;
        [Tooltip("알림이 오면 짧게 진동")]
        public bool vibrateOnNotification = true;
        [Tooltip("알림 진동 길이 (초)")]
        public float notificationBuzz = 0.35f;
        [Tooltip("전화 진동: 한 번 떨리는 길이와 쉬는 길이 (초). 받을지 고를 때까지 반복한다.")]
        public float callBuzz = 0.7f;
        public float callPause = 0.45f;
        [Tooltip("좌우로 흔들리는 폭 (픽셀)")]
        public float shakeDistance = 5f;
        [Tooltip("흔들리면서 기울어지는 각도")]
        public float shakeAngle = 2f;
        [Tooltip("1초에 몇 번 흔들리는지")]
        public float shakeFrequency = 28f;

        Coroutine _pop;
        Coroutine _vibrate;
        bool _ringing;
        bool _hasRestPose;
        Vector2 _restPosition;
        Quaternion _restRotation;

        RectTransform Target => vibrateTarget != null ? vibrateTarget : (RectTransform)transform;

        /// <summary>전화가 와서 울리는 중인지.</summary>
        public bool IsRinging => _ringing;

        public void SetClock(int hour, string date)
        {
            if (clockText != null) clockText.text = GameConfig.FormatHour(hour);
            if (dateText != null) dateText.text = date;
        }

        public void ShowNotification(PhoneNotification n, bool animate)
        {
            bool has = n != null;
            if (notificationCard != null) notificationCard.gameObject.SetActive(has);
            if (emptyState != null) emptyState.SetActive(!has);
            if (!has) return;

            if (appIcon != null) appIcon.color = n.AppColor;
            if (appNameText != null) appNameText.text = n.App;
            if (timeText != null) timeText.text = GameConfig.FormatHour(n.Hour);
            if (titleText != null) titleText.text = $"<b>{n.Title}</b>";
            if (bodyText != null) bodyText.text = n.Body;

            if (animate && animateNewNotification && notificationCard != null && isActiveAndEnabled)
            {
                if (_pop != null) StopCoroutine(_pop);
                _pop = StartCoroutine(Pop());
            }
            // 전화가 울리는 동안에는 전화 진동을 끊지 않는다
            if (animate && vibrateOnNotification && !_ringing) Vibrate(notificationBuzz);
        }

        // ───────── 전화 ─────────

        /// <summary>전화 수신 화면을 띄우고, StopIncomingCall 전까지 진동을 반복한다.</summary>
        public void ShowIncomingCall(string callerName)
        {
            if (incomingCallerText != null) incomingCallerText.text = callerName;
            if (incomingCallPanel != null)
            {
                incomingCallPanel.SetActive(true);
                incomingCallPanel.transform.SetAsLastSibling();
            }
            _ringing = true;
            StartVibration(Ring());
        }

        /// <summary>전화를 받거나 거절했다: 수신 화면을 닫고 진동을 멈춘다.</summary>
        public void StopIncomingCall()
        {
            _ringing = false;
            if (incomingCallPanel != null) incomingCallPanel.SetActive(false);
            StopVibration();
        }

        // ───────── 진동 ─────────

        /// <summary>duration 초 동안 한 번 떤다 (알림).</summary>
        public void Vibrate(float duration) => StartVibration(Buzz(duration));

        void StartVibration(IEnumerator routine)
        {
            StopVibration();
            if (!isActiveAndEnabled) return;
            var t = Target;
            _restPosition = t.anchoredPosition;
            _restRotation = t.localRotation;
            _hasRestPose = true;
            _vibrate = StartCoroutine(routine);
        }

        void StopVibration()
        {
            if (_vibrate != null) StopCoroutine(_vibrate);
            _vibrate = null;
            RestorePose();
        }

        void RestorePose()
        {
            if (!_hasRestPose) return;
            var t = Target;
            t.anchoredPosition = _restPosition;
            t.localRotation = _restRotation;
            _hasRestPose = false;
        }

        IEnumerator Ring()
        {
            while (true)
            {
                yield return Shake(callBuzz);
                yield return new WaitForSecondsRealtime(callPause);
            }
        }

        IEnumerator Buzz(float duration)
        {
            yield return Shake(duration);
            RestorePose();
            _vibrate = null;
        }

        /// <summary>좌우로 빠르게 흔들고 살짝 기울인다. 끝나면 제자리.</summary>
        IEnumerator Shake(float duration)
        {
            var t = Target;
            float time = 0;
            while (time < duration)
            {
                time += Time.unscaledDeltaTime;
                // 시작과 끝은 약하게
                float envelope = Mathf.Sin(Mathf.Clamp01(time / duration) * Mathf.PI);
                float wave = Mathf.Sin(time * shakeFrequency * Mathf.PI * 2f);
                t.anchoredPosition = _restPosition + new Vector2(wave * shakeDistance * envelope, 0);
                t.localRotation = _restRotation * Quaternion.Euler(0, 0, -wave * shakeAngle * envelope);
                yield return null;
            }
            t.anchoredPosition = _restPosition;
            t.localRotation = _restRotation;
        }

        void OnDisable()
        {
            // 꺼질 때 흔들린 자리로 남지 않게
            _vibrate = null;
            RestorePose();
        }

        IEnumerator Pop()
        {
            var card = notificationCard;
            float t = 0;
            while (t < popDuration)
            {
                t += Time.unscaledDeltaTime;
                float k = Mathf.Clamp01(t / popDuration);
                // 살짝 커졌다가 원래 크기로
                float s = 1f + 0.08f * Mathf.Sin(k * Mathf.PI);
                card.localScale = new Vector3(s, s, 1);
                yield return null;
            }
            card.localScale = Vector3.one;
            _pop = null;
        }
    }
}
