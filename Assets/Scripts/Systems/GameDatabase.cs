using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace DepressionDefense
{
    /// <summary>
    /// 게임 데이터 로더. Resources/DepressionDefense 아래 에셋을 우선 사용하고,
    /// 없으면 DefaultContent 의 코드 기본값을 사용한다.
    /// </summary>
    public class GameDatabase
    {
        public const string ResourceRoot = "DepressionDefense";

        public GameConfig Config { get; private set; }
        public List<ActionData> Actions { get; private set; }
        public ActionData IdleAction { get; private set; }
        public List<EndingData> Endings { get; private set; }
        public List<GameEventData> Events { get; private set; }

        public static GameDatabase Load()
        {
            var db = new GameDatabase();

            db.Config = Resources.Load<GameConfig>($"{ResourceRoot}/GameConfig");
            if (db.Config == null) db.Config = GameConfig.CreateDefault();

            var actions = Resources.LoadAll<ActionData>($"{ResourceRoot}/Actions").ToList();
            if (actions.Count == 0) actions = DefaultContent.CreateActions();
            db.IdleAction = actions.FirstOrDefault(a => a.id == DefaultContent.IdleActionId) ?? DefaultContent.CreateIdleAction();
            actions.Remove(db.IdleAction);
            db.Actions = actions.OrderBy(a => a.category).ThenBy(a => a.sortOrder).ToList();

            var endings = Resources.LoadAll<EndingData>($"{ResourceRoot}/Endings").ToList();
            if (endings.Count == 0) endings = DefaultContent.CreateEndings();
            db.Endings = endings.OrderByDescending(e => e.priority).ToList();

            var events = Resources.LoadAll<GameEventData>($"{ResourceRoot}/Events").ToList();
            if (events.Count == 0) events = DefaultContent.CreateEvents();
            db.Events = events;

            return db;
        }

        public EndingData FindEnding(GameState state, EndingTiming timing)
        {
            foreach (var e in Endings)
                if (e.timing == timing && e.IsMet(state)) return e;
            return null;
        }
    }
}
