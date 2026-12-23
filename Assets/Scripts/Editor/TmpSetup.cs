using System.Collections.Generic;
using System.IO;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

namespace DepressionDefense.EditorTools
{
    /// <summary>
    /// TextMeshPro 준비와 예전 Text → TextMeshPro 변환.
    ///  1) TMP Essential Resources 가 없으면 가져온다 (TMP 셰이더, 설정).
    ///  2) 한글 폰트 에셋 Resources/DepressionDefense/Fonts/KoreanFont SDF 를 만든다
    ///     (OS 의 맑은 고딕을 참조하는 동적 폰트. 기호용 SymbolFallback SDF 를 대체 폰트로 붙인다).
    ///  3) 씬과 행동 버튼 프리팹의 UnityEngine.UI.Text 를 TextMeshProUGUI 로 바꾸고,
    ///     그 Text 를 가리키던 모든 참조(GameUI, 각 View, Button 등)를 새 TMP 글자로 다시 연결한다.
    /// 씬 UI 자동 업데이트가 씬을 열 때 자동으로 실행한다. 메뉴로도 실행할 수 있다.
    /// </summary>
    public static class TmpSetup
    {
        const string MenuPath = "Tools/취준생 우울증 디펜스/TextMeshPro 변환 (Text → TMP)";
        const string FontFolder = "Assets/Resources/DepressionDefense/Fonts";
        static string FontPath => $"{FontFolder}/KoreanFont SDF.asset";
        static string SymbolFontPath => $"{FontFolder}/SymbolFallback SDF.asset";

        static bool _importing;

        [MenuItem(MenuPath, priority = 31)]
        static void MenuConvert()
        {
            if (!EnsureReady())
            {
                EditorUtility.DisplayDialog("TextMeshPro 변환", "TMP Essential Resources 를 가져오는 중이에요. 끝나면 자동으로 이어서 변환합니다.", "확인");
                return;
            }
            int count = ConvertActionButtonPrefab();
            var scene = EditorSceneManager.GetActiveScene();
            count += ConvertScene(scene);
            if (count > 0 && !string.IsNullOrEmpty(scene.path)) EditorSceneManager.SaveScene(scene);
            Debug.Log($"[DepressionDefense] TextMeshPro 변환: 글자 {count}개를 바꿨어요.");
        }

        // ───────── 1) 2) 준비 ─────────

        /// <summary>
        /// TMP 를 쓸 준비가 됐는지. 안 됐으면 준비를 시작하고 false (가져오기가 끝나면 onReady 를 다시 부른다).
        /// </summary>
        public static bool EnsureReady(System.Action onReady = null)
        {
            if (AssetDatabase.FindAssets("t:TMP_Settings").Length == 0)
            {
                if (_importing) return false;
                string package = FindEssentialsPackage();
                if (package == null)
                {
                    Debug.LogError("[DepressionDefense] TMP Essential Resources 패키지를 찾지 못했어요. " +
                                   "메뉴 Window > TextMeshPro > Import TMP Essential Resources 를 실행해 주세요.");
                    return false;
                }
                _importing = true;
                AssetDatabase.ImportPackageCallback done = null;
                done = name =>
                {
                    AssetDatabase.importPackageCompleted -= done;
                    _importing = false;
                    if (onReady != null) EditorApplication.delayCall += () => onReady();
                };
                AssetDatabase.importPackageCompleted += done;
                Debug.Log("[DepressionDefense] TextMeshPro 를 쓰기 위해 TMP Essential Resources 를 가져옵니다.");
                AssetDatabase.ImportPackage(package, false);
                return false;
            }

            EnsureFontAsset();
            return true;
        }

        static string FindEssentialsPackage()
        {
            string root = Path.GetFullPath("Packages/com.unity.ugui");
            if (!Directory.Exists(root)) return null;
            var files = Directory.GetFiles(root, "TMP Essential Resources.unitypackage", SearchOption.AllDirectories);
            return files.Length > 0 ? files[0] : null;
        }

        /// <summary>한글 폰트 에셋이 없으면 만든다. TMP 기본 폰트도 이 폰트로 바꾼다 (새로 만드는 TMP 글자도 한글이 나오게).</summary>
        public static TMP_FontAsset EnsureFontAsset()
        {
            var font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FontPath);
            if (font != null) return font;

            Directory.CreateDirectory(FontFolder);
            font = CreateAndSave(KoreanFont.KoreanFamilies, FontPath, "KoreanFont SDF", out string family);
            if (font == null)
            {
                Debug.LogError("[DepressionDefense] OS 에서 한글 폰트(맑은 고딕 등)를 찾지 못해 TMP 폰트 에셋을 만들지 못했어요. " +
                               "한글 TTF 로 TMP 폰트 에셋을 만들어 " + FontPath + " 에 두거나 GameUI 의 Korean Font 에 넣어 주세요.");
                return null;
            }

            var symbol = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(SymbolFontPath);
            if (symbol == null) symbol = CreateAndSave(KoreanFont.SymbolFamilies, SymbolFontPath, "SymbolFallback SDF", out _);
            if (symbol != null)
            {
                font.fallbackFontAssetTable = new List<TMP_FontAsset> { symbol };
                EditorUtility.SetDirty(font);
            }

            // TMP 설정의 기본 폰트를 한글 폰트로
            var settingsGuid = AssetDatabase.FindAssets("t:TMP_Settings").FirstOrDefault();
            if (settingsGuid != null)
            {
                var settings = AssetDatabase.LoadAssetAtPath<TMP_Settings>(AssetDatabase.GUIDToAssetPath(settingsGuid));
                if (settings != null)
                {
                    var so = new SerializedObject(settings);
                    var prop = so.FindProperty("m_defaultFontAsset");
                    if (prop != null)
                    {
                        prop.objectReferenceValue = font;
                        so.ApplyModifiedPropertiesWithoutUndo();
                    }
                }
            }

            AssetDatabase.SaveAssets();
            KoreanFont.ClearCache();
            Debug.Log($"[DepressionDefense] TMP 한글 폰트 에셋을 만들었어요: {FontPath} (OS 폰트 '{family}' 참조)");
            return font;
        }

        /// <summary>OS 폰트로 동적 폰트 에셋을 만들어 아틀라스와 머티리얼을 함께 저장한다.</summary>
        static TMP_FontAsset CreateAndSave(string[] families, string path, string assetName, out string family)
        {
            var font = KoreanFont.CreateFromOS(families, out family);
            if (font == null) return null;
            font.name = assetName;
            AssetDatabase.CreateAsset(font, path);
            if (font.atlasTextures != null)
                for (int i = 0; i < font.atlasTextures.Length; i++)
                {
                    var tex = font.atlasTextures[i];
                    if (tex == null || AssetDatabase.Contains(tex)) continue;
                    tex.name = $"{assetName} Atlas{(i > 0 ? " " + i : "")}";
                    AssetDatabase.AddObjectToAsset(tex, font);
                }
            if (font.material != null && !AssetDatabase.Contains(font.material))
            {
                font.material.name = assetName + " Material";
                AssetDatabase.AddObjectToAsset(font.material, font);
            }
            EditorUtility.SetDirty(font);
            AssetDatabase.SaveAssets();
            return font;
        }

        // ───────── 3) 변환 ─────────

        /// <summary>씬의 Text 를 TMP 로 바꾼다 (프리팹 인스턴스 안의 Text 는 프리팹에서 바꾼다). 바꾼 수.</summary>
        public static int ConvertScene(UnityEngine.SceneManagement.Scene scene)
        {
            if (!scene.IsValid()) return 0;
            var roots = scene.GetRootGameObjects();
            int count = Convert(roots, true);

            // 프리팹 인스턴스의 행동 버튼 글자: 프리팹 변환으로 씬에서 덮어쓴 글자가 사라졌으므로 다시 채운다
            if (count >= 0) RelabelActionButtons(roots);
            return count;
        }

        /// <summary>행동 버튼 프리팹(있으면)의 Text 를 TMP 로 바꾼다. 바꾼 수.</summary>
        public static int ConvertActionButtonPrefab()
        {
            string path = ActionButtonPrefabTool.PrefabPath;
            if (AssetDatabase.LoadAssetAtPath<GameObject>(path) == null) return 0;
            var contents = PrefabUtility.LoadPrefabContents(path);
            int count = 0;
            try
            {
                count = Convert(new[] { contents }, false);
                if (count > 0) PrefabUtility.SaveAsPrefabAsset(contents, path);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(contents);
            }
            return count;
        }

        /// <summary>씬이나 프리팹에 예전 Text 가 남아 있는지.</summary>
        public static bool HasLegacyText(UnityEngine.SceneManagement.Scene scene)
        {
            if (scene.IsValid())
                foreach (var root in scene.GetRootGameObjects())
                    foreach (var t in root.GetComponentsInChildren<Text>(true))
                        if (!PrefabUtility.IsPartOfPrefabInstance(t)) return true;
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(ActionButtonPrefabTool.PrefabPath);
            return prefab != null && prefab.GetComponentsInChildren<Text>(true).Length > 0;
        }

        struct Ref
        {
            public Object Owner;
            public string Path;
            public GameObject Target;
        }

        static int Convert(GameObject[] roots, bool undo)
        {
            var texts = new List<Text>();
            foreach (var root in roots)
                foreach (var t in root.GetComponentsInChildren<Text>(true))
                    if (!PrefabUtility.IsPartOfPrefabInstance(t)) texts.Add(t);
            if (texts.Count == 0) return 0;

            var textIds = new HashSet<int>(texts.Select(t => t.GetInstanceID()));
            var byId = texts.ToDictionary(t => t.GetInstanceID(), t => t.gameObject);

            // 바꾸기 전에, 이 Text 들을 가리키는 참조를 모두 적어 둔다.
            // (필드 타입이 TMP_Text 로 바뀌어 '타입 불일치'가 된 참조도 직렬화 데이터에는 남아 있다)
            var refs = new List<Ref>();
            foreach (var root in roots)
                foreach (var comp in root.GetComponentsInChildren<Component>(true))
                {
                    if (comp == null || comp is Transform || comp is Text) continue;
                    var so = new SerializedObject(comp);
                    var it = so.GetIterator();
                    while (it.Next(true))
                    {
                        if (it.propertyType != SerializedPropertyType.ObjectReference) continue;
                        int id = it.objectReferenceInstanceIDValue;
                        if (id == 0 || !textIds.Contains(id)) continue;
                        refs.Add(new Ref { Owner = comp, Path = it.propertyPath, Target = byId[id] });
                    }
                }

            var font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FontPath);
            foreach (var t in texts) Replace(t, font, undo);

            // 참조를 새 TMP 글자로 다시 연결
            foreach (var group in refs.GroupBy(r => r.Owner))
            {
                if (group.Key == null) continue;
                var so = new SerializedObject(group.Key);
                foreach (var r in group)
                {
                    var prop = so.FindProperty(r.Path);
                    if (prop != null) prop.objectReferenceValue = r.Target.GetComponent<TextMeshProUGUI>();
                }
                if (undo) so.ApplyModifiedProperties();
                else so.ApplyModifiedPropertiesWithoutUndo();
            }
            return texts.Count;
        }

        /// <summary>Text 하나를 같은 오브젝트의 TextMeshProUGUI 로 바꾼다 (글자, 크기, 색, 정렬, 줄바꿈, 자동 크기).</summary>
        static void Replace(Text t, TMP_FontAsset font, bool undo)
        {
            var go = t.gameObject;
            string text = t.text;
            int size = t.fontSize;
            var color = t.color;
            var align = t.alignment;
            var style = t.fontStyle;
            bool bestFit = t.resizeTextForBestFit;
            int minSize = t.resizeTextMinSize, maxSize = t.resizeTextMaxSize;
            float lineSpacing = t.lineSpacing;
            bool wrap = t.horizontalOverflow == HorizontalWrapMode.Wrap;
            bool rich = t.supportRichText;
            bool raycast = t.raycastTarget;
            bool enabled = t.enabled;

            if (undo) Undo.DestroyObjectImmediate(t);
            else Object.DestroyImmediate(t, true);

            var tmp = undo ? Undo.AddComponent<TextMeshProUGUI>(go) : go.AddComponent<TextMeshProUGUI>();
            if (font != null) tmp.font = font;
            tmp.text = text;
            tmp.fontSize = size;
            tmp.color = color;
            tmp.alignment = KoreanFont.ToTmp(align);
            tmp.fontStyle = style == FontStyle.Bold ? FontStyles.Bold
                : style == FontStyle.Italic ? FontStyles.Italic
                : style == FontStyle.BoldAndItalic ? FontStyles.Bold | FontStyles.Italic
                : FontStyles.Normal;
            tmp.enableAutoSizing = bestFit;
            if (bestFit)
            {
                tmp.fontSizeMin = minSize;
                tmp.fontSizeMax = maxSize;
            }
            tmp.lineSpacing = (lineSpacing - 1f) * 100f;
            tmp.textWrappingMode = wrap ? TextWrappingModes.Normal : TextWrappingModes.NoWrap;
            tmp.overflowMode = TextOverflowModes.Overflow;
            tmp.richText = rich;
            tmp.raycastTarget = raycast;
            tmp.enabled = enabled;
        }

        static void RelabelActionButtons(GameObject[] roots)
        {
            GameDatabase db = null;
            foreach (var root in roots)
                foreach (var view in root.GetComponentsInChildren<ActionButtonView>(true))
                {
                    if (view.label == null || !view.autoLabel || !PrefabUtility.IsPartOfPrefabInstance(view)) continue;
                    if (db == null) db = GameDatabase.Load();
                    var action = db.Actions.Find(a => a.id == view.actionId);
                    if (action == null) continue;
                    string label = ActionButtonView.BuildLabel(action);
                    if (view.label.text == label) continue;
                    Undo.RecordObject(view.label, "행동 버튼 글자");
                    view.label.text = label;
                    PrefabUtility.RecordPrefabInstancePropertyModifications(view.label);
                }
        }
    }
}
