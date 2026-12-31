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
        [SerializeField] internal Color normalColor = new Color(0.13f, 0.32f, 0.80f, 1f);
        [SerializeField] internal Color matchColor = new Color(0.25f, 0.62f, 1f, 1f);

        public DreamCard Card { get; private set; }

        public void Show(DreamCard card)
        {
            Card = card;
            gameObject.SetActive(card != null);
            if (card == null) return;
            label.text = card.Text;
            Highlight("");
        }

        public void Highlight(string typedKey)
        {
            bool match = Card != null && typedKey.Length > 0 && Card.Key.StartsWith(typedKey, System.StringComparison.Ordinal);
            background.color = match ? matchColor : normalColor;
        }
    }
}
