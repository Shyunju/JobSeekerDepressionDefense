using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace DepressionDefense
{
    /// <summary>행동 스크롤 목록 안의 카테고리 묶음 (제목 + 버튼 그리드).</summary>
    public class ActionCategorySectionView : MonoBehaviour
    {
        public ActionCategory category;
        [Tooltip("카테고리 제목 배경")]
        public Image headerBackground;
        public TMP_Text headerLabel;
        [Tooltip("이 카테고리의 행동 버튼들이 들어가는 부모 (GridLayoutGroup)")]
        public Transform buttonContainer;
        [Tooltip("켜면 실행 시 제목 배경을 카테고리 색으로 칠한다.")]
        public bool autoColor = true;

        public void Refresh(int actionCount)
        {
            if (headerLabel != null)
                headerLabel.text = $"<b>{category.DisplayName()}</b>  <size=16>({actionCount})</size>";
            if (autoColor && headerBackground != null)
                headerBackground.color = category.PlaceholderColor();
        }
    }
}
