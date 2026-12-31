using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace DepressionDefense
{
    /// <summary>
    /// 꿈 미니게임 '마음 지키기' (기획서 10장).
    /// 내려오는 불안한 말을, 카드의 응원을 입력해 만든 탄환으로 맞혀 응원의 말로 바꾼다. 정해진 시간 동안 보호막을 지키면 성공.
    ///  - 메인 게임에서는 DreamRunner 가 씬을 겹쳐 불러온 뒤 Begin 을 부른다.
    ///  - 꿈 씬만 열고 Play 하면 아래 '혼자 시험' 스탯으로 바로 시작하고, 끝나면 다시 시작한다.
    /// </summary>
    public class DreamGame : MonoBehaviour
    {
        const float BigScale = 2.5f;
        const float SplitAngle = 28f;

        [Header("프리팹")]
        [SerializeField] internal DreamWord wordPrefab;
        [SerializeField] internal DreamBullet bulletPrefab;
        [Tooltip("맞았을 때 퍼지는 고리")]
        [SerializeField] internal SpriteRenderer popPrefab;

        [Header("꿈속 세계")]
        [SerializeField] internal Camera dreamCamera;
        [Tooltip("말과 탄환이 생기는 곳")]
        [SerializeField] internal Transform field;
        [SerializeField] internal Transform shield;
        [SerializeField] internal SpriteRenderer shieldFill;
        [SerializeField] internal SpriteRenderer shieldRing;
        [Tooltip("뒤척이는 주인공")]
        [SerializeField] internal Transform sleeper;
        [SerializeField] internal TMP_Text sleepText;
        [Tooltip("성공하면 밝아 오는 새벽빛")]
        [SerializeField] internal SpriteRenderer dawn;
        [Tooltip("반원 보호막의 반지름 (shield 위치가 반원 바닥의 가운데)")]
        [SerializeField] internal float shieldRadius = 2.1f;
        [SerializeField] internal Color shieldColor = new Color(0.45f, 0.80f, 1f);
        [Tooltip("불안한 말이 닿으면 이 색으로 깜빡인다")]
        [SerializeField] internal Color shieldHitColor = new Color(1f, 0.15f, 0.15f);
        [Tooltip("응원으로 바뀐 말이 닿으면 이 색으로 깜빡인다")]
        [SerializeField] internal Color shieldComfortColor = new Color(0.65f, 1f, 0.25f);
        [SerializeField] internal int shieldBlinks = 2;
        [Tooltip("한 번 깜빡일 때 색이 바뀌어 있는 시간(초). 돌아온 시간도 같다")]
        [SerializeField] internal float shieldBlinkSeconds = 0.12f;
        [SerializeField] internal float spawnY = 5.4f;
        [Tooltip("폭발형 탄환이 함께 바꾸는 범위")]
        [SerializeField] internal float burstRadius = 2.8f;

        [Header("화면 글자")]
        [SerializeField] internal DreamInput input;
        [SerializeField] internal DreamCardView[] cards;
        [SerializeField] internal Image timeFill;
        [SerializeField] internal TMP_Text timeText;
        [SerializeField] internal Image shieldBar;
        [SerializeField] internal TMP_Text shieldText;
        [SerializeField] internal TMP_Text traitText;
        [SerializeField] internal TMP_Text hintText;
        [SerializeField] internal TMP_Text placeholderText;
        [Tooltip("시작 안내와 결과 글자")]
        [SerializeField] internal CanvasGroup banner;
        [SerializeField] internal TMP_Text bannerTitle;
        [SerializeField] internal TMP_Text bannerBody;
        [SerializeField] internal float introSeconds = 3.5f;

        [Header("혼자 시험 (꿈 씬만 Play 할 때)")]
        [SerializeField, Range(0, 100)] internal int testDepression = 60;
        [SerializeField, Range(1, 100)] internal int testStamina = 80;
        [SerializeField, Range(0, 100)] internal int testMotivation = 50;
        [SerializeField, Range(0, 100)] internal int testSelfEsteem = 60;
        [SerializeField, Range(0, 100)] internal int testBond = 60;

        readonly List<DreamWord> _words = new List<DreamWord>();
        readonly List<DreamBullet> _bullets = new List<DreamBullet>();
        readonly List<DreamWorry> _worryBag = new List<DreamWorry>();
        DreamRequest _request;
        DreamDeck _deck;
        Action<DreamResult> _onDone;
        bool _playing;
        float _elapsed, _nextSpawn, _shake, _glow, _blink, _hintUntil, _lastSpawnX;
        int _shieldNow, _comforted;
        Color _blinkColor;
        Vector3 _cameraHome, _sleeperHome;

        /// <summary>한 판이 진행 중인지 (안내가 끝난 뒤부터 결과가 정해질 때까지).</summary>
        public bool IsPlaying => _playing;
        public int ShieldNow => _shieldNow;
        public int Comforted => _comforted;
        public float Elapsed => _elapsed;
        Vector2 ShieldCenter => shield.position;

        void Awake()
        {
            _cameraHome = dreamCamera.transform.position;
            _sleeperHome = sleeper.localPosition;
            banner.alpha = 0;
            input.SetListening(false);
            foreach (var c in cards) c.Show(null);
        }

        void Start()
        {
            if (_request != null || GameManager.Instance != null) return;
            UIFactory.EnsureEventSystem();
            var db = GameDatabase.Load();
            var stats = new StatBlock();
            stats.Set(StatType.Depression, testDepression);
            stats.Set(StatType.Stamina, testStamina);
            stats.Set(StatType.Motivation, testMotivation);
            stats.Set(StatType.SelfEsteem, testSelfEsteem);
            stats.Set(StatType.Bond, testBond);
            var praises = db.Actions.Where(a => a.praises.Length > 0).Take(3).Select(a => a.praises[0]).ToList();
            var request = new DreamRequest(db.Config, db.Dream, stats, testStamina, praises);
            void Restart(DreamResult r)
            {
                Debug.Log($"[DepressionDefense] 꿈 시험: {(r.Success ? "성공" : "실패")}, 응원으로 바꾼 말 {r.Comforted}개");
                Begin(request, Restart);
            }
            Begin(request, Restart);
        }

        public void Begin(DreamRequest request, Action<DreamResult> onDone)
        {
            StopAllCoroutines();
            _request = request;
            _onDone = onDone;
            foreach (Transform child in field) Destroy(child.gameObject);
            _words.Clear();
            _bullets.Clear();
            _worryBag.Clear();
            _elapsed = 0;
            _nextSpawn = 0;
            _comforted = 0;
            _glow = 0;
            _blink = 0;
            _shieldNow = request.Shield;
            shield.gameObject.SetActive(true);
            sleepText.text = "zZ";
            dawn.color = WithAlpha(dawn.color, 0);
            hintText.text = "";
            placeholderText.text = GameText.Get("dream.placeholder");
            traitText.text = GameText.Get("dream.traitLabel", ("traits", TraitLabel(request.Trait)));

            _deck = new DreamDeck(request);
            foreach (var c in cards) c.Show(null);
            for (int i = 0; i < cards.Length; i++) cards[i].Show(DrawCard(i));
            input.Submitted = Submit;
            RefreshStatus();
            StartCoroutine(Intro());
        }

        IEnumerator Intro()
        {
            input.SetListening(false);
            bannerTitle.text = GameText.Get("dream.introTitle");
            bannerBody.text = GameText.Get("dream.introBody");
            banner.alpha = 1;
            yield return new WaitForSeconds(introSeconds);
            for (float t = 0; t < 0.4f; t += Time.deltaTime)
            {
                banner.alpha = 1 - t / 0.4f;
                yield return null;
            }
            banner.alpha = 0;
            _playing = true;
            input.SetListening(true);
        }

        static string TraitLabel(DreamTrait trait)
        {
            var names = new List<string>();
            if ((trait & DreamTrait.Big) != 0) names.Add(GameText.Get("dream.traitBig"));
            if ((trait & DreamTrait.Split) != 0) names.Add(GameText.Get("dream.traitSplit"));
            if ((trait & DreamTrait.Burst) != 0) names.Add(GameText.Get("dream.traitBurst"));
            return string.Join(" + ", names);
        }

        // ───────── 응원 입력 ─────────

        /// <summary>앞의 두 장은 칭찬·친구의 말을 먼저 뽑는다. 나머지는 기본 응원.</summary>
        DreamCard DrawCard(int slot)
        {
            var onTable = new HashSet<string>();
            foreach (var c in cards)
                if (c.Card != null) onTable.Add(c.Card.Key);
            return _deck.Draw(slot < 2, onTable);
        }

        /// <summary>카드와 같은 말이면 발사하고 그 카드를 새 카드로 바꾼다.</summary>
        bool Submit(string text)
        {
            if (!_playing) return false;
            string key = DreamCard.Normalize(text);
            for (int i = 0; i < cards.Length; i++)
            {
                if (cards[i].Card == null || cards[i].Card.Key != key) continue;
                Fire(cards[i].Card.Text);
                cards[i].Show(DrawCard(i));
                hintText.text = "";
                return true;
            }
            hintText.text = GameText.Get("dream.hintNoMatch");
            _hintUntil = Time.time + 2f;
            return false;
        }

        void Fire(string text)
        {
            var targets = WorriesByDanger();
            // 이미 다른 탄환이 노리는 말은 뒤로 미룬다
            targets = targets.OrderBy(w => _bullets.Any(b => b.Target == w) ? 1 : 0).ToList();
            float scale = Has(DreamTrait.Big) ? BigScale : 1f;
            Vector2 origin = ShieldCenter + Vector2.up * (shieldRadius * 0.6f);
            Vector2 aim = targets.Count > 0 ? (Vector2)targets[0].transform.position - origin : Vector2.up;
            int count = Has(DreamTrait.Split) ? 3 : 1;
            for (int i = 0; i < count; i++)
            {
                float angle = i == 0 ? 0 : i == 1 ? SplitAngle : -SplitAngle;
                var bullet = Instantiate(bulletPrefab, origin, Quaternion.identity, field);
                bullet.Init(text, scale, Quaternion.Euler(0, 0, angle) * aim, i < targets.Count ? targets[i] : null);
                _bullets.Add(bullet);
            }
        }

        bool Has(DreamTrait trait) => (_request.Trait & trait) != 0;

        /// <summary>보호막에 빨리 닿을 순서의 불안한 말.</summary>
        List<DreamWord> WorriesByDanger() =>
            _words.Where(w => !w.IsComfort).OrderBy(w => w.DistanceTo(ShieldCenter)).ToList();

        // ───────── 진행 ─────────

        void Update()
        {
            if (_request == null) return;
            float dt = Time.deltaTime;
            Animate(dt);
            TickWords(dt);
            TickBullets(dt);
            if (!_playing) return;

            _elapsed += dt;
            if (_elapsed >= _nextSpawn) Spawn();
            string typed = DreamCard.Normalize(input.Text);
            foreach (var c in cards) c.Highlight(typed);
            if (typed.Any(ch => ch >= 'a' && ch <= 'z'))
            {
                hintText.text = GameText.Get("dream.hintEnglish");
                _hintUntil = Time.time + 1f;
            }
            else if (Time.time > _hintUntil) hintText.text = "";
            RefreshStatus();

            if (_shieldNow <= 0) StartCoroutine(Finish(false));
            else if (_elapsed >= _request.Config.dreamSeconds) StartCoroutine(Finish(true));
        }

        void Spawn()
        {
            var cfg = _request.Config;
            _nextSpawn = _elapsed + Mathf.Max(0.3f, Mathf.Lerp(cfg.dreamSpawnSeconds.x, cfg.dreamSpawnSeconds.y, _request.Difficulty));

            if (_worryBag.Count == 0) _worryBag.AddRange(_request.Book.Worries.OrderBy(_ => UnityEngine.Random.value));
            var worry = _worryBag[_worryBag.Count - 1];
            _worryBag.RemoveAt(_worryBag.Count - 1);

            // 방금 나온 자리와 떨어진 곳에서 나온다
            float range = Mathf.Max(1f, Mathf.Min(6.2f, dreamCamera.orthographicSize * dreamCamera.aspect - 2.4f));
            float x = 0;
            for (int i = 0; i < 8; i++)
            {
                x = UnityEngine.Random.Range(-range, range);
                if (Mathf.Abs(x - _lastSpawnX) > range * 0.6f) break;
            }
            _lastSpawnX = x;

            float fall = Mathf.Max(1f, Mathf.Lerp(cfg.dreamFallSeconds.x, cfg.dreamFallSeconds.y, _request.Difficulty));
            var position = new Vector2(x, spawnY);
            var word = Instantiate(wordPrefab, position, Quaternion.identity, field);
            word.Init(worry, Mathf.Max(0.1f, Vector2.Distance(position, ShieldCenter) - shieldRadius) / fall);
            _words.Add(word);
        }

        void TickWords(float dt)
        {
            for (int i = _words.Count - 1; i >= 0; i--)
            {
                var word = _words[i];
                word.Tick(ShieldCenter, dt);
                if (word.DistanceTo(ShieldCenter) > shieldRadius) continue;
                if (word.IsComfort)
                {
                    _glow = Mathf.Min(1f, _glow + 0.12f); // 내려앉은 응원만큼 보호막이 밝아진다
                    // 맞아서 붉게 깜빡이는 중이면 그대로 둔다 (위험 신호가 먼저)
                    if (_blink <= 0 || _blinkColor != shieldHitColor) Blink(shieldComfortColor);
                    Pop(word.transform.position, 1.2f, word.comfortBackdrop);
                }
                else if (_playing)
                {
                    _shieldNow = Mathf.Max(0, _shieldNow - _request.Config.dreamHitDamage);
                    _shake = 1f;
                    Blink(shieldHitColor);
                    Pop(word.transform.position, 1.6f, shieldHitColor);
                }
                _words.RemoveAt(i);
                Destroy(word.gameObject);
            }
        }

        void Blink(Color color)
        {
            _blinkColor = color;
            _blink = shieldBlinks * 2 * shieldBlinkSeconds;
        }

        void TickBullets(float dt)
        {
            for (int i = _bullets.Count - 1; i >= 0; i--)
            {
                var bullet = _bullets[i];
                if (bullet.Target == null || bullet.Target.IsComfort)
                    bullet.Target = WorriesByDanger().FirstOrDefault(w => !_bullets.Any(b => b != bullet && b.Target == w));
                bullet.Tick(dt);
                Vector2 at = bullet.transform.position;
                var touched = _words.Where(w => !w.IsComfort && w.DistanceTo(at) <= bullet.Radius).ToList();
                if (touched.Count > 0)
                {
                    float reach = bullet.Radius;
                    if (Has(DreamTrait.Burst))
                    {
                        reach = burstRadius;
                        touched = _words.Where(w => !w.IsComfort && w.DistanceTo(at) <= burstRadius).ToList();
                    }
                    foreach (var word in touched) Comfort(word);
                    Pop(at, reach * 2f, new Color(1f, 0.85f, 0.5f));
                }
                bool outside = Mathf.Abs(at.y) > spawnY + 2f || Mathf.Abs(at.x) > 14f;
                if (touched.Count == 0 && !outside) continue;
                _bullets.RemoveAt(i);
                Destroy(bullet.gameObject);
            }
        }

        void Comfort(DreamWord word)
        {
            word.TurnToComfort();
            _comforted++;
        }

        IEnumerator Finish(bool success)
        {
            _playing = false;
            input.SetListening(false);
            hintText.text = "";
            RefreshStatus();
            foreach (var b in _bullets) Destroy(b.gameObject);
            _bullets.Clear();

            // 성공: 새벽빛이 밝아 오며 남은 불안이 모두 응원으로 바뀐다. 실패: 보호막이 깨지고 잠에서 깬다.
            if (success)
            {
                foreach (var w in _words)
                    if (!w.IsComfort) Comfort(w);
                sleepText.text = _request.Book.Thanks;
            }
            else
            {
                while (_blink > 0) yield return null; // 마지막으로 맞은 깜빡임을 보여 주고 깨진다
                Pop(ShieldCenter, shieldRadius * 3f, shieldColor);
                shield.gameObject.SetActive(false);
                sleepText.text = "!";
            }
            bannerTitle.text = GameText.Get(success ? "dream.successTitle" : "dream.failTitle");
            bannerBody.text = "";
            float seconds = success ? 4f : 2.5f;
            for (float t = 0; t < seconds; t += Time.deltaTime)
            {
                if (success) dawn.color = WithAlpha(dawn.color, Mathf.SmoothStep(0, 0.85f, t / 2.5f));
                banner.alpha = Mathf.Clamp01(t / 0.6f);
                yield return null;
            }
            var done = _onDone;
            _onDone = null;
            done?.Invoke(new DreamResult { Success = success, Comforted = _comforted });
        }

        // ───────── 연출 ─────────

        void Animate(float dt)
        {
            _shake = Mathf.MoveTowards(_shake, 0, dt * 2.5f);
            dreamCamera.transform.position = _cameraHome + (Vector3)(UnityEngine.Random.insideUnitCircle * (_shake * 0.18f));

            // 응원이 쌓일수록 덜 뒤척인다
            float toss = Mathf.Lerp(5f, 0.5f, _glow);
            sleeper.localRotation = Quaternion.Euler(0, 0, Mathf.Sin(Time.time * 2.2f) * toss * 0.5f);
            sleeper.localPosition = _sleeperHome + Vector3.up * (Mathf.Sin(Time.time * 1.4f) * 0.04f);

            float ratio = Mathf.Clamp01(_shieldNow / (float)_request.Shield);
            _blink = Mathf.Max(0, _blink - dt);
            // 깜빡임 색 → 하늘색을 부드럽게 섞지 않고 딱딱 바꾼다
            bool lit = _blink > 0 && Mathf.CeilToInt(_blink / Mathf.Max(0.01f, shieldBlinkSeconds)) % 2 == 0;
            var color = lit ? _blinkColor : Color.Lerp(shieldColor, Color.white, _glow * 0.35f);
            shieldFill.color = WithAlpha(color, lit ? 0.55f : Mathf.Lerp(0.12f, 0.30f, ratio) + _glow * 0.12f);
            shieldRing.color = WithAlpha(color, lit ? 1f : Mathf.Lerp(0.45f, 1f, ratio));
        }

        void Pop(Vector2 position, float size, Color color)
        {
            StartCoroutine(PopRoutine(Instantiate(popPrefab, position, Quaternion.identity, field), size, color));
        }

        static IEnumerator PopRoutine(SpriteRenderer ring, float size, Color color)
        {
            const float seconds = 0.45f;
            for (float t = 0; t < seconds && ring != null; t += Time.deltaTime)
            {
                float k = t / seconds;
                ring.transform.localScale = Vector3.one * (size * (0.3f + 0.7f * Mathf.Sqrt(k)));
                ring.color = WithAlpha(color, 1 - k);
                yield return null;
            }
            if (ring != null) Destroy(ring.gameObject);
        }

        void RefreshStatus()
        {
            float total = Mathf.Max(1f, _request.Config.dreamSeconds);
            float left = Mathf.Max(0, total - _elapsed);
            timeFill.rectTransform.anchorMax = new Vector2(left / total, 1);
            timeText.text = Mathf.CeilToInt(left).ToString();
            shieldBar.rectTransform.anchorMax = new Vector2(Mathf.Clamp01(_shieldNow / (float)_request.Shield), 1);
            shieldText.text = $"{GameText.Get("dream.shield")} {_shieldNow}";
        }

        static Color WithAlpha(Color c, float a)
        {
            c.a = a;
            return c;
        }
    }
}
