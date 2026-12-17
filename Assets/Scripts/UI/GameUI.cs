using System.Collections.Generic;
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
        [SerializeField] internal Text dayText;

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
        [SerializeField] internal Image characterImage;
        [Tooltip("우울도가 오를수록 캐릭터 이미지를 어둡게 칠한다.")]
        [SerializeField] internal bool tintCharacterByDepression = true;
        [SerializeField] internal Color characterBrightColor = new Color(1f, 0.85f, 0.45f);
        [SerializeField] internal Color characterDarkColor = new Color(0.22f, 0.22f, 0.38f);
        [SerializeField] internal Text moodText;
        [Tooltip("행동 버튼에 마우스를 올리면 설명이 표시되는 텍스트")]
        [SerializeField] internal Text infoText;
        [Tooltip("주인공 패널 아래의 휴대폰 (현재 시각 + 최신 알림)")]
        [SerializeField] internal PhoneView phoneView;

        [Header("일정 (시간표)")]
        [SerializeField] internal ScheduleTimelineView timeline;
        [SerializeField] internal Text remainingTimeText;
        [SerializeField] internal Button startButton;
        [SerializeField] internal Button clearButton;

        [Header("드래그")]
        [Tooltip("행동을 끄는 동안 포인터를 따라다니는 표시")]
        [SerializeField] internal Image dragGhostImage;
        [SerializeField] internal Text dragGhostLabel;

        [Header("로그")]
        [SerializeField] internal Text logText;
        [SerializeField] internal int maxLogLines = 40;

        [Header("엔딩")]
        [SerializeField] internal EndingPanelView endingPanel;

        [Header("폰트")]
        [Tooltip("한글 폰트 에셋 (예: Noto Sans KR). 비워두면 실행 시 OS 한글 폰트(맑은 고딕)를 사용한다. " +
                 "Unity 기본 폰트(LegacyRuntime)를 쓰는 텍스트에만 적용된다.")]
        [SerializeField] internal Font koreanFont;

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
        }

        void OnDestroy()
        {
            if (_gm == null) return;
            _gm.OnStateChanged -= Refresh;
            _gm.OnLog -= AppendLog;
            _gm.OnEnding -= ShowEnding;
            _gm.OnNotification -= ShowNotification;
        }

        /// <summary>씬에 예전 구성의 패널이 있으면 실행 중에만 새 구성으로 바꾼다 (씬 파일은 그대로).</summary>
        void UpgradeOldPanels()
        {
            var root = CanvasRoot;
            if (NeedsStatLayoutUpgrade())
            {
                Debug.LogWarning("[DepressionDefense] 스탯 표시가 예전 구성이라 실행 중에만 상단 바(스탯 10개 + 통장 잔고)와 주인공 패널을 새 구성으로 바꿔 보여줍니다. " +
                                 "메뉴 Tools > 취준생 우울증 디펜스 > 상단 바·주인공 패널 다시 만들기 (스탯) 를 실행해 씬에 저장하세요.", this);
                ReplacePanel(root, "TopBar", () => GameUILayoutBuilder.BuildTopBar(this, root));
                ReplacePanel(root, "CharacterPanel", () => GameUILayoutBuilder.BuildCharacterPanel(this, root));
            }
            if (timeline == null)
            {
                Debug.LogWarning("[DepressionDefense] 일정 패널이 예전(4칸) 구성이라 실행 중에만 시간표로 바꿔 보여줍니다. " +
                                 "메뉴 Tools > 취준생 우울증 디펜스 > 일정·주인공 패널 다시 만들기 를 실행해 씬에 저장하세요.", this);
                ReplacePanel(root, "SchedulePanel", () => GameUILayoutBuilder.BuildSchedulePanel(this, root, _gm.Config));
            }
            if (phoneView == null)
            {
                Debug.LogWarning("[DepressionDefense] 주인공 패널에 휴대폰이 없어 실행 중에만 새 구성으로 바꿔 보여줍니다. " +
                                 "메뉴 Tools > 취준생 우울증 디펜스 > 일정·주인공 패널 다시 만들기 를 실행해 씬에 저장하세요.", this);
                ReplacePanel(root, "CharacterPanel", () => GameUILayoutBuilder.BuildCharacterPanel(this, root));
            }
            if (dragGhostImage == null)
                GameUILayoutBuilder.BuildDragGhost(this, root);
        }

        static void ReplacePanel(Transform root, string panelName, System.Func<RectTransform> build)
        {
            var old = root.Find(panelName);
            int index = old != null ? old.GetSiblingIndex() : -1;
            if (old != null)
            {
                // Destroy 는 프레임 끝에 처리되므로, 이번 프레임의 검색에 걸리지 않게 떼어낸다.
                old.gameObject.SetActive(false);
                old.SetParent(null, false);
                Destroy(old.gameObject);
            }
            var panel = build();
            if (index >= 0) panel.SetSiblingIndex(index);
        }

        /// <summary>
        /// 스탯 표시가 예전 구성인지: 11가지 중 빠진 스탯이 있거나, 주인공 패널 안에 스탯이 있으면 (이전 버전) 새로 만든다.
        /// </summary>
        bool NeedsStatLayoutUpgrade()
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

        void ApplyKoreanFont()
        {
            var target = koreanFont != null ? koreanFont : UIFactory.OSKoreanFont;
            foreach (var t in GetComponentsInChildren<Text>(true))
                if (t.font == null || t.font == UIFactory.BuiltinFont) t.font = target;
        }

        // ───────────────────────── Bind ─────────────────────────

        void Bind()
        {
            var db = _gm.Database;
            _statViews = GetComponentsInChildren<StatView>(true);

            // 행동 버튼: 씬에 있는 버튼을 연결하고, 버튼이 없는 행동은 카테고리 묶음에 자동 생성
            _actionButtons.Clear();
            if (actionButtonContainer != null)
                _actionButtons.AddRange(actionButtonContainer.GetComponentsInChildren<ActionButtonView>(true));

            var existingIds = new HashSet<string>();
            foreach (var view in _actionButtons) existingIds.Add(view.actionId);

            bool spawned = false;
            foreach (var a in db.Actions)
            {
                if (existingIds.Contains(a.id)) continue;
                var parent = FindSectionContainer(a.category);
                if (parent == null) continue;
                ActionButtonView view;
                if (actionButtonPrefab != null)
                {
                    view = Instantiate(actionButtonPrefab, parent);
                    view.name = "Action_" + a.id;
                    view.actionId = a.id;
                }
                else
                {
                    view = GameUILayoutBuilder.CreateActionButton(parent, a);
                }
                _actionButtons.Add(view);
                spawned = true;
                Debug.Log($"[DepressionDefense] 씬에 없는 행동 '{a.displayName}'({a.id}) 버튼을 자동 생성했습니다.", view);
            }
            if (spawned) ApplyKoreanFont();

            foreach (var view in _actionButtons)
            {
                var action = db.Actions.Find(a => a.id == view.actionId);
                view.Bind(action, a => _gm.PlaceAtFirstFit(a), ShowActionInfo, ClearActionInfo, this);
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

            if (startButton != null) startButton.onClick.AddListener(_gm.StartDay);
            if (clearButton != null) clearButton.onClick.AddListener(_gm.ClearSchedule);

            if (endingPanel != null)
            {
                endingPanel.Hide();
                if (endingPanel.restartButton != null)
                    endingPanel.restartButton.onClick.AddListener(Restart);
            }

            if (dragGhostImage != null) dragGhostImage.gameObject.SetActive(false);
            if (phoneView != null) phoneView.ShowNotification(_gm.LatestNotification, false);
            if (infoText != null) infoText.text = "";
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
            _logLines.Clear();
            _lastPlanningDay = -1;
            _resetStatViews = true;
            _gm.NewGame();
        }

        void ShowActionInfo(ActionData a)
        {
            if (infoText == null) return;
            string condition = "";
            if (a.HasUnlockCondition)
            {
                bool unlocked = _gm.IsUnlocked(a);
                condition = $"  <color={(unlocked ? "#9BE59B" : "#FF9C9C")}>[{a.UnlockConditionLabel}]</color>";
            }
            infoText.text = $"<b>{a.displayName}</b> <size=14>{a.category.DisplayName()} · {a.DurationLabel}</size>{condition}\n{a.description}";
        }

        void ClearActionInfo()
        {
            if (infoText != null) infoText.text = "";
        }

        // ───────────────────────── 시간표 블록 선택 / 취소 ─────────────────────────

        void OnBlockClicked(ScheduleBlockView block)
        {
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
            if (!_gm.IsUnlocked(action)) return $"{action.UnlockConditionLabel} 필요";
            if (hour < s.WakeHour) return "기상 전이에요";
            if (hour + action.durationHours > s.SleepHour) return "24시를 넘겨요";
            return "다른 일정과 겹쳐요";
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

            foreach (var b in _actionButtons) b.SetInteractable(planning);
            if (startButton != null) startButton.interactable = planning;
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

            int dep = state.Stats[StatType.Depression];
            if (characterImage != null && tintCharacterByDepression)
                characterImage.color = Color.Lerp(characterBrightColor, characterDarkColor, dep / 100f);
            if (moodText != null) moodText.text = MoodLabel(dep) + StatusTags(state.Stats, cfg);
        }

        /// <summary>기분 아래에 붙는 상태 표시 (배고픔, 지침, 고립, 자존감).</summary>
        static string StatusTags(StatBlock stats, GameConfig cfg)
        {
            var tags = new List<string>();
            if (stats[StatType.Fullness] < cfg.hungryThreshold) tags.Add("<color=#FFC27A>배고픔</color>");
            if (stats[StatType.Stamina] <= 20) tags.Add("<color=#FFC27A>체력 부족</color>");
            if (stats[StatType.Bond] <= cfg.isolationThreshold) tags.Add("<color=#FF9C9C>고립</color>");
            if (stats[StatType.SelfEsteem] <= cfg.lowSelfEsteemThreshold) tags.Add("<color=#FF9C9C>자존감 낮음</color>");
            else if (stats[StatType.SelfEsteem] >= cfg.highSelfEsteemThreshold) tags.Add("<color=#9BE59B>자신감</color>");
            return tags.Count == 0 ? "" : $"\n<size=16>{string.Join(" · ", tags)}</size>";
        }

        static string MoodLabel(int depression)
        {
            if (depression < 30) return "<color=#9BE59B>씩씩함</color>";
            if (depression < 60) return "<color=#E5D99B>조금 지침</color>";
            if (depression < 85) return "<color=#E5A77B>우울함</color>";
            return "<color=#FF6B6B><b>위험! 잠식 직전</b></color>";
        }

        void ShowNotification(PhoneNotification n)
        {
            if (phoneView != null) phoneView.ShowNotification(n, true);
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
