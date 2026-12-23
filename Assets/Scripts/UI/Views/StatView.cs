using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace DepressionDefense
{
    /// <summary>
    /// 스탯 하나의 표시 (이름/값 텍스트 + 채움 막대).
    /// valueText 를 비워두면 label 에 "이름  값" 을 함께 표시하고,
    /// valueText 를 넣으면 label 에는 이름, valueText 에는 값을 따로 표시한다.
    /// 값이 바뀌면 잠깐 초록(좋아짐)/빨강(나빠짐)으로 깜빡인다.
    /// </summary>
    public class StatView : MonoBehaviour
    {
        public StatType stat;
        public TMP_Text label;
        [Tooltip("(선택) 값만 따로 표시할 텍스트")]
        public TMP_Text valueText;
        [Tooltip("채움 막대. anchorMax.x 를 값/100 으로 바꿔 비율을 표시한다. 재력처럼 막대가 없으면 비워둔다.")]
        public RectTransform fill;
        [Tooltip("끄면 스탯 이름을 표시하지 않는다 (스탯 이름을 아이콘 스프라이트로 바꿀 때)")]
        public bool showStatName = true;
        [Tooltip("(선택) 스탯 이름 대신 표시할 이름. 예: 재력 → 통장 잔고")]
        public string displayNameOverride;

        [Header("변화 표시")]
        public bool flashOnChange = true;
        public Color goodColor = new Color(0.55f, 1f, 0.55f);
        public Color badColor = new Color(1f, 0.5f, 0.5f);
        public float flashDuration = 0.8f;

        int _value;
        bool _hasValue;
        Color _baseColor = Color.white;
        bool _baseColorStored;
        Coroutine _flash;

        TMP_Text FlashTarget => valueText != null ? valueText : label;

        string StatName => string.IsNullOrEmpty(displayNameOverride) ? stat.DisplayName() : displayNameOverride;

        public void SetValue(int value)
        {
            int delta = _hasValue ? value - _value : 0;
            _value = value;
            _hasValue = true;

            if (valueText != null)
            {
                if (label != null) label.text = showStatName ? StatName : "";
                valueText.text = $"<b>{stat.FormatValue(value)}</b>";
            }
            else if (label != null)
            {
                label.text = showStatName
                    ? $"{StatName}  <b>{stat.FormatValue(value)}</b>"
                    : $"<b>{stat.FormatValue(value)}</b>";
            }

            if (fill != null)
                fill.anchorMax = new Vector2(Mathf.Clamp01(value / (float)StatBlock.Max), fill.anchorMax.y);

            if (delta != 0 && flashOnChange) Flash(stat.HigherIsBad() ? delta < 0 : delta > 0);
        }

        /// <summary>새 게임 등으로 값이 처음부터 다시 시작될 때 (깜빡임 없이 표시).</summary>
        public void ResetValue(int value)
        {
            _hasValue = false;
            SetValue(value);
        }

        void Flash(bool good)
        {
            var target = FlashTarget;
            if (target == null || !isActiveAndEnabled) return;
            if (!_baseColorStored)
            {
                _baseColor = target.color;
                _baseColorStored = true;
            }
            if (_flash != null) StopCoroutine(_flash);
            _flash = StartCoroutine(FlashRoutine(target, good ? goodColor : badColor));
        }

        IEnumerator FlashRoutine(TMP_Text target, Color color)
        {
            for (float t = 0; t < flashDuration; t += Time.deltaTime)
            {
                target.color = Color.Lerp(color, _baseColor, t / flashDuration);
                yield return null;
            }
            target.color = _baseColor;
            _flash = null;
        }

        void OnDisable()
        {
            if (_flash != null && FlashTarget != null) FlashTarget.color = _baseColor;
            _flash = null;
        }
    }
}
