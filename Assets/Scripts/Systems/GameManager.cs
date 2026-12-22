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

        ActionResolver _resolver;
        EventResolver _events;
        /// <summary>이벤트 규칙 (달력 UI 에서 날짜별 이벤트를 조회할 때 사용).</summary>
        public EventResolver Events => _events;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void AutoBootstrap()
        {
            if (FindAnyObjectByType<GameManager>() != null) return;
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
            State = new GameState(Config);
            Ending = null;
            ExecutingItem = null;
            _notifications.Clear();
            _events.PlanNewGame(State);
            StartMorning(null);
            Log($"<b>{Config.FormatDate(State.Day)}.</b> 올해 안에 취업해보자! 행동을 시간표에 끌어다 놓아 하루를 계획하자. (빈 시간은 '멍때리기'가 된다)");
            Notify(PhoneApps.Message, PhoneApps.MessageColor, "엄마", "오늘부터 다시 시작이지? 엄마가 응원할게!");
            RunMorningEvents();
            OnStateChanged?.Invoke();
        }

        /// <param name="wake">기상 이벤트 판정 결과. null 이면 기본 기상 (첫날).</param>
        void StartMorning(ActionResolver.WakeResult wake)
        {
            State.NormalWakeHour = Config.wakeHour;
            State.WakeHour = wake != null ? wake.WakeHour : Config.wakeHour;
            State.WakeNote = wake != null ? wake.Note : "";
            State.SleepHour = Config.sleepHour;
            State.ClearAll();
            CurrentHour = State.WakeHour;
            ExecutingItem = null;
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
                Log($"{Josa.EunNeun(action.displayName)} {action.UnlockConditionLabel}이어야 할 수 있다.");
                return false;
            }
            int hour = State.FindFirstFit(action);
            if (hour < 0)
            {
                Log($"{Josa.IGa(action.displayName)} 들어갈 {action.DurationLabel}의 빈 시간이 없다.");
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
            Log($"<b>── {Config.FormatDate(State.Day)} 시작 ──</b>");
            var wait = new WaitForSeconds(Config.secondsPerHour);
            bool collapsed = false;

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
                    if (ev.checkTiming == EventCheckTiming.AtStart)
                    {
                        eventSuccess = ev.ConditionsMet(State);
                        if (!eventSuccess)
                            Log($"{GameConfig.FormatHour(hour)} · {ev.title}: 조건을 채우지 못했다. ({ev.BuildConditionLabel(State.Stats)})");
                    }
                }
                else
                {
                    bool afford = item != null && _resolver.CanAfford(State, item.Action);
                    if (item != null && !afford)
                    {
                        LogResult(hour, _resolver.FailToAfford(State, item.Action));
                        Notify(PhoneApps.Bank, PhoneApps.BankColor, "결제 실패",
                            $"{item.Action.MerchantLabel} {item.Action.MoneyCost:N0}원 · 잔액이 부족합니다");
                        if (CheckImmediateEnding()) yield break;
                    }

                    // 돈이 없어 못 한 행동의 시간은 멍때리기로 보낸다
                    action = item != null && afford ? item.Action : Database.IdleAction;
                    duration = item != null ? item.Duration : 1;
                    ExecutingItem = item != null && afford ? item : null;
                }

                for (int i = 0; i < duration && !collapsed; i++)
                {
                    CurrentHour = hour + i;
                    OnStateChanged?.Invoke();
                    yield return wait;

                    var upkeep = _resolver.ApplyHourlyUpkeep(State);
                    LogResult(CurrentHour, upkeep);
                    collapsed = upkeep.Collapsed;
                    if (CheckImmediateEnding()) yield break;

                    // 빈 시간(멍때리기)은 1시간마다 효과 적용
                    if (action == Database.IdleAction && !collapsed)
                        collapsed = ApplyAction(CurrentHour, action);
                    if (CheckImmediateEnding()) yield break;
                }

                // 행동은 끝난 시점에 효과를 한 번에 적용한다 (중단 없음)
                if (ev == null && action != Database.IdleAction && !collapsed)
                {
                    collapsed = ApplyAction(hour + duration - 1, action);
                    if (CheckImmediateEnding()) yield break;
                }

                // 이벤트 결과 (쓰러져서 끝까지 못 하면 실패)
                if (ev != null)
                {
                    if (ev.checkTiming == EventCheckTiming.AtEnd && !collapsed) eventSuccess = ev.ConditionsMet(State);
                    bool eventCollapsed = ApplyEvent(Mathf.Min(CurrentHour, hour + duration - 1), ev, eventSuccess && !collapsed, collapsed ? "중도 포기" : null);
                    collapsed |= eventCollapsed;
                    if (CheckImmediateEnding()) yield break;
                }

                hour += duration;
            }

            ExecutingItem = null;
            CurrentHour = State.SleepHour;
            OnStateChanged?.Invoke();
            yield return wait;

            var night = _resolver.EndDay(State);
            foreach (var line in night.Logs) Log(line);
            if (night.LivingCostPaid > 0)
                Notify(PhoneApps.Bank, PhoneApps.BankColor, "자동이체 출금",
                    $"생활비 {night.LivingCostPaid:N0}원 · 잔액 {State.Stats[StatType.Money]:N0}원");
            if (night.Broke)
                Notify(PhoneApps.Bank, PhoneApps.BankColor, "잔액 부족", "생활비 자동이체에 실패했습니다.");
            if (CheckImmediateEnding()) yield break;

            if (State.Day >= Config.totalDays)
            {
                TriggerEnding(Database.FindEnding(State, EndingTiming.Final));
                yield break;
            }

            State.Day++;
            var wake = _resolver.DetermineWake(State);
            StartMorning(wake);
            Log($"<b>{Config.FormatDate(State.Day)} 아침.</b> (D-{Config.totalDays - State.Day})");
            LogWake(wake);
            if (UnityEngine.Random.value < Config.parentMessageChance)
                Notify(PhoneApps.Message, PhoneApps.MessageColor, "엄마", PhoneApps.RandomParentMessage());
            RunMorningEvents();
            OnStateChanged?.Invoke();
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
                        $"{ev.noticeMessage}\n조건: {ev.BuildConditionLabel(State.Stats, false)}");
                else
                    Notify(PhoneApps.Message, PhoneApps.MessageColor, ev.noticeSender, ev.noticeMessage);
                Log($"<color=#C9A8FF>[예고] {when} {ev.title} · {ev.TimeLabel} · 조건: {ev.BuildConditionLabel(State.Stats)}</color>");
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
                Notify(PhoneApps.Message, PhoneApps.MessageColor, ev.startSender, ev.startMessage);

            // 시간을 쓰지 않는 이벤트: 바로 판정, 바로 적용
            if (!ev.HasTime)
            {
                ApplyEvent(CurrentHour, ev, ev.ConditionsMet(State), null);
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
                Log($"{ev.title}: 시간이 맞지 않아 이번에는 생기지 않았다.");
                return;
            }

            Log($"<color=#C9A8FF>[이벤트] 오늘 {ev.TimeLabel}에 {Josa.IGa(ev.title)} 있다. 그 시간에는 다른 행동을 놓을 수 없다.</color>");
            var body = $"{ev.description}\n\n" +
                       $"<b>시간</b>  {ev.TimeLabel} (시간표에 고정)\n" +
                       $"<b>조건</b>  {ev.BuildConditionLabel(State.Stats)}{(ev.checkTiming == EventCheckTiming.AtEnd ? " · 끝날 때 판정" : " · 시작할 때 판정")}\n" +
                       $"<b>{(string.IsNullOrEmpty(ev.successLabel) ? "효과" : ev.successLabel)}</b>  {ev.BuildSuccessEffectLabel()}\n" +
                       $"<b>{ev.failLabel}</b>  {GameEventData.BuildEffectLabel(ev.failEffects)}";
            ShowPopup(ev, ev.title, subtitle, body);
        }

        /// <summary>
        /// 늦잠으로 시작 시각을 넘겨 이벤트를 놓쳤다 (시험 결시). 알림 창에는 안내만, 페널티는 로그에만 표시한다.
        /// </summary>
        void MissByOversleep(GameEventData ev)
        {
            Log($"<color=#FF9C9C>{GameConfig.FormatHour(State.WakeHour)}에 일어나 {GameConfig.FormatHour(ev.startHour)}에 시작하는 {Josa.EulReul(ev.title)} 놓쳤다.</color>");
            ApplyEvent(CurrentHour, ev, false, "결시", false);

            string message = !string.IsNullOrEmpty(ev.missedMessage) ? ev.missedMessage : $"오늘 {Josa.EulReul(ev.title)} 늦잠으로 인해 치르지 못했다.";
            string wake = string.IsNullOrEmpty(State.WakeNote) ? "" : $" ({State.WakeNote})";
            ShowPopup(ev, GameEventData.TitleWithResult(ev.title, "결시"), $"{ev.kind.DisplayName()} · {Config.FormatDate(State.Day)}",
                $"{message}\n\n<size=17>{GameConfig.FormatHour(State.WakeHour)}에 일어났다{wake}. 원래 시험 시간({ev.TimeLabel})에는 다른 행동을 해도 된다.</size>");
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
        bool ApplyEvent(int hour, GameEventData ev, bool success, string resultNote, bool showPopup = true)
        {
            int wakeBefore = State.WakeHour;
            var result = _resolver.ApplyEventResult(State, ev, success, resultNote);
            if (Phase == GamePhase.Planning) CurrentHour = State.WakeHour; // 감기 몸살로 기상이 늦어졌을 수 있다
            LogResult(hour, result);
            var record = State.EventHistory[State.EventHistory.Count - 1];

            if (result.MoneyDelta < 0)
                Notify(PhoneApps.Bank, PhoneApps.BankColor, "체크카드 승인",
                    $"{ev.title} {-result.MoneyDelta:N0}원 · 잔액 {State.Stats[StatType.Money]:N0}원");
            else if (result.MoneyDelta > 0)
                Notify(PhoneApps.Bank, PhoneApps.BankColor, "입금",
                    $"{ev.title} {result.MoneyDelta:N0}원 · 잔액 {State.Stats[StatType.Money]:N0}원");
            if (!string.IsNullOrEmpty(ev.resultSender))
                Notify(PhoneApps.Mail, PhoneApps.MailColor, ev.resultSender, $"{ev.title} 결과: {record.ResultLabel}");

            if (showPopup)
            {
                string message = success ? ev.successMessage : ev.failMessage;
                string effects = success ? ev.BuildSuccessEffectLabel() : GameEventData.BuildEffectLabel(ev.failEffects);
                // 시간을 쓰지 않는 이벤트는 이 창이 첫 알림이라 설명도 함께 보여준다
                string intro = !ev.HasTime && !string.IsNullOrEmpty(ev.description) ? $"<size=17>{ev.description}</size>\n\n" : "";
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

        void LogWake(ActionResolver.WakeResult wake)
        {
            string time = GameConfig.FormatHour(wake.WakeHour);
            foreach (var line in wake.Logs) Log($"{time} · {line}");
            if (wake.LateHours > 0)
            {
                Log($"<color=#FF9C9C>{wake.Note}: {time}에 일어났다. 오늘은 {State.AvailableHours}시간뿐이다.</color>");
                Notify(PhoneApps.Alarm, PhoneApps.AlarmColor, "알람",
                    $"{GameConfig.FormatHour(Config.wakeHour)} 알람 · 다시 알림을 {wake.LateHours * 6}번 미뤘습니다");
            }
            else if (wake.FreshMorning)
            {
                Log($"<color=#9BE59B>상쾌한 아침: {time}에 일어났다! 오늘은 {State.AvailableHours}시간을 쓸 수 있다.</color>");
            }
        }

        /// <summary>행동 효과 적용 + 로그 + 은행 알림. 쓰러지면 true.</summary>
        bool ApplyAction(int hour, ActionData action)
        {
            var result = _resolver.Complete(State, action);
            LogResult(hour, result);

            if (result.MoneyDelta < 0)
                Notify(PhoneApps.Bank, PhoneApps.BankColor, "체크카드 승인",
                    $"{action.MerchantLabel} {-result.MoneyDelta:N0}원 · 잔액 {State.Stats[StatType.Money]:N0}원");
            else if (result.MoneyDelta > 0)
                Notify(PhoneApps.Bank, PhoneApps.BankColor, "입금",
                    $"{action.MerchantLabel} {result.MoneyDelta:N0}원 · 잔액 {State.Stats[StatType.Money]:N0}원");

            OnStateChanged?.Invoke();
            return result.Collapsed;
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
            Phase = GamePhase.Ended;
            Ending = ending;
            Log($"<b>엔딩: {(ending != null ? ending.title : "(엔딩 데이터 없음)")}</b>");
            OnStateChanged?.Invoke();
            OnEnding?.Invoke(ending);
        }

        // ───────── 휴대폰 알림 ─────────

        /// <summary>휴대폰 알림을 보낸다. 이벤트 시스템 등에서 호출.</summary>
        public void Notify(string app, Color appColor, string title, string body)
        {
            var n = new PhoneNotification(app, appColor, title, body, State.Day, CurrentHour);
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
        /// 테스트용: 이벤트를 지금 바로 일으킨다 (계획 중에만). 돌발 이벤트 확인용.
        /// 시간을 쓰는 이벤트면 놓아둔 행동을 먼저 비운다. 발생 횟수 제한과 조건은 무시한다.
        /// </summary>
        public void DebugTriggerEvent(GameEventData ev)
        {
            if (State == null || ev == null || Phase != GamePhase.Planning) return;
            if (ev.HasTime) State.ClearSchedule();
            Log($"<color=#8FA8FF>[디버그] {Josa.EulReul(ev.title)} 바로 일으킨다.</color>");
            StartEvent(ev);
            OnStateChanged?.Invoke();
        }

        void Log(string message)
        {
            Debug.Log($"[DepressionDefense] {message}");
            OnLog?.Invoke(message);
        }
    }
}
