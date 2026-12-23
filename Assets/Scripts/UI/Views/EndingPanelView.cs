using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace DepressionDefense
{
    /// <summary>엔딩 화면. 평소에는 비활성 상태로 씬에 둔다.</summary>
    public class EndingPanelView : MonoBehaviour
    {
        public Image background;
        public TMP_Text title;
        public TMP_Text body;
        public TMP_Text summary;
        public Button restartButton;
        [Tooltip("켜면 엔딩 데이터의 임시 색으로 배경을 칠한다.")]
        public bool autoColor = true;

        public void Show(EndingData ending, GameState state, IEnumerable<ActionData> actions)
        {
            gameObject.SetActive(true);
            transform.SetAsLastSibling();

            if (ending == null)
            {
                if (autoColor && background != null) background.color = Color.black;
                if (title != null) title.text = "엔딩 없음";
                if (body != null) body.text = "조건에 맞는 엔딩 데이터가 없습니다. (조건 없는 기본 엔딩을 추가하세요)";
            }
            else
            {
                if (autoColor && background != null) background.color = ending.placeholderColor;
                if (title != null) title.text = $"<b>{ending.title}</b>";
                if (body != null) body.text = ending.body;
            }

            if (summary != null)
            {
                var counts = new List<string>();
                foreach (var a in actions)
                {
                    int c = state.GetActionCount(a.id);
                    if (c > 0) counts.Add($"{a.displayName} {c}");
                }
                summary.text =
                    $"<b>역량</b>  {state.Stats.ToString(StatGroup.Ability)}\n" +
                    $"<b>마음</b>  {state.Stats.ToString(StatGroup.Mind)}\n" +
                    $"<b>상태</b>  {state.Stats.ToString(StatGroup.State)}\n" +
                    $"<size=16>{string.Join(" · ", counts)}</size>";
            }
        }

        public void Hide()
        {
            gameObject.SetActive(false);
        }
    }
}
