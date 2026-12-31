using TMPro;
using UnityEngine;

namespace DepressionDefense
{
    /// <summary>플레이어가 입력한 응원의 말. 목표인 불안한 말을 향해 휘어 날아간다. 판정은 DreamGame 이 한다.</summary>
    public class DreamBullet : MonoBehaviour
    {
        [SerializeField] internal TMP_Text label;
        [Tooltip("글자 뒤의 바탕 (글자 크기에 맞춰 늘어난다)")]
        [SerializeField] internal SpriteRenderer backdrop;
        [SerializeField] internal float speed = 13f;
        [Tooltip("맞는 범위 (기본 크기일 때 반지름)")]
        [SerializeField] internal float radius = 0.3f;

        public DreamWord Target { get; set; }
        public float Radius => radius * transform.localScale.x;
        Vector2 _direction;
        float _age;

        public void Init(string text, float scale, Vector2 direction, DreamWord target)
        {
            label.text = text;
            label.ForceMeshUpdate();
            backdrop.size = (Vector2)label.textBounds.size + new Vector2(0.26f, 0.16f);
            transform.localScale = Vector3.one * scale;
            _direction = direction.normalized;
            Target = target;
        }

        public void Tick(float dt)
        {
            _age += dt;
            if (Target != null)
            {
                // 시간이 지날수록 급하게 꺾어 목표 둘레를 맴돌지 않게 한다
                Vector2 to = Target.transform.position - transform.position;
                _direction = Vector3.RotateTowards(_direction, to.normalized, (2f + 25f * _age) * dt, 0f);
            }
            transform.position += (Vector3)(_direction * (speed * dt));
        }
    }
}
