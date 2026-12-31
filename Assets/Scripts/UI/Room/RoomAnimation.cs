using UnityEngine;

namespace DepressionDefense
{
    /// <summary>
    /// 방 안의 주인공 모습 하나 (예: 침대에 앉음, 책상 앞 뒷모습). 스프라이트 여러 장을 차례로 보여준다.
    ///  - frames 에 그림을 넣으면 그 그림이 재생되고, 비어 있으면 area 자리에 사각형을 보여준다.
    ///  - 그림은 방 전체 크기(168×126) 투명 캔버스가 기본이다 (방 레이어 도구의 결과). 그보다 작은 그림은 area 자리에 넣는다.
    /// 새로 만들기: Project 창 우클릭 > Create > DepressionDefense > 방 애니메이션
    /// </summary>
    [CreateAssetMenu(menuName = "DepressionDefense/방 애니메이션", fileName = "NewRoomAnimation")]
    public class RoomAnimation : ScriptableObject
    {
        /// <summary>방 캔버스 크기 (도트).</summary>
        public static readonly Vector2Int Canvas = new Vector2Int(168, 126);

        [Tooltip("끄면 방에 주인공이 보이지 않는다 (외출)")]
        public bool visible = true;
        [Tooltip("차례로 보여줄 그림. 한 장이면 멈춘 그림, 비우면 임시 사각형")]
        public Sprite[] frames = new Sprite[0];
        [Tooltip("1초에 보여줄 그림 수")]
        [Min(0.1f)] public float framesPerSecond = 4f;
        [Tooltip("끄면 마지막 그림에서 멈춘다")]
        public bool loop = true;

        [Header("그림이 없을 때의 사각형 (168×126 도트, 왼쪽 위가 0,0)")]
        public RectInt area = new RectInt(18, 62, 22, 32);
        public Color placeholderColor = new Color(1f, 0.85f, 0.45f);

        public bool HasFrames => frames != null && frames.Length > 0;

        /// <summary>시작한 지 seconds 초가 지났을 때의 그림. 그림이 없으면 null.</summary>
        public Sprite FrameAt(float seconds)
        {
            if (!HasFrames) return null;
            int index = Mathf.FloorToInt(Mathf.Max(0, seconds) * framesPerSecond);
            return frames[loop ? index % frames.Length : Mathf.Min(index, frames.Length - 1)];
        }
    }
}
