using UnityEngine;
using UnityEngine.UI;

namespace DepressionDefense
{
    /// <summary>
    /// 방(RoomView) 안의 주인공. 지금 하는 행동에 맞는 RoomAnimation 을 골라 재생한다.
    /// 행동 → 애니메이션 연결은 RoomAnimationSet 에셋에서 바꾼다. 이 스크립트는 고치지 않아도 된다.
    /// </summary>
    public class RoomCharacterView : MonoBehaviour
    {
        [Tooltip("주인공 그림. 부모는 방 전체 크기(168×126 비율)여야 한다")]
        [SerializeField] internal Image image;
        [Tooltip("비워두면 Resources/DepressionDefense/Room/RoomAnimationSet 을 쓴다")]
        [SerializeField] internal RoomAnimationSet animationSet;

        float _time;

        public RoomAnimation Current { get; private set; }
        /// <summary>디버그: 비어 있지 않으면 진행 상황과 상관없이 이 행동의 모습을 보여준다.</summary>
        public string PreviewActionId { get; private set; } = "";

        RoomAnimationSet Set
        {
            get
            {
                if (animationSet == null) animationSet = Resources.Load<RoomAnimationSet>(RoomAnimationSet.ResourcePath);
                return animationSet;
            }
        }

        /// <summary>게임 상태가 바뀔 때마다 GameUI 가 부른다. 같은 애니메이션이면 끊지 않고 이어서 재생한다.</summary>
        public void Refresh(GameManager gm)
        {
            var set = Set;
            if (set == null) return;
            if (PreviewActionId.Length > 0) Play(set.ForAction(PreviewActionId));
            else if (gm.ExecutingItem != null && gm.ExecutingItem.IsEvent) Play(set.eventBlock != null ? set.eventBlock : set.planning);
            else if (gm.CurrentAction != null) Play(set.ForAction(gm.CurrentAction.id));
            else Play(set.planning);
        }

        public void Preview(string actionId, GameManager gm)
        {
            PreviewActionId = actionId ?? "";
            Refresh(gm);
        }

        public void Play(RoomAnimation animation)
        {
            if (animation == Current) return;
            Current = animation;
            _time = 0;
            Render();
        }

        void Update()
        {
            if (Current == null || !Current.visible || !Current.HasFrames) return;
            _time += Time.deltaTime;
            Render();
        }

        void Render()
        {
            if (image == null) return;
            image.enabled = Current != null && Current.visible;
            if (!image.enabled) return;

            var sprite = Current.FrameAt(_time);
            image.sprite = sprite;
            image.color = sprite != null ? Color.white : Current.placeholderColor;

            // 방 전체 크기의 그림은 방에 꽉 채우고, 그 밖에는 area 자리에 넣는다
            Vector2 canvas = RoomAnimation.Canvas;
            var area = sprite != null && sprite.rect.size == canvas
                ? new RectInt(Vector2Int.zero, RoomAnimation.Canvas)
                : Current.area;
            var rt = image.rectTransform;
            rt.anchorMin = new Vector2(area.xMin / canvas.x, 1f - area.yMax / canvas.y);
            rt.anchorMax = new Vector2(area.xMax / canvas.x, 1f - area.yMin / canvas.y);
            rt.offsetMin = rt.offsetMax = Vector2.zero;
        }
    }
}
