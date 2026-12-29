using System;
using UnityEngine;

namespace DepressionDefense
{
    /// <summary>이벤트 알림 창에 띄울 내용 (기획서 8-2: 아침에 알림 창으로 알린다).</summary>
    public class EventPopupInfo
    {
        public string Title;
        /// <summary>예: "필수 이벤트 · 12월 11일 (금)"</summary>
        public string Subtitle;
        public string Body;
        public Color Color;
        public GameEventData Event;

        // ── 선택 (거절할 수 있는 이벤트, 걸려 온 전화) ──
        /// <summary>받아들이는 버튼 글자 (예: 참석한다, 받는다)</summary>
        public string AcceptLabel;
        /// <summary>거절하는 버튼 글자 (예: 가지 않는다, 받지 않는다)</summary>
        public string DeclineLabel;
        public Action OnAccept;
        public Action OnDecline;
        /// <summary>받아들이는 버튼을 누를 수 있는지 (예: 안경 수리에서 돈이 모자라면 '새 안경'을 못 누른다).</summary>
        public bool AcceptEnabled = true;

        /// <summary>두 버튼 중 하나를 골라야 닫히는 창인지.</summary>
        public bool HasChoice => OnAccept != null || OnDecline != null;
    }
}
