using System;
using System.Collections.Generic;
using UnityEngine;

namespace DepressionDefense
{
    /// <summary>
    /// 어떤 상황에 어떤 방 애니메이션을 쓸지 정한 표 (Resources/DepressionDefense/Room/RoomAnimationSet).
    /// 여러 행동이 같은 애니메이션을 써도 되고, 행동 하나만 다른 애니메이션으로 바꿔 끼워도 된다.
    /// </summary>
    public class RoomAnimationSet : ScriptableObject
    {
        public const string ResourcePath = "DepressionDefense/Room/RoomAnimationSet";

        [Serializable]
        public class Entry
        {
            [Tooltip("actions.json 의 행동 id")]
            public string actionId;
            [Tooltip("알아보기 위한 이름 (게임에는 쓰이지 않는다)")]
            public string note;
            public RoomAnimation animation;
        }

        [Tooltip("일과를 짜는 중. 표에 없거나 애니메이션이 비어 있는 행동도 이것을 쓴다")]
        public RoomAnimation planning;
        [Tooltip("시간표의 이벤트(시험, 파티 등)를 하는 중")]
        public RoomAnimation eventBlock;
        public List<Entry> actions = new List<Entry>();

        public RoomAnimation ForAction(string actionId)
        {
            var entry = actions.Find(e => e.actionId == actionId);
            return entry != null && entry.animation != null ? entry.animation : planning;
        }
    }
}
