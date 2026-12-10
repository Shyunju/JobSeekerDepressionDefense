using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace DepressionDefense
{
    /// <summary>
    /// 프로토타입용 메인 화면. 모든 UI 를 임시 도형으로 코드에서 생성한다.
    /// 레이아웃 (1920x1080 기준)
    ///  ┌──────────────── 상단: 일차 / 스탯 바 ────────────────┐
    ///  │ 행동 버튼(15)        │ 주인공(임시 도형) │ 오늘의 일정 │
    ///  ├──────────────────── 하단: 로그 ─────────────────────┤
    /// </summary>
    [DefaultExecutionOrder(100)]
    public class GameUI : MonoBehaviour
    {
        const int MaxLogLines = 40;

        static readonly Color BgColor = new Color(0.12f, 0.13f, 0.17f);
        static readonly Color PanelColor = new Color(0.18f, 0.19f, 0.24f);
        static readonly Color SlotEmptyColor = new Color(0.28f, 0.29f, 0.34f);
        static readonly Color HighlightColor = new Color(1f, 0.9f, 0.4f);

        GameManager _gm;

        Text _dayText;
        readonly Dictionary<StatType, Text> _statTexts = new Dictionary<StatType, Text>();
        readonly Dictionary<StatType, RectTransform> _statFills = new Dictionary<StatType, RectTransform>();
        readonly List<Button> _actionButtons = new List<Button>();
        readonly List<Image> _slotImages = new List<Image>();
        readonly List<Text> _slotTexts = new List<Text>();
        readonly List<Outline> _slotOutlines = new List<Outline>();
        Button _startButton, _clearButton;
        Image _character;
        Text _moodText, _infoText, _logText;
        readonly List<string> _logLines = new List<string>();

        GameObject _endingPanel;
        Image _endingBg;
        Text _endingTitle, _endingBody, _endingStats;

        void Awake()
        {
            _gm = GetComponent<GameManager>();
            UIFactory.EnsureCamera(BgColor);
            UIFactory.EnsureEventSystem();
            Build();
            _gm.OnStateChanged += Refresh;
            _gm.OnLog += AppendLog;
            _gm.OnEnding += ShowEnding;
        }

        void OnDestroy()
        {
            if (_gm == null) return;
            _gm.OnStateChanged -= Refresh;
            _gm.OnLog -= AppendLog;
            _gm.OnEnding -= ShowEnding;
        }

        // ───────────────────────── Build ─────────────────────────

        void Build()
        {
            var canvas = UIFactory.CreateCanvas("GameCanvas");
            canvas.transform.SetParent(transform, false);
            var root = canvas.transform;

            UIFactory.CreatePanel("Background", root, BgColor).rectTransform.Stretch();

            BuildTopBar(root);
            BuildActionPanel(root);
            BuildCharacterPanel(root);
            BuildSchedulePanel(root);
            BuildLogPanel(root);
            BuildEndingPanel(root);
        }

        void BuildTopBar(Transform root)
        {
            var bar = UIFactory.CreatePanel("TopBar", root, PanelColor).rectTransform;
            bar.Place(new Vector2(0, 0.885f), new Vector2(1, 1), 8);

            _dayText = UIFactory.CreateText("Day", bar, "", 34, TextAnchor.MiddleCenter);
            _dayText.rectTransform.Place(new Vector2(0, 0), new Vector2(0.16f, 1), 6);

            var stats = UIFactory.CreateRect("Stats", bar).Place(new Vector2(0.16f, 0), new Vector2(1, 1), 6);
            var all = StatTypeExtensions.All;
            for (int i = 0; i < all.Length; i++)
            {
                var t = all[i];
                var cell = UIFactory.CreateRect(t.ToString(), stats)
                    .Place(new Vector2(i / (float)all.Length, 0), new Vector2((i + 1) / (float)all.Length, 1), 8);

                var label = UIFactory.CreateText("Label", cell, "", 22, TextAnchor.MiddleLeft);
                if (t == StatType.Money)
                {
                    label.rectTransform.Stretch();
                    label.fontSize = 26;
                }
                else
                {
                    label.rectTransform.Place(new Vector2(0, 0.5f), new Vector2(1, 1));
                    var back = UIFactory.CreatePanel("BarBack", cell, new Color(0.08f, 0.08f, 0.1f)).rectTransform;
                    back.Place(new Vector2(0, 0.12f), new Vector2(1, 0.45f));
                    var fill = UIFactory.CreatePanel("BarFill", back, StatColor(t)).rectTransform;
                    fill.Place(Vector2.zero, Vector2.one);
                    _statFills[t] = fill;
                }
                _statTexts[t] = label;
            }
        }

        void BuildActionPanel(Transform root)
        {
            var panel = UIFactory.CreatePanel("ActionPanel", root, PanelColor).rectTransform;
            panel.Place(new Vector2(0, 0.245f), new Vector2(0.5f, 0.88f), 8);

            var header = UIFactory.CreateText("Header", panel, "<b>행동 선택</b>  <size=18>(클릭하면 일정의 빈 칸에 추가)</size>", 26);
            header.rectTransform.Place(new Vector2(0, 0.91f), new Vector2(1, 1), 10);

            var grid = UIFactory.CreateRect("Grid", panel).Place(new Vector2(0, 0), new Vector2(1, 0.91f), 10);
            var layout = grid.gameObject.AddComponent<GridLayoutGroup>();
            layout.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            layout.constraintCount = 3;
            layout.cellSize = new Vector2(300, 112);
            layout.spacing = new Vector2(8, 8);
            layout.childAlignment = TextAnchor.UpperCenter;

            foreach (var action in _gm.Database.Actions)
            {
                var a = action;
                string label = $"<b>{a.displayName}</b>\n<size=15>{a.BuildEffectSummary()}</size>";
                var btn = UIFactory.CreateButton("Action_" + a.id, grid, label, 24, a.category.PlaceholderColor(),
                    () => _gm.AddToSchedule(a));
                AddHover(btn.gameObject,
                    () => _infoText.text = $"<b>{a.displayName}</b> <size=18>[{a.category.DisplayName()}]</size>\n{a.description}",
                    () => _infoText.text = "");
                _actionButtons.Add(btn);
            }
        }

        void BuildCharacterPanel(Transform root)
        {
            var panel = UIFactory.CreatePanel("CharacterPanel", root, PanelColor).rectTransform;
            panel.Place(new Vector2(0.5f, 0.245f), new Vector2(0.72f, 0.88f), 8);

            var nameText = UIFactory.CreateText("Name", panel, "<b>주인공</b>\n<size=18>게임 개발자 지망 취준생</size>", 26, TextAnchor.MiddleCenter);
            nameText.rectTransform.Place(new Vector2(0, 0.86f), new Vector2(1, 1), 6);

            // 임시 캐릭터: 사각형 + 눈 두 개
            var holder = UIFactory.CreateRect("CharacterHolder", panel).Place(new Vector2(0.2f, 0.42f), new Vector2(0.8f, 0.84f));
            _character = UIFactory.CreatePanel("Character", holder, Color.white);
            var aspect = _character.gameObject.AddComponent<AspectRatioFitter>();
            aspect.aspectMode = AspectRatioFitter.AspectMode.FitInParent;
            aspect.aspectRatio = 1f;
            UIFactory.CreatePanel("EyeL", _character.transform, Color.black).rectTransform.Place(new Vector2(0.25f, 0.55f), new Vector2(0.35f, 0.7f));
            UIFactory.CreatePanel("EyeR", _character.transform, Color.black).rectTransform.Place(new Vector2(0.65f, 0.55f), new Vector2(0.75f, 0.7f));

            _moodText = UIFactory.CreateText("Mood", panel, "", 26, TextAnchor.MiddleCenter);
            _moodText.rectTransform.Place(new Vector2(0, 0.32f), new Vector2(1, 0.42f), 4);

            _infoText = UIFactory.CreateText("Info", panel, "", 19, TextAnchor.UpperCenter, new Color(0.85f, 0.85f, 0.9f));
            _infoText.rectTransform.Place(new Vector2(0, 0), new Vector2(1, 0.31f), 12);
        }

        void BuildSchedulePanel(Transform root)
        {
            var panel = UIFactory.CreatePanel("SchedulePanel", root, PanelColor).rectTransform;
            panel.Place(new Vector2(0.72f, 0.245f), new Vector2(1, 0.88f), 8);

            var header = UIFactory.CreateText("Header", panel, "<b>오늘의 일정</b>  <size=18>(칸 클릭 시 비우기)</size>", 26);
            header.rectTransform.Place(new Vector2(0, 0.9f), new Vector2(1, 1), 10);

            int slots = _gm.Config.slotNames.Length;
            const float top = 0.9f, bottom = 0.2f;
            float h = (top - bottom) / slots;
            for (int i = 0; i < slots; i++)
            {
                int index = i;
                var btn = UIFactory.CreateButton("Slot" + i, panel, "", 24, SlotEmptyColor, () => _gm.ClearSlot(index), out var label);
                ((RectTransform)btn.transform).Place(new Vector2(0, top - (i + 1) * h), new Vector2(1, top - i * h), 8);
                label.alignment = TextAnchor.MiddleLeft;
                label.rectTransform.Stretch(16);
                var outline = btn.gameObject.AddComponent<Outline>();
                outline.effectColor = HighlightColor;
                outline.effectDistance = new Vector2(5, 5);
                outline.enabled = false;
                _slotImages.Add(btn.image);
                _slotTexts.Add(label);
                _slotOutlines.Add(outline);
            }

            _clearButton = UIFactory.CreateButton("Clear", panel, "일정 비우기", 24, new Color(0.4f, 0.4f, 0.45f), _gm.ClearSchedule);
            ((RectTransform)_clearButton.transform).Place(new Vector2(0, 0), new Vector2(0.4f, 0.2f), 10);

            _startButton = UIFactory.CreateButton("Start", panel, "<b>하루 시작 ▶</b>", 30, new Color(0.85f, 0.35f, 0.4f), _gm.StartDay);
            ((RectTransform)_startButton.transform).Place(new Vector2(0.4f, 0), new Vector2(1, 0.2f), 10);
        }

        void BuildLogPanel(Transform root)
        {
            var panel = UIFactory.CreatePanel("LogPanel", root, new Color(0.08f, 0.09f, 0.11f)).rectTransform;
            panel.Place(new Vector2(0, 0), new Vector2(1, 0.245f), 8);
            panel.gameObject.AddComponent<RectMask2D>();

            // 아래 정렬 + Overflow: 최신 로그가 항상 아래에 보이고, 넘치는 윗줄은 마스크로 잘린다.
            _logText = UIFactory.CreateText("Log", panel, "", 19, TextAnchor.LowerLeft, new Color(0.88f, 0.88f, 0.9f));
            _logText.rectTransform.Stretch(14);
            _logText.verticalOverflow = VerticalWrapMode.Overflow;
            _logText.lineSpacing = 1.1f;
        }

        void BuildEndingPanel(Transform root)
        {
            _endingBg = UIFactory.CreatePanel("EndingPanel", root, Color.black);
            _endingBg.rectTransform.Stretch();
            _endingPanel = _endingBg.gameObject;

            var box = UIFactory.CreatePanel("Box", _endingBg.transform, new Color(0, 0, 0, 0.55f)).rectTransform;
            box.Place(new Vector2(0.2f, 0.12f), new Vector2(0.8f, 0.88f));

            _endingTitle = UIFactory.CreateText("Title", box, "", 56, TextAnchor.MiddleCenter);
            _endingTitle.rectTransform.Place(new Vector2(0, 0.78f), new Vector2(1, 0.97f), 10);

            _endingBody = UIFactory.CreateText("Body", box, "", 28, TextAnchor.UpperCenter);
            _endingBody.rectTransform.Place(new Vector2(0, 0.4f), new Vector2(1, 0.76f), 30);

            _endingStats = UIFactory.CreateText("Stats", box, "", 20, TextAnchor.UpperCenter, new Color(0.85f, 0.85f, 0.85f));
            _endingStats.rectTransform.Place(new Vector2(0, 0.17f), new Vector2(1, 0.4f), 30);

            var restart = UIFactory.CreateButton("Restart", box, "<b>다시 시작</b>", 30, new Color(0.85f, 0.35f, 0.4f), () =>
            {
                _endingPanel.SetActive(false);
                _logLines.Clear();
                _gm.NewGame();
            });
            ((RectTransform)restart.transform).Place(new Vector2(0.35f, 0.03f), new Vector2(0.65f, 0.14f));

            _endingPanel.SetActive(false);
        }

        // ───────────────────────── Refresh ─────────────────────────

        void Refresh()
        {
            var state = _gm.State;
            var cfg = _gm.Config;
            if (state == null) return;

            _dayText.text = $"<b>{state.Day}일차</b>\n<size=20>D-{cfg.totalDays - state.Day}</size>";

            foreach (var t in StatTypeExtensions.All)
            {
                int v = state.Stats[t];
                _statTexts[t].text = $"{t.DisplayName()}  <b>{t.FormatValue(v)}</b>";
                if (_statFills.TryGetValue(t, out var fill))
                    fill.anchorMax = new Vector2(Mathf.Clamp01(v / (float)StatBlock.Max), 1);
            }

            bool planning = _gm.Phase == GamePhase.Planning;
            foreach (var b in _actionButtons) b.interactable = planning;
            _startButton.interactable = planning;
            _clearButton.interactable = planning;

            for (int i = 0; i < _slotImages.Count; i++)
            {
                var a = state.Schedule[i];
                _slotImages[i].color = a != null ? a.category.PlaceholderColor() : SlotEmptyColor;
                _slotTexts[i].text = $"<size=18>{cfg.slotNames[i]}</size>   <b>{(a != null ? a.displayName : "<color=#999999>(비어있음 · 멍때리기)</color>")}</b>";
                _slotOutlines[i].enabled = _gm.ExecutingSlot == i;
            }

            int dep = state.Stats[StatType.Depression];
            _character.color = Color.Lerp(new Color(1f, 0.85f, 0.45f), new Color(0.22f, 0.22f, 0.38f), dep / 100f);
            _moodText.text = MoodLabel(dep);
        }

        static string MoodLabel(int depression)
        {
            if (depression < 30) return "<color=#9BE59B>씩씩함</color>";
            if (depression < 60) return "<color=#E5D99B>조금 지침</color>";
            if (depression < 85) return "<color=#E5A77B>우울함</color>";
            return "<color=#FF6B6B><b>위험! 잠식 직전</b></color>";
        }

        static Color StatColor(StatType t)
        {
            switch (t)
            {
                case StatType.Depression: return new Color(0.55f, 0.35f, 0.75f);
                case StatType.Motivation: return new Color(0.95f, 0.6f, 0.25f);
                case StatType.Fullness: return new Color(0.9f, 0.8f, 0.3f);
                case StatType.Stamina: return new Color(0.4f, 0.8f, 0.45f);
                case StatType.Growth: return new Color(0.35f, 0.6f, 0.95f);
                default: return Color.white;
            }
        }

        void AppendLog(string line)
        {
            _logLines.Add(line);
            if (_logLines.Count > MaxLogLines) _logLines.RemoveAt(0);
            _logText.text = string.Join("\n", _logLines);
        }

        void ShowEnding(EndingData ending)
        {
            _endingPanel.SetActive(true);
            _endingPanel.transform.SetAsLastSibling();
            var s = _gm.State;
            if (ending == null)
            {
                _endingBg.color = Color.black;
                _endingTitle.text = "엔딩 없음";
                _endingBody.text = "조건에 맞는 엔딩 데이터가 없습니다. (조건 없는 기본 엔딩을 추가하세요)";
            }
            else
            {
                _endingBg.color = ending.placeholderColor;
                _endingTitle.text = $"<b>{ending.title}</b>";
                _endingBody.text = ending.body;
            }

            var counts = new List<string>();
            foreach (var a in _gm.Database.Actions)
                counts.Add($"{a.displayName} {s.GetActionCount(a.id)}");
            _endingStats.text = $"{s.Day}일차 · {s.Stats}\n<size=17>{string.Join(" · ", counts)}</size>";
        }

        static void AddHover(GameObject go, System.Action onEnter, System.Action onExit)
        {
            var trigger = go.AddComponent<EventTrigger>();
            var enter = new EventTrigger.Entry { eventID = EventTriggerType.PointerEnter };
            enter.callback.AddListener(_ => onEnter());
            trigger.triggers.Add(enter);
            var exit = new EventTrigger.Entry { eventID = EventTriggerType.PointerExit };
            exit.callback.AddListener(_ => onExit());
            trigger.triggers.Add(exit);
        }
    }
}
