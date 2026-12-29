using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace DepressionDefense
{
    /// <summary>
    /// 게임 데이터 로더.
    ///  - 행동, 이벤트, 엔딩: Resources/DepressionDefense/Data/ 의 JSON 을 읽어 ScriptableObject 로 만든다 (ContentLoader).
    ///  - 일정 도중 걸려 오는 전화: calls.json.
    ///  - 꿈 미니게임의 말: dream.json.
    ///  - 문구: texts.json (GameText).
    ///  - 밸런스 수치(GameConfig): Resources/DepressionDefense/GameConfig 에셋, 없으면 코드 기본값.
    /// </summary>
    public class GameDatabase
    {
        public const string ResourceRoot = "DepressionDefense";
        /// <summary>빈 시간마다 자동으로 실행되는 '멍때리기' 행동의 id (actions.json 에 있어야 한다).</summary>
        public const string IdleActionId = "idle";

        public GameConfig Config { get; private set; }
        public List<ActionData> Actions { get; private set; }
        public ActionData IdleAction { get; private set; }
        public List<EndingData> Endings { get; private set; }
        public List<GameEventData> Events { get; private set; }
        /// <summary>일정 도중 걸려 오는 전화 (calls.json).</summary>
        public ContentLoader.CallBook Calls { get; private set; }

        /// <summary>꿈 미니게임의 말 (dream.json).</summary>
        public DreamBook Dream { get; private set; }

        /// <summary>전화할 사람을 weight 비율로 무작위로 고른다. 없으면 null.</summary>
        public PhoneCallerData PickCaller()
        {
            float total = 0;
            foreach (var c in Calls.Callers) if (c.RandomCall() != null) total += c.weight;
            if (total <= 0) return null;
            float r = Random.value * total;
            foreach (var c in Calls.Callers)
            {
                if (c.RandomCall() == null) continue;
                r -= c.weight;
                if (r <= 0) return c;
            }
            return Calls.Callers.FindLast(c => c.RandomCall() != null);
        }

        public static GameDatabase Load()
        {
            var db = new GameDatabase();
            db.Config = Resources.Load<GameConfig>($"{ResourceRoot}/GameConfig");
            if (db.Config == null) db.Config = GameConfig.CreateDefault();

            GameText.Load();

            var actions = ContentLoader.LoadActions();
            db.IdleAction = actions.FirstOrDefault(a => a.id == IdleActionId) ?? CreateFallbackIdle();
            actions.Remove(db.IdleAction);
            db.Actions = actions.OrderBy(a => a.category).ThenBy(a => a.sortOrder).ToList();

            db.Endings = ContentLoader.LoadEndings().OrderByDescending(e => e.priority).ToList();
            db.Events = ContentLoader.LoadEvents();
            db.Calls = ContentLoader.LoadCalls();
            db.Dream = ContentLoader.LoadDream();
            return db;
        }

        /// <summary>
        /// 플레이 중에 JSON 을 다시 읽는다. 문구와 수치는 바로 바뀐다.
        /// 행동은 이미 있는 것만 갱신한다 (새로 추가하거나 뺀 행동은 Play 를 다시 시작해야 버튼에 반영된다).
        /// </summary>
        public void Reload()
        {
            GameText.Load();

            var all = new List<ActionData>(Actions) { IdleAction };
            var loaded = ContentLoader.LoadActions(all);
            foreach (var a in loaded)
                if (!all.Contains(a))
                    Debug.LogWarning($"[DepressionDefense] 새 행동 \"{a.id}\" 는 Play 를 다시 시작해야 나타나요.");
            foreach (var a in all)
                if (!loaded.Contains(a))
                    Debug.LogWarning($"[DepressionDefense] actions.json 에 없는 행동 \"{a.id}\" 는 Play 를 다시 시작해야 사라져요.");
            Actions = Actions.OrderBy(a => a.category).ThenBy(a => a.sortOrder).ToList();

            // 이벤트는 같은 리스트 안의 내용을 바꾼다 (EventResolver 가 이 리스트를 들고 있다)
            var events = ContentLoader.LoadEvents(Events);
            Events.Clear();
            Events.AddRange(events);

            Endings = ContentLoader.LoadEndings(Endings).OrderByDescending(e => e.priority).ToList();
            Calls = ContentLoader.LoadCalls(Calls.Callers);
            Dream = ContentLoader.LoadDream();
            Debug.Log($"[DepressionDefense] JSON 다시 불러오기 완료 (행동 {loaded.Count}, 이벤트 {Events.Count}, 엔딩 {Endings.Count}, 전화 상대 {Calls.Callers.Count})");
        }

        static ActionData CreateFallbackIdle()
        {
            Debug.LogWarning($"[DepressionDefense] actions.json 에 id \"{IdleActionId}\" (멍때리기) 행동이 없어서 임시로 만들었어요.");
            var idle = ScriptableObject.CreateInstance<ActionData>();
            idle.name = "Action_" + IdleActionId;
            idle.id = IdleActionId;
            idle.displayName = "멍때리기";
            idle.category = ActionCategory.Life;
            idle.durationHours = 1;
            idle.effects.Add(new StatDelta(StatType.Depression, 2));
            idle.effects.Add(new StatDelta(StatType.Motivation, -2));
            return idle;
        }

        public EndingData FindEnding(GameState state, EndingTiming timing)
        {
            foreach (var e in Endings)
                if (e.timing == timing && e.IsMet(state)) return e;
            return null;
        }
    }
}
