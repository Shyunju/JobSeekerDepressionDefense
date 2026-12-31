using System;
using System.IO;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace DepressionDefense.EditorTools
{
    /// <summary>
    /// 꿈 미니게임 씬(DreamScene)과 임시 그림, 프리팹을 만들고 빌드 설정에 넣는다.
    /// 그림(Assets/Art/Dream)과 프리팹(Assets/Prefabs/Dream)은 이미 있으면 그대로 쓴다. 씬은 새로 만든다.
    /// </summary>
    public static class DreamSceneBuilder
    {
        const string MenuPath = "Tools/취준생 우울증 디펜스/꿈 미니게임 씬 만들기";
        public const string ScenePath = "Assets/Scenes/DreamScene.unity";
        const string ArtFolder = "Assets/Art/Dream";
        const string PrefabFolder = "Assets/Prefabs/Dream";
        const string TypingFontPath = "Assets/Fonts/NotoSansKR/NotoSansKR-Regular.otf";
        const string UnlitMaterialPath = "Packages/com.unity.render-pipelines.universal/Runtime/Materials/Sprite-Unlit-Default.mat";

        static Material _unlit;
        static Sprite _disc, _ring, _glow, _box, _sky, _pixelBox, _dome, _domeLine;

        [MenuItem(MenuPath, priority = 6)]
        static void MenuBuild()
        {
            if (EditorApplication.isPlaying) return;
            if (File.Exists(ScenePath) && !EditorUtility.DisplayDialog("꿈 미니게임 씬 만들기",
                    $"{ScenePath} 가 이미 있어요. 새로 만들까요?\n(그 씬에서 작업한 내용은 사라집니다)", "새로 만들기", "취소"))
                return;
            Build();
        }

        public static void Build()
        {
            var open = SceneManager.GetSceneByPath(ScenePath);
            if (open.isLoaded)
            {
                Debug.LogError("[DepressionDefense] 꿈 씬이 열려 있어요. 다른 씬을 연 뒤 다시 실행해 주세요.");
                return;
            }

            PrepareArt();
            var wordPrefab = EnsurePrefab("DreamWord", BuildWord).GetComponent<DreamWord>();
            var bulletPrefab = EnsurePrefab("DreamBullet", BuildBullet).GetComponent<DreamBullet>();
            var popPrefab = EnsurePrefab("DreamPop", BuildPop).GetComponent<SpriteRenderer>();

            // 지금 열린 씬은 건드리지 않고 옆에서 만들어 저장한 뒤 닫는다
            var previous = SceneManager.GetActiveScene();
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
            try
            {
                SceneManager.SetActiveScene(scene);
                BuildScene(wordPrefab, bulletPrefab, popPrefab);
                Directory.CreateDirectory(Path.GetDirectoryName(ScenePath));
                EditorSceneManager.SaveScene(scene, ScenePath);
            }
            finally
            {
                SceneManager.SetActiveScene(previous);
                EditorSceneManager.CloseScene(scene, true);
            }

            if (EditorBuildSettings.scenes.All(s => s.path != ScenePath))
                EditorBuildSettings.scenes = EditorBuildSettings.scenes.Append(new EditorBuildSettingsScene(ScenePath, true)).ToArray();
            AssetDatabase.SaveAssets();
            Debug.Log($"[DepressionDefense] 꿈 미니게임 씬을 만들었어요 → {ScenePath}");
        }

        // ───────── 임시 그림 ─────────

        static void PrepareArt()
        {
            _unlit = AssetDatabase.LoadAssetAtPath<Material>(UnlitMaterialPath);
            _disc = EnsureSprite("Disc", 256, 256, 256, Vector4.zero, (x, y) => Alpha(Mathf.Clamp01((1 - Radius(x, y)) * 128)));
            _ring = EnsureSprite("Ring", 512, 512, 512, Vector4.zero, (x, y) =>
            {
                float r = Radius(x, y);
                float line = Mathf.Clamp01(1 - Mathf.Abs(r - 0.96f) / 0.02f);
                float haze = r < 0.96f ? Mathf.Pow(Mathf.Clamp01((r - 0.7f) / 0.26f), 3) * 0.35f : 0;
                return Alpha(Mathf.Max(line, haze));
            });
            _glow = EnsureSprite("Glow", 256, 256, 256, Vector4.zero, (x, y) => Alpha(Mathf.Pow(Mathf.Clamp01(1 - Radius(x, y)), 2)));
            _box = EnsureSprite("Box", 64, 64, 100, Vector4.one * 24, (x, y) =>
            {
                float dx = Mathf.Max(0, Mathf.Abs(x - 0.5f) * 64 - 8), dy = Mathf.Max(0, Mathf.Abs(y - 0.5f) * 64 - 8);
                return Alpha(Mathf.Clamp01(24 - Mathf.Sqrt(dx * dx + dy * dy)));
            });
            _sky = EnsureSprite("Sky", 4, 256, 256, Vector4.zero, (x, y) =>
                Color.Lerp(new Color(0.271f, 0.122f, 0.38f), new Color(0.042f, 0.055f, 0.21f), y)); // 아래 보라 → 위 남색

            // 도트 그림: 한 칸이 크게 보이도록 작게 그리고 보간 없이 늘린다
            _pixelBox = EnsureSprite("PixelBox", 8, 8, PixelsPerUnit, Vector4.one * 3, (x, y) =>
            {
                bool corner = (x < 0.125f || x > 0.875f) && (y < 0.125f || y > 0.875f);
                return Alpha(corner ? 0 : 1);
            }, true);
            _dome = EnsureSprite("ShieldDome", DomePixels * 2, DomePixels, DomePixels, Vector4.zero,
                (x, y) => Alpha(DomeRadius(x, y) <= DomePixels ? 1 : 0), true);
            _domeLine = EnsureSprite("ShieldDomeLine", DomePixels * 2, DomePixels, DomePixels, Vector4.zero, (x, y) =>
            {
                float r = DomeRadius(x, y);
                bool line = r <= DomePixels && (r > DomePixels - 1.5f || y * DomePixels < 1f);
                return Alpha(line ? 1 : 0);
            }, true);
        }

        /// <summary>도트 그림의 1유닛당 칸 수.</summary>
        const int PixelsPerUnit = 20;
        /// <summary>반원 보호막의 반지름(칸).</summary>
        const int DomePixels = 42;
        /// <summary>반원 바닥 가운데에서의 거리(칸).</summary>
        static float DomeRadius(float x, float y) => new Vector2((x * 2 - 1) * DomePixels, y * DomePixels).magnitude;

        static Color Alpha(float a) => new Color(1, 1, 1, a);
        /// <summary>가운데 0, 가장자리 1.</summary>
        static float Radius(float x, float y) => new Vector2(x * 2 - 1, y * 2 - 1).magnitude;

        static Sprite EnsureSprite(string name, int width, int height, float pixelsPerUnit, Vector4 border, Func<float, float, Color> paint, bool pixelArt = false)
        {
            string path = $"{ArtFolder}/{name}.png";
            if (!File.Exists(path))
            {
                Directory.CreateDirectory(ArtFolder);
                var texture = new Texture2D(width, height, TextureFormat.RGBA32, false);
                for (int y = 0; y < height; y++)
                    for (int x = 0; x < width; x++)
                        texture.SetPixel(x, y, paint((x + 0.5f) / width, (y + 0.5f) / height));
                File.WriteAllBytes(path, texture.EncodeToPNG());
                UnityEngine.Object.DestroyImmediate(texture);
                AssetDatabase.ImportAsset(path);

                var importer = (TextureImporter)AssetImporter.GetAtPath(path);
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.spritePixelsPerUnit = pixelsPerUnit;
                importer.spriteBorder = border;
                importer.mipmapEnabled = false;
                importer.filterMode = pixelArt ? FilterMode.Point : FilterMode.Bilinear;
                importer.wrapMode = TextureWrapMode.Clamp;
                importer.textureCompression = TextureImporterCompression.Uncompressed;
                var settings = new TextureImporterSettings();
                importer.ReadTextureSettings(settings);
                settings.spriteMeshType = SpriteMeshType.FullRect;
                importer.SetTextureSettings(settings);
                importer.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }

        // ───────── 프리팹 ─────────

        static GameObject EnsurePrefab(string name, Func<GameObject> build)
        {
            string path = $"{PrefabFolder}/{name}.prefab";
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (prefab != null) return prefab;
            Directory.CreateDirectory(PrefabFolder);
            var go = build();
            go.name = name;
            prefab = PrefabUtility.SaveAsPrefabAsset(go, path);
            UnityEngine.Object.DestroyImmediate(go);
            return prefab;
        }

        static GameObject BuildWord()
        {
            var go = new GameObject("DreamWord");
            var word = go.AddComponent<DreamWord>();
            word.backdrop = AddSprite("Backdrop", go.transform, _pixelBox, word.worryBackdrop, Vector2.zero, Vector2.one, 20);
            word.backdrop.drawMode = SpriteDrawMode.Sliced;
            word.label = AddText("Label", go.transform, "불안한 말", 2.8f, word.worryColor, Vector2.zero, 21, 3.4f);
            return go;
        }

        static GameObject BuildBullet()
        {
            var go = new GameObject("DreamBullet");
            var bullet = go.AddComponent<DreamBullet>();
            bullet.backdrop = AddSprite("Backdrop", go.transform, _pixelBox, new Color(0.13f, 0.36f, 0.92f), Vector2.zero, Vector2.one, 31);
            bullet.backdrop.drawMode = SpriteDrawMode.Sliced;
            bullet.label = AddText("Label", go.transform, "응원", 2f, Color.white, Vector2.zero, 32, 6f);
            return go;
        }

        static GameObject BuildPop() => AddSprite("DreamPop", null, _ring, Color.white, Vector2.zero, Vector2.one, 40).gameObject;

        static SpriteRenderer AddSprite(string name, Transform parent, Sprite sprite, Color color, Vector2 position, Vector2 scale, int order)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = position;
            go.transform.localScale = new Vector3(scale.x, scale.y, 1);
            var renderer = go.AddComponent<SpriteRenderer>();
            renderer.sprite = sprite;
            renderer.color = color;
            renderer.sortingOrder = order;
            if (_unlit != null) renderer.sharedMaterial = _unlit; // 2D 조명 없이 그대로 보인다
            return renderer;
        }

        static SpriteRenderer AddBox(string name, Transform parent, Color color, Vector2 position, Vector2 size, int order)
        {
            var renderer = AddSprite(name, parent, _box, color, position, Vector2.one, order);
            renderer.drawMode = SpriteDrawMode.Sliced;
            renderer.size = size;
            return renderer;
        }

        static TextMeshPro AddText(string name, Transform parent, string text, float size, Color color, Vector2 position, int order, float width)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var t = go.AddComponent<TextMeshPro>();
            t.rectTransform.sizeDelta = new Vector2(width, 2f);
            t.transform.localPosition = position;
            if (KoreanFont.Asset != null) t.font = KoreanFont.Asset;
            t.text = text;
            t.fontSize = size;
            t.color = color;
            t.alignment = TextAlignmentOptions.Center;
            t.textWrappingMode = TextWrappingModes.Normal;
            t.sortingOrder = order;
            return t;
        }

        // ───────── 씬 ─────────

        static void BuildScene(DreamWord wordPrefab, DreamBullet bulletPrefab, SpriteRenderer popPrefab)
        {
            var game = new GameObject("DreamGame").AddComponent<DreamGame>();
            game.wordPrefab = wordPrefab;
            game.bulletPrefab = bulletPrefab;
            game.popPrefab = popPrefab;

            var cam = new GameObject("Dream Camera").AddComponent<Camera>();
            cam.transform.position = new Vector3(0, 0, -10);
            cam.orthographic = true;
            cam.orthographicSize = 5;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.042f, 0.055f, 0.21f);
            game.dreamCamera = cam;

            var world = new GameObject("World").transform;
            AddSprite("Sky", world, _sky, Color.white, Vector2.zero, new Vector2(2000, 11), -100);
            game.dawn = AddSprite("Dawn", world, _glow, new Color(1f, 0.62f, 0.42f, 0), new Vector2(0, -3.5f), new Vector2(34, 17), -90);

            var shield = new GameObject("Shield").transform;
            shield.SetParent(world, false);
            shield.localPosition = new Vector3(0, -2.45f, 0); // 반원 바닥의 가운데
            game.shield = shield;
            var domeCenter = new Vector2(0, game.shieldRadius / 2f);
            game.shieldFill = AddSprite("Fill", shield, _dome, new Color(game.shieldColor.r, game.shieldColor.g, game.shieldColor.b, 0.3f), domeCenter, Vector2.one * game.shieldRadius, 0);
            game.shieldRing = AddSprite("Ring", shield, _domeLine, game.shieldColor, domeCenter, Vector2.one * game.shieldRadius, 10);

            var bed = new GameObject("Bed").transform;
            bed.SetParent(world, false);
            bed.localPosition = new Vector3(0, -1.75f, 0);
            AddBox("Frame", bed, new Color(0.32f, 0.24f, 0.36f), new Vector2(0, -0.25f), new Vector2(2.7f, 0.55f), 2);
            AddBox("Pillow", bed, new Color(0.85f, 0.86f, 0.95f), new Vector2(-0.85f, 0.12f), new Vector2(0.85f, 0.5f), 3);
            var sleeper = new GameObject("Sleeper").transform;
            sleeper.SetParent(bed, false);
            sleeper.localPosition = new Vector3(0, 0.25f, 0);
            game.sleeper = sleeper;
            AddSprite("Hair", sleeper, _disc, new Color(0.16f, 0.13f, 0.18f), new Vector2(-0.86f, 0.13f), Vector2.one * 0.64f, 4);
            AddSprite("Face", sleeper, _disc, new Color(0.98f, 0.85f, 0.74f), new Vector2(-0.80f, 0.06f), Vector2.one * 0.52f, 5);
            AddBox("Blanket", sleeper, new Color(0.38f, 0.52f, 0.82f), new Vector2(0.38f, -0.05f), new Vector2(1.85f, 0.62f), 6);
            game.sleepText = AddText("SleepText", world, "zZ", 4.5f, new Color(0.92f, 0.92f, 1f), new Vector2(0, -0.6f), 12, 4f);

            game.field = new GameObject("Field").transform;
            game.field.SetParent(world, false);

            BuildUI(game);
        }

        static void BuildUI(DreamGame game)
        {
            var canvas = UIFactory.CreateCanvas("DreamCanvas");
            canvas.sortingOrder = 10;
            var root = canvas.transform;
            var dark = new Color(0.08f, 0.07f, 0.18f, 0.85f);

            // 위: 남은 시간, 보호막, 탄환 특성
            game.timeFill = Bar("TimeBar", root, new Vector2(0.36f, 0.955f), new Vector2(0.64f, 0.975f), new Color(0.75f, 0.78f, 1f), dark);
            game.timeText = UIFactory.CreateText("TimeText", root, "60", 34, TextAnchor.UpperCenter);
            game.timeText.rectTransform.Place(new Vector2(0.45f, 0.90f), new Vector2(0.55f, 0.95f));
            game.shieldBar = Bar("ShieldBar", root, new Vector2(0.02f, 0.955f), new Vector2(0.22f, 0.975f), game.shieldColor, dark);
            game.shieldText = UIFactory.CreateText("ShieldText", root, "보호막", 24, TextAnchor.UpperLeft);
            game.shieldText.rectTransform.Place(new Vector2(0.02f, 0.905f), new Vector2(0.3f, 0.95f));
            game.traitText = UIFactory.CreateText("TraitText", root, "오늘의 마음", 22, TextAnchor.UpperRight, new Color(1f, 0.88f, 0.6f));
            game.traitText.rectTransform.Place(new Vector2(0.66f, 0.90f), new Vector2(0.98f, 0.975f));

            // 아래: 응원 카드와 입력창
            game.cards = new DreamCardView[4];
            for (int i = 0; i < game.cards.Length; i++)
            {
                var card = UIFactory.CreatePanel($"Card{i + 1}", root, dark);
                card.sprite = _box;
                card.type = Image.Type.Sliced;
                card.rectTransform.Place(new Vector2(0.06f + i * 0.22f, 0.115f), new Vector2(0.06f + i * 0.22f + 0.21f, 0.20f), 4);
                var view = card.gameObject.AddComponent<DreamCardView>();
                view.background = card;
                view.label = UIFactory.CreateText("Label", card.transform, "응원 카드", 28, TextAnchor.MiddleCenter);
                view.label.rectTransform.Place(Vector2.zero, new Vector2(1, 0.78f), 4);
                view.label.enableAutoSizing = true;
                view.label.fontSizeMin = 16;
                view.label.fontSizeMax = 28;
                view.tagLabel = UIFactory.CreateText("Tag", card.transform, "", 16, TextAnchor.MiddleCenter);
                view.tagLabel.rectTransform.Place(new Vector2(0, 0.70f), Vector2.one, 2);
                game.cards[i] = view;
            }

            var box = UIFactory.CreatePanel("Input", root, new Color(0.95f, 0.95f, 1f, 0.96f));
            box.sprite = _box;
            box.type = Image.Type.Sliced;
            box.rectTransform.Place(new Vector2(0.28f, 0.035f), new Vector2(0.72f, 0.105f));
            var viewport = UIFactory.CreateRect("Viewport", box.transform);
            viewport.Stretch();
            viewport.offsetMin = new Vector2(28, 6);
            viewport.offsetMax = new Vector2(-28, -6);
            viewport.gameObject.AddComponent<RectMask2D>();
            var ink = new Color(0.12f, 0.10f, 0.24f);
            var placeholder = UIFactory.CreateText("Placeholder", viewport, "응원의 말을 입력하고 Enter", 30, TextAnchor.MiddleLeft, new Color(ink.r, ink.g, ink.b, 0.4f));
            placeholder.rectTransform.Stretch();
            var text = UIFactory.CreateText("Text", viewport, "", 32, TextAnchor.MiddleLeft, ink);
            text.rectTransform.Stretch();
            text.richText = false;
            text.textWrappingMode = TextWrappingModes.NoWrap;
            var field = box.gameObject.AddComponent<TMP_InputField>();
            field.textViewport = viewport;
            field.textComponent = text;
            field.placeholder = placeholder;
            field.fontAsset = text.font;
            field.pointSize = 32;
            field.customCaretColor = true;
            field.caretColor = ink;
            field.caretWidth = 3;
            field.characterLimit = 40;
            field.richText = false;
            field.transition = Selectable.Transition.None;
            game.placeholderText = placeholder;
            game.input = box.gameObject.AddComponent<DreamInput>();
            game.input.typingFont = AssetDatabase.LoadAssetAtPath<Font>(TypingFontPath);

            game.hintText = UIFactory.CreateText("Hint", root, "", 20, TextAnchor.MiddleCenter, new Color(1f, 0.75f, 0.6f));
            game.hintText.rectTransform.Place(new Vector2(0.28f, 0.003f), new Vector2(0.72f, 0.034f));

            // 가운데: 시작 안내와 결과
            var banner = UIFactory.CreateRect("Banner", root);
            banner.Place(new Vector2(0.2f, 0.55f), new Vector2(0.8f, 0.8f));
            game.banner = banner.gameObject.AddComponent<CanvasGroup>();
            game.banner.blocksRaycasts = false;
            game.bannerTitle = UIFactory.CreateText("Title", banner, "꿈속으로", 60, TextAnchor.LowerCenter, new Color(1f, 0.94f, 0.78f));
            game.bannerTitle.rectTransform.Place(new Vector2(0, 0.5f), Vector2.one);
            game.bannerBody = UIFactory.CreateText("Body", banner, "", 28, TextAnchor.UpperCenter);
            game.bannerBody.rectTransform.Place(Vector2.zero, new Vector2(1, 0.46f));
        }

        /// <summary>막대를 만들고 채워지는 부분을 돌려준다 (너비 비율은 anchorMax.x).</summary>
        static Image Bar(string name, Transform parent, Vector2 min, Vector2 max, Color fillColor, Color backColor)
        {
            var back = UIFactory.CreatePanel(name, parent, backColor);
            back.rectTransform.Place(min, max);
            back.raycastTarget = false;
            var fill = UIFactory.CreatePanel("Fill", back.transform, fillColor);
            fill.rectTransform.Stretch();
            fill.raycastTarget = false;
            return fill;
        }
    }
}
