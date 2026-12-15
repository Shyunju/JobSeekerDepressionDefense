using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace DepressionDefense
{
    /// <summary>
    /// 메인 화면 컨트롤러. 씬에 배치된 UI 오브젝트들을 참조해서 게임 상태를 표시한다.
    /// - 씬 구성 메뉴(Tools > 취준생 우울증 디펜스 > 씬 구성하기)로 기본 UI 를 씬에 만들어 둘 수 있다.
    /// - 참조가 비어 있으면(씬에 UI 가 없으면) 실행 시 기본 레이아웃을 코드로 생성한다.
    /// 각 요소의 이미지는 자유롭게 스프라이트로 바꾸거나 프리팹으로 만들어도 된다.
    /// </summary>
    [DefaultExecutionOrder(100)]
    public class GameUI : MonoBehaviour
    {
        [Header("상단")]
        [SerializeField] internal Text dayText;
        [SerializeField] internal StatView[] statViews;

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

        [Header("일정")]
        [SerializeField] internal ScheduleSlotView[] slots;
        [SerializeField] internal Button startButton;
        [SerializeField] internal Button clearButton;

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
        readonly List<ActionButtonView> _actionButtons = new List<ActionButtonView>();
        readonly List<string> _logLines = new List<string>();

        /// <summary>씬에 UI 가 만들어져 있는지 (핵심 참조가 연결되어 있는지).</summary>
        public bool HasLayout => startButton != null && logText != null && slots != null && slots.Length > 0;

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
                GameUILayoutBuilder.Build(this, _gm.Database.Actions, _gm.Config.slotNames);

            ApplyKoreanFont();
            Bind();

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
                view.Bind(action, a => _gm.AddToSchedule(a), ShowActionInfo, ClearActionInfo);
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

            // 일정 칸
            if (slots != null)
            {
                foreach (var slot in slots)
                {
                    if (slot == null || slot.button == null) continue;
                    int index = slot.index;
                    slot.button.onClick.AddListener(() => _gm.ClearSlot(index));
                }
                if (slots.Length != _gm.Config.slotNames.Length)
                    Debug.LogWarning($"[DepressionDefense] 일정 칸 UI 는 {slots.Length}개인데 설정(GameConfig.slotNames)은 {_gm.Config.slotNames.Length}개입니다.", this);
            }

            if (startButton != null) startButton.onClick.AddListener(_gm.StartDay);
            if (clearButton != null) clearButton.onClick.AddListener(_gm.ClearSchedule);

            if (endingPanel != null)
            {
                endingPanel.Hide();
                if (endingPanel.restartButton != null)
                    endingPanel.restartButton.onClick.AddListener(Restart);
            }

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
            _gm.NewGame();
        }

        void ShowActionInfo(ActionData a)
        {
            if (infoText != null)
                infoText.text = $"<b>{a.displayName}</b> <size=18>[{a.category.DisplayName()}]</size>\n{a.description}";
        }

        void ClearActionInfo()
        {
            if (infoText != null) infoText.text = "";
        }

        // ───────────────────────── Refresh ─────────────────────────

        void Refresh()
        {
            var state = _gm.State;
            var cfg = _gm.Config;
            if (state == null) return;

            if (dayText != null)
                dayText.text = $"<b>{state.Day}일차</b>\n<size=20>D-{cfg.totalDays - state.Day}</size>";

            if (statViews != null)
                foreach (var v in statViews)
                    if (v != null) v.SetValue(state.Stats[v.stat]);

            bool planning = _gm.Phase == GamePhase.Planning;
            foreach (var b in _actionButtons) b.SetInteractable(planning);
            if (startButton != null) startButton.interactable = planning;
            if (clearButton != null) clearButton.interactable = planning;

            if (slots != null)
            {
                foreach (var slot in slots)
                {
                    if (slot == null) continue;
                    int i = slot.index;
                    bool valid = i >= 0 && i < state.Schedule.Length;
                    slot.SetContent(valid ? cfg.slotNames[i] : $"칸{i}", valid ? state.Schedule[i] : null);
                    slot.SetHighlighted(_gm.ExecutingSlot == i);
                    slot.SetInteractable(planning);
                }
            }

            int dep = state.Stats[StatType.Depression];
            if (characterImage != null && tintCharacterByDepression)
                characterImage.color = Color.Lerp(characterBrightColor, characterDarkColor, dep / 100f);
            if (moodText != null) moodText.text = MoodLabel(dep);
        }

        static string MoodLabel(int depression)
        {
            if (depression < 30) return "<color=#9BE59B>씩씩함</color>";
            if (depression < 60) return "<color=#E5D99B>조금 지침</color>";
            if (depression < 85) return "<color=#E5A77B>우울함</color>";
            return "<color=#FF6B6B><b>위험! 잠식 직전</b></color>";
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
