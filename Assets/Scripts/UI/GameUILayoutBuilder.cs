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
    ///  ├─ TopBar ─ Day, Stats/(상태 스탯 5개: 우울, 의욕, 포만, 체력, 재력)
    ///  ├─ ActionPanel ─ Header, Tabs, ScrollView/Viewport/Content/Section_*(카테고리별 행동 버튼)
    ///  ├─ CharacterPanel ─ Name, CharacterHolder/Character, Mood, Stats(역량 4개 + 마음 2개), Info,
    ///  │                   Phone(휴대폰: 시각 + 최신 알림)
    ///  ├─ SchedulePanel ─ Header, RemainingTime, Hint, ScrollView(시간표 08~24시), ClearButton, StartButton
    ///  ├─ LogPanel ─ Log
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
            BuildEndingPanel(ui, root);
            BuildDragGhost(ui, root);
        }

        static Transform SetParentAndReturn(this Transform child, Transform parent)
        {
            child.SetParent(parent, false);
            return child;
        }

        /// <summary>상단 바: 날짜(D-day) + 상태 스탯 5개 (우울, 의욕, 포만, 체력, 재력).</summary>
        public static RectTransform BuildTopBar(GameUI ui, Transform root)
        {
            var bar = UIFactory.CreatePanel("TopBar", root, PanelColor).rectTransform;
            bar.Place(new Vector2(0, 0.885f), new Vector2(1, 1), 8);

            ui.dayText = UIFactory.CreateText("Day", bar, "<b>12월 1일</b>\nD-30", 28, TextAnchor.MiddleCenter);
            ui.dayText.rectTransform.Place(new Vector2(0, 0), new Vector2(0.16f, 1), 6);

            var stats = UIFactory.CreateRect("Stats", bar).Place(new Vector2(0.16f, 0), new Vector2(1, 1), 6);
            var all = new List<StatType>();
            foreach (var t in StatTypeExtensions.All)
                if (t.Group() == StatGroup.State) all.Add(t);
            for (int i = 0; i < all.Count; i++)
            {
                var t = all[i];
                var cell = UIFactory.CreateRect(t.ToString(), stats)
                    .Place(new Vector2(i / (float)all.Count, 0), new Vector2((i + 1) / (float)all.Count, 1), 8);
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
            panel.Place(new Vector2(0, 0.245f), new Vector2(0.5f, 0.88f), 8);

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
                    CreateActionButton(section.buttonContainer, a);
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
            gridLayout.cellSize = new Vector2(284, 104);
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

        /// <summary>
        /// 주인공 패널 (위에서부터):
        ///  이름 / 캐릭터(임시 도형) + 기분 / 스탯(역량 4개 + 마음 2개) / 행동 설명 / 아래 1/3 은 휴대폰 화면.
        /// </summary>
        public static RectTransform BuildCharacterPanel(GameUI ui, Transform root)
        {
            var panel = UIFactory.CreatePanel("CharacterPanel", root, PanelColor).rectTransform;
            panel.Place(new Vector2(0.5f, 0.245f), new Vector2(0.72f, 0.88f), 8);

            var nameText = UIFactory.CreateText("Name", panel, "<b>주인공</b>  <size=16>게임 개발자 지망 취준생</size>", 24, TextAnchor.MiddleCenter);
            nameText.rectTransform.Place(new Vector2(0, 0.925f), new Vector2(1, 1), 4);

            // 임시 캐릭터: 사각형 + 눈 두 개. Character 의 Image 에 스프라이트를 넣으면 된다.
            var holder = UIFactory.CreateRect("CharacterHolder", panel).Place(new Vector2(0.04f, 0.745f), new Vector2(0.42f, 0.925f), 4);
            ui.characterImage = UIFactory.CreatePanel("Character", holder, new Color(1f, 0.85f, 0.45f));
            var aspect = ui.characterImage.gameObject.AddComponent<AspectRatioFitter>();
            aspect.aspectMode = AspectRatioFitter.AspectMode.FitInParent;
            aspect.aspectRatio = 1f;
            UIFactory.CreatePanel("EyeL", ui.characterImage.transform, Color.black).rectTransform.Place(new Vector2(0.25f, 0.55f), new Vector2(0.35f, 0.7f));
            UIFactory.CreatePanel("EyeR", ui.characterImage.transform, Color.black).rectTransform.Place(new Vector2(0.65f, 0.55f), new Vector2(0.75f, 0.7f));

            ui.moodText = UIFactory.CreateText("Mood", panel, "씩씩함", 22, TextAnchor.MiddleLeft);
            ui.moodText.rectTransform.Place(new Vector2(0.45f, 0.745f), new Vector2(1, 0.925f), 6);

            BuildCharacterStats(panel);

            ui.infoText = UIFactory.CreateText("Info", panel, "", 15, TextAnchor.UpperLeft, new Color(0.85f, 0.85f, 0.9f));
            ui.infoText.rectTransform.Place(new Vector2(0, 0.338f), new Vector2(1, 0.44f), 6);

            ui.phoneView = BuildPhone(panel);
            return panel;
        }

        /// <summary>
        /// 주인공 패널의 스탯 표: 분류 제목(역량, 마음) + 한 줄에 스탯 하나 (이름 | 막대 | 값).
        /// Stats ─ Header_Ability, DevSkill, Portfolio, Documents, Knowledge, Header_Mind, SelfEsteem, Bond
        /// </summary>
        static void BuildCharacterStats(Transform panel)
        {
            var box = UIFactory.CreatePanel("Stats", panel, new Color(0.13f, 0.14f, 0.18f)).rectTransform;
            box.Place(new Vector2(0.03f, 0.445f), new Vector2(0.97f, 0.74f));

            const float headerUnits = 0.8f;
            var groups = new[] { StatGroup.Ability, StatGroup.Mind };
            float totalUnits = 0;
            foreach (var g in groups)
            {
                totalUnits += headerUnits;
                foreach (var t in StatTypeExtensions.All)
                    if (t.Group() == g) totalUnits += 1;
            }

            float y = 1f; // 위에서부터 채운다
            RectTransform Row(string rowName, float units)
            {
                float h = units / totalUnits;
                var rt = UIFactory.CreateRect(rowName, box).Place(new Vector2(0, y - h), new Vector2(1, y));
                rt.offsetMin = new Vector2(10, rt.offsetMin.y);
                rt.offsetMax = new Vector2(-10, rt.offsetMax.y);
                y -= h;
                return rt;
            }

            foreach (var g in groups)
            {
                var header = Row("Header_" + g, headerUnits);
                var headerText = UIFactory.CreateText("Label", header, $"<b>{g.DisplayName()}</b>", 15, TextAnchor.LowerLeft, GroupColor(g));
                headerText.rectTransform.Stretch();

                foreach (var t in StatTypeExtensions.All)
                {
                    if (t.Group() != g) continue;
                    var row = Row(t.ToString(), 1);
                    var view = row.gameObject.AddComponent<StatView>();
                    view.stat = t;

                    view.label = UIFactory.CreateText("Label", row, t.DisplayName(), 16, TextAnchor.MiddleLeft);
                    view.label.rectTransform.Place(new Vector2(0, 0), new Vector2(0.46f, 1));

                    var back = UIFactory.CreatePanel("BarBack", row, new Color(0.08f, 0.08f, 0.1f)).rectTransform;
                    back.Place(new Vector2(0.47f, 0.28f), new Vector2(0.8f, 0.72f));
                    view.fill = UIFactory.CreatePanel("BarFill", back, StatColor(t)).rectTransform;
                    view.fill.Place(Vector2.zero, new Vector2(0.5f, 1));

                    view.valueText = UIFactory.CreateText("Value", row, "0", 16, TextAnchor.MiddleRight);
                    view.valueText.rectTransform.Place(new Vector2(0.8f, 0), new Vector2(1, 1));
                }
            }
        }

        static Color GroupColor(StatGroup g)
        {
            switch (g)
            {
                case StatGroup.Ability: return new Color(0.55f, 0.75f, 1f);
                case StatGroup.Mind: return new Color(1f, 0.7f, 0.75f);
                default: return Color.white;
            }
        }

        /// <summary>휴대폰 윗부분: 상태 표시줄(시각, 날짜) + 최신 알림 카드.</summary>
        static PhoneView BuildPhone(Transform panel)
        {
            var body = UIFactory.CreatePanel("Phone", panel, new Color(0.05f, 0.05f, 0.06f));
            body.rectTransform.Place(new Vector2(0.06f, 0), new Vector2(0.94f, 1f / 3f));
            body.rectTransform.offsetMax = new Vector2(body.rectTransform.offsetMax.x, -4);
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
            view.clockText = UIFactory.CreateText("Clock", status, "09:00", 20);
            view.clockText.fontStyle = FontStyle.Bold;
            view.clockText.rectTransform.Place(new Vector2(0, 0), new Vector2(0.3f, 1));
            view.dateText = UIFactory.CreateText("Date", status, "12월 1일 (화)", 15, TextAnchor.MiddleCenter, new Color(0.8f, 0.82f, 0.9f));
            view.dateText.rectTransform.Place(new Vector2(0.25f, 0), new Vector2(0.75f, 1));
            view.statusIconsText = UIFactory.CreateText("StatusIcons", status, "LTE ▮▮▮ 87%", 14, TextAnchor.MiddleRight, new Color(0.8f, 0.82f, 0.9f));
            view.statusIconsText.rectTransform.Place(new Vector2(0.7f, 0), new Vector2(1, 1));

            // 알림 카드
            var card = UIFactory.CreatePanel("NotificationCard", screen, new Color(0.95f, 0.95f, 0.97f)).rectTransform;
            card.Stretch();
            card.offsetMin = new Vector2(8, 8);
            card.offsetMax = new Vector2(-8, -36);
            view.notificationCard = card;

            var dark = new Color(0.15f, 0.15f, 0.18f);
            var gray = new Color(0.45f, 0.45f, 0.5f);

            view.appIcon = UIFactory.CreatePanel("AppIcon", card, PhoneApps.MessageColor);
            SetTopLeft(view.appIcon.rectTransform, 10, 8, 26, 26);

            view.appNameText = UIFactory.CreateText("AppName", card, "메시지", 15, TextAnchor.MiddleLeft, gray);
            SetTopRow(view.appNameText.rectTransform, 44, 90, 8, 26);
            view.timeText = UIFactory.CreateText("Time", card, "09:00", 14, TextAnchor.MiddleRight, gray);
            SetTopRow(view.timeText.rectTransform, 44, 10, 8, 26);

            view.titleText = UIFactory.CreateText("Title", card, "<b>엄마</b>", 19, TextAnchor.UpperLeft, dark);
            SetTopRow(view.titleText.rectTransform, 12, 10, 38, 26);
            view.bodyText = UIFactory.CreateText("Body", card, "알림 내용", 17, TextAnchor.UpperLeft, dark);
            view.bodyText.rectTransform.Stretch();
            view.bodyText.rectTransform.offsetMin = new Vector2(12, 6);
            view.bodyText.rectTransform.offsetMax = new Vector2(-10, -64);

            var empty = UIFactory.CreateText("EmptyState", screen, "새 알림이 없습니다", 17, TextAnchor.MiddleCenter, new Color(0.6f, 0.62f, 0.7f));
            empty.rectTransform.Stretch();
            empty.rectTransform.offsetMax = new Vector2(0, -32);
            empty.gameObject.SetActive(false);
            view.emptyState = empty.gameObject;
            return view;
        }

        /// <summary>부모의 왼쪽 위 기준으로 (x, y) 위치에 w×h 크기로 배치.</summary>
        static void SetTopLeft(RectTransform rt, float x, float y, float w, float h)
        {
            rt.anchorMin = rt.anchorMax = new Vector2(0, 1);
            rt.pivot = new Vector2(0, 1);
            rt.anchoredPosition = new Vector2(x, -y);
            rt.sizeDelta = new Vector2(w, h);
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
            label.alignment = TextAnchor.MiddleLeft;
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
