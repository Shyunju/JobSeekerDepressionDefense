using System.Collections.Generic;
using TMPro;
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
    ///  ├─ TopBar ─ Left/(Day, Bank: 통장 잔고), Stats/(스탯 10개, 5열 2행)
    ///  ├─ ActionPanel ─ Header, Tabs, ScrollView/Viewport/Content/Section_*(카테고리별 행동 버튼)
    ///  ├─ CharacterPanel ─ Name, RoomView(방 4:3), FaceView/Character(표정 칸), Mood, Phone(휴대폰: 시각 + 최신 알림)
    ///  ├─ SchedulePanel ─ Header, RemainingTime, Hint, ScrollView(시간표 08~24시), ClearButton, StartButton
    ///  ├─ LogPanel ─ Log
    ///  ├─ CalendarPanel (비활성, 상단 바의 날짜를 클릭하면 열림)
    ///  ├─ EventPopup (비활성, 이벤트 알림 창)
    ///  ├─ EndingPanel (비활성)
    ///  └─ DragGhost (비활성, 드래그 중 표시)
    /// </summary>
    public static class GameUILayoutBuilder
    {
        public static readonly Color BgColor = new Color(0.12f, 0.13f, 0.17f);
        static readonly Color PanelColor = new Color(0.18f, 0.19f, 0.24f);
            static readonly Color HighlightColor = new Color(1f, 0.9f, 0.4f);

        public static void Build(GameUI ui, IList<ActionData> actions, GameConfig config)
        {
            Transform root = ui.transform;
            if (ui.GetComponent<Canvas>() == null)
                root = UIFactory.CreateCanvas("GameCanvas").transform.SetParentAndReturn(ui.transform);

            UIFactory.CreatePanel("Background", root, BgColor).rectTransform.Stretch();
            BuildTopBar(ui, root);
            BuildActionPanel(ui, root, actions);
            BuildCharacterPanel(ui, root);
            BuildSchedulePanel(ui, root, config);
            BuildLogPanel(ui, root);
            BuildCalendar(ui, root, config);
            BuildEventPopup(ui, root);
            BuildEndingPanel(ui, root);
            BuildDragGhost(ui, root);
            BuildActionTooltip(ui, root);
        }

        static Transform SetParentAndReturn(this Transform child, Transform parent)
        {
            child.SetParent(parent, false);
            return child;
        }

        /// <summary>상단 바 스탯 배치 (5열 2행). 재력은 왼쪽 날짜 아래 '통장 잔고'로 따로 표시한다.</summary>
        public static readonly StatType[][] TopBarStatRows =
        {
            new[] { StatType.Depression, StatType.Motivation, StatType.Fullness, StatType.Stamina, StatType.SelfEsteem },
            new[] { StatType.DevSkill, StatType.Portfolio, StatType.Documents, StatType.Knowledge, StatType.Bond },
        };

        /// <summary>
        /// 상단 바: 왼쪽은 D-day(+날짜)와 통장 잔고, 오른쪽은 스탯 10개 (5열 2행).
        /// TopBar ─ Left/(Day, Bank/(Label, Value)), Stats/(스탯 10개)
        /// </summary>
        public static RectTransform BuildTopBar(GameUI ui, Transform root)
        {
            var bar = UIFactory.CreatePanel("TopBar", root, PanelColor).rectTransform;
            bar.Place(new Vector2(0, 0.885f), new Vector2(1, 1), 8);

            // 왼쪽: D-day + 통장 잔고
            var left = UIFactory.CreateRect("Left", bar).Place(new Vector2(0, 0), new Vector2(0.16f, 1), 4);
            ui.dayText = UIFactory.CreateText("Day", left, "<b>D-30</b>", 30, TextAnchor.MiddleCenter);
            ui.dayText.rectTransform.Place(new Vector2(0, 0.5f), new Vector2(1, 1));
            AddCalendarButton(ui);

            var bank = UIFactory.CreatePanel("Bank", left, new Color(0.13f, 0.14f, 0.18f)).rectTransform;
            bank.Place(new Vector2(0, 0), new Vector2(1, 0.5f), 2);
            var bankView = bank.gameObject.AddComponent<StatView>();
            bankView.stat = StatType.Money;
            bankView.displayNameOverride = "통장 잔고";
            bankView.label = UIFactory.CreateText("Label", bank, "통장 잔고", 15, TextAnchor.MiddleLeft, new Color(0.75f, 0.77f, 0.85f));
            bankView.label.rectTransform.Place(new Vector2(0, 0), new Vector2(0.45f, 1), 8);
            bankView.valueText = UIFactory.CreateText("Value", bank, "100,000원", 20, TextAnchor.MiddleRight);
            bankView.valueText.rectTransform.Place(new Vector2(0.4f, 0), new Vector2(1, 1), 8);

            // 오른쪽: 스탯 10개 (5열 2행)
            var stats = UIFactory.CreateRect("Stats", bar).Place(new Vector2(0.16f, 0), new Vector2(1, 1), 4);
            int rows = TopBarStatRows.Length;
            for (int r = 0; r < rows; r++)
            {
                var rowStats = TopBarStatRows[r];
                int cols = rowStats.Length;
                float yMax = 1f - r / (float)rows;
                float yMin = 1f - (r + 1) / (float)rows;
                for (int c = 0; c < cols; c++)
                {
                    var t = rowStats[c];
                    var cell = UIFactory.CreateRect(t.ToString(), stats)
                        .Place(new Vector2(c / (float)cols, yMin), new Vector2((c + 1) / (float)cols, yMax), 6);
                    var view = cell.gameObject.AddComponent<StatView>();
                    view.stat = t;

                    view.label = UIFactory.CreateText("Label", cell, t.DisplayName(), 18);
                    view.label.rectTransform.Place(new Vector2(0, 0.42f), new Vector2(1, 1));
                    var back = UIFactory.CreatePanel("BarBack", cell, new Color(0.08f, 0.08f, 0.1f)).rectTransform;
                    back.Place(new Vector2(0, 0.06f), new Vector2(1, 0.38f));
                    view.fill = UIFactory.CreatePanel("BarFill", back, StatColor(t)).rectTransform;
                    view.fill.Place(Vector2.zero, new Vector2(0.5f, 1));
                }
            }
            return bar;
        }

        /// <summary>
        /// 행동 패널: 제목 + 카테고리 탭 + 스크롤 목록(카테고리별 섹션).
        /// ActionPanel
        ///  ├─ Header
        ///  ├─ Tabs ─ Tab_All, Tab_Career, Tab_Rest, Tab_Life
        ///  └─ ScrollView (ScrollRect)
        ///      ├─ Viewport ─ Content ─ Section_Career ─ Header, Grid/(버튼)
        ///      │                      ├─ Section_Rest …
        ///      │                      └─ Section_Life …
        ///      └─ Scrollbar
        /// </summary>
        public static RectTransform BuildActionPanel(GameUI ui, Transform root, IList<ActionData> actions)
        {
            var panel = UIFactory.CreatePanel("ActionPanel", root, PanelColor).rectTransform;
            panel.Place(new Vector2(0, 0.245f), new Vector2(0.496f, 0.88f), 8);
            panel.offsetMax = new Vector2(-113.9f, -8);

            var header = UIFactory.CreateText("Header", panel, "<b>행동 선택</b>  <size=18>(클릭하면 일정의 빈 칸에 추가)</size>", 26);
            header.rectTransform.Place(new Vector2(0, 0.91f), new Vector2(1, 1), 10);

            // ── 카테고리 탭 ──
            var tabsRow = UIFactory.CreateRect("Tabs", panel).Place(new Vector2(0, 0.82f), new Vector2(1, 0.91f));
            tabsRow.offsetMin = new Vector2(10, 4);
            tabsRow.offsetMax = new Vector2(-10, -2);
            var tabsLayout = tabsRow.gameObject.AddComponent<HorizontalLayoutGroup>();
            tabsLayout.spacing = 8;
            tabsLayout.childControlWidth = true;
            tabsLayout.childControlHeight = true;
            tabsLayout.childForceExpandWidth = true;
            tabsLayout.childForceExpandHeight = true;

            var tabs = new List<ActionCategoryTabView> { CreateTab(tabsRow, true, default) };
            foreach (var c in Categories) tabs.Add(CreateTab(tabsRow, false, c));
            ui.categoryTabs = tabs.ToArray();

            // ── 스크롤 뷰 ──
            var scrollRt = UIFactory.CreateRect("ScrollView", panel).Place(new Vector2(0, 0), new Vector2(1, 0.82f));
            scrollRt.offsetMin = new Vector2(10, 10);
            scrollRt.offsetMax = new Vector2(-10, -4);
            var scroll = scrollRt.gameObject.AddComponent<ScrollRect>();
            scroll.horizontal = false;
            scroll.vertical = true;
            scroll.movementType = ScrollRect.MovementType.Clamped;
            scroll.scrollSensitivity = 30;

            var viewport = UIFactory.CreatePanel("Viewport", scrollRt, new Color(0, 0, 0, 0.15f));
            viewport.rectTransform.Stretch();
            viewport.rectTransform.offsetMax = new Vector2(-18, 0); // 스크롤바 자리
            viewport.gameObject.AddComponent<RectMask2D>();

            var content = UIFactory.CreateRect("Content", viewport.transform);
            content.anchorMin = new Vector2(0, 1);
            content.anchorMax = new Vector2(1, 1);
            content.pivot = new Vector2(0.5f, 1);
            content.offsetMin = Vector2.zero;
            content.offsetMax = Vector2.zero;
            var contentLayout = content.gameObject.AddComponent<VerticalLayoutGroup>();
            contentLayout.padding = new RectOffset(8, 8, 8, 8);
            contentLayout.spacing = 14;
            contentLayout.childControlWidth = true;
            contentLayout.childControlHeight = true;
            contentLayout.childForceExpandWidth = true;
            contentLayout.childForceExpandHeight = false;
            var fitter = content.gameObject.AddComponent<ContentSizeFitter>();
            fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            scroll.viewport = viewport.rectTransform;
            scroll.content = content;
            scroll.verticalScrollbar = CreateVerticalScrollbar(scrollRt);
            scroll.verticalScrollbarVisibility = ScrollRect.ScrollbarVisibility.Permanent;

            var sections = new List<ActionCategorySectionView>();
            foreach (var c in Categories)
            {
                var section = CreateSection(content, c);
                int count = 0;
                foreach (var a in actions)
                {
                    if (a.category != c) continue;
                    CreateActionButton(section.buttonContainer, a, ui.actionButtonPrefab);
                    count++;
                }
                section.Refresh(count);
                sections.Add(section);
            }
            ui.categorySections = sections.ToArray();
            ui.actionButtonContainer = content;
            ui.actionScrollRect = scroll;

            return panel;
        }

        static ActionCategory[] Categories => (ActionCategory[])System.Enum.GetValues(typeof(ActionCategory));

        static ActionCategoryTabView CreateTab(Transform parent, bool showAll, ActionCategory category)
        {
            string tabName = showAll ? "Tab_All" : "Tab_" + category;
            var btn = UIFactory.CreateButton(tabName, parent, showAll ? "전체" : category.DisplayName(), 20, Color.gray, out var label);
            var view = btn.gameObject.AddComponent<ActionCategoryTabView>();
            view.showAll = showAll;
            view.category = category;
            view.button = btn;
            view.background = btn.image;
            view.label = label;

            var mark = UIFactory.CreatePanel("SelectedMark", btn.transform, Color.white);
            mark.raycastTarget = false;
            mark.rectTransform.Place(new Vector2(0, 0), new Vector2(1, 0));
            mark.rectTransform.offsetMax = new Vector2(0, 5);
            view.selectedMark = mark.gameObject;

            view.SetSelected(showAll);
            return view;
        }

        static ActionCategorySectionView CreateSection(Transform content, ActionCategory category)
        {
            var sectionRt = UIFactory.CreateRect("Section_" + category, content);
            var layout = sectionRt.gameObject.AddComponent<VerticalLayoutGroup>();
            layout.spacing = 8;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = true;
            layout.childForceExpandHeight = false;
            var view = sectionRt.gameObject.AddComponent<ActionCategorySectionView>();
            view.category = category;

            var header = UIFactory.CreatePanel("Header", sectionRt, category.PlaceholderColor());
            header.gameObject.AddComponent<LayoutElement>().preferredHeight = 38;
            view.headerBackground = header;
            view.headerLabel = UIFactory.CreateText("Label", header.transform, category.DisplayName(), 22);
            view.headerLabel.rectTransform.Stretch();
            view.headerLabel.rectTransform.offsetMin = new Vector2(14, 0);

            var grid = UIFactory.CreateRect("Grid", sectionRt);
            var gridLayout = grid.gameObject.AddComponent<GridLayoutGroup>();
            gridLayout.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            gridLayout.constraintCount = 3;
            gridLayout.cellSize = ActionButtonSize;
            gridLayout.spacing = new Vector2(8, 8);
            gridLayout.childAlignment = TextAnchor.UpperLeft;
            view.buttonContainer = grid;
            return view;
        }

        static Scrollbar CreateVerticalScrollbar(Transform parent)
        {
            var track = UIFactory.CreatePanel("Scrollbar", parent, new Color(0.08f, 0.08f, 0.1f));
            track.rectTransform.Place(new Vector2(1, 0), new Vector2(1, 1));
            track.rectTransform.offsetMin = new Vector2(-14, 0);
            track.rectTransform.offsetMax = Vector2.zero;

            var area = UIFactory.CreateRect("Sliding Area", track.transform).Stretch(2);
            var handle = UIFactory.CreatePanel("Handle", area, new Color(0.55f, 0.56f, 0.62f));
            handle.rectTransform.Stretch();

            var bar = track.gameObject.AddComponent<Scrollbar>();
            bar.direction = Scrollbar.Direction.BottomToTop;
            bar.handleRect = handle.rectTransform;
            bar.targetGraphic = handle;
            return bar;
        }

        /// <summary>행동 버튼 크기 (행동 묶음의 칸 크기).</summary>
        public static readonly Vector2 ActionButtonSize = new Vector2(253, 70);

        /// <summary>
        /// 행동 버튼 하나를 만든다. prefab(GameUI.actionButtonPrefab)이 있으면 그 프리팹으로 만들고,
        /// 없으면 코드로 기본 모양을 만든다. 에디터(편집 중)에서는 프리팹 연결을 유지한다.
        /// </summary>
        public static ActionButtonView CreateActionButton(Transform parent, ActionData action, ActionButtonView prefab = null)
        {
            if (prefab != null)
            {
                ActionButtonView view;
#if UNITY_EDITOR
                if (!Application.isPlaying)
                    view = (ActionButtonView)UnityEditor.PrefabUtility.InstantiatePrefab(prefab, parent);
                else
#endif
                    view = Object.Instantiate(prefab, parent);
                view.name = "Action_" + action.id;
                view.actionId = action.id;
                if (view.label != null) view.label.text = ActionButtonView.BuildLabel(action);
                if (view.autoColor && view.background != null) view.background.color = action.category.PlaceholderColor();
                view.gameObject.SetActive(true);
                return view;
            }
            return CreateDefaultActionButton(parent, action);
        }

        /// <summary>코드로 만드는 기본 행동 버튼 (프리팹이 없을 때, 프리팹을 처음 만들 때).</summary>
        public static ActionButtonView CreateDefaultActionButton(Transform parent, ActionData action)
        {
            var btn = UIFactory.CreateButton("Action_" + action.id, parent, ActionButtonView.BuildLabel(action), 24,
                action.category.PlaceholderColor(), out var label);
            var view = btn.gameObject.AddComponent<ActionButtonView>();
            view.actionId = action.id;
            view.button = btn;
            view.background = btn.image;
            view.label = label;
            FitActionLabel(label);
            AddLockMark(view);
            return view;
        }

        /// <summary>이름이 길면 줄을 바꾸지 않고 글자를 줄인다.</summary>
        public static void FitActionLabel(TMP_Text label)
        {
            label.textWrappingMode = TextWrappingModes.NoWrap;
            label.enableAutoSizing = true;
            label.fontSizeMin = 14;
            label.fontSizeMax = 24;
        }

        /// <summary>행동 버튼 오른쪽 위의 '잠김' 표시 (평소 비활성). Image 에 자물쇠 스프라이트를 넣어도 된다.</summary>
        public static GameObject AddLockMark(ActionButtonView view)
        {
            var mark = UIFactory.CreatePanel("LockMark", view.transform, new Color(0.08f, 0.08f, 0.1f, 0.85f));
            mark.raycastTarget = false;
            var rt = mark.rectTransform;
            rt.anchorMin = rt.anchorMax = new Vector2(1, 1);
            rt.pivot = new Vector2(1, 1);
            rt.anchoredPosition = new Vector2(-4, -4);
            rt.sizeDelta = new Vector2(46, 22);
            var text = UIFactory.CreateText("Label", rt, "잠김", 13, TextAnchor.MiddleCenter, new Color(1f, 0.82f, 0.48f));
            text.rectTransform.Stretch();
            text.raycastTarget = false;
            mark.gameObject.SetActive(false);
            view.lockMark = mark.gameObject;
            return mark.gameObject;
        }

        /// <summary>
        /// 주인공 패널 (위에서부터): 이름 / 주인공의 방(4:3) / 왼쪽 아래 휴대폰, 오른쪽 아래 표정 칸과 기분.
        /// </summary>
        public static RectTransform BuildCharacterPanel(GameUI ui, Transform root)
        {
            var panel = UIFactory.CreatePanel("CharacterPanel", root, PanelColor).rectTransform;
            panel.Place(new Vector2(0.496f, 0.245f), new Vector2(0.72f, 0.88f), 8);
            panel.offsetMin = new Vector2(-97.9f, 8); // 1920x1080 에서 폭 520

            var nameText = UIFactory.CreateText("Name", panel, "<b>주인공</b>  <size=15>게임 개발자 지망 취준생</size>", 24, TextAnchor.MiddleCenter);
            SetTopLeft(nameText.rectTransform, 4, 2, 512, 32);

            // 주인공의 방: 4:3. 폭에 맞춰 높이가 정해진다. (지금은 구역만 보이는 사각형)
            var room = UIFactory.CreatePanel("RoomView", panel, new Color(0.30f, 0.36f, 0.50f));
            room.raycastTarget = false;
            var roomRt = room.rectTransform;
            roomRt.anchorMin = new Vector2(0, 1);
            roomRt.anchorMax = new Vector2(1, 1);
            roomRt.pivot = new Vector2(0.5f, 1);
            roomRt.offsetMin = new Vector2(8, -416); // 504×378 = 168×126 도트의 3배
            roomRt.offsetMax = new Vector2(-8, -38);
            var roomAspect = room.gameObject.AddComponent<AspectRatioFitter>();
            roomAspect.aspectMode = AspectRatioFitter.AspectMode.WidthControlsHeight;
            roomAspect.aspectRatio = 4f / 3f; // 모드를 바꾸면 비율이 다시 계산되므로 나중에 정한다
            AddZoneBorder(room, new Color(0.75f, 0.82f, 1f));
            UIFactory.CreateText("ZoneLabel", roomRt, "주인공의 방 (4:3)", 24, TextAnchor.MiddleCenter).rectTransform.Stretch();

            AddRoomCharacter(ui, room.transform);

            // 표정 칸: 정사각형. 임시 얼굴(사각형 + 눈 두 개). Character 의 Image 에 스프라이트를 넣으면 된다.
            var face = UIFactory.CreatePanel("FaceView", panel, new Color(0.16f, 0.17f, 0.22f));
            face.raycastTarget = false;
            SetTopRight(face.rectTransform, 6, 454, 144, 144);
            AddZoneBorder(face, Color.white);
            ui.characterImage = UIFactory.CreatePanel("Character", face.transform, new Color(1f, 0.85f, 0.45f));
            var aspect = ui.characterImage.gameObject.AddComponent<AspectRatioFitter>();
            aspect.aspectMode = AspectRatioFitter.AspectMode.FitInParent;
            aspect.aspectRatio = 1f;
            UIFactory.CreatePanel("EyeL", ui.characterImage.transform, Color.black).rectTransform.Place(new Vector2(0.25f, 0.55f), new Vector2(0.35f, 0.7f));
            UIFactory.CreatePanel("EyeR", ui.characterImage.transform, Color.black).rectTransform.Place(new Vector2(0.65f, 0.55f), new Vector2(0.75f, 0.7f));
            UIFactory.CreateText("ZoneLabel", ui.characterImage.transform, "표정 (1:1)", 18, TextAnchor.LowerCenter, Color.black).rectTransform.Stretch(8);

            ui.moodText = UIFactory.CreateText("Mood", panel, "씩씩함", 24, TextAnchor.MiddleCenter);
            ui.moodText.enableAutoSizing = true;
            ui.moodText.fontSizeMin = 12;
            ui.moodText.fontSizeMax = 22;
            SetTopRight(ui.moodText.rectTransform, 6, 607, 148, 44);

            ui.phoneView = BuildPhone(panel);
            return panel;
        }

        /// <summary>
        /// 방 안의 주인공을 만든다. RoomView/Characters(방 전체 크기)/Protagonist. 배경 레이어는 Characters 보다 위(먼저)에 두면 뒤에 그려진다.
        /// room 을 비우면 씬의 RoomView 를 찾는다. 만든 오브젝트를 반환한다 (방이 없으면 null).
        /// </summary>
        public static GameObject AddRoomCharacter(GameUI ui, Transform room = null)
        {
            if (room == null) room = ui.transform.Find("CharacterPanel/RoomView");
            if (room == null) return null;
            var layer = UIFactory.CreateRect("Characters", room).Stretch();
            var image = UIFactory.CreatePanel("Protagonist", layer, new Color(1f, 0.85f, 0.45f));
            image.raycastTarget = false;
            ui.roomCharacter = layer.gameObject.AddComponent<RoomCharacterView>();
            ui.roomCharacter.image = image;
            Vector2 canvas = RoomAnimation.Canvas;
            image.rectTransform.Place(new Vector2(18 / canvas.x, 1 - 94 / canvas.y), new Vector2(40 / canvas.x, 1 - 62 / canvas.y)); // 침대에 앉은 자리
            return layer.gameObject;
        }

        /// <summary>휴대폰 윗부분: 상태 표시줄(시각, 날짜) + 최신 알림 카드.</summary>
        static PhoneView BuildPhone(Transform panel)
        {
            var body = UIFactory.CreatePanel("Phone", panel, new Color(0.05f, 0.05f, 0.06f));
            // 왼쪽 아래. 오른쪽에는 표정 칸과 기분이 들어간다
            body.rectTransform.anchorMin = Vector2.zero;
            body.rectTransform.anchorMax = new Vector2(1, 0);
            body.rectTransform.offsetMin = new Vector2(6, 0);
            body.rectTransform.offsetMax = new Vector2(-160, 236);
            var view = body.gameObject.AddComponent<PhoneView>();

            var speaker = UIFactory.CreatePanel("Speaker", body.transform, new Color(0.2f, 0.2f, 0.22f));
            speaker.rectTransform.anchorMin = new Vector2(0.42f, 1);
            speaker.rectTransform.anchorMax = new Vector2(0.58f, 1);
            speaker.rectTransform.offsetMin = new Vector2(0, -14);
            speaker.rectTransform.offsetMax = new Vector2(0, -8);

            // 화면 (아래쪽은 패널 끝에서 잘린 것처럼 테두리 없음)
            var screen = UIFactory.CreatePanel("Screen", body.transform, new Color(0.13f, 0.15f, 0.22f)).rectTransform;
            screen.Stretch();
            screen.offsetMin = new Vector2(10, 0);
            screen.offsetMax = new Vector2(-10, -22);

            // 상태 표시줄
            var status = UIFactory.CreateRect("StatusBar", screen);
            status.anchorMin = new Vector2(0, 1);
            status.anchorMax = new Vector2(1, 1);
            status.offsetMin = new Vector2(10, -32);
            status.offsetMax = new Vector2(-10, 0);
            view.dateText = UIFactory.CreateText("Date", status, "12월 1일 (화)", 15, TextAnchor.MiddleCenter, new Color(0.8f, 0.82f, 0.9f));
            view.dateText.rectTransform.Place(new Vector2(0.25f, 0), new Vector2(0.75f, 1));
            // 날짜 바로 아래의 큰 시계
            view.clockText = UIFactory.CreateText("Clock", view.dateText.transform, "09:00", 30, TextAnchor.MiddleCenter);
            view.clockText.fontStyle = FontStyles.Bold;
            var clock = view.clockText.rectTransform;
            clock.anchorMin = new Vector2(0.5f, 0);
            clock.anchorMax = new Vector2(0.5f, 1);
            clock.offsetMin = new Vector2(-47.32f, -30);
            clock.offsetMax = new Vector2(47.32f, -30);
            view.statusIconsText = UIFactory.CreateText("StatusIcons", status, "5G ▮▮▮", 14, TextAnchor.MiddleLeft, new Color(0.8f, 0.82f, 0.9f));
            view.statusIconsText.rectTransform.Place(new Vector2(0, 0), new Vector2(0.3f, 1));
            UIFactory.CreateText("Battery", status, "87%", 14, TextAnchor.MiddleRight, new Color(0.8f, 0.82f, 0.9f))
                .rectTransform.Place(new Vector2(0.7f, 0), new Vector2(1, 1));

            // 알림 카드
            var card = UIFactory.CreatePanel("NotificationCard", screen, new Color(0.95f, 0.95f, 0.97f)).rectTransform;
            card.Place(Vector2.zero, new Vector2(0.961f, 0.675f));
            card.offsetMin = new Vector2(8, 8);
            card.offsetMax = new Vector2(5, 0);
            view.notificationCard = card;

            var dark = new Color(0.15f, 0.15f, 0.18f);
            var gray = new Color(0.45f, 0.45f, 0.5f);

            view.appIcon = UIFactory.CreatePanel("AppIcon", card, PhoneApps.MessageColor);
            SetTopLeft(view.appIcon.rectTransform, 8, 37, 50, 50);

            view.appNameText = UIFactory.CreateText("AppName", card, "메시지", 15, TextAnchor.LowerLeft, gray);
            SetTopRow(view.appNameText.rectTransform, 44, 90, 8, 26);

            view.titleText = UIFactory.CreateText("Title", card, "<b>엄마</b>", 19, TextAnchor.UpperLeft, dark);
            SetTopRow(view.titleText.rectTransform, 67.22f, 10, 38, 26);
            view.bodyText = UIFactory.CreateText("Body", card, "알림 내용", 17, TextAnchor.UpperLeft, dark);
            view.bodyText.rectTransform.Stretch();
            view.bodyText.rectTransform.offsetMin = new Vector2(67.22f, 6);
            view.bodyText.rectTransform.offsetMax = new Vector2(-10, -64);

            var empty = UIFactory.CreateText("EmptyState", screen, "새 알림이 없습니다", 17, TextAnchor.MiddleCenter, new Color(0.6f, 0.62f, 0.7f));
            empty.rectTransform.Stretch();
            empty.rectTransform.offsetMax = new Vector2(0, -32);
            empty.gameObject.SetActive(false);
            view.emptyState = empty.gameObject;

            AddIncomingCall(view);
            return view;
        }

        /// <summary>
        /// 전화 수신 화면: 알림 구역(상태 표시줄 아래)을 덮는 어두운 화면에 걸어온 사람 이름만 크게 보여준다.
        /// Screen/IncomingCall/(CallerName). 평소에는 꺼져 있다. 만든 오브젝트를 반환한다 (Screen 이 없으면 null).
        /// </summary>
        public static GameObject AddIncomingCall(PhoneView view)
        {
            var screen = view.transform.Find("Screen") as RectTransform;
            if (screen == null) return null;

            var panel = UIFactory.CreatePanel("IncomingCall", screen, new Color(0.03f, 0.03f, 0.05f, 0.97f)).rectTransform;
            panel.Stretch();
            panel.offsetMin = new Vector2(0, 0);
            panel.offsetMax = new Vector2(0, -34);

            view.incomingCallerText = UIFactory.CreateText("CallerName", panel, "엄마", 40, TextAnchor.MiddleCenter);
            view.incomingCallerText.fontStyle = FontStyles.Bold;
            view.incomingCallerText.rectTransform.Stretch(8);

            panel.gameObject.SetActive(false);
            view.incomingCallPanel = panel.gameObject;
            return panel.gameObject;
        }

        /// <summary>부모의 왼쪽 위 기준으로 (x, y) 위치에 w×h 크기로 배치.</summary>
        static void SetTopLeft(RectTransform rt, float x, float y, float w, float h)
        {
            rt.anchorMin = rt.anchorMax = new Vector2(0, 1);
            rt.pivot = new Vector2(0, 1);
            rt.anchoredPosition = new Vector2(x, -y);
            rt.sizeDelta = new Vector2(w, h);
        }

        /// <summary>부모의 오른쪽 위 기준으로 (오른쪽 여백, 위에서 y) 위치에 w×h 크기로 배치.</summary>
        static void SetTopRight(RectTransform rt, float right, float y, float w, float h)
        {
            rt.anchorMin = rt.anchorMax = rt.pivot = Vector2.one;
            rt.anchoredPosition = new Vector2(-right, -y);
            rt.sizeDelta = new Vector2(w, h);
        }

        static void AddZoneBorder(Image zone, Color color)
        {
            var border = zone.gameObject.AddComponent<Outline>();
            border.effectColor = color;
            border.effectDistance = new Vector2(3, 3);
            border.useGraphicAlpha = false;
        }

        /// <summary>부모 너비를 채우는 줄: 왼쪽/오른쪽 여백, 위에서 y, 높이 h.</summary>
        static void SetTopRow(RectTransform rt, float left, float right, float y, float h)
        {
            rt.anchorMin = new Vector2(0, 1);
            rt.anchorMax = new Vector2(1, 1);
            rt.offsetMin = new Vector2(left, -(y + h));
            rt.offsetMax = new Vector2(-right, -y);
        }

        /// <summary>
        /// 일정 패널: 남은 시간, 세로 시간표 스크롤 뷰(08~24시), 일정 비우기 / 하루 시작 버튼.
        /// </summary>
        public static RectTransform BuildSchedulePanel(GameUI ui, Transform root, GameConfig config)
        {
            var panel = UIFactory.CreatePanel("SchedulePanel", root, PanelColor).rectTransform;
            panel.Place(new Vector2(0.72f, 0.245f), new Vector2(1, 0.88f), 8);

            var header = UIFactory.CreateText("Header", panel, "<b>오늘의 일정</b>", 26);
            header.rectTransform.Place(new Vector2(0, 0.92f), new Vector2(0.55f, 1), 10);
            ui.remainingTimeText = UIFactory.CreateText("RemainingTime", panel, "남은 시간 15h / 15h", 18, TextAnchor.MiddleRight, new Color(0.85f, 0.85f, 0.9f));
            ui.remainingTimeText.rectTransform.Place(new Vector2(0.5f, 0.92f), new Vector2(1, 1), 10);

            var hint = UIFactory.CreateText("Hint", panel, "행동을 끌어다 놓기 · 블록 클릭 후 X로 취소", 15, TextAnchor.MiddleLeft, new Color(0.65f, 0.66f, 0.72f));
            hint.rectTransform.Place(new Vector2(0, 0.875f), new Vector2(1, 0.92f));
            hint.rectTransform.offsetMin = new Vector2(10, 0);

            // ── 시간표 스크롤 뷰 ──
            var scrollRt = UIFactory.CreateRect("ScrollView", panel).Place(new Vector2(0, 0.2f), new Vector2(1, 0.875f));
            scrollRt.offsetMin = new Vector2(10, 4);
            scrollRt.offsetMax = new Vector2(-10, -2);
            var scroll = scrollRt.gameObject.AddComponent<ScrollRect>();
            scroll.horizontal = false;
            scroll.vertical = true;
            scroll.movementType = ScrollRect.MovementType.Clamped;
            scroll.scrollSensitivity = 30;

            var viewport = UIFactory.CreatePanel("Viewport", scrollRt, new Color(0, 0, 0, 0.15f));
            viewport.rectTransform.Stretch();
            viewport.rectTransform.offsetMax = new Vector2(-18, 0);
            viewport.gameObject.AddComponent<RectMask2D>();

            var timeline = scrollRt.gameObject.AddComponent<ScheduleTimelineView>();
            timeline.firstHour = config.timelineFirstHour;
            int hourCount = config.TimelineHourCount;
            float rowH = timeline.rowHeight;

            var content = UIFactory.CreateRect("Content", viewport.transform);
            content.anchorMin = new Vector2(0, 1);
            content.anchorMax = new Vector2(1, 1);
            content.pivot = new Vector2(0.5f, 1);
            content.offsetMin = Vector2.zero;
            content.offsetMax = Vector2.zero;
            content.sizeDelta = new Vector2(0, hourCount * rowH);

            scroll.viewport = viewport.rectTransform;
            scroll.content = content;
            scroll.verticalScrollbar = CreateVerticalScrollbar(scrollRt);
            scroll.verticalScrollbarVisibility = ScrollRect.ScrollbarVisibility.Permanent;

            // 1시간 줄
            var rowsRoot = UIFactory.CreateRect("Rows", content).Stretch();
            var rows = new List<ScheduleHourRowView>();
            for (int i = 0; i < hourCount; i++)
            {
                int hour = config.timelineFirstHour + i;
                var row = UIFactory.CreatePanel($"Hour{hour:00}", rowsRoot, new Color(0.24f, 0.25f, 0.3f));
                SetTopRow(row.rectTransform, 0, 0, i * rowH + 1, rowH - 2);
                var view = row.gameObject.AddComponent<ScheduleHourRowView>();
                view.hour = hour;
                view.background = row;
                view.hourLabel = UIFactory.CreateText("HourLabel", row.transform, GameConfig.FormatHour(hour), 18, TextAnchor.MiddleCenter);
                view.hourLabel.rectTransform.Place(new Vector2(0, 0), new Vector2(0, 1));
                view.hourLabel.rectTransform.offsetMax = new Vector2(timeline.blockLeftInset - 6, 0);
                view.note = UIFactory.CreateText("Note", row.transform, "", 16, TextAnchor.MiddleLeft, new Color(0.5f, 0.5f, 0.55f));
                view.note.rectTransform.Stretch();
                view.note.rectTransform.offsetMin = new Vector2(timeline.blockLeftInset + 10, 0);
                rows.Add(view);
            }
            timeline.rows = rows.ToArray();

            // 블록 층
            var layer = UIFactory.CreateRect("BlockLayer", content).Stretch();
            timeline.blockLayer = layer;

            timeline.blockTemplate = CreateBlockTemplate(layer);

            var preview = UIFactory.CreatePanel("DropPreview", layer, timeline.validColor);
            preview.raycastTarget = false;
            timeline.dropPreview = preview;
            timeline.dropPreviewLabel = UIFactory.CreateText("Label", preview.transform, "", 18, TextAnchor.MiddleCenter);
            timeline.dropPreviewLabel.rectTransform.Stretch(4);
            preview.gameObject.SetActive(false);

            var now = UIFactory.CreatePanel("NowLine", layer, new Color(1f, 0.85f, 0.3f));
            now.raycastTarget = false;
            timeline.nowLine = now.rectTransform;
            now.gameObject.SetActive(false);

            timeline.scrollRect = scroll;
            timeline.content = content;
            ui.timeline = timeline;

            // ── 버튼 ──
            ui.clearButton = UIFactory.CreateButton("ClearButton", panel, "일정 비우기", 24, new Color(0.4f, 0.4f, 0.45f));
            ((RectTransform)ui.clearButton.transform).Place(new Vector2(0, 0), new Vector2(0.4f, 0.2f), 10);

            ui.startButton = UIFactory.CreateButton("StartButton", panel, "<b>하루 시작 ▶</b>", 30, new Color(0.85f, 0.35f, 0.4f));
            ((RectTransform)ui.startButton.transform).Place(new Vector2(0.4f, 0), new Vector2(1, 0.2f), 10);

            return panel;
        }

        static ScheduleBlockView CreateBlockTemplate(Transform layer)
        {
            var btn = UIFactory.CreateButton("BlockTemplate", layer, "", 20, Color.gray, out var label);
            var view = btn.gameObject.AddComponent<ScheduleBlockView>();
            view.button = btn;
            view.background = btn.image;
            label.alignment = TextAlignmentOptions.Left;
            label.rectTransform.Stretch();
            label.rectTransform.offsetMin = new Vector2(18, 4);
            label.rectTransform.offsetMax = new Vector2(-48, -4);
            view.label = label;

            // 실행 중 표시: 왼쪽 노란 막대
            var mark = UIFactory.CreatePanel("ExecutingMark", btn.transform, HighlightColor);
            mark.raycastTarget = false;
            mark.rectTransform.Place(new Vector2(0, 0), new Vector2(0, 1));
            mark.rectTransform.offsetMax = new Vector2(8, 0);
            view.executingMark = mark.gameObject;
            mark.gameObject.SetActive(false);

            // 취소(X) 버튼: 오른쪽 위
            var remove = UIFactory.CreateButton("RemoveButton", btn.transform, "<b>X</b>", 22, new Color(0.85f, 0.25f, 0.3f));
            var rrt = (RectTransform)remove.transform;
            rrt.anchorMin = rrt.anchorMax = new Vector2(1, 1);
            rrt.pivot = new Vector2(1, 1);
            rrt.anchoredPosition = new Vector2(-6, -6);
            rrt.sizeDelta = new Vector2(36, 36);
            view.removeButton = remove;
            remove.gameObject.SetActive(false);

            btn.gameObject.SetActive(false);
            return view;
        }

        /// <summary>드래그 중 포인터를 따라다니는 행동 표시. 캔버스 맨 위에 둔다.</summary>
        public static void BuildDragGhost(GameUI ui, Transform root)
        {
            var ghost = UIFactory.CreatePanel("DragGhost", root, new Color(1, 1, 1, 0.9f));
            ghost.raycastTarget = false;
            var rt = ghost.rectTransform;
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = new Vector2(240, 60);
            var group = ghost.gameObject.AddComponent<CanvasGroup>();
            group.blocksRaycasts = false;
            group.interactable = false;
            ui.dragGhostImage = ghost;
            ui.dragGhostLabel = UIFactory.CreateText("Label", rt, "", 20, TextAnchor.MiddleCenter);
            ui.dragGhostLabel.rectTransform.Stretch(4);
            ghost.gameObject.SetActive(false);
        }

        /// <summary>
        /// 마우스를 따라다니는 설명 팝업. 에디터에서는 프리팹(ActionTooltipView.PrefabPath)이 있으면 그것으로 만들고, 없으면 기본 모양으로 만든다.
        /// </summary>
        public static ActionTooltipView BuildActionTooltip(GameUI ui, Transform root)
        {
#if UNITY_EDITOR
            var prefab = Application.isPlaying ? null : UnityEditor.AssetDatabase.LoadAssetAtPath<ActionTooltipView>(ActionTooltipView.PrefabPath);
            if (prefab != null)
            {
                ui.actionTooltip = (ActionTooltipView)UnityEditor.PrefabUtility.InstantiatePrefab(prefab, root);
                return ui.actionTooltip;
            }
#endif
            var box = UIFactory.CreatePanel("ActionTooltip", root, new Color(0.09f, 0.10f, 0.15f, 0.97f));
            box.raycastTarget = false;
            var rt = box.rectTransform;
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0, 1);
            rt.sizeDelta = new Vector2(320, 120);
            var border = box.gameObject.AddComponent<Outline>();
            border.effectColor = new Color(0.75f, 0.82f, 1f);
            border.effectDistance = new Vector2(2, 2);
            var group = box.gameObject.AddComponent<CanvasGroup>();
            group.blocksRaycasts = false;
            group.interactable = false;
            var layout = box.gameObject.AddComponent<VerticalLayoutGroup>();
            layout.padding = new RectOffset(14, 14, 12, 12);
            layout.spacing = 6;
            layout.childControlWidth = layout.childControlHeight = true;
            layout.childForceExpandWidth = true;
            layout.childForceExpandHeight = false;
            box.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            var view = box.gameObject.AddComponent<ActionTooltipView>();
            view.titleText = UIFactory.CreateText("Title", rt, "<b>행동 이름</b>", 22, TextAnchor.UpperLeft);
            view.bodyText = UIFactory.CreateText("Body", rt, "행동 설명", 17, TextAnchor.UpperLeft, new Color(0.85f, 0.85f, 0.9f));
            view.effectText = UIFactory.CreateText("Effects", rt, "스탯 변화", 17, TextAnchor.UpperLeft);
            view.conditionText = UIFactory.CreateText("Condition", rt, "해금 조건", 16, TextAnchor.UpperLeft);
            foreach (var t in new[] { view.titleText, view.bodyText, view.effectText, view.conditionText }) t.raycastTarget = false;
            box.gameObject.SetActive(false);
            ui.actionTooltip = view;
            return view;
        }

        /// <summary>상단 바의 날짜(D-day) 글자를 눌러 달력을 열 수 있게 버튼을 붙인다.</summary>
        public static Button AddCalendarButton(GameUI ui)
        {
            if (ui.dayText == null) return null;
            var go = ui.dayText.gameObject;
            var button = go.GetComponent<Button>();
            if (button == null) button = go.AddComponent<Button>();
            button.targetGraphic = ui.dayText;
            ui.dayText.raycastTarget = true;
            var colors = button.colors;
            colors.highlightedColor = new Color(1f, 0.92f, 0.6f);
            button.colors = colors;
            ui.calendarButton = button;
            return button;
        }

        /// <summary>
        /// 달력 팝업 (12월 한 달).
        /// CalendarPanel ─ Box/(Title, CloseButton, Weekdays/(일~토), Grid/(Day_01 ~ Day_31), Detail)
        /// </summary>
        public static RectTransform BuildCalendar(GameUI ui, Transform root, GameConfig config)
        {
            var dim = UIFactory.CreatePanel("CalendarPanel", root, new Color(0, 0, 0, 0.6f));
            dim.rectTransform.Stretch();
            var view = dim.gameObject.AddComponent<CalendarView>();

            var box = UIFactory.CreatePanel("Box", dim.transform, PanelColor).rectTransform;
            box.Place(new Vector2(0.2f, 0.06f), new Vector2(0.8f, 0.94f));

            view.titleText = UIFactory.CreateText("Title", box, "<b>2026년 12월</b>", 30, TextAnchor.MiddleLeft);
            view.titleText.rectTransform.Place(new Vector2(0, 0.91f), new Vector2(0.85f, 1), 14);

            view.closeButton = UIFactory.CreateButton("CloseButton", box, "닫기", 22, new Color(0.4f, 0.4f, 0.46f));
            ((RectTransform)view.closeButton.transform).Place(new Vector2(0.86f, 0.92f), new Vector2(1, 0.99f), 8);

            string[] weekdays = { "일", "월", "화", "수", "목", "금", "토" };
            var weekRow = UIFactory.CreateRect("Weekdays", box).Place(new Vector2(0, 0.86f), new Vector2(1, 0.91f), 8);
            for (int i = 0; i < 7; i++)
            {
                var color = i == 0 ? new Color(1f, 0.6f, 0.6f) : i == 6 ? new Color(0.6f, 0.75f, 1f) : new Color(0.8f, 0.8f, 0.85f);
                var t = UIFactory.CreateText("Weekday_" + i, weekRow, weekdays[i], 18, TextAnchor.MiddleCenter, color);
                t.rectTransform.Place(new Vector2(i / 7f, 0), new Vector2((i + 1) / 7f, 1));
            }

            var grid = UIFactory.CreateRect("Grid", box).Place(new Vector2(0, 0.3f), new Vector2(1, 0.86f), 8);
            int offset = (int)config.GetDate(1).DayOfWeek;
            int rows = Mathf.CeilToInt((offset + config.totalDays) / 7f);
            var cells = new List<CalendarDayCellView>();
            for (int day = 1; day <= config.totalDays; day++)
            {
                int index = offset + day - 1;
                int col = index % 7;
                int row = index / 7;
                var cellBg = UIFactory.CreatePanel($"Day_{day:00}", grid, new Color(0.22f, 0.23f, 0.29f));
                cellBg.rectTransform.Place(new Vector2(col / 7f, 1f - (row + 1) / (float)rows), new Vector2((col + 1) / 7f, 1f - row / (float)rows), 3);
                var cell = cellBg.gameObject.AddComponent<CalendarDayCellView>();
                cell.day = day;
                cell.background = cellBg;
                cell.button = cellBg.gameObject.AddComponent<Button>();
                cell.button.targetGraphic = cellBg;

                var selected = UIFactory.CreatePanel("SelectedMark", cellBg.transform, new Color(1f, 0.85f, 0.4f, 0.25f));
                selected.rectTransform.Stretch();
                selected.raycastTarget = false;
                selected.gameObject.SetActive(false);
                cell.selectedMark = selected.gameObject;

                var today = UIFactory.CreatePanel("TodayMark", cellBg.transform, new Color(1f, 0.85f, 0.4f));
                today.rectTransform.anchorMin = new Vector2(0, 0);
                today.rectTransform.anchorMax = new Vector2(1, 0);
                today.rectTransform.offsetMin = Vector2.zero;
                today.rectTransform.offsetMax = new Vector2(0, 5);
                today.raycastTarget = false;
                today.gameObject.SetActive(false);
                cell.todayMark = today.gameObject;

                var dayColor = col == 0 ? new Color(1f, 0.6f, 0.6f) : col == 6 ? new Color(0.6f, 0.75f, 1f) : Color.white;
                cell.dayLabel = UIFactory.CreateText("DayLabel", cellBg.transform, day.ToString(), 18, TextAnchor.UpperLeft, dayColor);
                cell.dayLabel.rectTransform.Stretch(6);
                cell.dayLabel.raycastTarget = false;
                cell.eventLabel = UIFactory.CreateText("EventLabel", cellBg.transform, "", 15, TextAnchor.LowerRight);
                cell.eventLabel.rectTransform.Stretch(6);
                cell.eventLabel.raycastTarget = false;
                cells.Add(cell);
            }
            view.cells = cells.ToArray();

            var detailBg = UIFactory.CreatePanel("Detail", box, new Color(0.13f, 0.14f, 0.18f)).rectTransform;
            detailBg.Place(new Vector2(0, 0), new Vector2(1, 0.3f), 10);
            view.detailText = UIFactory.CreateText("Text", detailBg, "", 18, TextAnchor.UpperLeft, new Color(0.9f, 0.9f, 0.93f));
            view.detailText.rectTransform.Stretch(12);

            dim.gameObject.SetActive(false);
            ui.calendar = view;
            return dim.rectTransform;
        }

        /// <summary>
        /// 이벤트 알림 창. GameUI 의 알림 창 프리팹이 있고 최신 구성이면 그 프리팹으로, 아니면 기본 도형으로 만든다.
        /// </summary>
        public static RectTransform BuildEventPopup(GameUI ui, Transform root)
        {
            var prefab = ui.eventPopupPrefab;
            if (prefab != null && prefab.layoutVersion >= EventPopupView.CurrentLayoutVersion)
            {
                EventPopupView view;
#if UNITY_EDITOR
                if (!Application.isPlaying)
                    view = (EventPopupView)UnityEditor.PrefabUtility.InstantiatePrefab(prefab, root);
                else
#endif
                    view = Object.Instantiate(prefab, root);
                view.name = "EventPopup";
                view.gameObject.SetActive(false);
                ui.eventPopup = view;
                return (RectTransform)view.transform;
            }
            return BuildDefaultEventPopup(ui, root);
        }

        /// <summary>
        /// 기본 도형 알림 창 (프리팹의 원본).
        /// EventPopup ─ Box/(ColorBar, Title, Subtitle, Body, ConfirmButton, Choices)
        /// </summary>
        public static RectTransform BuildDefaultEventPopup(GameUI ui, Transform root)
        {
            var dim = UIFactory.CreatePanel("EventPopup", root, new Color(0, 0, 0, 0.55f));
            dim.rectTransform.Stretch();
            var view = dim.gameObject.AddComponent<EventPopupView>();

            // 화면 가운데 창 (가로 24%, 세로 31.2%)
            var box = UIFactory.CreatePanel("Box", dim.transform, PanelColor).rectTransform;
            box.Place(new Vector2(0.38f, 0.344f), new Vector2(0.62f, 0.656f));
            box.anchoredPosition += new Vector2(0, 150); // 화면 가운데보다 150px 위

            view.colorBar = UIFactory.CreatePanel("ColorBar", box, new Color(0.8f, 0.45f, 0.7f));
            view.colorBar.rectTransform.Place(new Vector2(0, 0.97f), new Vector2(1, 1));

            view.subtitleText = UIFactory.CreateText("Subtitle", box, "필수 이벤트 · 12월 11일 (금)", 12, TextAnchor.LowerLeft, new Color(0.75f, 0.77f, 0.85f));
            view.subtitleText.rectTransform.Place(new Vector2(0, 0.85f), new Vector2(1, 0.95f), 10);
            view.titleText = UIFactory.CreateText("Title", box, "<b>이벤트</b>", 19, TextAnchor.UpperLeft);
            view.titleText.rectTransform.Place(new Vector2(0, 0.73f), new Vector2(1, 0.86f), 10);
            view.bodyText = UIFactory.CreateText("Body", box, "", 25, TextAnchor.UpperLeft, new Color(0.9f, 0.9f, 0.93f));
            view.bodyText.rectTransform.Place(new Vector2(0, 0.19f), new Vector2(1, 0.73f), 10);
            // 본문은 25. 내용이 창보다 길면 글자를 줄여서 창 안에 맞춘다 (최소 12)
            view.bodyText.enableAutoSizing = true;
            view.bodyText.fontSizeMin = 12;
            view.bodyText.fontSizeMax = 25;

            view.confirmButton = UIFactory.CreateButton("ConfirmButton", box, "확인", 15, new Color(0.35f, 0.55f, 0.85f), out var label);
            ((RectTransform)view.confirmButton.transform).Place(new Vector2(0.3f, 0.04f), new Vector2(0.7f, 0.16f));
            view.confirmLabel = label;

            AddEventPopupChoices(view);
            view.layoutVersion = EventPopupView.CurrentLayoutVersion;
            dim.gameObject.SetActive(false);
            ui.eventPopup = view;
            return dim.rectTransform;
        }

        /// <summary>
        /// 알림 창의 선택 버튼 두 개 (받기 / 거절). Box/Choices/(AcceptButton, DeclineButton). 평소에는 꺼져 있다.
        /// 만든 오브젝트를 반환한다 (Box 가 없으면 null).
        /// </summary>
        public static GameObject AddEventPopupChoices(EventPopupView view)
        {
            var box = view.transform.Find("Box") as RectTransform;
            if (box == null) return null;

            var group = UIFactory.CreateRect("Choices", box);
            group.Place(new Vector2(0.05f, 0.04f), new Vector2(0.95f, 0.16f));

            view.declineButton = UIFactory.CreateButton("DeclineButton", group, "거절한다", 15, new Color(0.45f, 0.45f, 0.52f), out var declineLabel);
            ((RectTransform)view.declineButton.transform).Place(new Vector2(0, 0), new Vector2(0.47f, 1));
            view.declineLabel = declineLabel;

            view.acceptButton = UIFactory.CreateButton("AcceptButton", group, "받아들인다", 15, new Color(0.35f, 0.55f, 0.85f), out var acceptLabel);
            ((RectTransform)view.acceptButton.transform).Place(new Vector2(0.53f, 0), new Vector2(1, 1));
            view.acceptLabel = acceptLabel;

            group.gameObject.SetActive(false);
            view.choiceGroup = group.gameObject;
            return group.gameObject;
        }

        static void BuildLogPanel(GameUI ui, Transform root)
        {
            var panel = UIFactory.CreatePanel("LogPanel", root, new Color(0.08f, 0.09f, 0.11f)).rectTransform;
            panel.Place(new Vector2(0, 0), new Vector2(1, 0.245f), 8);
            panel.gameObject.AddComponent<RectMask2D>();

            // 아래 정렬 + Overflow: 최신 로그가 항상 아래에 보이고, 넘치는 윗줄은 마스크로 잘린다.
            ui.logText = UIFactory.CreateText("Log", panel, "", 19, TextAnchor.LowerLeft, new Color(0.88f, 0.88f, 0.9f));
            ui.logText.rectTransform.Stretch(14);
            ui.logText.overflowMode = TextOverflowModes.Overflow; // 넘치는 윗줄은 RectMask2D 로 잘린다
            ui.logText.lineSpacing = 10f;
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

            view.summary = UIFactory.CreateText("Summary", box, "", 18, TextAnchor.UpperCenter, new Color(0.85f, 0.85f, 0.85f));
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
                case StatType.DevSkill: return new Color(0.35f, 0.6f, 0.95f);
                case StatType.Portfolio: return new Color(0.3f, 0.78f, 0.85f);
                case StatType.Documents: return new Color(0.7f, 0.7f, 0.95f);
                case StatType.Knowledge: return new Color(0.5f, 0.45f, 0.95f);
                case StatType.SelfEsteem: return new Color(0.95f, 0.55f, 0.65f);
                case StatType.Bond: return new Color(0.95f, 0.75f, 0.45f);
                default: return Color.white;
            }
        }
    }
}
