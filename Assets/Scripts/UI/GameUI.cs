using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace DepressionDefense
{
    /// <summary>
    /// 메인 화면 컨트롤러. 씬에 배치된 UI 오브젝트들을 참조해서 게임 상태를 표시한다.
    /// - 씬 구성 메뉴(Tools > 취준생 우울증 디펜스 > 씬 구성하기)로 기본 UI 를 씬에 만들어 둘 수 있다.
    /// - 참조가 비어 있으면(씬에 UI 가 없으면) 실행 시 기본 레이아웃을 코드로 생성한다.
    /// - 예전 구성의 패널(4칸 일정, 휴대폰 없는 주인공 패널)은 실행 시 새 구성으로 바꿔서 보여준다.
    /// 각 요소의 이미지는 자유롭게 스프라이트로 바꾸거나 프리팹으로 만들어도 된다.
    /// </summary>
    [DefaultExecutionOrder(100)]
    public class GameUI : MonoBehaviour, IActionDragReceiver
    {
        [Header("상단")]
        [Tooltip("날짜와 D-day. 스탯 표시(StatView)는 GameCanvas 아래 어디에 있든 자동으로 찾아 연결한다.")]
        [SerializeField] internal TMP_Text dayText;

        [Header("행동")]
        [Tooltip("ActionButtonView 들을 찾을 최상위 부모 (스크롤 뷰의 Content). 자식 버튼은 actionId 로 행동 데이터와 연결된다.")]
        [SerializeField] internal Transform actionButtonContainer;
        [SerializeField] internal ScrollRect actionScrollRect;
        [Tooltip("카테고리별 묶음. 씬에 버튼이 없는 행동은 같은 카테고리 묶음에 자동으로 추가된다.")]
        [SerializeField] internal ActionCategorySectionView[] categorySections;
        [SerializeField] internal ActionCategoryTabView[] categoryTabs;
        [Tooltip("(선택) 씬에 버튼이 없는 행동을 자동으로 만들 때 쓸 버튼 프리팹. 비워두면 기본 도형 버튼을 만든다.")]
        [SerializeField] internal ActionButtonView actionButtonPrefab;

        [Header("주인공")]
        [Tooltip("방 안의 주인공 (행동에 따라 모습이 바뀐다)")]
        [SerializeField] internal RoomCharacterView roomCharacter;
        [SerializeField] internal Image characterImage;
        [Tooltip("우울도가 오를수록 캐릭터 이미지를 어둡게 칠한다.")]
        [SerializeField] internal bool tintCharacterByDepression = true;
        [SerializeField] internal Color characterBrightColor = new Color(1f, 0.85f, 0.45f);
        [SerializeField] internal Color characterDarkColor = new Color(0.22f, 0.22f, 0.38f);
        [SerializeField] internal TMP_Text moodText;
        [Tooltip("주인공 패널 아래의 휴대폰 (현재 시각 + 최신 알림)")]
        [SerializeField] internal PhoneView phoneView;

        [Header("일정 (시간표)")]
        [SerializeField] internal ScheduleTimelineView timeline;
        [SerializeField] internal TMP_Text remainingTimeText;
        [SerializeField] internal Button startButton;
        [SerializeField] internal Button clearButton;

        [Header("드래그")]
        [Tooltip("행동을 끄는 동안 포인터를 따라다니는 표시")]
        [SerializeField] internal Image dragGhostImage;
        [SerializeField] internal TMP_Text dragGhostLabel;

        [Header("설명 팝업")]
        [Tooltip("행동 버튼에 마우스를 올리면 마우스 옆에 나타나는 작은 팝업 (프리팹: Assets/Prefabs/UI/ActionTooltip)")]
        [SerializeField] internal ActionTooltipView actionTooltip;

        [Header("로그")]
        [SerializeField] internal TMP_Text logText;
        [SerializeField] internal int maxLogLines = 40;

        [Header("이벤트 / 달력")]
        [Tooltip("이벤트 알림 창")]
        [SerializeField] internal EventPopupView eventPopup;
        [Tooltip("알림 창 프리팹 (Assets/Prefabs/UI/EventPopup.prefab). UI 를 다시 만들 때 이 프리팹으로 만든다. 비워두면 기본 도형으로 만든다.")]
        [SerializeField] internal EventPopupView eventPopupPrefab;
        [Tooltip("12월 달력 팝업")]
        [SerializeField] internal CalendarView calendar;
        [Tooltip("누르면 달력이 열리는 버튼 (기본: 상단 바의 날짜 글자)")]
        [SerializeField] internal Button calendarButton;

        [Header("엔딩")]
        [SerializeField] internal EndingPanelView endingPanel;

        [Header("폰트")]
        [Tooltip("TextMeshPro 한글 폰트 에셋 (예: Noto Sans KR SDF). 비워두면 Resources/DepressionDefense/Fonts/KoreanFont SDF " +
                 "(맑은 고딕 동적 폰트)를 쓴다. 폰트가 없거나 TMP 기본 폰트(LiberationSans)인 글자에만 적용된다.")]
        [SerializeField] internal TMP_FontAsset koreanFont;

        GameManager _gm;
        StatView[] _statViews = new StatView[0];
        bool _resetStatViews = true;
        readonly List<ActionButtonView> _actionButtons = new List<ActionButtonView>();
        readonly List<string> _logLines = new List<string>();
        readonly List<RaycastResult> _raycastResults = new List<RaycastResult>();

        ScheduleBlockView _selectedBlock;
        ActionData _dragAction;
        int _lastPlanningDay = -1;

        /// <summary>씬에 UI 가 만들어져 있는지 (핵심 참조가 연결되어 있는지).</summary>
        public bool HasLayout => startButton != null && logText != null;

        Transform CanvasRoot
        {
            get
            {
                var canvas = GetComponent<Canvas>();
                if (canvas == null) canvas = GetComponentInChildren<Canvas>(true);
                return canvas != null ? canvas.transform : transform;
            }
        }

        void Awake()
        {
            _gm = GameManager.Instance != null ? GameManager.Instance : FindAnyObjectByType<GameManager>();
            if (_gm == null || _gm.Database == null)
            {
                Debug.LogError("[DepressionDefense] GameManager 를 찾을 수 없어 GameUI 를 비활성화합니다.", this);
                enabled = false;
                return;
            }

            UIFactory.EnsureCamera(GameUILayoutBuilder.BgColor);
            UIFactory.EnsureEventSystem();
            if (!HasLayout)
                GameUILayoutBuilder.Build(this, _gm.Database.Actions, _gm.Config);
            UpgradeOldPanels();

            ApplyKoreanFont();
            Bind();

            _gm.OnStateChanged += Refresh;
            _gm.OnLog += AppendLog;
            _gm.OnEnding += ShowEnding;
            _gm.OnNotification += ShowNotification;
            _gm.OnEventPopup += ShowEventPopup;
            _gm.OnIncomingCall += ShowIncomingCall;
            _gm.OnCallEnded += EndIncomingCall;
        }

        void OnDestroy()
        {
            if (_gm == null) return;
            _gm.OnStateChanged -= Refresh;
            _gm.OnLog -= AppendLog;
            _gm.OnEnding -= ShowEnding;
            _gm.OnNotification -= ShowNotification;
            _gm.OnEventPopup -= ShowEventPopup;
            _gm.OnIncomingCall -= ShowIncomingCall;
            _gm.OnCallEnded -= EndIncomingCall;
        }

        /// <summary>씬에 예전 구성이 남아 있으면 실행 중에만 새 구성으로 바꾼다 (씬 파일은 그대로).</summary>
        void UpgradeOldPanels()
        {
            var changes = UpgradeOutdatedParts(_gm.Config, _gm.Database.Actions, DestroyAtRuntime, null);
            if (changes.Count > 0)
                Debug.LogWarning("[DepressionDefense] 씬의 UI 가 예전 구성이라 실행 중에만 새 구성으로 바꿔 보여줍니다: " +
                                 string.Join(", ", changes) + "\n에디터에서 씬을 다시 열거나 스크립트가 다시 컴파일되면 씬에 자동으로 반영되고 저장됩니다.", this);
        }

        static void DestroyAtRuntime(GameObject go)
        {
            // Destroy 는 프레임 끝에 처리되므로, 이번 프레임의 검색에 걸리지 않게 떼어낸다.
            go.SetActive(false);
            go.transform.SetParent(null, false);
            Destroy(go);
        }

        /// <summary>
        /// 예전 구성의 UI 를 새 구성으로 바꾸고, 씬에 없는 행동 버튼을 만든다. 바뀐 항목 이름을 반환한다.
        /// 에디터(씬 자동 업데이트)와 실행 중 모두에서 쓰인다.
        /// </summary>
        /// <param name="destroy">오브젝트 삭제 방법 (에디터에서는 Undo 삭제)</param>
        /// <param name="created">새로 만든 오브젝트 알림 (에디터에서는 Undo 등록). null 가능.</param>
        public List<string> UpgradeOutdatedParts(GameConfig config, IList<ActionData> actions,
            System.Action<GameObject> destroy, System.Action<GameObject> created)
        {
            var changes = new List<string>();
            if (!HasLayout) return changes;
            var root = CanvasRoot;

            if (NeedsStatLayoutUpgrade())
            {
                ReplacePanel(root, "TopBar", () => GameUILayoutBuilder.BuildTopBar(this, root), destroy, created);
                ReplacePanel(root, "CharacterPanel", () => GameUILayoutBuilder.BuildCharacterPanel(this, root), destroy, created);
                changes.Add("상단 바(스탯 10개 + 통장 잔고)");
                changes.Add("주인공 패널");
            }
            if (timeline == null)
            {
                ReplacePanel(root, "SchedulePanel", () => GameUILayoutBuilder.BuildSchedulePanel(this, root, config), destroy, created);
                changes.Add("일정 패널(시간표)");
            }
            if (phoneView == null)
            {
                ReplacePanel(root, "CharacterPanel", () => GameUILayoutBuilder.BuildCharacterPanel(this, root), destroy, created);
                changes.Add("주인공 패널(휴대폰)");
            }
            if (roomCharacter == null)
            {
                var character = GameUILayoutBuilder.AddRoomCharacter(this);
                if (character != null)
                {
                    created?.Invoke(character);
                    changes.Add("방 안의 주인공");
                }
            }
            if (dragGhostImage == null)
            {
                GameUILayoutBuilder.BuildDragGhost(this, root);
                created?.Invoke(dragGhostImage.gameObject);
                changes.Add("드래그 표시");
            }
            if (actionTooltip == null)
            {
                created?.Invoke(GameUILayoutBuilder.BuildActionTooltip(this, root).gameObject);
                changes.Add("행동 설명 팝업");
            }
            if (calendar == null)
            {
                created?.Invoke(GameUILayoutBuilder.BuildCalendar(this, root, config).gameObject);
                changes.Add("달력");
            }
            if (eventPopup == null)
            {
                created?.Invoke(GameUILayoutBuilder.BuildEventPopup(this, root).gameObject);
                changes.Add("이벤트 알림 창");
            }
            if (eventPopup != null && eventPopup.layoutVersion < EventPopupView.CurrentLayoutVersion)
            {
                ReplacePanel(root, "EventPopup", () => GameUILayoutBuilder.BuildEventPopup(this, root), destroy, created);
                changes.Add("이벤트 알림 창(작은 크기)");
            }
            if (eventPopup != null && eventPopup.choiceGroup == null)
            {
                var choices = GameUILayoutBuilder.AddEventPopupChoices(eventPopup);
                if (choices != null)
                {
                    created?.Invoke(choices);
                    changes.Add("알림 창 선택 버튼(받기/거절)");
                }
            }
            if (phoneView != null && phoneView.incomingCallPanel == null)
            {
                var call = GameUILayoutBuilder.AddIncomingCall(phoneView);
                if (call != null)
                {
                    created?.Invoke(call);
                    changes.Add("휴대폰 전화 수신 화면");
                }
            }
            if (calendarButton == null && dayText != null)
            {
                GameUILayoutBuilder.AddCalendarButton(this);
                changes.Add("날짜 클릭으로 달력 열기");
            }

            var spawned = SpawnMissingActionButtons(actions, created);
            if (spawned.Count > 0) changes.Add("행동 버튼 " + string.Join("/", spawned));

            // 잠김 표시가 없는 행동 버튼에 기본 잠김 표시를 붙인다
            int lockMarks = 0;
            if (actionButtonContainer != null)
                foreach (var view in actionButtonContainer.GetComponentsInChildren<ActionButtonView>(true))
                {
                    if (view.lockMark != null || !view.useLockMark) continue;
                    created?.Invoke(GameUILayoutBuilder.AddLockMark(view));
                    lockMarks++;
                }
            if (lockMarks > 0) changes.Add($"행동 버튼 잠김 표시 {lockMarks}개");
            return changes;
        }

        static void ReplacePanel(Transform root, string panelName, System.Func<RectTransform> build,
            System.Action<GameObject> destroy, System.Action<GameObject> created)
        {
            var old = root.Find(panelName);
            int index = old != null ? old.GetSiblingIndex() : -1;
            if (old != null) destroy(old.gameObject);
            var panel = build();
            created?.Invoke(panel.gameObject);
            if (index >= 0) panel.SetSiblingIndex(index);
        }

        /// <summary>
        /// 행동 데이터는 있는데 씬에 버튼이 없는 행동의 버튼을 같은 카테고리 묶음에 만든다.
        /// 행동 순서(sortOrder)에 맞는 자리에 끼워 넣는다. 만든 행동 이름을 반환한다.
        /// </summary>
        List<string> SpawnMissingActionButtons(IList<ActionData> actions, System.Action<GameObject> created)
        {
            var names = new List<string>();
            if (actionButtonContainer == null || actions == null) return names;

            var existing = new List<ActionButtonView>(actionButtonContainer.GetComponentsInChildren<ActionButtonView>(true));
            var existingIds = new HashSet<string>();
            foreach (var view in existing) existingIds.Add(view.actionId);

            var orderOf = new Dictionary<string, int>();
            foreach (var a in actions) orderOf[a.id] = a.sortOrder;

            foreach (var a in actions)
            {
                if (existingIds.Contains(a.id)) continue;
                var parent = FindSectionContainer(a.category);
                if (parent == null) continue;

                var view = GameUILayoutBuilder.CreateActionButton(parent, a, actionButtonPrefab);

                // 같은 묶음 안에서 sortOrder 가 더 큰 첫 버튼 앞에 둔다
                int index = parent.childCount - 1;
                for (int i = 0; i < parent.childCount; i++)
                {
                    var other = parent.GetChild(i).GetComponent<ActionButtonView>();
                    if (other == null || other == view) continue;
                    if (orderOf.TryGetValue(other.actionId, out int o) && o > a.sortOrder)
                    {
                        index = i;
                        break;
                    }
                }
                view.transform.SetSiblingIndex(index);

                created?.Invoke(view.gameObject);
                existingIds.Add(a.id);
                names.Add(a.displayName);
            }
            return names;
        }

        /// <summary>
        /// 스탯 표시가 예전 구성인지: 11가지 중 빠진 스탯이 있거나, 주인공 패널 안에 스탯이 있으면 (이전 버전) 새로 만든다.
        /// </summary>
        public bool NeedsStatLayoutUpgrade()
        {
            var shown = new HashSet<StatType>();
            var character = CanvasRoot.Find("CharacterPanel");
            foreach (var v in GetComponentsInChildren<StatView>(true))
            {
                if (character != null && v.transform.IsChildOf(character)) return true;
                shown.Add(v.stat);
            }
            foreach (var t in StatTypeExtensions.All)
                if (!shown.Contains(t)) return true;
            return false;
        }

        /// <summary>
        /// 폰트가 없거나 TMP 기본 폰트(한글 없음)인 글자에 한글 폰트를 넣는다.
        /// 직접 다른 폰트 에셋을 넣은 글자는 그대로 둔다.
        /// </summary>
        void ApplyKoreanFont()
        {
            var target = koreanFont != null ? koreanFont : KoreanFont.Asset;
            if (target == null) return;
            foreach (var t in GetComponentsInChildren<TMP_Text>(true))
                if (t.font == null || t.font.name.StartsWith("LiberationSans")) t.font = target;
        }

        // ───────────────────────── Bind ─────────────────────────

        void Bind()
        {
            var db = _gm.Database;
            _statViews = GetComponentsInChildren<StatView>(true);

            // 행동 버튼: 씬에 있는 버튼을 연결한다 (버튼이 없는 행동은 UpgradeOutdatedParts 에서 미리 만든다)
            _actionButtons.Clear();
            if (actionButtonContainer != null)
                _actionButtons.AddRange(actionButtonContainer.GetComponentsInChildren<ActionButtonView>(true));


            foreach (var view in _actionButtons)
            {
                var action = db.Actions.Find(a => a.id == view.actionId);
                view.Bind(action, a => _gm.PlaceAtFirstFit(a), ShowActionTooltip, HideTooltip, this);
            }

            // 카테고리 묶음 제목 (행동 개수)
            if (categorySections != null)
                foreach (var section in categorySections)
                    if (section != null) section.Refresh(db.Actions.FindAll(a => a.category == section.category).Count);

            // 카테고리 탭
            if (categoryTabs != null)
            {
                foreach (var tab in categoryTabs)
                {
                    if (tab == null || tab.button == null) continue;
                    var t = tab;
                    tab.button.onClick.AddListener(() => SelectTab(t));
                }
                var first = System.Array.Find(categoryTabs, t => t != null && t.showAll)
                            ?? System.Array.Find(categoryTabs, t => t != null);
                if (first != null) SelectTab(first);
            }

            if (startButton != null)
            {
                startButton.onClick.AddListener(OnStartButton);
                // 하루 진행 중에는 속도 2배 버튼이 되므로, 계획 중 모습(글자, 색)을 기억해 둔다
                _startLabel = startButton.GetComponentInChildren<TMP_Text>(true);
                _startLabelText = _startLabel != null ? _startLabel.text : null;
                _startColor = startButton.image != null ? startButton.image.color : Color.white;
            }
            if (clearButton != null) clearButton.onClick.AddListener(_gm.ClearSchedule);

            if (endingPanel != null)
            {
                endingPanel.Hide();
                if (endingPanel.restartButton != null)
                    endingPanel.restartButton.onClick.AddListener(Restart);
            }

            if (eventPopup != null) eventPopup.Hide();
            if (calendar != null) calendar.Hide();
            if (calendarButton != null) calendarButton.onClick.AddListener(ToggleCalendar);

            if (dragGhostImage != null) dragGhostImage.gameObject.SetActive(false);
            HideTooltip();
            if (phoneView != null) phoneView.ShowNotification(_gm.LatestNotification, false);
            if (phoneView != null) phoneView.StopIncomingCall();
            if (logText != null) logText.text = "";
        }

        Transform FindSectionContainer(ActionCategory category)
        {
            if (categorySections != null)
                foreach (var section in categorySections)
                    if (section != null && section.category == category && section.buttonContainer != null)
                        return section.buttonContainer;
            return actionButtonContainer;
        }

        /// <summary>탭 선택: 해당 카테고리 묶음만 보이고 스크롤을 맨 위로 올린다.</summary>
        void SelectTab(ActionCategoryTabView selected)
        {
            foreach (var tab in categoryTabs)
                if (tab != null) tab.SetSelected(tab == selected);

            if (categorySections != null)
                foreach (var section in categorySections)
                    if (section != null) section.gameObject.SetActive(selected.Matches(section.category));

            if (actionScrollRect != null)
            {
                Canvas.ForceUpdateCanvases();
                actionScrollRect.verticalNormalizedPosition = 1f;
            }
        }

        void Restart()
        {
            if (endingPanel != null) endingPanel.Hide();
            if (eventPopup != null) eventPopup.Clear();
            if (calendar != null) calendar.Hide();
            _logLines.Clear();
            _lastPlanningDay = -1;
            _resetStatViews = true;
            _gm.NewGame();
        }

        // ───────────────────────── 시간표 블록 선택 / 취소 ─────────────────────────

        void ShowEventPopup(EventPopupInfo info)
        {
            if (eventPopup != null) eventPopup.Enqueue(info);
        }

        void ToggleCalendar()
        {
            if (calendar == null) return;
            if (calendar.IsOpen) calendar.Hide();
            else calendar.Open(_gm);
        }

        // ───────────────────────── 설명 팝업 ─────────────────────────

        void ShowActionTooltip(ActionButtonView view)
        {
            if (actionTooltip == null || _dragAction != null) return;
            var a = view.Action;
            string condition = "";
            if (a.HasUnlockCondition)
                condition = _gm.IsUnlocked(a)
                    ? $"<color=#9BE59B>{a.UnlockConditionLabel}</color>"
                    : $"<color=#FFD27A><b>잠김</b> · {a.UnlockConditionLabel}</color>";
            actionTooltip.Show(view.transform,
                $"<b>{a.displayName}</b>  <size=70%>{a.category.DisplayName()} · {a.DurationLabel}</size>",
                a.description, a.BuildEffectSummary().Replace(" / 실패:", "\n실패:"), condition);
        }

        void ShowEventTooltip(ScheduleBlockView block)
        {
            var ev = block.Item.Event;
            if (actionTooltip == null || ev == null) return;
            actionTooltip.Show(block.transform, $"<b>[이벤트] {ev.title}</b>",
                $"{ev.kind.DisplayName()} · {ev.TimeLabel} · 취소 불가", $"조건: {ev.BuildConditionLabel(_gm.State.Stats)}", "");
        }

        void HideTooltip()
        {
            if (actionTooltip != null) actionTooltip.Hide();
        }

        void OnBlockClicked(ScheduleBlockView block)
        {
            // 이벤트 블록은 고정: X 대신 설명을 보여준다
            if (block.Item != null && block.Item.IsFixed)
            {
                DeselectBlock();
                ShowEventTooltip(block);
                return;
            }
            if (_gm.Phase != GamePhase.Planning) return;
            if (_selectedBlock == block)
            {
                DeselectBlock();
                return;
            }
            DeselectBlock();
            _selectedBlock = block;
            block.SetRemoveVisible(true);
        }

        void DeselectBlock()
        {
            if (_selectedBlock != null) _selectedBlock.SetRemoveVisible(false);
            _selectedBlock = null;
        }

        void OnBlockRemove(ScheduledAction item)
        {
            _selectedBlock = null;
            _gm.RemoveFromSchedule(item);
        }

        void Update()
        {
            // 선택한 블록 바깥을 클릭하면 X 버튼을 숨긴다
            if (_selectedBlock == null) return;
            if (!PointerPressedThisFrame(out var pos)) return;
            if (IsPointerOver(_selectedBlock.transform, pos)) return;
            DeselectBlock();
        }

        static bool PointerPressedThisFrame(out Vector2 pos)
        {
#if ENABLE_INPUT_SYSTEM
            var mouse = UnityEngine.InputSystem.Mouse.current;
            if (mouse != null && mouse.leftButton.wasPressedThisFrame)
            {
                pos = mouse.position.ReadValue();
                return true;
            }
            pos = default;
            return false;
#else
            pos = Input.mousePosition;
            return Input.GetMouseButtonDown(0);
#endif
        }

        bool IsPointerOver(Transform target, Vector2 screenPos)
        {
            var es = EventSystem.current;
            if (es == null) return false;
            _raycastResults.Clear();
            es.RaycastAll(new PointerEventData(es) { position = screenPos }, _raycastResults);
            foreach (var r in _raycastResults)
                if (r.gameObject != null && r.gameObject.transform.IsChildOf(target)) return true;
            return false;
        }

        // ───────────────────────── 드래그 앤 드롭 ─────────────────────────

        public void OnActionDragBegin(ActionButtonView view, PointerEventData e)
        {
            if (_gm.Phase != GamePhase.Planning || view.Action == null) return;
            _dragAction = view.Action;
            DeselectBlock();

            if (dragGhostImage != null)
            {
                dragGhostImage.gameObject.SetActive(true);
                dragGhostImage.transform.SetAsLastSibling();
                var c = _dragAction.category.PlaceholderColor();
                dragGhostImage.color = new Color(c.r, c.g, c.b, 0.9f);
                if (dragGhostLabel != null)
                    dragGhostLabel.text = $"<b>{_dragAction.displayName}</b>  {_dragAction.DurationLabel}";
            }
            OnActionDrag(view, e);
        }

        public void OnActionDrag(ActionButtonView view, PointerEventData e)
        {
            if (_dragAction == null) return;
            MoveGhost(e);
            if (timeline == null) return;

            timeline.AutoScroll(e.position, e.pressEventCamera);
            if (timeline.TryGetHourAt(e.position, e.pressEventCamera, out int hour))
            {
                bool valid = _gm.CanPlace(_dragAction, hour);
                string text = valid
                    ? $"{GameConfig.FormatHour(hour)} ~ {GameConfig.FormatHour(hour + _dragAction.durationHours)}"
                    : InvalidReason(_dragAction, hour);
                timeline.ShowPreview(hour, _dragAction.durationHours, valid, text);
            }
            else
            {
                timeline.HidePreview();
            }
        }

        public void OnActionDragEnd(ActionButtonView view, PointerEventData e)
        {
            if (_dragAction != null && timeline != null &&
                timeline.TryGetHourAt(e.position, e.pressEventCamera, out int hour))
                _gm.TryPlace(_dragAction, hour);

            _dragAction = null;
            if (dragGhostImage != null) dragGhostImage.gameObject.SetActive(false);
            if (timeline != null) timeline.HidePreview();
        }

        void MoveGhost(PointerEventData e)
        {
            if (dragGhostImage == null) return;
            var rt = dragGhostImage.rectTransform;
            var parent = rt.parent as RectTransform;
            if (parent != null &&
                RectTransformUtility.ScreenPointToLocalPointInRectangle(parent, e.position, e.pressEventCamera, out var local))
                rt.localPosition = local;
        }

        string InvalidReason(ActionData action, int hour)
        {
            var s = _gm.State;
            if (!_gm.IsUnlocked(action)) return GameText.Get("ui.invalid.locked", ("condition", action.UnlockConditionLabel));
            if (hour < s.WakeHour)
                return hour >= s.NormalWakeHour && !string.IsNullOrEmpty(s.WakeNote)
                    ? GameText.Get("ui.invalid.lateWake", ("note", s.WakeNote))
                    : GameText.Get("ui.invalid.beforeWake");
            if (hour + action.durationHours > s.SleepHour) return GameText.Get("ui.invalid.pastMidnight");
            for (int h = hour; h < hour + action.durationHours; h++)
            {
                var other = s.GetAt(h);
                if (other != null && other.IsEvent) return GameText.Get("ui.invalid.event", ("title", other.DisplayName));
            }
            return GameText.Get("ui.invalid.overlap");
        }

        // ───────────────────────── Refresh ─────────────────────────

        void Refresh()
        {
            var state = _gm.State;
            var cfg = _gm.Config;
            if (state == null) return;
            bool planning = _gm.Phase == GamePhase.Planning;
            bool executing = _gm.Phase == GamePhase.Executing;

            if (dayText != null)
            {
                int left = cfg.totalDays - state.Day;
                string dday = left > 0 ? $"D-{left}" : "D-DAY";
                dayText.text = $"<b><size=32>{dday}</size></b>  <size=16>{cfg.FormatDate(state.Day)}</size>";
            }

            foreach (var v in _statViews)
            {
                if (v == null) continue;
                if (_resetStatViews) v.ResetValue(state.Stats[v.stat]);
                else v.SetValue(state.Stats[v.stat]);
            }
            _resetStatViews = false;

            foreach (var b in _actionButtons) b.SetState(planning, _gm.IsUnlocked(b.Action));
            RefreshStartButton(planning, executing);
            if (clearButton != null) clearButton.interactable = planning;

            // 시간표
            if (timeline != null)
            {
                _selectedBlock = null; // 블록은 다시 만들어진다
                timeline.Render(state, _gm.ExecutingItem, planning, OnBlockClicked, OnBlockRemove);
                timeline.ShowNow(executing ? _gm.CurrentHour : -1);
                if (planning && _lastPlanningDay != state.Day)
                {
                    _lastPlanningDay = state.Day;
                    Canvas.ForceUpdateCanvases();
                    timeline.ScrollToHour(state.WakeHour);
                }
            }
            if (remainingTimeText != null)
            {
                remainingTimeText.text = executing
                    ? $"진행 중 · {GameConfig.FormatHour(_gm.CurrentHour)}"
                    : $"남은 시간 <b>{state.FreeHours}h</b> / {state.AvailableHours}h";
            }

            if (phoneView != null) phoneView.SetClock(_gm.CurrentHour, cfg.FormatDate(state.Day));
            if (calendar != null && calendar.IsOpen) calendar.Render();

            if (roomCharacter != null) roomCharacter.Refresh(_gm);

            int dep = state.Stats[StatType.Depression];
            if (characterImage != null && tintCharacterByDepression)
                characterImage.color = Color.Lerp(characterBrightColor, characterDarkColor, dep / 100f);
            if (moodText != null) moodText.text = MoodLabel(dep) + StatusTags(state.Stats, cfg);
        }

        /// <summary>기분 아래에 붙는 상태 표시 (배고픔, 지침, 고립, 자존감).</summary>
        static string StatusTags(StatBlock stats, GameConfig cfg)
        {
            var tags = new List<string>();
            if (stats[StatType.Fullness] < cfg.hungryThreshold) tags.Add($"<color=#FFC27A>{GameText.Get("ui.status.hungry")}</color>");
            if (stats[StatType.Stamina] <= 20) tags.Add($"<color=#FFC27A>{GameText.Get("ui.status.lowStamina")}</color>");
            if (stats[StatType.Bond] <= cfg.isolationThreshold) tags.Add($"<color=#FF9C9C>{GameText.Get("ui.status.isolated")}</color>");
            if (stats[StatType.SelfEsteem] <= cfg.lowSelfEsteemThreshold) tags.Add($"<color=#FF9C9C>{GameText.Get("ui.status.lowSelfEsteem")}</color>");
            else if (stats[StatType.SelfEsteem] >= cfg.highSelfEsteemThreshold) tags.Add($"<color=#9BE59B>{GameText.Get("ui.status.confident")}</color>");
            return tags.Count == 0 ? "" : $"\n<size=70%>{string.Join(" · ", tags)}</size>";
        }

        static string MoodLabel(int depression)
        {
            if (depression < 30) return $"<color=#9BE59B>{GameText.Get("ui.mood.good")}</color>";
            if (depression < 60) return $"<color=#E5D99B>{GameText.Get("ui.mood.tired")}</color>";
            if (depression < 85) return $"<color=#E5A77B>{GameText.Get("ui.mood.depressed")}</color>";
            return $"<color=#FF6B6B><b>{GameText.Get("ui.mood.danger")}</b></color>";
        }

        void ShowNotification(PhoneNotification n)
        {
            if (phoneView != null) phoneView.ShowNotification(n, true);
        }

        // ───────── 하루 시작 / 속도 2배 버튼 ─────────

        [Header("속도 2배 버튼 (하루 진행 중 시작 버튼 자리)")]
        [SerializeField] internal Color fastForwardOffColor = new Color(0.35f, 0.4f, 0.5f);
        [SerializeField] internal Color fastForwardOnColor = new Color(0.95f, 0.6f, 0.2f);

        TMP_Text _startLabel;
        string _startLabelText;
        Color _startColor;

        /// <summary>계획 중: 확인 창을 띄운다. 하루 진행 중: 속도 2배 켜기/끄기.</summary>
        void OnStartButton()
        {
            if (_gm.Phase == GamePhase.Executing)
            {
                _gm.ToggleFastForward();
                return;
            }
            if (_gm.Phase != GamePhase.Planning) return;

            // 실수로 누르는 일을 막기 위해 한 번 더 묻는다
            if (eventPopup == null)
            {
                _gm.StartDay();
                return;
            }
            if (eventPopup.IsShowing) return;

            var state = _gm.State;
            int planned = 0;
            foreach (var item in state.Schedule)
                if (!item.IsFixed) planned++;
            eventPopup.Enqueue(new EventPopupInfo
            {
                Title = GameText.Get("ui.start.confirmTitle"),
                Subtitle = _gm.Config.FormatDate(state.Day),
                Body = GameText.Get("ui.start.confirmBody", ("count", planned), ("idle", state.FreeHours)),
                Color = _startColor,
                AcceptLabel = GameText.Get("ui.start.confirmAccept"),
                DeclineLabel = GameText.Get("ui.start.confirmDecline"),
                OnAccept = _gm.StartDay,
                OnDecline = () => { },
            });
        }

        void RefreshStartButton(bool planning, bool executing)
        {
            if (startButton == null) return;
            startButton.interactable = planning || executing;
            if (_startLabel != null)
                _startLabel.text = executing ? GameText.Get(_gm.FastForward ? "ui.start.fastOn" : "ui.start.fastOff") : _startLabelText;
            if (startButton.image != null)
                startButton.image.color = executing ? (_gm.FastForward ? fastForwardOnColor : fastForwardOffColor) : _startColor;
        }

        void ShowIncomingCall(string callerName)
        {
            if (phoneView != null) phoneView.ShowIncomingCall(callerName);
        }

        void EndIncomingCall()
        {
            if (phoneView != null) phoneView.StopIncomingCall();
        }

        void AppendLog(string line)
        {
            if (logText == null) return;
            _logLines.Add(line);
            if (_logLines.Count > maxLogLines) _logLines.RemoveAt(0);
            logText.text = string.Join("\n", _logLines);
        }

        void ShowEnding(EndingData ending)
        {
            if (endingPanel != null) endingPanel.Show(ending, _gm.State, _gm.Database.Actions);
        }
    }
}
