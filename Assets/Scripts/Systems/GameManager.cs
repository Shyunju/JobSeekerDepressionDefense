using System;
using System.Collections;
using UnityEngine;

namespace DepressionDefense
{
    public enum GamePhase
    {
        Planning,  // 스케줄 짜는 중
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
        /// <summary>실행 중인 슬롯 번호 (-1 = 없음)</summary>
        public int ExecutingSlot { get; private set; } = -1;
        public EndingData Ending { get; private set; }

        public event Action OnStateChanged;
        public event Action<string> OnLog;
        public event Action<EndingData> OnEnding;

        ActionResolver _resolver;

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
            ExecutingSlot = -1;
            Phase = GamePhase.Planning;
            Log("<b>취업 준비 1일차.</b> 오늘 하루 일정을 정해보자. (빈 칸은 '멍때리기'가 된다)");
            OnStateChanged?.Invoke();
        }

        // ───────── 스케줄 편집 ─────────

        /// <summary>첫 번째 빈 칸에 행동을 넣는다.</summary>
        public bool AddToSchedule(ActionData action)
        {
            if (Phase != GamePhase.Planning) return false;
            for (int i = 0; i < State.Schedule.Length; i++)
            {
                if (State.Schedule[i] != null) continue;
                State.Schedule[i] = action;
                OnStateChanged?.Invoke();
                return true;
            }
            Log("오늘 일정이 가득 찼다. 칸을 클릭해서 비울 수 있다.");
            return false;
        }

        public void ClearSlot(int index)
        {
            if (Phase != GamePhase.Planning) return;
            if (index < 0 || index >= State.Schedule.Length) return;
            State.Schedule[index] = null;
            OnStateChanged?.Invoke();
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
            Log($"<b>── {State.Day}일차 시작 ──</b>");
            var wait = new WaitForSeconds(Config.secondsPerSlot);

            for (int i = 0; i < State.Schedule.Length; i++)
            {
                ExecutingSlot = i;
                OnStateChanged?.Invoke();
                yield return wait;

                var action = State.Schedule[i] != null ? State.Schedule[i] : Database.IdleAction;
                var result = _resolver.Execute(State, action);
                foreach (var line in result.Logs) Log($"{Config.slotNames[i]} · {line}");
                OnStateChanged?.Invoke();

                if (CheckImmediateEnding()) yield break;
                if (result.Collapsed) break;
            }

            ExecutingSlot = -1;
            yield return wait;

            foreach (var line in _resolver.EndDay(State)) Log(line);
            if (CheckImmediateEnding()) yield break;

            if (State.Day >= Config.totalDays)
            {
                TriggerEnding(Database.FindEnding(State, EndingTiming.Final));
                yield break;
            }

            State.Day++;
            State.ClearSchedule();
            Phase = GamePhase.Planning;
            Log($"<b>{State.Day}일차 아침.</b> (D-{Config.totalDays - State.Day})");
            OnStateChanged?.Invoke();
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
            ExecutingSlot = -1;
            Phase = GamePhase.Ended;
            Ending = ending;
            Log($"<b>엔딩: {(ending != null ? ending.title : "(엔딩 데이터 없음)")}</b>");
            OnStateChanged?.Invoke();
            OnEnding?.Invoke(ending);
        }

        void Log(string message)
        {
            Debug.Log($"[DepressionDefense] {message}");
            OnLog?.Invoke(message);
        }
    }
}
