using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace DepressionDefense
{
    public enum GamePhase
    {
        Planning,  // 시간표 짜는 중
        Executing, // 하루 진행 중
        Ended,     // 엔딩
    }

    /// <summary>
    /// 게임 흐름 관리. 씬에 GameManager 가 없으면 Play 시 자동으로 생성된다.
    /// (빈 씬에서 바로 Play 해도 동작. UI 도 없으면 실행 중에 기본 UI 를 만든다)
    /// </summary>
    [DefaultExecutionOrder(-100)]
    public class GameManager : MonoBehaviour
    {
        public static GameManager Instance { get; private set; }

        public GameDatabase Database { get; private set; }
        public GameConfig Config => Database.Config;
        public GameState State { get; private set; }
        public GamePhase Phase { get; private set; }
        /// <summary>지금 진행 중인 시각. 계획 중에는 기상 시각, 하루가 끝나면 취침 시각.</summary>
        public int CurrentHour { get; private set; }
        /// <summary>실행 중인 시간표 항목 (없으면 null = 빈 시간).</summary>
        public ScheduledAction ExecutingItem { get; private set; }
        /// <summary>지금 하고 있는 행동. 빈 시간에는 멍때리기, 계획 중이거나 이벤트 블록이면 null.</summary>
        public ActionData CurrentAction { get; private set; }
        public EndingData Ending { get; private set; }

        readonly List<PhoneNotification> _notifications = new List<PhoneNotification>();
        public IReadOnlyList<PhoneNotification> Notifications => _notifications;
        public PhoneNotification LatestNotification => _notifications.Count > 0 ? _notifications[_notifications.Count - 1] : null;

        public event Action OnStateChanged;
        public event Action<string> OnLog;
        public event Action<EndingData> OnEnding;
        public event Action<PhoneNotification> OnNotification;
        /// <summary>이벤트 알림 창을 띄울 때 (아침 이벤트 발생, 이벤트 결과).</summary>
        public event Action<EventPopupInfo> OnEventPopup;
        /// <summary>일정 도중 전화가 왔다 (걸어온 사람 이름). 받을지 고를 때까지 휴대폰이 울린다.</summary>
        public event Action<string> OnIncomingCall;
        /// <summary>전화를 받거나 거절했다 (휴대폰 수신 화면과 진동을 멈춘다).</summary>
        public event Action OnCallEnded;

        /// <summary>테스트용: 다음 시간(또는 다음 하루의 첫 시간)에 전화가 오게 한다.</summary>
        bool _debugCallPending;
        /// <summary>통화 결과로 쓰러졌는지 (PhoneCall 코루틴의 결과).</summary>
        bool _callCollapsed;
        public bool IsRinging { get; private set; }

        /// <summary>하루 진행을 빠르게 (배속은 GameConfig.fastForwardMultiplier). 끄기 전까지 다음 날에도 유지된다.</summary>
        public bool FastForward { get; private set; }
        float SpeedMultiplier => FastForward ? Mathf.Max(0.1f, Config.fastForwardMultiplier) : 1f;

        /// <summary>속도 2배 켜기/끄기 (하루 진행 중 시작 버튼 자리의 버튼).</summary>
        public void ToggleFastForward()
        {
            FastForward = !FastForward;
            OnStateChanged?.Invoke();
        }

        /// <summary>연출 대기. 진행 중에 배속을 바꾸면 바로 반영된다.</summary>
        IEnumerator Wait(float seconds)
        {
            float t = 0;
            while (t < seconds)
            {
                t += Time.deltaTime * SpeedMultiplier;
                yield return null;
            }
        }

        /// <summary>hour 부터 이어지는 빈 시간(멍때리기) 수.</summary>
        int CountEmptyHours(int hour)
        {
            int h = hour;
            while (h < State.SleepHour && State.GetStartingAt(h) == null) h++;
            return Mathf.Max(1, h - hour);
        }

        ActionResolver _resolver;
        EventResolver _events;
        /// <summary>이벤트 규칙 (달력 UI 에서 날짜별 이벤트를 조회할 때 사용).</summary>
        public EventResolver Events => _events;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void AutoBootstrap()
        {
            if (FindAnyObjectByType<GameManager>() != null) return;
            if (FindAnyObjectByType<DreamGame>() != null) return; // 꿈 씬만 열고 Play 하면 미니게임만 시험한다
            var go = new GameObject("GameManager");
            go.AddComponent<GameManager>();
        }

        void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;

            Database = GameDatabase.Load();
            _resolver = new ActionResolver(Config);
            _events = new EventResolver(Database.Events, Config);

            // 씬에 UI 가 없으면 실행 중에 기본 UI 를 만든다. (씬 구성 메뉴로 미리 만들어 두는 것을 추천)
            if (FindAnyObjectByType<GameUI>(FindObjectsInactive.Include) == null)
            {
                var canvas = UIFactory.CreateCanvas("GameCanvas (Runtime)");
                canvas.gameObject.AddComponent<GameUI>();
            }
        }

        void Start()
        {
            NewGame();
        }

        public void NewGame()
        {
            StopAllCoroutines();
            DreamRunner.Abort();
            EndRinging();
            _debugCallPending = false;
            State = new GameState(Config);
            Ending = null;
            ExecutingItem = null;
            CurrentAction = null;
            _notifications.Clear();
            _events.PlanNewGame(State);
            StartMorning(null);
            Log(GameText.Get("game.start", ("date", Config.FormatDate(State.Day))));
            Notify(PhoneApps.Message, PhoneApps.MessageColor, GameText.Get("phone.mom.name"), GameText.Get("phone.mom.start"));
            RunMorningEvents();
            OnStateChanged?.Invoke();
        }

        /// <param name="wake">기상 이벤트 판정 결과. null 이면 기본 기상 (첫날).</param>
        void StartMorning(ActionResolver.WakeResult wake)
        {
            State.NormalWakeHour = Config.wakeHour;
            State.WakeHour = wake != null ? wake.WakeHour : Config.wakeHour;
            State.WakeReasons.Clear();
            if (wake != null) State.WakeReasons.AddRange(wake.Reasons);
            State.SleepHour = Config.sleepHour;
            State.ClearAll();
            CurrentHour = State.WakeHour;
            ExecutingItem = null;
            CurrentAction = null;
            Phase = GamePhase.Planning;
        }

        // ───────── 시간표 편집 ─────────

        /// <summary>해금 조건(최소 재력)을 만족하는지.</summary>
        public bool IsUnlocked(ActionData action) => action != null && action.IsUnlocked(State.Stats);

        public bool CanPlace(ActionData action, int startHour) =>
            Phase == GamePhase.Planning && IsUnlocked(action) && State.CanPlace(action, startHour);

        /// <summary>startHour 에 행동을 놓는다 (드래그 앤 드롭).</summary>
        public bool TryPlace(ActionData action, int startHour)
        {
            if (!CanPlace(action, startHour)) return false;
            State.Place(action, startHour);
            OnStateChanged?.Invoke();
            return true;
        }

        /// <summary>들어갈 수 있는 가장 이른 빈 시간에 놓는다 (버튼 클릭).</summary>
        public bool PlaceAtFirstFit(ActionData action)
        {
            if (Phase != GamePhase.Planning) return false;
            if (!IsUnlocked(action))
            {
                Log(GameText.Get("plan.locked", ("action", action.displayName), ("condition", action.UnlockConditionLabel)));
                return false;
            }
            int hour = State.FindFirstFit(action);
            if (hour < 0)
            {
                Log(GameText.Get("plan.noSpace", ("action", action.displayName), ("duration", action.DurationLabel)));
                return false;
            }
            return TryPlace(action, hour);
        }

        public void RemoveFromSchedule(ScheduledAction item)
        {
            if (Phase != GamePhase.Planning || item == null) return;
            if (State.Remove(item)) OnStateChanged?.Invoke();
        }

        public void ClearSchedule()
        {
            if (Phase != GamePhase.Planning) return;
            State.ClearSchedule();
            OnStateChanged?.Invoke();
        }

        // ───────── 하루 진행 ─────────

        public void StartDay()
        {
            if (Phase != GamePhase.Planning) return;
            StartCoroutine(RunDay());
        }

        IEnumerator RunDay()
        {
            Phase = GamePhase.Executing;
            Log(GameText.Get("game.dayStart", ("date", Config.FormatDate(State.Day))));
            float itemSeconds = Mathf.Max(0f, Config.secondsPerScheduleItem);
            int idleLeft = 0;          // 지금 이어지는 빈 시간 중 남은 시간
            float idleHourSeconds = 0; // 빈 시간 한 시간당 연출 시간
            bool collapsed = false;
            int callHour = RollCallHour();

            int hour = State.WakeHour;
            while (hour < State.SleepHour && !collapsed)
            {
                var item = State.GetStartingAt(hour);
                GameEventData ev = item != null && item.IsEvent ? item.Event : null;
                bool eventSuccess = false;
                ActionData action;
                int duration;

                if (ev != null)
                {
                    // 이벤트 블록: 시간 동안 자리를 지키고, 효과는 끝날 때 적용
                    action = null;
                    duration = item.Duration;
                    ExecutingItem = item;
                    if (ev.checkTiming == EventCheckTiming.AtStart || ev.checkTiming == EventCheckTiming.OnOccur)
                    {
                        eventSuccess = ev.ConditionsMet(State);
                        if (!eventSuccess)
                            Log($"{GameConfig.FormatHour(hour)} · " + GameText.Get("event.conditionFailed", ("title", ev.title), ("conditions", ev.BuildConditionLabel(State.Stats))));
                    }
                }
                else
                {
                    bool afford = item != null && _resolver.CanAfford(State, item.Action);
                    if (item != null && !afford)
                    {
                        LogResult(hour, _resolver.FailToAfford(State, item.Action));
                        Notify(PhoneApps.Bank, PhoneApps.BankColor, GameText.Get("phone.bank.payFailedTitle"),
                            GameText.Get("phone.bank.payFailed", ("merchant", item.Action.MerchantLabel), ("amount", GameText.Won(item.Action.MoneyCost))));
                        if (CheckImmediateEnding()) yield break;
                    }

                    // 돈이 없어 못 한 행동의 시간은 멍때리기로 보낸다
                    action = item != null && afford ? item.Action : Database.IdleAction;
                    duration = item != null ? item.Duration : 1;
                    ExecutingItem = item != null && afford ? item : null;
                }

                CurrentAction = action;

                // 연출 시간: 일정 하나 = secondsPerScheduleItem 초. 이어진 빈 시간은 묶어서 한 일정으로 친다.
                float hourSeconds;
                if (item == null)
                {
                    if (idleLeft <= 0)
                    {
                        idleLeft = CountEmptyHours(hour);
                        idleHourSeconds = itemSeconds / idleLeft;
                    }
                    idleLeft--;
                    hourSeconds = idleHourSeconds;
                }
                else
                {
                    idleLeft = 0;
                    hourSeconds = itemSeconds / Mathf.Max(1, duration);
                }

                // 행동 결과는 시작할 때 정해서 로그로 보여주고, 스탯 변화는 끝날 때 적용한다
                bool idle = action == Database.IdleAction;
                ActionPlan plan = ev == null && !idle ? BeginAction(hour, action) : null;

                for (int i = 0; i < duration && !collapsed; i++)
                {
                    CurrentHour = hour + i;
                    OnStateChanged?.Invoke();
                    // 빈 시간(멍때리기)은 1시간이 한 번의 행동이다
                    if (ev == null && idle) plan = BeginAction(CurrentHour, action);

                    // 일정 도중 걸려 오는 전화 (하루 최대 1번, 이벤트 블록 중에는 끝날 때까지 미룬다)
                    if (ev == null && ((callHour >= 0 && CurrentHour >= callHour) || _debugCallPending))
                    {
                        callHour = -1;
                        _debugCallPending = false;
                        yield return StartCoroutine(PhoneCall());
                        if (CheckImmediateEnding()) yield break;
                        if (_callCollapsed)
                        {
                            collapsed = true;
                            break;
                        }
                    }

                    yield return Wait(hourSeconds);

                    var upkeep = _resolver.ApplyHourlyUpkeep(State);
                    LogResult(CurrentHour, upkeep);
                    collapsed = upkeep.Collapsed;
                    if (CheckImmediateEnding()) yield break;

                    // 빈 시간(멍때리기)은 1시간마다 효과 적용
                    if (ev == null && idle && !collapsed)
                        collapsed = ApplyAction(CurrentHour, plan);
                    if (CheckImmediateEnding()) yield break;
                }

                // 행동은 끝난 시점에 효과를 한 번에 적용한다 (중단 없음)
                if (ev == null && !idle)
                {
                    if (collapsed) // 도중에 쓰러져 효과를 받지 못했다 (로그는 시작할 때 이미 나왔다)
                        Log($"{GameConfig.FormatHour(CurrentHour)} · " + GameText.Get("action.abandoned", ("action", action.displayName)));
                    else
                        collapsed = ApplyAction(hour + duration - 1, plan);
                    if (CheckImmediateEnding()) yield break;
                }

                // 이벤트 결과 (쓰러져서 끝까지 못 하면 실패)
                if (ev != null)
                {
                    if (ev.checkTiming == EventCheckTiming.AtEnd && !collapsed) eventSuccess = ev.ConditionsMet(State);
                    bool eventCollapsed = ApplyEvent(Mathf.Min(CurrentHour, hour + duration - 1), ev, eventSuccess && !collapsed, collapsed ? GameText.Get("event.abandonedLabel") : null);
                    collapsed |= eventCollapsed;
                    if (CheckImmediateEnding()) yield break;
                }

                hour += duration;
            }

            ExecutingItem = null;
            CurrentAction = null;
            CurrentHour = State.SleepHour;
            OnStateChanged?.Invoke();
            yield return Wait(Config.nightSeconds);

            int bedtimeStamina = State.Stats[StatType.Stamina]; // 밤 회복 전, 화면에 보이던 체력이 꿈속 보호막이 된다
            var night = _resolver.EndDay(State);
            foreach (var line in night.Logs) Log(line);
            if (night.LivingCostPaid > 0)
                Notify(PhoneApps.Bank, PhoneApps.BankColor, GameText.Get("phone.bank.livingCostTitle"),
                    GameText.Get("phone.bank.livingCost", ("amount", GameText.Won(night.LivingCostPaid)), ("balance", GameText.Won(State.Stats[StatType.Money]))));
            if (night.Broke)
                Notify(PhoneApps.Bank, PhoneApps.BankColor, GameText.Get("phone.bank.brokeTitle"), GameText.Get("phone.bank.broke"));
            if (CheckImmediateEnding()) yield break;

            // 꿈: 밤 처리까지 끝난 우울도로 정하고, 결과를 반영한 스탯으로 엔딩과 다음 날 기상을 판정한다
            DreamResult dream = null;
            if (State.Stats[StatType.Depression] >= Config.dreamDepressionThreshold)
                yield return DreamRunner.Run(BuildDreamRequest(State.ActionsToday, bedtimeStamina), r => dream = r);
            State.ActionsToday.Clear();
            string dreamLog = ApplyDream(dream);
            if (dreamLog != null && (State.Day >= Config.totalDays || Database.FindEnding(State, EndingTiming.Immediate) != null))
            {
                Log(dreamLog); // 다음 아침이 없으면 여기서 남긴다
                dreamLog = null;
            }
            if (CheckImmediateEnding()) yield break;

            if (State.Day >= Config.totalDays)
            {
                TriggerEnding(Database.FindEnding(State, EndingTiming.Final));
                yield break;
            }

            State.Day++;
            var wake = _resolver.DetermineWake(State, dream != null && dream.Success);
            StartMorning(wake);
            Log(GameText.Get("game.morning", ("date", Config.FormatDate(State.Day)), ("daysLeft", Config.totalDays - State.Day)));
            if (dreamLog != null) Log(dreamLog);
            LogWake(wake);
            if (UnityEngine.Random.value < Config.parentMessageChance)
                Notify(PhoneApps.Message, PhoneApps.MessageColor, GameText.Get("phone.mom.name"), GameText.Get("phone.mom.random"));
            RunMorningEvents();
            OnStateChanged?.Invoke();
        }

        // ───────── 꿈 미니게임 ─────────

        DreamRequest BuildDreamRequest(IEnumerable<string> actionIds, int stamina)
        {
            var praises = new List<string>();
            foreach (var id in actionIds)
            {
                var action = Database.Actions.Find(a => a.id == id);
                if (action == null || action.praises == null || action.praises.Length == 0) continue;
                string praise = action.praises[UnityEngine.Random.Range(0, action.praises.Length)];
                if (!praises.Contains(praise)) praises.Add(praise);
            }
            return new DreamRequest(Config, Database.Dream, State.Stats, stamina, praises);
        }

        /// <summary>꿈의 결과를 우울도에 반영하고 아침에 남길 로그를 돌려준다. 꿈을 꾸지 않았으면 null.</summary>
        string ApplyDream(DreamResult dream)
        {
            if (dream == null) return null;
            var before = State.Stats.Clone();
            int amount = dream.Success ? Config.dreamSuccessDepression : Config.dreamFailDepression;
            if (amount > 0) _resolver.AddDepression(State, amount);
            else State.Stats.Add(StatType.Depression, amount);
            OnStateChanged?.Invoke();
            return Paint(GameText.Get("dream.morningLog", ("text", Database.Dream.RandomLog(dream.Success)), ("diff", State.Stats.DiffFrom(before))),
                dream.Success ? GoodColor : BadColor);
        }

        // ───────── 이벤트 ─────────

        /// <summary>아침: 이벤트 예고 알림, 오늘 생기는 이벤트 시작 (기상 판정 직후, 계획 전).</summary>
        void RunMorningEvents()
        {
            foreach (var ev in _events.GetNotices(State))
            {
                string when = Config.FormatDate(State.Day + ev.noticeDaysBefore);
                if (string.IsNullOrEmpty(ev.noticeSender))
                    Notify(PhoneApps.Calendar, PhoneApps.CalendarColor, ev.title,
                        GameText.Get("event.noticeCalendarBody", ("message", ev.noticeMessage), ("conditions", ev.BuildConditionLabel(State.Stats, false))));
                else
                    Notify(PhoneApps.Message, PhoneApps.MessageColor, ev.noticeSender, ev.noticeMessage);
                Log(Paint(GameText.Get("event.notice", ("date", when), ("title", ev.title), ("time", ev.TimeLabel),
                    ("conditions", ev.BuildConditionLabel(State.Stats))), EventColor));
            }

            // 기상을 늦추는 이벤트(감기 몸살)를 먼저 적용해야 시험 결시 판정이 맞는다
            var today = _events.RollTodayEvents(State);
            var ordered = today.FindAll(e => e.lateWakeHours > 0);
            ordered.AddRange(today.FindAll(e => e.lateWakeHours <= 0));
            foreach (var ev in ordered)
            {
                StartEvent(ev);
                if (Phase == GamePhase.Ended) return;
            }
        }

        void StartEvent(GameEventData ev)
        {
            State.IncrementEventCount(ev.id);
            string subtitle = $"{ev.kind.DisplayName()} · {Config.FormatDate(State.Day)}";

            if (!string.IsNullOrEmpty(ev.startSender) && !string.IsNullOrEmpty(ev.startMessage))
            {
                // alert.app 이 있으면 그 앱(이벤트 색)으로, 없으면 메시지 앱으로 알린다
                bool customApp = !string.IsNullOrEmpty(ev.startApp);
                Notify(customApp ? ev.startApp : PhoneApps.Message, customApp ? ev.placeholderColor : PhoneApps.MessageColor, ev.startSender, ev.startMessage);
            }

            // 시간을 쓰지 않는 이벤트: 바로 판정, 바로 적용
            if (!ev.HasTime)
            {
                if (ev.declinable)
                {
                    // 거절할 수 있으면 먼저 고르게 한다. 받아들이면 그때 판정한다.
                    ShowChoicePopup(ev, ev.title, subtitle, BuildEventBody(ev),
                        () =>
                        {
                            if (Phase != GamePhase.Planning) return;
                            ApplyEvent(CurrentHour, ev, ev.ConditionsMet(State), null);
                            CheckImmediateEnding();
                        },
                        () => DeclineEvent(ev, null), CanAcceptNow(ev));
                    return;
                }
                ApplyEvent(CurrentHour, ev, ev.ConditionsMet(State), null);
                CheckImmediateEnding();
                return;
            }

            // 생길 때 판정하는 이벤트: 조건을 못 채우면 바로 실패. 블록을 놓지 않으므로 그 시간은 자유롭게 쓸 수 있다.
            // (고를 수 있는 이벤트는 바로 실패시키지 않고, 알림 창에서 받아들이는 버튼만 막는다)
            if (ev.checkTiming == EventCheckTiming.OnOccur && !ev.declinable && !ev.ConditionsMet(State))
            {
                Log(GameText.Get("event.conditionFailed", ("title", ev.title), ("conditions", ev.BuildConditionLabel(State.Stats))));
                ApplyEvent(CurrentHour, ev, false, null);
                CheckImmediateEnding();
                return;
            }

            // 늦잠으로 시작 시각에 못 맞춘 경우 (예: 시험 결시). 블록을 놓지 않으므로 그 시간은 자유롭게 쓸 수 있다.
            if (ev.failIfLateForStart && State.WakeHour > ev.startHour)
            {
                MissByOversleep(ev);
                CheckImmediateEnding();
                return;
            }

            var item = State.PlaceEvent(ev);
            if (item == null)
            {
                Log(GameText.Get("event.noRoom", ("title", ev.title)));
                return;
            }

            Log(Paint(GameText.Get("event.started", ("time", ev.TimeLabel), ("title", ev.title)), EventColor));
            if (ev.declinable)
                ShowChoicePopup(ev, ev.title, subtitle, BuildEventBody(ev), null, () => DeclineEvent(ev, item), CanAcceptNow(ev));
            else
                ShowPopup(ev, ev.title, subtitle, BuildEventBody(ev));
        }

        /// <summary>이벤트가 생길 때 알림 창 본문: 설명, 시간, 조건, 성공/실패(/거절) 효과.</summary>
        string BuildEventBody(GameEventData ev)
        {
            string successName = string.IsNullOrEmpty(ev.successLabel) ? GameText.Get("event.popup.effect") : ev.successLabel;
            var body = $"{ev.description}\n\n";
            if (ev.HasTime)
            {
                string checkAt = GameText.Get(CheckAtKey(ev.checkTiming));
                body += $"<b>{GameText.Get("event.popup.time")}</b>  {ev.TimeLabel} ({GameText.Get("event.popup.fixed")})\n" +
                        $"<b>{GameText.Get("event.popup.condition")}</b>  {ev.BuildConditionLabel(State.Stats)} · {checkAt}\n";
            }
            else if (ev.HasConditions)
            {
                body += $"<b>{GameText.Get("event.popup.condition")}</b>  {ev.BuildConditionLabel(State.Stats)}\n";
            }
            body += $"<b>{successName}</b>  {ev.BuildSuccessEffectLabel()}";
            if (ev.HasConditions || ev.failEffects.Count > 0)
                body += $"\n<b>{ev.failLabel}</b>  {GameEventData.BuildEffectLabel(ev.failEffects)}";
            // 거절 효과가 실패와 같고 이름도 같으면 (예: 안경 수리의 '버티기') 한 줄만 보여준다
            if (ev.declinable && (ev.hasDeclineEffects || DeclineLabel(ev) != ev.failLabel))
                body += $"\n<b>{DeclineLabel(ev)}</b>  {GameEventData.BuildEffectLabel(ev.DeclineEffects)}";
            return body;
        }

        static string CheckAtKey(EventCheckTiming timing) =>
            timing == EventCheckTiming.AtEnd ? "event.popup.checkAtEnd"
            : timing == EventCheckTiming.OnOccur ? "event.popup.checkAtOccur"
            : "event.popup.checkAtStart";

        static string DeclineLabel(GameEventData ev) =>
            string.IsNullOrEmpty(ev.declineLabel) ? GameText.Get("event.declineLabel") : ev.declineLabel;

        /// <summary>
        /// 플레이어가 이벤트를 거절했다 (기획서 8-2의 4번). 시간표에서 이벤트 블록을 빼고, 거절 효과(없으면 실패 효과)를 받는다.
        /// </summary>
        void DeclineEvent(GameEventData ev, ScheduledAction item)
        {
            if (State == null || Phase != GamePhase.Planning) return;
            State.RemoveEvent(item); // 없으면 아무 일도 없다
            // 거절 이름을 따로 정한 이벤트(예: 안경 수리의 '버티기')는 "무엇을 골랐다"로 남긴다
            bool namedChoice = !string.IsNullOrEmpty(ev.declineLabel) && ev.declineLabel != GameText.Get("event.declineLabel");
            Log(Paint(!namedChoice
                ? GameText.Get("event.declinedLog", ("title", ev.title))
                : GameText.Get("event.choseLog", ("title", ev.title), ("label", ev.declineLabel)), EventColor));
            ApplyEvent(CurrentHour, ev, false, DeclineLabel(ev), true, true);
            CheckImmediateEnding();
        }

        /// <summary>
        /// 늦잠으로 시작 시각을 넘겨 이벤트를 놓쳤다 (시험 결시). 알림 창에는 안내만, 페널티는 로그에만 표시한다.
        /// </summary>
        void MissByOversleep(GameEventData ev)
        {
            string wakeTime = GameConfig.FormatHour(State.WakeHour);
            Log(Paint(GameText.Get("event.missedLog", ("wakeTime", wakeTime), ("startTime", GameConfig.FormatHour(ev.startHour)), ("title", ev.title)), BadColor));
            string missed = GameText.Get("event.missedLabel");
            ApplyEvent(CurrentHour, ev, false, missed, false);

            string message = !string.IsNullOrEmpty(ev.missedMessage) ? ev.missedMessage : GameText.Get("event.missedMessage", ("title", ev.title));
            string detail = GameText.Get("event.missedDetail", ("wakeTime", wakeTime), ("wakeNote", State.WakeNote), ("time", ev.TimeLabel));
            ShowPopup(ev, GameEventData.TitleWithResult(ev.title, missed), $"{ev.kind.DisplayName()} · {Config.FormatDate(State.Day)}",
                $"{message}\n\n<size=17>{detail}</size>");
        }

        /// <summary>기상이 늦어져 이미 시간표에 놓인 이벤트의 시작 시각을 넘겼으면 결시 처리한다.</summary>
        void CheckMissedEvents()
        {
            foreach (var item in new List<ScheduledAction>(State.Schedule))
            {
                if (!item.IsEvent || !item.Event.failIfLateForStart || item.StartHour >= State.WakeHour) continue;
                State.RemoveEvent(item);
                MissByOversleep(item.Event);
                if (Phase == GamePhase.Ended) return;
            }
        }

        /// <summary>이벤트 결과 적용 + 로그 + 알림 + 알림 창(showPopup). 쓰러지면 true.</summary>
        /// <param name="declined">플레이어가 거절했다 (거절 효과와 메시지)</param>
        bool ApplyEvent(int hour, GameEventData ev, bool success, string resultNote, bool showPopup = true, bool declined = false)
        {
            int wakeBefore = State.WakeHour;
            if (declined) success = false;
            var result = _resolver.ApplyEventResult(State, ev, success, resultNote, declined);
            if (Phase == GamePhase.Planning) CurrentHour = State.WakeHour; // 감기 몸살로 기상이 늦어졌을 수 있다
            LogResult(hour, result);
            var record = State.EventHistory[State.EventHistory.Count - 1];

            NotifyMoney(ev.title, result.MoneyDelta);
            if (!string.IsNullOrEmpty(ev.resultSender))
                Notify(PhoneApps.Mail, PhoneApps.MailColor, ev.resultSender,
                    GameText.Get("phone.mail.eventResult", ("title", ev.title), ("result", record.ResultLabel)));

            if (showPopup)
            {
                string message = declined ? ev.DeclineMessage : success ? ev.successMessage : ev.failMessage;
                string effects = declined ? GameEventData.BuildEffectLabel(ev.DeclineEffects)
                    : success ? ev.BuildSuccessEffectLabel() : GameEventData.BuildEffectLabel(ev.failEffects);
                // 시간을 쓰지 않는 이벤트는 이 창이 첫 알림이라 설명도 함께 보여준다 (거절할 수 있는 이벤트는 앞 창에서 이미 보여줬다)
                // 생길 때 판정에서 바로 실패한 경우도 이 창이 첫 알림이다
                bool firstPopup = !ev.HasTime || (ev.checkTiming == EventCheckTiming.OnOccur && !success && Phase == GamePhase.Planning);
                string intro = firstPopup && !ev.declinable && !string.IsNullOrEmpty(ev.description) ? $"<size=17>{ev.description}</size>\n\n" : "";
                ShowPopup(ev, GameEventData.TitleWithResult(ev.title, record.ResultLabel), $"{ev.kind.DisplayName()} · {Config.FormatDate(State.Day)}",
                    $"{intro}{message}\n\n<size=18>{effects}</size>");
            }

            // 감기 몸살 등으로 기상이 늦어졌으면, 이미 놓인 시험이 결시가 되는지 확인
            if (Phase == GamePhase.Planning && State.WakeHour > wakeBefore) CheckMissedEvents();

            OnStateChanged?.Invoke();
            return result.Collapsed;
        }

        void ShowPopup(GameEventData ev, string title, string subtitle, string body)
        {
            OnEventPopup?.Invoke(new EventPopupInfo
            {
                Title = title,
                Subtitle = subtitle,
                Body = body,
                Color = ev.placeholderColor,
                Event = ev,
            });
        }

        /// <summary>두 버튼(받아들이기 / 거절) 중 하나를 골라야 닫히는 알림 창.</summary>
        /// <summary>생길 때 판정하는 이벤트는 조건을 못 채우면 받아들일 수 없다 (거절만 고를 수 있다).</summary>
        bool CanAcceptNow(GameEventData ev) => ev.checkTiming != EventCheckTiming.OnOccur || ev.ConditionsMet(State);

        void ShowChoicePopup(GameEventData ev, string title, string subtitle, string body, Action onAccept, Action onDecline, bool acceptEnabled = true)
        {
            OnEventPopup?.Invoke(new EventPopupInfo
            {
                Title = title,
                Subtitle = subtitle,
                Body = body,
                Color = ev.placeholderColor,
                Event = ev,
                AcceptLabel = string.IsNullOrEmpty(ev.acceptButton) ? GameText.Get("event.popup.accept") : ev.acceptButton,
                DeclineLabel = string.IsNullOrEmpty(ev.declineButton) ? GameText.Get("event.popup.decline") : ev.declineButton,
                OnAccept = onAccept ?? (() => { }),
                OnDecline = onDecline,
                AcceptEnabled = acceptEnabled,
            });
        }

        // ───────── 일정 도중 걸려 오는 전화 ─────────

        /// <summary>오늘 전화가 올 시각. 안 오면 -1 (calls.json 의 dailyChance).</summary>
        int RollCallHour()
        {
            var calls = Database.Calls;
            if (calls == null || calls.Callers.Count == 0 || State.SleepHour <= State.WakeHour) return -1;
            if (UnityEngine.Random.value >= calls.DailyChance) return -1;
            return UnityEngine.Random.Range(State.WakeHour, State.SleepHour);
        }

        /// <summary>
        /// 전화가 온다: 휴대폰이 울리고, 알림 창에서 받을지 고를 때까지 하루 진행이 멈춘다.
        /// 받으면 대화가 로그에 한 줄씩 나온다. 결과(스탯 변화)는 알려주지 않는다.
        /// </summary>
        IEnumerator PhoneCall()
        {
            _callCollapsed = false;
            var caller = Database.PickCaller();
            if (caller == null) yield break;

            string name = caller.callerName;
            string time = GameConfig.FormatHour(CurrentHour);
            bool? answer = null;

            IsRinging = true;
            OnIncomingCall?.Invoke(name);
            Log(Paint(GameText.Get("call.incomingLog", ("time", time), ("name", name)), CallColor));
            OnEventPopup?.Invoke(new EventPopupInfo
            {
                Title = GameText.Get("call.popup.title", ("name", name)),
                Subtitle = GameText.Get("call.popup.subtitle", ("time", time), ("date", Config.FormatDate(State.Day))),
                Body = GameText.Get("call.popup.body", ("name", name)),
                Color = CallPopupColor,
                AcceptLabel = GameText.Get("call.popup.accept"),
                DeclineLabel = GameText.Get("call.popup.decline"),
                OnAccept = () => answer = true,
                OnDecline = () => answer = false,
            });
            while (answer == null) yield return null;
            EndRinging();

            ActionResult result;
            if (answer.Value)
            {
                var call = caller.RandomCall();
                Log(Paint(GameText.Get("call.answered", ("time", time), ("name", name)), CallColor));
                float lineSeconds = Database.Calls.LineSeconds;
                foreach (var line in call.lines)
                {
                    yield return Wait(lineSeconds);
                    Log(GameText.Get("call.line", ("line", FormatCallLine(line))));
                }
                yield return Wait(lineSeconds);
                Log(Paint(GameText.Get("call.ended", ("name", name)), CallColor));
                result = _resolver.ApplyHiddenEffects(State, call.effects);
            }
            else
            {
                Log(Paint(!string.IsNullOrEmpty(caller.declineLog) ? $"{time} · {caller.declineLog}"
                    : GameText.Get("call.declined", ("time", time), ("name", name)), CallColor));
                result = _resolver.ApplyHiddenEffects(State, caller.declineEffects);
            }

            LogResult(CurrentHour, result); // 쓰러졌을 때만 줄이 있다
            _callCollapsed = result.Collapsed;
            OnStateChanged?.Invoke();
        }

        void EndRinging()
        {
            if (!IsRinging) return;
            IsRinging = false;
            OnCallEnded?.Invoke();
        }

        /// <summary>"엄마: 밥은 먹었니?" → 말한 사람 이름을 굵게.</summary>
        static string FormatCallLine(string line)
        {
            int colon = line.IndexOf(':');
            if (colon <= 0 || colon > 12) return line;
            return $"<b>{line.Substring(0, colon).Trim()}</b>: {line.Substring(colon + 1).TrimStart()}";
        }

        void LogWake(ActionResolver.WakeResult wake)
        {
            string time = GameConfig.FormatHour(wake.WakeHour);
            foreach (var line in wake.Logs) Log($"{time} · {line}");
            if (wake.LateHours > 0)
            {
                Log(Paint(GameText.Get("wake.lateSummary", ("note", State.WakeNote), ("time", time), ("hours", State.AvailableHours)), BadColor));
                Notify(PhoneApps.Alarm, PhoneApps.AlarmColor, GameText.Get("phone.alarm.title"),
                    GameText.Get("phone.alarm.snoozed", ("time", GameConfig.FormatHour(Config.wakeHour)), ("count", wake.LateHours * 6)));
            }
            else if (wake.FreshMorning)
            {
                Log(Paint(GameText.Get("wake.freshSummary", ("time", time), ("hours", State.AvailableHours)), GoodColor));
            }
        }

        /// <summary>행동 끝: 시작할 때 정한 효과 적용 + 은행 알림. 쓰러지면 true.</summary>
        bool ApplyAction(int hour, ActionPlan plan)
        {
            var action = plan.Action;
            var result = _resolver.Complete(State, plan);
            LogResult(hour, result);

            NotifyMoney(action.MerchantLabel, result.MoneyDelta);
            if (action.HasChance && result.Succeeded && !string.IsNullOrEmpty(action.successAlertMessage))
                Notify(PhoneApps.Mail, PhoneApps.MailColor,
                    string.IsNullOrEmpty(action.successAlertSender) ? action.displayName : action.successAlertSender, action.successAlertMessage);

            OnStateChanged?.Invoke();
            return result.Collapsed;
        }

        /// <summary>행동 시작: 결과를 정하고 로그를 보여준다.</summary>
        ActionPlan BeginAction(int hour, ActionData action)
        {
            var plan = _resolver.Begin(State, action);
            Log($"{GameConfig.FormatHour(hour)} · {plan.Log}");
            return plan;
        }

        void LogResult(int hour, ActionResult result)
        {
            foreach (var line in result.Logs) Log($"{GameConfig.FormatHour(hour)} · {line}");
        }

        bool CheckImmediateEnding()
        {
            var ending = Database.FindEnding(State, EndingTiming.Immediate);
            if (ending == null) return false;
            TriggerEnding(ending);
            return true;
        }

        void TriggerEnding(EndingData ending)
        {
            ExecutingItem = null;
            CurrentAction = null;
            Phase = GamePhase.Ended;
            Ending = ending;
            OnStateChanged?.Invoke();
            StartCoroutine(ShowEndingAfterPause(ending));
        }

        /// <summary>마지막 로그를 읽을 수 있게 잠깐 멈췄다가 엔딩 화면을 띄운다. 읽는 시간이라 속도 2배의 영향을 받지 않는다.</summary>
        IEnumerator ShowEndingAfterPause(EndingData ending)
        {
            yield return new WaitForSeconds(Mathf.Max(0f, Config.endingDelaySeconds));
            Log(GameText.Get("game.ending", ("title", ending != null ? ending.title : GameText.Get("game.endingMissing"))));
            OnEnding?.Invoke(ending);
        }

        // ───────── 휴대폰 알림 ─────────

        /// <summary>돈이 오가면 은행 알림 (음수 = 체크카드 승인, 양수 = 입금).</summary>
        void NotifyMoney(string merchant, int delta)
        {
            if (delta == 0) return;
            Notify(PhoneApps.Bank, PhoneApps.BankColor, GameText.Get(delta < 0 ? "phone.bank.cardTitle" : "phone.bank.depositTitle"),
                GameText.Get("phone.bank.payment", ("merchant", merchant), ("amount", GameText.Won(Mathf.Abs(delta))),
                    ("balance", GameText.Won(State.Stats[StatType.Money]))));
        }

        /// <summary>휴대폰 알림을 보낸다. 이벤트 시스템 등에서 호출.</summary>
        public void Notify(string app, Color appColor, string title, string body)
        {
            var n = new PhoneNotification(app, appColor, title, body, State.Day);
            _notifications.Add(n);
            OnNotification?.Invoke(n);
        }

        // ───────── 디버그 (에디터 인스펙터용) ─────────

        /// <summary>테스트용: 스탯 값을 바로 바꾸고 화면을 갱신한다. 즉시 엔딩 조건(우울도 100 등)도 확인한다.</summary>
        public void DebugSetStat(StatType stat, int value)
        {
            if (State == null || Phase == GamePhase.Ended) return;
            int before = State.Stats[stat];
            State.Stats.Set(stat, value);
            if (State.Stats[stat] == before) return;
            Log($"<color=#8FA8FF>[디버그] {stat.DisplayName()} {stat.FormatValue(before)} → {stat.FormatValue(State.Stats[stat])}</color>");
            OnStateChanged?.Invoke();
            if (Phase == GamePhase.Planning) CheckImmediateEnding();
        }

        /// <summary>테스트용: 날짜를 바꾼다 (계획 중에만). 마지막 날로 옮겨 엔딩을 확인할 때 쓴다.</summary>
        public void DebugSetDay(int day)
        {
            if (State == null || Phase != GamePhase.Planning) return;
            day = Mathf.Clamp(day, 1, Config.totalDays);
            if (day == State.Day) return;
            State.Day = day;
            State.ClearAll(); // 놓아둔 행동이 이벤트 시간과 겹치지 않게 시간표를 비운다
            Log($"<color=#8FA8FF>[디버그] 날짜를 {Config.FormatDate(day)} (D-{Config.totalDays - day})로 바꿨다. 그날 아침 이벤트를 다시 판정한다.</color>");
            RunMorningEvents();
            OnStateChanged?.Invoke();
        }

        /// <summary>
        /// 테스트용: 이벤트를 지금 바로 일으킨다 (계획 중에만). 모든 이벤트(돌발·시즌·필수)에 쓸 수 있다.
        /// 발생 조건(날짜, 확률, 횟수, trigger)은 무시하고, 수행 조건은 지금 스탯으로 판정한다.
        /// 시간을 쓰는 이벤트면 놓아둔 행동과 겹치는 이벤트 블록을 먼저 비운다.
        /// </summary>
        public void DebugTriggerEvent(GameEventData ev)
        {
            if (State == null || ev == null || Phase != GamePhase.Planning) return;
            if (ev.HasTime)
            {
                State.ClearSchedule();
                foreach (var item in new List<ScheduledAction>(State.Schedule))
                    if (item.IsEvent && item.StartHour < ev.EndHour && ev.startHour < item.EndHour)
                        State.RemoveEvent(item);
            }
            Log($"<color=#8FA8FF>[디버그] {Josa.EulReul(ev.title)} 바로 일으킨다.</color>");
            StartEvent(ev);
            OnStateChanged?.Invoke();
        }

        /// <summary>테스트용: 하루 진행 중이면 다음 시간에, 계획 중이면 하루를 시작하자마자 전화가 오게 한다.</summary>
        public void DebugQueueCall()
        {
            if (State == null || Phase == GamePhase.Ended) return;
            if (Database.Calls == null || Database.Calls.Callers.Count == 0)
            {
                Log("<color=#8FA8FF>[디버그] calls.json 에 전화 상대가 없다.</color>");
                return;
            }
            _debugCallPending = true;
            Log($"<color=#8FA8FF>[디버그] {(Phase == GamePhase.Executing ? "다음 시간에" : "하루를 시작하면 바로")} 전화가 온다.</color>");
        }

        /// <summary>테스트용: 지금 스탯으로 바로 꿈을 꾼다 (계획 중에만, 우울도 기준은 무시). 칭찬 카드는 시간표에 놓은 행동으로 만든다.</summary>
        public void DebugStartDream()
        {
            if (State == null || Phase != GamePhase.Planning) return;
            StartCoroutine(DebugDream());
        }

        IEnumerator DebugDream()
        {
            Phase = GamePhase.Executing; // 꿈꾸는 동안 시간표를 건드리지 못하게
            Log("<color=#8FA8FF>[디버그] 꿈을 꾸게 한다.</color>");
            OnStateChanged?.Invoke();
            var ids = new List<string>();
            foreach (var item in State.Schedule)
                if (!item.IsEvent) ids.Add(item.Id);
            DreamResult dream = null;
            yield return DreamRunner.Run(BuildDreamRequest(ids, State.Stats[StatType.Stamina]), r => dream = r);
            Phase = GamePhase.Planning;
            string log = ApplyDream(dream);
            if (log != null) Log(log);
            OnStateChanged?.Invoke();
            CheckImmediateEnding();
        }

        /// <summary>테스트용: JSON(행동, 이벤트, 엔딩, 문구, 전화)을 다시 읽어 바로 반영한다.</summary>
        public void DebugReloadData()
        {
            if (Database == null) return;
            Database.Reload();
            Log("<color=#8FA8FF>[디버그] JSON 을 다시 불러왔다.</color>");
            OnStateChanged?.Invoke();
        }

        const string EventColor = "#C9A8FF";
        const string BadColor = "#FF9C9C";
        const string GoodColor = "#9BE59B";
        const string CallColor = "#9FD3FF";
        static readonly Color CallPopupColor = new Color(0.35f, 0.75f, 0.45f);
        static string Paint(string text, string color) => $"<color={color}>{text}</color>";

        void Log(string message)
        {
            Debug.Log($"[DepressionDefense] {message}");
            OnLog?.Invoke(message);
        }
    }
}
