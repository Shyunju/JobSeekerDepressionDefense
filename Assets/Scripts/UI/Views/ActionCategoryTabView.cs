using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace DepressionDefense
{
    /// <summary>행동 목록 카테고리 탭. 누르면 해당 카테고리만 보여준다.</summary>
    public class ActionCategoryTabView : MonoBehaviour
    {
        [Tooltip("켜면 '전체' 탭 (모든 카테고리 표시)")]
        public bool showAll;
        public ActionCategory category;
        public Button button;
        public Image background;
        public TMP_Text label;
        [Tooltip("선택된 탭에만 켜지는 표시 오브젝트")]
        public GameObject selectedMark;
        [Tooltip("켜면 선택 여부에 따라 배경 밝기를 바꾼다.")]
        public bool autoColor = true;
        public Color allTabColor = new Color(0.45f, 0.46f, 0.52f);

        public string DisplayName => showAll ? "전체" : category.DisplayName();

        public bool Matches(ActionCategory c) => showAll || category == c;

        public void SetSelected(bool selected)
        {
            if (selectedMark != null && selectedMark.activeSelf != selected) selectedMark.SetActive(selected);
            if (autoColor && background != null)
            {
                var c = showAll ? allTabColor : category.PlaceholderColor();
                background.color = selected ? c : Color.Lerp(c, new Color(0.15f, 0.15f, 0.18f), 0.55f);
            }
            if (label != null) label.color = selected ? Color.white : new Color(0.8f, 0.8f, 0.82f);
        }
    }
}
