using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace DepressionDefense
{
    /// <summary>
    /// 기본 화면 레이아웃(임시 도형)을 만들고 GameUI 의 참조를 채운다.
    /// 에디터의 씬 구성 메뉴에서 호출해 씬에 저장하거나, 씬에 UI 가 없을 때 실행 중에 호출된다.
    ///
    /// GameCanvas (Canvas, GameUI)
    ///  ├─ Background
    ///  ├─ TopBar ─ Day, Stats/(스탯 6개)
    ///  ├─ ActionPanel ─ Header, Grid/(행동 버튼)
    ///  ├─ CharacterPanel ─ Name, CharacterHolder/Character, Mood, Info
    ///  ├─ SchedulePanel ─ Header, Slot0~3, ClearButton, StartButton
    ///  ├─ LogPanel ─ Log
    ///  └─ EndingPanel (비활성)
    /// </summary>
    public static class GameUILayoutBuilder
    {
        public static readonly Color BgColor = new Color(0.12f, 0.13f, 0.17f);
        static readonly Color PanelColor = new Color(0.18f, 0.19f, 0.24f);
        static readonly Color SlotEmptyColor = new Color(0.28f, 0.29f, 0.34f);
        static readonly Color HighlightColor = new Color(1f, 0.9f, 0.4f);

        public static void Build(GameUI ui, IList<ActionData> actions, string[] slotNames)
        {
            Transform root = ui.transform;
            if (ui.GetComponent<Canvas>() == null)
                root = UIFactory.CreateCanvas("GameCanvas").transform.SetParentAndReturn(ui.transform);

            UIFactory.CreatePanel("Background", root, BgColor).rectTransform.Stretch();
            BuildTopBar(ui, root);
            BuildActionPanel(ui, root, actions);
            BuildCharacterPanel(ui, root);
            BuildSchedulePanel(ui, root, slotNames);
            BuildLogPanel(ui, root);
            BuildEndingPanel(ui, root);
        }

        static Transform SetParentAndReturn(this Transform child, Transform parent)
        {
            child.SetParent(parent, false);
            return child;
        }

        static void BuildTopBar(GameUI ui, Transform root)
        {
            var bar = UIFactory.CreatePanel("TopBar", root, PanelColor).rectTransform;
            bar.Place(new Vector2(0, 0.885f), new Vector2(1, 1), 8);

            ui.dayText = UIFactory.CreateText("Day", bar, "<b>1일차</b>", 34, TextAnchor.MiddleCenter);
            ui.dayText.rectTransform.Place(new Vector2(0, 0), new Vector2(0.16f, 1), 6);

            var stats = UIFactory.CreateRect("Stats", bar).Place(new Vector2(0.16f, 0), new Vector2(1, 1), 6);
            var all = StatTypeExtensions.All;
            var views = new List<StatView>();
            for (int i = 0; i < all.Length; i++)
            {
                var t = all[i];
                var cell = UIFactory.CreateRect(t.ToString(), stats)
                    .Place(new Vector2(i / (float)all.Length, 0), new Vector2((i + 1) / (float)all.Length, 1), 8);
                var view = cell.gameObject.AddComponent<StatView>();
                view.stat = t;

                view.label = UIFactory.CreateText("Label", cell, t.DisplayName(), 22);
                if (t == StatType.Money)
                {
                    view.label.rectTransform.Stretch();
                    view.label.fontSize = 26;
                }
                else
                {
                    view.label.rectTransform.Place(new Vector2(0, 0.5f), new Vector2(1, 1));
                    var back = UIFactory.CreatePanel("BarBack", cell, new Color(0.08f, 0.08f, 0.1f)).rectTransform;
                    back.Place(new Vector2(0, 0.12f), new Vector2(1, 0.45f));
                    view.fill = UIFactory.CreatePanel("BarFill", back, StatColor(t)).rectTransform;
                    view.fill.Place(Vector2.zero, new Vector2(0.5f, 1));
                }
                views.Add(view);
            }
            ui.statViews = views.ToArray();
        }

        static void BuildActionPanel(GameUI ui, Transform root, IList<ActionData> actions)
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
            ui.actionButtonContainer = grid;

            foreach (var a in actions)
                CreateActionButton(grid, a);
        }

        public static ActionButtonView CreateActionButton(Transform parent, ActionData action)
        {
            var btn = UIFactory.CreateButton("Action_" + action.id, parent, ActionButtonView.BuildLabel(action), 24,
                action.category.PlaceholderColor(), out var label);
            var view = btn.gameObject.AddComponent<ActionButtonView>();
            view.actionId = action.id;
            view.button = btn;
            view.background = btn.image;
            view.label = label;
            return view;
        }

        static void BuildCharacterPanel(GameUI ui, Transform root)
        {
            var panel = UIFactory.CreatePanel("CharacterPanel", root, PanelColor).rectTransform;
            panel.Place(new Vector2(0.5f, 0.245f), new Vector2(0.72f, 0.88f), 8);

            var nameText = UIFactory.CreateText("Name", panel, "<b>주인공</b>\n<size=18>게임 개발자 지망 취준생</size>", 26, TextAnchor.MiddleCenter);
            nameText.rectTransform.Place(new Vector2(0, 0.86f), new Vector2(1, 1), 6);

            // 임시 캐릭터: 사각형 + 눈 두 개. Character 의 Image 에 스프라이트를 넣으면 된다.
            var holder = UIFactory.CreateRect("CharacterHolder", panel).Place(new Vector2(0.2f, 0.42f), new Vector2(0.8f, 0.84f));
            ui.characterImage = UIFactory.CreatePanel("Character", holder, new Color(1f, 0.85f, 0.45f));
            var aspect = ui.characterImage.gameObject.AddComponent<AspectRatioFitter>();
            aspect.aspectMode = AspectRatioFitter.AspectMode.FitInParent;
            aspect.aspectRatio = 1f;
            UIFactory.CreatePanel("EyeL", ui.characterImage.transform, Color.black).rectTransform.Place(new Vector2(0.25f, 0.55f), new Vector2(0.35f, 0.7f));
            UIFactory.CreatePanel("EyeR", ui.characterImage.transform, Color.black).rectTransform.Place(new Vector2(0.65f, 0.55f), new Vector2(0.75f, 0.7f));

            ui.moodText = UIFactory.CreateText("Mood", panel, "씩씩함", 26, TextAnchor.MiddleCenter);
            ui.moodText.rectTransform.Place(new Vector2(0, 0.32f), new Vector2(1, 0.42f), 4);

            ui.infoText = UIFactory.CreateText("Info", panel, "", 19, TextAnchor.UpperCenter, new Color(0.85f, 0.85f, 0.9f));
            ui.infoText.rectTransform.Place(new Vector2(0, 0), new Vector2(1, 0.31f), 12);
        }

        static void BuildSchedulePanel(GameUI ui, Transform root, string[] slotNames)
        {
            var panel = UIFactory.CreatePanel("SchedulePanel", root, PanelColor).rectTransform;
            panel.Place(new Vector2(0.72f, 0.245f), new Vector2(1, 0.88f), 8);

            var header = UIFactory.CreateText("Header", panel, "<b>오늘의 일정</b>  <size=18>(칸 클릭 시 비우기)</size>", 26);
            header.rectTransform.Place(new Vector2(0, 0.9f), new Vector2(1, 1), 10);

            int count = slotNames.Length;
            const float top = 0.9f, bottom = 0.2f;
            float h = (top - bottom) / count;
            var slots = new List<ScheduleSlotView>();
            for (int i = 0; i < count; i++)
            {
                var btn = UIFactory.CreateButton("Slot" + i, panel, "", 24, SlotEmptyColor, out var label);
                ((RectTransform)btn.transform).Place(new Vector2(0, top - (i + 1) * h), new Vector2(1, top - i * h), 8);
                label.alignment = TextAnchor.MiddleLeft;
                label.rectTransform.Stretch(16);
                label.rectTransform.offsetMin = new Vector2(30, 16);

                // 실행 중 표시: 왼쪽 노란 막대
                var highlight = UIFactory.CreatePanel("Highlight", btn.transform, HighlightColor);
                highlight.raycastTarget = false;
                highlight.rectTransform.Place(new Vector2(0, 0), new Vector2(0, 1));
                highlight.rectTransform.offsetMax = new Vector2(14, 0);
                highlight.gameObject.SetActive(false);

                var view = btn.gameObject.AddComponent<ScheduleSlotView>();
                view.index = i;
                view.button = btn;
                view.background = btn.image;
                view.label = label;
                view.highlight = highlight.gameObject;
                view.emptyColor = SlotEmptyColor;
                view.SetContent(slotNames[i], null);
                slots.Add(view);
            }
            ui.slots = slots.ToArray();

            ui.clearButton = UIFactory.CreateButton("ClearButton", panel, "일정 비우기", 24, new Color(0.4f, 0.4f, 0.45f));
            ((RectTransform)ui.clearButton.transform).Place(new Vector2(0, 0), new Vector2(0.4f, 0.2f), 10);

            ui.startButton = UIFactory.CreateButton("StartButton", panel, "<b>하루 시작 ▶</b>", 30, new Color(0.85f, 0.35f, 0.4f));
            ((RectTransform)ui.startButton.transform).Place(new Vector2(0.4f, 0), new Vector2(1, 0.2f), 10);
        }

        static void BuildLogPanel(GameUI ui, Transform root)
        {
            var panel = UIFactory.CreatePanel("LogPanel", root, new Color(0.08f, 0.09f, 0.11f)).rectTransform;
            panel.Place(new Vector2(0, 0), new Vector2(1, 0.245f), 8);
            panel.gameObject.AddComponent<RectMask2D>();

            // 아래 정렬 + Overflow: 최신 로그가 항상 아래에 보이고, 넘치는 윗줄은 마스크로 잘린다.
            ui.logText = UIFactory.CreateText("Log", panel, "", 19, TextAnchor.LowerLeft, new Color(0.88f, 0.88f, 0.9f));
            ui.logText.rectTransform.Stretch(14);
            ui.logText.verticalOverflow = VerticalWrapMode.Overflow;
            ui.logText.lineSpacing = 1.1f;
        }

        static void BuildEndingPanel(GameUI ui, Transform root)
        {
            var bg = UIFactory.CreatePanel("EndingPanel", root, Color.black);
            bg.rectTransform.Stretch();
            var view = bg.gameObject.AddComponent<EndingPanelView>();
            view.background = bg;

            var box = UIFactory.CreatePanel("Box", bg.transform, new Color(0, 0, 0, 0.55f)).rectTransform;
            box.Place(new Vector2(0.2f, 0.12f), new Vector2(0.8f, 0.88f));

            view.title = UIFactory.CreateText("Title", box, "엔딩 제목", 56, TextAnchor.MiddleCenter);
            view.title.rectTransform.Place(new Vector2(0, 0.78f), new Vector2(1, 0.97f), 10);

            view.body = UIFactory.CreateText("Body", box, "엔딩 내용", 28, TextAnchor.UpperCenter);
            view.body.rectTransform.Place(new Vector2(0, 0.4f), new Vector2(1, 0.76f), 30);

            view.summary = UIFactory.CreateText("Summary", box, "", 20, TextAnchor.UpperCenter, new Color(0.85f, 0.85f, 0.85f));
            view.summary.rectTransform.Place(new Vector2(0, 0.17f), new Vector2(1, 0.4f), 30);

            view.restartButton = UIFactory.CreateButton("RestartButton", box, "<b>다시 시작</b>", 30, new Color(0.85f, 0.35f, 0.4f));
            ((RectTransform)view.restartButton.transform).Place(new Vector2(0.35f, 0.03f), new Vector2(0.65f, 0.14f));

            bg.gameObject.SetActive(false);
            ui.endingPanel = view;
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
    }
}
