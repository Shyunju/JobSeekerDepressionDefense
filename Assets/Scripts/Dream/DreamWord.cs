using TMPro;
using UnityEngine;

namespace DepressionDefense
{
    /// <summary>
    /// 꿈속에서 내려오는 불안한 말. 탄환에 맞으면 짝이 되는 응원의 말로 바뀌어 보호막 위로 천천히 내려앉는다.
    /// 도트 그래픽에 맞춰 부드럽게 흐르지 않고 한 칸씩 뚝뚝 끊어 움직인다.
    /// 움직임과 판정은 DreamGame 이 돌린다. 모양은 프리팹(Assets/Prefabs/Dream/DreamWord)에서 바꾼다.
    /// </summary>
    public class DreamWord : MonoBehaviour
    {
        [SerializeField] internal TMP_Text label;
        [Tooltip("글자 뒤의 바탕 (글자 크기에 맞춰 늘어난다)")]
        [SerializeField] internal SpriteRenderer backdrop;
        [SerializeField] internal Color worryColor = Color.black;
        [SerializeField] internal Color worryBackdrop = new Color(1f, 0.33f, 0.30f);
        [SerializeField] internal Color comfortColor = Color.white;
        [SerializeField] internal Color comfortBackdrop = new Color(0.42f, 0.70f, 0.16f);
        [Tooltip("응원으로 바뀐 말이 내려앉는 속도")]
        [SerializeField] internal float comfortSpeed = 1.6f;
        [Tooltip("불안한 말이 한 칸 움직이는 간격(초). 길수록 더 뚝뚝 끊겨 보인다 (내려오는 데 걸리는 시간은 그대로)")]
        [SerializeField] internal float worryStepSeconds = 0.6f;
        [Tooltip("응원으로 바뀐 말이 한 칸 움직이는 간격(초)")]
        [SerializeField] internal float comfortStepSeconds = 0.2f;

        public bool IsComfort { get; private set; }
        string _comfort;
        float _speed;
        float _stepTime;
        float _pop;
        Vector2 _half;

        public void Init(DreamWorry worry, float speed)
        {
            _comfort = worry.Comfort;
            _speed = speed;
            SetLook(worry.Text, worryColor, worryBackdrop);
        }

        void SetLook(string text, Color color, Color back)
        {
            // 한글이 낱말 중간에서 줄바꿈되지 않게 낱말마다 묶는다
            label.text = "<nobr>" + text.Replace(" ", "</nobr> <nobr>") + "</nobr>";
            label.color = color;
            label.ForceMeshUpdate();
            Vector2 size = label.textBounds.size;
            _half = size / 2f + new Vector2(0.10f, 0.06f);
            backdrop.color = back;
            backdrop.size = size + new Vector2(0.32f, 0.21f);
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
            // 시간을 모아 두었다가 한 칸씩 옮긴다
            float step = Mathf.Max(0.02f, IsComfort ? comfortStepSeconds : worryStepSeconds);
            float speed = IsComfort ? comfortSpeed : _speed;
            _stepTime += dt;
            while (_stepTime >= step)
            {
                _stepTime -= step;
                transform.position = Vector2.MoveTowards(transform.position, target, speed * step);
            }
            _pop = Mathf.MoveTowards(_pop, 0, dt * 2.5f);
            transform.localScale = Vector3.one * (_pop > 0.5f ? 1.3f : _pop > 0f ? 1.15f : 1f);
        }

        /// <summary>불안한 말 → 응원의 말.</summary>
        public void TurnToComfort()
        {
            if (IsComfort) return;
            IsComfort = true;
            _pop = 1f;
            _stepTime = 0;
            SetLook(_comfort, comfortColor, comfortBackdrop);
        }
    }
}
