using TMPro;
using UnityEngine;

namespace DepressionDefense
{
    /// <summary>
    /// 꿈속에서 내려오는 불안한 말. 탄환에 맞으면 짝이 되는 응원의 말로 바뀌어 보호막 위로 천천히 내려앉는다.
    /// 움직임과 판정은 DreamGame 이 돌린다. 모양은 프리팹(Assets/Prefabs/Dream/DreamWord)에서 바꾼다.
    /// </summary>
    public class DreamWord : MonoBehaviour
    {
        [SerializeField] internal TMP_Text label;
        [Tooltip("글자 뒤의 그림자 (글자 크기에 맞춰 늘어난다)")]
        [SerializeField] internal SpriteRenderer backdrop;
        [SerializeField] internal Color worryColor = new Color(0.80f, 0.78f, 0.92f);
        [SerializeField] internal Color worryBackdrop = new Color(0.10f, 0.06f, 0.20f, 0.75f);
        [SerializeField] internal Color comfortColor = new Color(1f, 0.93f, 0.70f);
        [SerializeField] internal Color comfortBackdrop = new Color(1f, 0.75f, 0.35f, 0.28f);
        [Tooltip("응원으로 바뀐 말이 내려앉는 속도")]
        [SerializeField] internal float comfortSpeed = 1.6f;

        public bool IsComfort { get; private set; }
        string _comfort;
        float _speed;
        float _age;
        float _pop;
        Vector2 _half;

        public void Init(DreamWorry worry, float speed)
        {
            _comfort = worry.Comfort;
            _speed = speed;
            _age = Random.value * 10f;
            SetLook(worry.Text, worryColor, worryBackdrop);
        }

        void SetLook(string text, Color color, Color back)
        {
            // 한글이 낱말 중간에서 줄바꿈되지 않게 낱말마다 묶는다
            label.text = "<nobr>" + text.Replace(" ", "</nobr> <nobr>") + "</nobr>";
            label.color = color;
            label.ForceMeshUpdate();
            Vector2 size = label.textBounds.size;
            _half = size / 2f + new Vector2(0.12f, 0.08f);
            backdrop.color = back;
            backdrop.size = size + new Vector2(0.7f, 0.45f);
        }

        /// <summary>글자 네모에서 point 와 가장 가까운 점까지의 거리.</summary>
        public float DistanceTo(Vector2 point)
        {
            Vector2 d = point - (Vector2)transform.position;
            d.x = Mathf.Max(0, Mathf.Abs(d.x) - _half.x);
            d.y = Mathf.Max(0, Mathf.Abs(d.y) - _half.y);
            return d.magnitude;
        }

        public void Tick(Vector2 target, float dt)
        {
            _age += dt;
            float speed = IsComfort ? comfortSpeed : _speed;
            transform.position = Vector2.MoveTowards(transform.position, target, speed * dt);
            label.transform.localRotation = Quaternion.Euler(0, 0, Mathf.Sin(_age * 1.3f) * (IsComfort ? 1f : 2.5f));
            _pop = Mathf.MoveTowards(_pop, 0, dt * 2.5f);
            transform.localScale = Vector3.one * (1f + _pop * 0.35f);
        }

        /// <summary>불안한 말 → 응원의 말.</summary>
        public void TurnToComfort()
        {
            if (IsComfort) return;
            IsComfort = true;
            _pop = 1f;
            SetLook(_comfort, comfortColor, comfortBackdrop);
        }
    }
}
