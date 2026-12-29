using System;
using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace DepressionDefense
{
    /// <summary>
    /// 메인 씬을 그대로 둔 채 꿈 씬을 겹쳐 불러와 한 판을 진행하고 돌아온다.
    /// 어두워짐 → 메인 화면(캔버스, 카메라) 숨김 + 꿈 씬 불러오기 → 밝아짐 → 미니게임 → 반대 순서로 돌아옴.
    /// 꿈 씬을 불러오지 못하면 결과 없이(null) 끝나 하루가 그대로 이어진다.
    /// </summary>
    public static class DreamRunner
    {
        public const string SceneName = "DreamScene";
        const float FadeSeconds = 0.8f;

        static Canvas _mainCanvas;
        static Camera _mainCamera;
        static Image _fade;

        public static bool IsRunning { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            IsRunning = false;
            _mainCanvas = null;
            _mainCamera = null;
            _fade = null;
        }

        public static IEnumerator Run(DreamRequest request, Action<DreamResult> onDone)
        {
            if (IsRunning || !request.Book.IsPlayable) yield break;
            if (!Application.CanStreamedLevelBeLoaded(SceneName))
            {
                Debug.LogError($"[DepressionDefense] 꿈 씬({SceneName})이 빌드 설정에 없어서 꿈을 건너뛰어요. 메뉴 '꿈 미니게임 씬 만들기'를 실행해 주세요.");
                yield break;
            }

            IsRunning = true;
            yield return Fade(0f, 1f);

            var ui = UnityEngine.Object.FindAnyObjectByType<GameUI>();
            _mainCanvas = ui != null ? ui.GetComponentInParent<Canvas>() : null;
            if (_mainCanvas != null) _mainCanvas = _mainCanvas.rootCanvas;
            _mainCamera = Camera.main;
            yield return SceneManager.LoadSceneAsync(SceneName, LoadSceneMode.Additive);
            SetMainVisible(false);

            DreamResult result = null;
            var game = UnityEngine.Object.FindAnyObjectByType<DreamGame>();
            if (game != null)
            {
                game.Begin(request, r => result = r);
                yield return Fade(1f, 0f);
                while (result == null && game != null) yield return null;
                yield return Fade(0f, 1f);
            }
            else Debug.LogError($"[DepressionDefense] {SceneName} 에 DreamGame 이 없어요.");

            yield return SceneManager.UnloadSceneAsync(SceneName);
            SetMainVisible(true);
            onDone(result);
            IsRunning = false;
            yield return Fade(1f, 0f);
            DestroyFade();
        }

        /// <summary>새 게임 등으로 도중에 멈출 때 화면을 되돌린다.</summary>
        public static void Abort()
        {
            if (!IsRunning && _fade == null) return;
            IsRunning = false;
            var scene = SceneManager.GetSceneByName(SceneName);
            if (scene.isLoaded) SceneManager.UnloadSceneAsync(scene);
            SetMainVisible(true);
            DestroyFade();
        }

        static void SetMainVisible(bool visible)
        {
            if (_mainCanvas != null) _mainCanvas.enabled = visible;
            if (_mainCamera != null) _mainCamera.enabled = visible;
        }

        static IEnumerator Fade(float from, float to)
        {
            if (_fade == null)
            {
                var canvas = UIFactory.CreateCanvas("DreamFade");
                canvas.sortingOrder = 1000;
                _fade = UIFactory.CreatePanel("Black", canvas.transform, Color.clear);
                _fade.rectTransform.Stretch();
            }
            _fade.raycastTarget = true; // 전환 중에는 클릭을 막는다
            for (float t = 0; t < FadeSeconds; t += Time.unscaledDeltaTime)
            {
                _fade.color = new Color(0, 0, 0, Mathf.Lerp(from, to, t / FadeSeconds));
                yield return null;
            }
            _fade.color = new Color(0, 0, 0, to);
            _fade.raycastTarget = to > 0f;
        }

        static void DestroyFade()
        {
            if (_fade != null) UnityEngine.Object.Destroy(_fade.canvas.gameObject);
            _fade = null;
        }
    }
}
