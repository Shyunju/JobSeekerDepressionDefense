using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace DepressionDefense
{
    /// <summary>
    /// 주인공 패널 아래의 휴대폰 화면 윗부분.
    /// 상태 표시줄(현재 시각, 날짜)과 가장 최근 알림 하나를 보여준다.
    /// </summary>
    public class PhoneView : MonoBehaviour
    {
        [Header("상태 표시줄")]
        public Text clockText;
        public Text dateText;
        public Text statusIconsText;

        [Header("알림 카드")]
        public RectTransform notificationCard;
        public Image appIcon;
        public Text appNameText;
        public Text timeText;
        public Text titleText;
        public Text bodyText;
        [Tooltip("알림이 없을 때 보이는 안내")]
        public GameObject emptyState;

        [Header("연출")]
        [Tooltip("새 알림이 올 때 카드가 튀어나오는 연출")]
        public bool animateNewNotification = true;
        public float popDuration = 0.25f;

        Coroutine _pop;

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
