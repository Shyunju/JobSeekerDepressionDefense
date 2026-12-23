using System;
using System.Collections.Generic;
using UnityEngine;

namespace DepressionDefense
{
    /// <summary>통화 한 번의 대화 내용. 로그에 한 줄씩 나온다.</summary>
    [Serializable]
    public class PhoneCallScript
    {
        [Tooltip("대화 줄. \"엄마: 밥은 먹었어?\" 처럼 '이름: 대사' 로 적으면 이름이 굵게 표시된다.")]
        [TextArea] public string[] lines = new string[0];
        [Tooltip("통화를 받았을 때의 스탯 변화 (플레이어에게 따로 알려주지 않는다)")]
        public List<StatDelta> effects = new List<StatDelta>();
    }

    /// <summary>
    /// 일정 도중 걸려 오는 전화의 상대 (예: 엄마, 친구). calls.json 에서 만들어진다.
    /// 한 사람이 여러 통화 내용을 가질 수 있고, 전화가 올 때 그중 하나를 무작위로 고른다.
    /// </summary>
    public class PhoneCallerData : ScriptableObject
    {
        [Tooltip("전화 화면과 알림 창에 표시되는 이름")]
        public string callerName;
        [Tooltip("여러 사람 중 이 사람이 전화할 가능성 (클수록 자주)")]
        [Min(0)] public float weight = 1f;
        [Tooltip("전화를 받지 않았을 때 로그 (비우면 기본 문구)")]
        [TextArea] public string declineLog;
        [Tooltip("전화를 받지 않았을 때의 스탯 변화 (알려주지 않는다)")]
        public List<StatDelta> declineEffects = new List<StatDelta>();
        public List<PhoneCallScript> calls = new List<PhoneCallScript>();

        public PhoneCallScript RandomCall()
        {
            var usable = calls.FindAll(c => c != null && c.lines != null && c.lines.Length > 0);
            return usable.Count == 0 ? null : usable[UnityEngine.Random.Range(0, usable.Count)];
        }
    }
}
