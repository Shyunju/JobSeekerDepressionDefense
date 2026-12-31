using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace DepressionDefense.EditorTools
{
    /// <summary>
    /// 방 레이어 만들기 (기획서 7-5-6).
    /// AI 나 도트 툴로 그린 "사물 크기" 그림(Source 폴더)을 방 전체 크기(168×126) 투명 캔버스의
    /// 정해진 위치에 붙여, 겹치기만 하면 되는 레이어 파일(Layers 폴더)로 저장한다.
    ///  - 위치와 크기는 설정 파일(RoomLayers.json)의 숫자로 정한다. 숫자만 고치고 다시 실행하면 된다.
    ///  - 배경색(기본 마젠타 #FF00FF)은 투명으로 바꾼다.
    ///  - 그림 크기가 설정과 다르면 최근접 이웃 방식으로 맞춘다 (도트가 흐려지지 않음).
    ///  - 만든 레이어는 도트용 설정(Point, 압축 없음, 밉맵 끔, Sprite)으로 임포트된다.
    /// </summary>
    public static class RoomLayerComposer
    {
        public const string RootDir = "Assets/Art/Room";
        public const string SourceDir = RootDir + "/Source";
        public const string OutputDir = RootDir + "/Layers";
        public const string ConfigPath = RootDir + "/RoomLayers.json";
        const string MenuRoot = "Tools/취준생 우울증 디펜스/방 레이어/";

        [Serializable]
        class LayerEntry
        {
            public string name;    // 만들 파일 이름 (확장자 없이). 예: desk
            public string source;  // Source 폴더 안의 그림 파일 이름. 예: desk.png
            public int x;          // 방 캔버스에서 그림 왼쪽 위의 위치 (왼쪽 위가 0,0)
            public int y;
            public int width;      // 그림 크기. 0 이면 원본 크기 그대로
            public int height;
            public bool noKey;     // true 면 이 레이어는 배경색을 지우지 않는다 (예: 창밖 하늘)
        }

        [Serializable]
        class Config
        {
            public int canvasWidth = 168;
            public int canvasHeight = 126;
            public string keyColor = "#FF00FF"; // 투명으로 바꿀 배경색. 비우면 바꾸지 않는다
            public int keyTolerance = 40;       // 배경색과 이만큼(0~255) 가까운 색까지 투명으로
            public bool removeFringe = true;    // 지운 곳 가장자리에 남은 분홍빛 테두리도 정리
            public LayerEntry[] layers = new LayerEntry[0];
        }

        // ───────── 메뉴 ─────────

        [MenuItem(MenuRoot + "방 레이어 만들기 (Source → Layers)", priority = 40)]
        public static void ComposeAll()
        {
            bool firstRun = EnsureSetup();

            var config = LoadConfig(out string error);
            if (config == null)
            {
                EditorUtility.DisplayDialog("방 레이어 만들기", $"설정 파일을 읽지 못했어요.\n{ConfigPath}\n\n{error}", "확인");
                SelectConfig();
                return;
            }

            // Source 폴더의 그림들. 이름은 대소문자와 확장자(png/jpg)를 가리지 않고 찾는다.
            var sources = FindSourceImages();
            var used = new HashSet<string>();

            var made = new List<string>();
            var missing = new List<string>();
            var notes = new List<string>();
            foreach (var layer in config.layers)
            {
                if (layer == null || string.IsNullOrWhiteSpace(layer.name) || string.IsNullOrWhiteSpace(layer.source)) continue;
                string key = Path.GetFileNameWithoutExtension(layer.source.Trim()).ToLowerInvariant();
                if (!sources.TryGetValue(key, out string srcPath))
                {
                    missing.Add(layer.source);
                    continue;
                }
                used.Add(key);
                string outPath = $"{OutputDir}/{layer.name}.png";
                if (Compose(config, layer, srcPath, outPath, notes)) made.Add(layer.name);
            }

            var unmatched = new List<string>();
            foreach (var kv in sources)
                if (!used.Contains(kv.Key)) unmatched.Add(Path.GetFileName(kv.Value));

            AssetDatabase.Refresh();

            // 콘솔 기록
            var log = new System.Text.StringBuilder();
            log.Append($"[DepressionDefense] 방 레이어 {made.Count}개를 만들었어요 ({OutputDir}, {config.canvasWidth}×{config.canvasHeight}).");
            if (made.Count > 0) log.Append("\n만든 레이어: " + string.Join(", ", made));
            if (unmatched.Count > 0) log.Append("\n설정에 없는 이름이라 쓰지 않은 그림: " + string.Join(", ", unmatched));
            if (missing.Count > 0) log.Append("\n아직 그림이 없는 레이어 (건너뜀): " + string.Join(", ", missing));
            foreach (var n in notes) log.Append("\n" + n);
            if (notes.Count > 0 || unmatched.Count > 0) Debug.LogWarning(log.ToString());
            else Debug.Log(log.ToString());

            // 결과 창
            var msg = new System.Text.StringBuilder();
            if (firstRun) msg.Append("처음 실행이라 폴더와 설정 파일을 만들었어요.\n\n");
            if (made.Count > 0)
                msg.Append($"레이어 {made.Count}개를 만들었어요 → {OutputDir}\n{string.Join(", ", made)}\n");
            else
                msg.Append("새로 만든 레이어가 없어요.\n");

            if (sources.Count == 0)
            {
                msg.Append($"\nSource 폴더에 그림(png, jpg)이 없어요.\n그림 넣는 곳: {SourceDir}\n(메뉴 '방 레이어 > Source 폴더 열기')");
            }
            else if (unmatched.Count > 0)
            {
                msg.Append("\n설정 파일에 없는 이름이라 쓰지 않은 그림:\n  " + string.Join(", ", unmatched) +
                           "\n파일 이름을 설정의 source 이름(예: desk.png)으로 바꾸거나, 설정 파일에 줄을 추가하세요.");
            }
            if (notes.Count > 0) msg.Append("\n\n" + string.Join("\n", notes));
            if (made.Count == 0 && sources.Count > 0 && unmatched.Count == 0 && notes.Count == 0)
                msg.Append("\n콘솔 창의 기록을 확인하세요.");
            EditorUtility.DisplayDialog("방 레이어 만들기", msg.ToString(), "확인");

            if (made.Count > 0) Selection.activeObject = AssetDatabase.LoadAssetAtPath<UnityEngine.Object>(OutputDir);
        }

        [MenuItem(MenuRoot + "설정 파일 열기 (위치·크기)", priority = 41)]
        static void OpenConfig()
        {
            EnsureSetup();
            SelectConfig();
            EditorUtility.OpenWithDefaultApp(ConfigPath);
        }

        [MenuItem(MenuRoot + "Source 폴더 열기", priority = 42)]
        static void OpenSourceFolder()
        {
            EnsureSetup();
            EditorUtility.RevealInFinder(SourceDir + "/");
        }

        // ───────── 처리 ─────────

        /// <summary>폴더와 기본 설정 파일이 없으면 만든다. 설정 파일을 새로 만들었으면 true.</summary>
        static bool EnsureSetup()
        {
            bool createdDir = !Directory.Exists(SourceDir) || !Directory.Exists(OutputDir);
            Directory.CreateDirectory(SourceDir);
            Directory.CreateDirectory(OutputDir);
            if (File.Exists(ConfigPath))
            {
                if (createdDir) AssetDatabase.Refresh();
                return false;
            }

            File.WriteAllText(ConfigPath, DefaultConfigJson);
            AssetDatabase.Refresh();
            return true;
        }

        /// <summary>Source 폴더의 그림 파일. 키는 확장자를 뺀 소문자 이름.</summary>
        static Dictionary<string, string> FindSourceImages()
        {
            var result = new Dictionary<string, string>();
            foreach (var file in Directory.GetFiles(SourceDir))
            {
                string ext = Path.GetExtension(file).ToLowerInvariant();
                if (ext != ".png" && ext != ".jpg" && ext != ".jpeg") continue;
                string key = Path.GetFileNameWithoutExtension(file).ToLowerInvariant();
                if (ext == ".png" || !result.ContainsKey(key)) result[key] = file.Replace('\\', '/');
            }
            return result;
        }

        static void SelectConfig()
        {
            var asset = AssetDatabase.LoadAssetAtPath<TextAsset>(ConfigPath);
            if (asset != null)
            {
                Selection.activeObject = asset;
                EditorGUIUtility.PingObject(asset);
            }
        }

        static Config LoadConfig(out string error)
        {
            error = null;
            try
            {
                var config = JsonUtility.FromJson<Config>(File.ReadAllText(ConfigPath));
                if (config == null) { error = "내용이 비어 있어요."; return null; }
                if (config.canvasWidth <= 0 || config.canvasHeight <= 0) { error = "canvasWidth, canvasHeight 는 1 이상이어야 해요."; return null; }
                if (config.layers == null) config.layers = new LayerEntry[0];
                return config;
            }
            catch (Exception e)
            {
                error = "JSON 형식이 틀렸어요 (쉼표, 따옴표, 괄호를 확인하세요).\n" + e.Message;
                return null;
            }
        }

        /// <summary>그림 하나를 방 캔버스에 붙여 저장한다.</summary>
        static bool Compose(Config config, LayerEntry layer, string srcPath, string outPath, List<string> notes)
        {
            var src = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            Texture2D canvas = null;
            try
            {
                if (!src.LoadImage(File.ReadAllBytes(srcPath)))
                {
                    notes.Add($"⚠ {layer.name}: 그림 파일을 읽지 못했어요 ({layer.source}). PNG 로 저장했는지 확인하세요.");
                    return false;
                }

                int w = src.width, h = src.height;
                Color32[] pixels = src.GetPixels32();

                // 크기 맞추기 (최근접 이웃)
                int targetW = layer.width > 0 ? layer.width : w;
                int targetH = layer.height > 0 ? layer.height : h;
                if (targetW != w || targetH != h)
                {
                    pixels = ResizeNearest(pixels, w, h, targetW, targetH);
                    notes.Add($"• {layer.name}: 그림 크기 {w}×{h} 를 {targetW}×{targetH} 로 맞췄어요 (최근접 이웃). 도트가 어긋나 보이면 미리 정확한 크기로 줄여 넣으세요.");
                    w = targetW;
                    h = targetH;
                }

                // 배경색 → 투명
                if (!layer.noKey && !string.IsNullOrWhiteSpace(config.keyColor))
                {
                    if (ColorUtility.TryParseHtmlString(config.keyColor, out Color key))
                    {
                        int tol = Mathf.Clamp(config.keyTolerance, 0, 255);
                        // 지정한 색(#FF00FF)과 그림 모서리에서 찾은 실제 배경색을 모두 지운다.
                        // (AI 배경은 #F004EA 처럼 조금 다르고, 손으로 칠한 곳은 정확한 #FF00FF 일 수 있다)
                        Color32 given = key;
                        Color32 detected = DetectKeyColor(pixels, w, h, given);
                        var keys = new[] { given, detected };
                        bool vivid = IsMagentaLike(given);
                        int keyed = KeyOut(pixels, keys, tol, vivid);
                        int fringe = config.removeFringe ? CleanFringe(pixels, w, h, keys, tol, vivid) : 0;
                        if (keyed == 0)
                            notes.Add($"⚠ {layer.name}: 배경색({config.keyColor})과 맞는 픽셀이 없어 아무것도 지우지 않았어요. 배경이 마젠타인지, keyTolerance 가 너무 작지 않은지 확인하세요.");
                        else if (fringe > 0)
                            notes.Add($"• {layer.name}: 배경 {keyed}픽셀을 지우고, 가장자리 분홍빛 {fringe}픽셀을 정리했어요.");
                    }
                    else
                        notes.Add($"⚠ keyColor '{config.keyColor}' 를 색으로 읽지 못해 배경색을 지우지 않았어요 (예: #FF00FF).");
                }

                // 방 캔버스에 붙이기. 설정의 x, y 는 왼쪽 위 기준, 텍스처 픽셀은 왼쪽 아래 기준이라 위아래를 뒤집는다.
                int cw = config.canvasWidth, ch = config.canvasHeight;
                var outPixels = new Color32[cw * ch];
                int clipped = 0;
                for (int py = 0; py < h; py++)
                {
                    int canvasRowFromTop = layer.y + py;
                    int srcRow = h - 1 - py;
                    for (int px = 0; px < w; px++)
                    {
                        var c = pixels[srcRow * w + px];
                        if (c.a == 0) continue;
                        int cx = layer.x + px;
                        if (cx < 0 || cx >= cw || canvasRowFromTop < 0 || canvasRowFromTop >= ch) { clipped++; continue; }
                        outPixels[(ch - 1 - canvasRowFromTop) * cw + cx] = c;
                    }
                }
                if (clipped > 0)
                    notes.Add($"⚠ {layer.name}: 그림 일부({clipped}픽셀)가 방 캔버스 밖으로 나가 잘렸어요. x, y 또는 크기를 확인하세요.");

                canvas = new Texture2D(cw, ch, TextureFormat.RGBA32, false);
                canvas.SetPixels32(outPixels);
                canvas.Apply();
                File.WriteAllBytes(outPath, canvas.EncodeToPNG());
                AssetDatabase.ImportAsset(outPath, ImportAssetOptions.ForceUpdate);
                ApplyPixelArtSettings(outPath);
                return true;
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(src);
                if (canvas != null) UnityEngine.Object.DestroyImmediate(canvas);
            }
        }

        static Color32[] ResizeNearest(Color32[] src, int sw, int sh, int dw, int dh)
        {
            var dst = new Color32[dw * dh];
            for (int y = 0; y < dh; y++)
            {
                int sy = Mathf.Min(sh - 1, (int)((y + 0.5f) * sh / dh));
                for (int x = 0; x < dw; x++)
                {
                    int sx = Mathf.Min(sw - 1, (int)((x + 0.5f) * sw / dw));
                    dst[y * dw + x] = src[sy * sw + sx];
                }
            }
            return dst;
        }

        static bool Near(Color32 c, Color32 k, int tolerance) =>
            Mathf.Abs(c.r - k.r) <= tolerance && Mathf.Abs(c.g - k.g) <= tolerance && Mathf.Abs(c.b - k.b) <= tolerance;

        /// <summary>
        /// AI 가 그린 배경은 정확히 #FF00FF 가 아닐 때가 많다 (예: #F205EE).
        /// 네 모서리(3×3)의 색 중 지정한 배경색과 비슷한 것들의 평균을 실제 배경색으로 쓴다.
        /// </summary>
        static Color32 DetectKeyColor(Color32[] pixels, int w, int h, Color32 key)
        {
            int r = 0, g = 0, b = 0, n = 0;
            int[] xs = { 0, Mathf.Max(0, w - 3) };
            int[] ys = { 0, Mathf.Max(0, h - 3) };
            foreach (int x0 in xs)
            foreach (int y0 in ys)
                for (int y = y0; y < Mathf.Min(h, y0 + 3); y++)
                for (int x = x0; x < Mathf.Min(w, x0 + 3); x++)
                {
                    var c = pixels[y * w + x];
                    if (c.a < 128 || !Near(c, key, 110)) continue;
                    r += c.r; g += c.g; b += c.b; n++;
                }
            return n == 0 ? key : new Color32((byte)(r / n), (byte)(g / n), (byte)(b / n), 255);
        }

        /// <summary>배경색과 가까운 픽셀을 투명으로. 지운 픽셀 수를 돌려준다.</summary>
        static bool NearAny(Color32 c, Color32[] keys, int tolerance)
        {
            foreach (var k in keys)
                if (Near(c, k, tolerance)) return true;
            return false;
        }

        /// <summary>배경색이 마젠타 계열인지 (빨강·파랑이 높고 초록이 낮음).</summary>
        static bool IsMagentaLike(Color32 c) => c.r > 150 && c.b > 150 && c.g < 100;

        /// <summary>그림에는 거의 쓰지 않는 아주 진한 마젠타. 손으로 칠한 곳의 색이 조금 달라도 지운다.</summary>
        static bool IsVividMagenta(Color32 c) => c.r - c.g > 150 && c.b - c.g > 150;

        static int KeyOut(Color32[] pixels, Color32[] keys, int tolerance, bool vivid)
        {
            int count = 0;
            for (int i = 0; i < pixels.Length; i++)
            {
                var c = pixels[i];
                if (c.a == 0) continue;
                if (NearAny(c, keys, tolerance) || (vivid && IsVividMagenta(c)))
                {
                    pixels[i] = new Color32(0, 0, 0, 0);
                    count++;
                }
            }
            return count;
        }

        /// <summary>
        /// 지운 곳과 맞닿은 픽셀 중 배경색이 섞인 분홍·보랏빛 픽셀을 정리한다 (두 번 반복).
        ///  - 배경색에 꽤 가까우면(허용치 2배 안) 지운다.
        ///  - 아니면 분홍빛만 빼서(빨강·파랑을 초록 수준으로) 외곽선 색으로 남긴다.
        /// 지운 곳과 닿지 않은 안쪽 색(예: 보라색 물건)은 건드리지 않는다.
        /// </summary>
        static int CleanFringe(Color32[] pixels, int w, int h, Color32[] keys, int tolerance, bool vivid)
        {
            int count = 0;
            int near = Mathf.Min(255, tolerance * 2);
            for (int pass = 0; pass < 2; pass++)
            {
                var changes = new List<KeyValuePair<int, Color32>>();
                for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    int i = y * w + x;
                    var c = pixels[i];
                    if (c.a == 0) continue;
                    bool touches = (x > 0 && pixels[i - 1].a == 0) || (x < w - 1 && pixels[i + 1].a == 0)
                                   || (y > 0 && pixels[i - w].a == 0) || (y < h - 1 && pixels[i + w].a == 0);
                    if (!touches) continue;
                    bool pinkish = c.r > c.g + 40 && c.b > c.g + 40;
                    if (NearAny(c, keys, near) || (vivid && IsVividMagenta(c)))
                        changes.Add(new KeyValuePair<int, Color32>(i, new Color32(0, 0, 0, 0)));
                    else if (pinkish)
                        changes.Add(new KeyValuePair<int, Color32>(i, new Color32(c.g, c.g, c.g, c.a)));
                }
                if (changes.Count == 0) break;
                foreach (var kv in changes) pixels[kv.Key] = kv.Value;
                count += changes.Count;
            }
            return count;
        }

        /// <summary>도트 그림용 임포트 설정: Sprite, Point, 압축 없음, 밉맵 끔.</summary>
        public static void ApplyPixelArtSettings(string path)
        {
            var importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (importer == null) return;
            if (SetPixelArt(importer)) importer.SaveAndReimport();
        }

        /// <summary>바꾼 설정이 있으면 true.</summary>
        internal static bool SetPixelArt(TextureImporter importer)
        {
            bool changed = importer.textureType != TextureImporterType.Sprite
                           || importer.filterMode != FilterMode.Point
                           || importer.textureCompression != TextureImporterCompression.Uncompressed
                           || importer.mipmapEnabled
                           || !importer.alphaIsTransparency;
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.filterMode = FilterMode.Point;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.mipmapEnabled = false;
            importer.alphaIsTransparency = true;
            importer.npotScale = TextureImporterNPOTScale.None;
            return changed;
        }

        // 기본 설정 (기획서 7-5-6 위치표 기준, 왼쪽 위가 0,0). 해·달·표정은 코드로 따로 배치하므로 넣지 않았다.
        const string DefaultConfigJson =
@"{
  ""canvasWidth"": 168,
  ""canvasHeight"": 126,
  ""keyColor"": ""#FF00FF"",
  ""keyTolerance"": 40,
  ""layers"": [
    { ""name"": ""wall"",          ""source"": ""wall.png"",          ""x"": 0,   ""y"": 0,  ""width"": 168, ""height"": 84 },
    { ""name"": ""floor"",         ""source"": ""floor.png"",         ""x"": 0,   ""y"": 84, ""width"": 168, ""height"": 42 },
    { ""name"": ""sky_morning"",   ""source"": ""sky_morning.png"",   ""x"": 116, ""y"": 12, ""width"": 48,  ""height"": 56 , ""noKey"": true },
    { ""name"": ""sky_day"",       ""source"": ""sky_day.png"",       ""x"": 116, ""y"": 12, ""width"": 48,  ""height"": 56 , ""noKey"": true },
    { ""name"": ""sky_evening"",   ""source"": ""sky_evening.png"",   ""x"": 116, ""y"": 12, ""width"": 48,  ""height"": 56 , ""noKey"": true },
    { ""name"": ""sky_night"",     ""source"": ""sky_night.png"",     ""x"": 116, ""y"": 12, ""width"": 48,  ""height"": 56 , ""noKey"": true },
    { ""name"": ""window_frame"",  ""source"": ""window_frame.png"",  ""x"": 112, ""y"": 8,  ""width"": 56,  ""height"": 64 },
    { ""name"": ""bed"",           ""source"": ""bed.png"",           ""x"": 0,   ""y"": 86, ""width"": 56,  ""height"": 40 },
    { ""name"": ""desk"",          ""source"": ""desk.png"",          ""x"": 58,  ""y"": 41, ""width"": 96,  ""height"": 79 },
    { ""name"": ""screen_off"",    ""source"": ""screen_off.png"",    ""x"": 63,  ""y"": 44, ""width"": 58,  ""height"": 32 },
    { ""name"": ""screen_on"",     ""source"": ""screen_on.png"",     ""x"": 63,  ""y"": 44, ""width"": 58,  ""height"": 32 },
    { ""name"": ""chair"",         ""source"": ""chair.png"",         ""x"": 81,  ""y"": 88, ""width"": 22,  ""height"": 30 },
    { ""name"": ""char_bed"",      ""source"": ""char_bed.png"",      ""x"": 18,  ""y"": 62, ""width"": 22,  ""height"": 32 },
    { ""name"": ""char_desk"",     ""source"": ""char_desk.png"",     ""x"": 80,  ""y"": 62, ""width"": 24,  ""height"": 36 },
    { ""name"": ""char_head_grip"",""source"": ""char_head_grip.png"",""x"": 78,  ""y"": 62, ""width"": 28,  ""height"": 36 },
    { ""name"": ""speech_bubble"", ""source"": ""speech_bubble.png"", ""x"": 104, ""y"": 46, ""width"": 28,  ""height"": 18 }
  ]
}
";
    }

    /// <summary>Assets/Art/Room 아래에 새로 들어온 그림은 처음 한 번 도트용 임포트 설정을 자동으로 적용한다.</summary>
    class RoomPixelArtImporter : AssetPostprocessor
    {
        void OnPreprocessTexture()
        {
            if (!assetPath.StartsWith(RoomLayerComposer.RootDir + "/")) return;
            if (!assetImporter.importSettingsMissing) return; // 사용자가 바꾼 설정은 건드리지 않는다
            RoomLayerComposer.SetPixelArt((TextureImporter)assetImporter);
        }
    }
}
