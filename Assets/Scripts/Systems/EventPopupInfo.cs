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
    }
}
