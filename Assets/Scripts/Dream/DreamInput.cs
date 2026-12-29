using System;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

namespace DepressionDefense
{
    /// <summary>
    /// 응원의 말 입력창. 한글은 조합 중인 글자(IME)가 있어 TMP_InputField 로 받는다.
    ///  - Enter 를 눌러도 입력창이 닫히지 않게 막는다 (닫히면 조합 중이던 마지막 글자가 사라진다).
    ///  - Enter 를 누르면 조합이 끝나기를 잠깐 기다렸다가 Submitted 로 알린다.
    ///  - 미리 구운 폰트에는 조합 중에만 잠깐 나오는 글자(예: 'ㄱ', '핻')가 없으므로, 입력창만 원본 폰트로 실행 중에 만든 폰트를 쓴다.
    /// </summary>
    [RequireComponent(typeof(TMP_InputField))]
    public class DreamInput : MonoBehaviour
    {
        const float CompositionWait = 0.15f;

        [Tooltip("입력창 글자용 원본 폰트 (모든 한글)")]
        [SerializeField] internal Font typingFont;

        TMP_InputField _field;
        TMP_FontAsset _runtimeFont;
        float _pendingSince = -1f;
        string _pendingText;
        string _leftover; // 보낸 말의 마지막 글자. IME 가 뒤늦게 다시 넣으면 지운다
        float _leftoverUntil;

        /// <summary>Enter 로 보낸 말. true 를 돌려주면 입력창을 비운다.</summary>
        public Func<string, bool> Submitted;
        public bool Listening { get; private set; }

        static string Composition
        {
            get
            {
                var module = EventSystem.current != null ? EventSystem.current.currentInputModule : null;
                return module != null && module.input != null ? module.input.compositionString ?? "" : "";
            }
        }

        /// <summary>지금까지 친 말 (조합 중인 글자 포함).</summary>
        public string Text => Field.text + Composition;

        TMP_InputField Field => _field != null ? _field : _field = GetComponent<TMP_InputField>();

        void Awake()
        {
            Field.lineType = TMP_InputField.LineType.MultiLineNewline;
            Field.onValidateInput = (text, index, c) => c == '\n' || c == '\r' || c == '\t' || c == '\v' ? '\0' : c;
            Field.textComponent.textWrappingMode = TextWrappingModes.NoWrap;
            Field.onFocusSelectAll = false;
            Field.restoreOriginalTextOnEscape = false;
            if (typingFont != null)
            {
                _runtimeFont = TMP_FontAsset.CreateFontAsset(typingFont);
                if (_runtimeFont != null) Field.fontAsset = _runtimeFont;
            }
        }

        void OnDestroy()
        {
            if (_runtimeFont != null) Destroy(_runtimeFont);
        }

        public void SetListening(bool on)
        {
            Listening = on;
            _pendingSince = -1f;
            Field.text = "";
            Field.interactable = on;
            if (!on) Field.DeactivateInputField();
        }

        void Update()
        {
            if (!Listening) return;
            // 다른 곳을 클릭하거나 Esc 를 눌러도 계속 입력할 수 있게 한다
            if (!Field.isFocused && EventSystem.current != null)
            {
                if (EventSystem.current.currentSelectedGameObject != gameObject) EventSystem.current.SetSelectedGameObject(gameObject);
                Field.ActivateInputField();
            }

            if (_leftover != null)
            {
                if (Time.unscaledTime > _leftoverUntil) _leftover = null;
                else if (Field.text == _leftover)
                {
                    Field.text = "";
                    _leftover = null;
                }
            }

            var keyboard = Keyboard.current;
            if (keyboard != null && (keyboard.enterKey.wasPressedThisFrame || keyboard.numpadEnterKey.wasPressedThisFrame)) RequestSubmit();
        }

        /// <summary>Enter 를 누른 것과 같다.</summary>
        public void RequestSubmit()
        {
            if (!Listening || _pendingSince >= 0) return;
            _pendingSince = Time.unscaledTime;
            _pendingText = Text;
        }

        void LateUpdate()
        {
            if (!Listening || _pendingSince < 0) return;
            float waited = Time.unscaledTime - _pendingSince;
            if (Composition.Length > 0 && waited < CompositionWait) return;
            if (waited <= 0f) return; // 조합이 끝난 글자가 들어오도록 최소 한 프레임 기다린다
            _pendingSince = -1f;

            // 조합이 끝나며 입력창에 다 들어왔으면 그 글자를, 아니면 Enter 를 누른 순간의 글자를 쓴다
            string text = Field.text.Length >= _pendingText.Length ? Field.text : _pendingText;
            if (DreamCard.Normalize(text).Length == 0) return;
            if (Submitted == null || !Submitted(text)) return;
            Field.text = "";
            _leftover = text.Substring(text.Length - 1);
            _leftoverUntil = Time.unscaledTime + CompositionWait;
        }
    }
}
