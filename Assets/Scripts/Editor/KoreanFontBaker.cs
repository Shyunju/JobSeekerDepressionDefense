using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.TextCore.LowLevel;

namespace DepressionDefense.EditorTools
{
    /// <summary>
    /// 한글 TMP 폰트 에셋을 정적(Static)으로 굽는다.
    ///  - 원본: Assets/Fonts 의 Noto Sans KR (기호는 Noto Sans Symbols 2). 둘 다 SIL OFL 라이선스.
    ///  - 넣는 글자: 자주 쓰는 한글 2350자(KS X 1001), 영문·숫자, JSON 문구, 스크립트, 열린 씬과 UI 프리팹에 있는 글자.
    ///  - 에셋이 이미 있으면 내용만 바꾼다 (GUID 와 머티리얼을 유지해 씬 연결이 끊기지 않는다).
    /// 정적이라 Play 해도 파일이 바뀌지 않는다. 대신 목록에 없는 드문 글자(예: '뷁')를 문구에 새로 쓰면
    /// 네모로 나오므로 메뉴 '한글 폰트 다시 굽기'를 한 번 실행한다.
    /// </summary>
    public static class KoreanFontBaker
    {
        const string MenuPath = "Tools/취준생 우울증 디펜스/한글 폰트 다시 굽기";
        const string KoreanSource = "Assets/Fonts/NotoSansKR/NotoSansKR-Regular.otf";
        const string SymbolSource = "Assets/Fonts/NotoSansSymbols2/NotoSansSymbols2-Regular.ttf";
        const string HangulList = "Assets/Fonts/NotoSansKR/Hangul-KSX1001.txt";
        const string DataFolder = "Assets/Resources/DepressionDefense/Data";
        const string PrefabFolder = "Assets/Prefabs";
        const int Padding = 5;

        [MenuItem(MenuPath, priority = 32)]
        static void MenuBake() => Bake();

        /// <summary>한글 폰트와 기호 폰트 에셋을 굽고 한글 폰트를 돌려준다. 원본 폰트가 없으면 null.</summary>
        public static TMP_FontAsset Bake()
        {
            var source = AssetDatabase.LoadAssetAtPath<Font>(KoreanSource);
            if (source == null)
            {
                Debug.LogError($"[DepressionDefense] 원본 폰트가 없어 한글 폰트를 굽지 못했어요: {KoreanSource}");
                return null;
            }

            var font = BakeAsset(source, TmpSetup.FontPath, CollectCharacters(), 4096, 2048, out string missing);
            if (font == null) return null;

            // 한글 폰트에 없는 기호(▮ 등)만 기호 폰트로 채운다
            var symbolSource = AssetDatabase.LoadAssetAtPath<Font>(SymbolSource);
            font.fallbackFontAssetTable = new List<TMP_FontAsset>();
            if (missing.Length > 0 && symbolSource != null)
            {
                var symbol = BakeAsset(symbolSource, TmpSetup.SymbolFontPath, missing, 256, 256, out missing);
                if (symbol != null) font.fallbackFontAssetTable.Add(symbol);
            }
            EditorUtility.SetDirty(font);
            AssetDatabase.SaveAssets();
            KoreanFont.ClearCache();

            if (missing.Length > 0)
                Debug.LogWarning($"[DepressionDefense] 폰트에 없어서 넣지 못한 글자가 있어요: {missing}");
            Debug.Log($"[DepressionDefense] 한글 폰트를 구웠어요: 글자 {font.characterTable.Count}개 ({TmpSetup.FontPath})");
            return font;
        }

        /// <summary>글자를 미리 그려 넣은 정적 폰트 에셋을 path 에 만들거나, 이미 있으면 내용만 바꾼다.</summary>
        static TMP_FontAsset BakeAsset(Font source, string path, string characters, int width, int height, out string missing)
        {
            var baked = TMP_FontAsset.CreateFontAsset(source, KoreanFont.SamplingPointSize, Padding,
                GlyphRenderMode.SDFAA, width, height, AtlasPopulationMode.Dynamic, false);
            if (baked == null)
            {
                missing = characters;
                Debug.LogError($"[DepressionDefense] 폰트를 읽지 못했어요: {AssetDatabase.GetAssetPath(source)}");
                return null;
            }
            baked.TryAddCharacters(characters, out missing);
            missing = missing ?? "";
            baked.atlasPopulationMode = AtlasPopulationMode.Static;

            string assetName = Path.GetFileNameWithoutExtension(path);
            var atlas = baked.atlasTextures[0];
            var bakedMaterial = baked.material;

            var asset = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(path);
            Material material;
            if (asset == null)
            {
                Directory.CreateDirectory(Path.GetDirectoryName(path));
                asset = baked;
                material = bakedMaterial;
                AssetDatabase.CreateAsset(asset, path);
                AssetDatabase.AddObjectToAsset(material, asset);
            }
            else
            {
                // 씬의 글자가 참조하는 에셋과 머티리얼 오브젝트는 그대로 두고 내용만 덮어쓴다
                material = AssetDatabase.LoadAllAssetsAtPath(path).OfType<Material>().FirstOrDefault();
                foreach (var old in AssetDatabase.LoadAllAssetsAtPath(path).OfType<Texture2D>().ToList())
                    Object.DestroyImmediate(old, true);
                EditorUtility.CopySerialized(baked, asset);
                if (material != null)
                {
                    EditorUtility.CopySerialized(bakedMaterial, material);
                    Object.DestroyImmediate(bakedMaterial);
                }
                else
                {
                    material = bakedMaterial;
                    AssetDatabase.AddObjectToAsset(material, asset);
                }
                // TMP_FontAsset 은 지워질 때 자기 아틀라스와 머티리얼도 지우므로 먼저 떼어 놓는다
                baked.atlasTextures = null;
                baked.material = null;
                Object.DestroyImmediate(baked);
            }

            asset.name = assetName;
            atlas.name = assetName + " Atlas";
            material.name = assetName + " Material";
            AssetDatabase.AddObjectToAsset(atlas, asset);
            asset.atlasTextures = new[] { atlas };
            asset.material = material;
            material.SetTexture(ShaderUtilities.ID_MainTex, atlas);

            asset.ReadFontAssetDefinition();
            EditorUtility.SetDirty(atlas);
            EditorUtility.SetDirty(material);
            EditorUtility.SetDirty(asset);
            AssetDatabase.SaveAssets();
            TMPro_EventManager.ON_FONT_PROPERTY_CHANGED(true, asset);
            return asset;
        }

        /// <summary>미리 넣을 글자 모음 (중복 없이).</summary>
        static string CollectCharacters()
        {
            var set = new SortedSet<char>();
            void Add(string text)
            {
                if (text == null) return;
                foreach (char c in text)
                    if (!char.IsControl(c) && !char.IsSurrogate(c) && c != '\uFEFF') set.Add(c);
            }

            for (char c = ' '; c <= '~'; c++) set.Add(c);
            set.Add('\u00A0');
            Add("·…‘’“”→←↑↓▲▼▶◀■□●○★☆♥♡※×÷±°₩");
            if (File.Exists(HangulList)) Add(File.ReadAllText(HangulList));
            foreach (var file in Directory.GetFiles(DataFolder, "*.json")) Add(File.ReadAllText(file));
            foreach (var file in Directory.GetFiles("Assets/Scripts", "*.cs", SearchOption.AllDirectories)) Add(File.ReadAllText(file));
            foreach (var t in Object.FindObjectsByType<TMP_Text>(FindObjectsInactive.Include, FindObjectsSortMode.None)) Add(t.text);
            if (AssetDatabase.IsValidFolder(PrefabFolder))
                foreach (var guid in AssetDatabase.FindAssets("t:Prefab", new[] { PrefabFolder }))
                {
                    var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(AssetDatabase.GUIDToAssetPath(guid));
                    foreach (var t in prefab.GetComponentsInChildren<TMP_Text>(true)) Add(t.text);
                }

            var sb = new StringBuilder(set.Count);
            foreach (char c in set) sb.Append(c);
            return sb.ToString();
        }
    }
}
