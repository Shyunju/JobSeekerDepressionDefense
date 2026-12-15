using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace DepressionDefense
{
    /// <summary>임시 도형 UI 를 코드로 생성하는 헬퍼. 에디터(씬 구성 메뉴)와 실행 중 모두에서 사용한다.</summary>
    public static class UIFactory
    {
        static Font _osFont;
        static Font _builtinFont;

        /// <summary>한글 표시용 OS 폰트 (윈도우: 맑은 고딕). 실행 중에만 사용한다 (씬에 저장되지 않음).</summary>
        public static Font OSKoreanFont
        {
            get
            {
                if (_osFont == null)
                {
                    _osFont = Font.CreateDynamicFontFromOSFont(
                        new[] { "Malgun Gothic", "맑은 고딕", "Apple SD Gothic Neo", "Noto Sans CJK KR", "NanumGothic", "Arial" }, 24);
                }
                return _osFont;
            }
        }

        /// <summary>Unity 기본 폰트. 씬에 저장해도 참조가 유지된다.</summary>
        public static Font BuiltinFont
        {
            get
            {
                if (_builtinFont == null) _builtinFont = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
                return _builtinFont;
            }
        }

        /// <summary>새로 만드는 텍스트에 쓸 폰트. 에디터에서는 씬에 저장 가능한 기본 폰트를 쓴다.</summary>
        public static Font DefaultFont => Application.isPlaying ? OSKoreanFont : BuiltinFont;

        public static Canvas CreateCanvas(string name)
        {
            var go = new GameObject(name, typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            var canvas = go.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = go.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.matchWidthOrHeight = 0.5f;
            return canvas;
        }

        /// <summary>EventSystem 이 없으면 만든다. 새로 만든 경우 그 오브젝트를 반환한다.</summary>
        public static GameObject EnsureEventSystem()
        {
            if (Object.FindAnyObjectByType<EventSystem>(FindObjectsInactive.Include) != null) return null;
            var go = new GameObject("EventSystem", typeof(EventSystem));
#if ENABLE_INPUT_SYSTEM
            go.AddComponent<UnityEngine.InputSystem.UI.InputSystemUIInputModule>();
#else
            go.AddComponent<StandaloneInputModule>();
#endif
            return go;
        }

        public static void EnsureCamera(Color background)
        {
            if (Camera.main != null) return;
            var go = new GameObject("Main Camera", typeof(Camera));
            go.tag = "MainCamera";
            go.transform.position = new Vector3(0, 0, -10);
            var cam = go.GetComponent<Camera>();
            cam.orthographic = true;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = background;
        }

        public static RectTransform CreateRect(string name, Transform parent)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            return (RectTransform)go.transform;
        }

        /// <summary>앵커 기준으로 부모 안에 배치 (anchorMin/Max 는 0~1 비율).</summary>
        public static RectTransform Place(this RectTransform rt, Vector2 anchorMin, Vector2 anchorMax, float padding = 0)
        {
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.offsetMin = new Vector2(padding, padding);
            rt.offsetMax = new Vector2(-padding, -padding);
            return rt;
        }

        public static RectTransform Stretch(this RectTransform rt, float padding = 0)
        {
            return rt.Place(Vector2.zero, Vector2.one, padding);
        }

        public static Image CreatePanel(string name, Transform parent, Color color)
        {
            var rt = CreateRect(name, parent);
            var img = rt.gameObject.AddComponent<Image>();
            img.color = color;
            return img;
        }

        public static Text CreateText(string name, Transform parent, string text, int size,
            TextAnchor align = TextAnchor.MiddleLeft, Color? color = null)
        {
            var rt = CreateRect(name, parent);
            var t = rt.gameObject.AddComponent<Text>();
            t.font = DefaultFont;
            t.text = text;
            t.fontSize = size;
            t.alignment = align;
            t.color = color ?? Color.white;
            t.supportRichText = true;
            t.horizontalOverflow = HorizontalWrapMode.Wrap;
            t.verticalOverflow = VerticalWrapMode.Truncate;
            t.raycastTarget = false;
            return t;
        }

        public static Button CreateButton(string name, Transform parent, string label, int fontSize, Color color,
            out Text labelText)
        {
            var img = CreatePanel(name, parent, color);
            var btn = img.gameObject.AddComponent<Button>();
            btn.targetGraphic = img;
            var colors = btn.colors;
            colors.highlightedColor = new Color(1.15f, 1.15f, 1.15f, 1f);
            colors.pressedColor = new Color(0.8f, 0.8f, 0.8f, 1f);
            colors.disabledColor = new Color(0.5f, 0.5f, 0.5f, 0.6f);
            btn.colors = colors;

            labelText = CreateText("Label", img.transform, label, fontSize, TextAnchor.MiddleCenter);
            labelText.rectTransform.Stretch(6);
            return btn;
        }

        public static Button CreateButton(string name, Transform parent, string label, int fontSize, Color color)
        {
            return CreateButton(name, parent, label, fontSize, color, out _);
        }
    }
}
