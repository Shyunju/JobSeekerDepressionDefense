using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace DepressionDefense
{
    /// <summary>화면 아래의 응원 카드 한 장. 입력 중인 말로 시작하는 카드는 밝아진다.</summary>
    public class DreamCardView : MonoBehaviour
    {
        [SerializeField] internal Image background;
        [SerializeField] internal TMP_Text label;
        [Tooltip("오늘 한 일 / 친구의 말 꼬리표")]
        [SerializeField] internal TMP_Text tagLabel;
        [SerializeField] internal Color normalColor = new Color(0.20f, 0.20f, 0.36f, 0.92f);
        [SerializeField] internal Color matchColor = new Color(0.85f, 0.58f, 0.25f, 1f);
        [SerializeField] internal Color praiseColor = new Color(0.62f, 0.90f, 0.62f);
        [SerializeField] internal Color friendColor = new Color(0.62f, 0.83f, 1f);

        public DreamCard Card { get; private set; }

        public void Show(DreamCard card)
        {
            Card = card;
            gameObject.SetActive(card != null);
            if (card == null) return;
            label.text = card.Text;
            tagLabel.text = card.Kind == DreamCardKind.Praise ? GameText.Get("dream.tagPraise")
                : card.Kind == DreamCardKind.Friend ? GameText.Get("dream.tagFriend") : "";
            tagLabel.color = card.Kind == DreamCardKind.Friend ? friendColor : praiseColor;
            Highlight("");
        }

        public void Highlight(string typedKey)
        {
            bool match = Card != null && typedKey.Length > 0 && Card.Key.StartsWith(typedKey, System.StringComparison.Ordinal);
            background.color = match ? matchColor : normalColor;
        }
    }
}
