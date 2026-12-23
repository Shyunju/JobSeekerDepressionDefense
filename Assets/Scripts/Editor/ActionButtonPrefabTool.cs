using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace DepressionDefense.EditorTools
{
    /// <summary>
    /// 행동 버튼 프리팹 (Assets/Prefabs/UI/ActionButton.prefab).
    ///  - 씬에 있는 행동 버튼 하나를 본떠 프리팹을 만들고, GameUI 의 actionButtonPrefab 에 연결한다.
    ///  - 씬의 행동 버튼들을 그 프리팹의 인스턴스로 바꾼다 (행동 id, 글자, 색은 그대로).
    ///  - 이후 새 행동 버튼, '행동 패널만 다시 만들기'는 이 프리팹으로 만들어진다.
    /// 프리팹을 열어 모양(스프라이트, 글꼴, 잠김 표시)을 바꾸면 모든 행동 버튼에 한 번에 반영된다.
    /// 씬 UI 자동 업데이트가 켜져 있으면 프리팹이 연결되지 않은 씬에서 한 번 자동으로 실행된다.
    /// </summary>
    public static class ActionButtonPrefabTool
    {
        public const string PrefabPath = "Assets/Prefabs/UI/ActionButton.prefab";
        const string MenuPath = "Tools/취준생 우울증 디펜스/행동 버튼 프리팹 만들기·적용";

        [MenuItem(MenuPath, priority = 30)]
        static void MenuApply()
        {
            var ui = Object.FindAnyObjectByType<GameUI>(FindObjectsInactive.Include);
            if (ui == null || !ui.HasLayout)
            {
                EditorUtility.DisplayDialog("행동 버튼 프리팹", "씬에 GameUI 가 없어요. 먼저 '씬 구성하기'를 실행하세요.", "확인");
                return;
            }

            Undo.SetCurrentGroupName("행동 버튼 프리팹 적용");
            int group = Undo.GetCurrentGroup();
            int replaced = Apply(ui, out bool createdPrefab);
            Undo.CollapseUndoOperations(group);

            var scene = ui.gameObject.scene;
            if (createdPrefab || replaced > 0)
            {
                EditorSceneManager.MarkSceneDirty(scene);
                if (!string.IsNullOrEmpty(scene.path)) EditorSceneManager.SaveScene(scene);
            }
            Debug.Log($"[DepressionDefense] 행동 버튼 프리팹: {(createdPrefab ? "새로 만듦, " : "")}씬의 버튼 {replaced}개를 프리팹 인스턴스로 바꿨어요. ({PrefabPath})");
            Selection.activeObject = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
        }

        /// <summary>프리팹이 GameUI 에 아직 연결되지 않았는지 (자동 업데이트에서 한 번만 실행하기 위해).</summary>
        public static bool NeedsSetup(GameUI ui) =>
            new SerializedObject(ui).FindProperty("actionButtonPrefab").objectReferenceValue == null;

        /// <summary>
        /// 프리팹을 만들거나 찾아서 GameUI 에 연결하고, 씬의 행동 버튼을 프리팹 인스턴스로 바꾼다.
        /// 바꾼 버튼 수를 반환한다.
        /// </summary>
        public static int Apply(GameUI ui, out bool createdPrefab)
        {
            createdPrefab = false;
            var so = new SerializedObject(ui);
            var prefabProp = so.FindProperty("actionButtonPrefab");
            var container = so.FindProperty("actionButtonContainer").objectReferenceValue as Transform;
            if (container == null) return 0;
            var sceneButtons = container.GetComponentsInChildren<ActionButtonView>(true);

            // 1) 프리팹 준비: 연결된 것 → 경로에 있는 것 → 씬 버튼을 본떠 새로 만들기
            var prefab = prefabProp.objectReferenceValue as ActionButtonView;
            if (prefab == null)
            {
                var asset = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
                prefab = asset != null ? asset.GetComponent<ActionButtonView>() : null;
                if (prefab == null)
                {
                    ActionButtonView source = null;
                    foreach (var v in sceneButtons)
                        if (!PrefabUtility.IsPartOfPrefabInstance(v)) { source = v; break; }
                    prefab = CreatePrefab(source);
                    createdPrefab = true;
                }
                prefabProp.objectReferenceValue = prefab;
                so.ApplyModifiedProperties();
            }
            if (prefab == null) return 0;

            // 2) 씬의 버튼을 프리팹 인스턴스로 바꾸기 (이미 이 프리팹의 인스턴스면 그대로)
            string prefabAssetPath = AssetDatabase.GetAssetPath(prefab.gameObject);
            int replaced = 0;
            foreach (var view in sceneButtons)
            {
                if (view == null) continue;
                if (PrefabUtility.IsPartOfPrefabInstance(view) &&
                    PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(view.gameObject) == prefabAssetPath)
                    continue;

                var parent = view.transform.parent;
                int index = view.transform.GetSiblingIndex();
                var instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab.gameObject, parent);
                Undo.RegisterCreatedObjectUndo(instance, "행동 버튼 프리팹 적용");
                instance.transform.SetSiblingIndex(index);
                instance.name = view.name;

                var newView = instance.GetComponent<ActionButtonView>();
                newView.actionId = view.actionId;
                if (newView.label != null && view.label != null) newView.label.text = view.label.text;
                if (newView.background != null && view.background != null) newView.background.color = view.background.color;
                instance.SetActive(view.gameObject.activeSelf);

                Undo.DestroyObjectImmediate(view.gameObject);
                replaced++;
            }
            return replaced;
        }

        /// <summary>source(씬의 행동 버튼)를 본떠 프리팹을 만든다. source 가 없으면 기본 모양으로 만든다.</summary>
        static ActionButtonView CreatePrefab(ActionButtonView source)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(PrefabPath));

            GameObject temp;
            ActionData placeholder = null;
            if (source != null)
            {
                temp = Object.Instantiate(source.gameObject);
            }
            else
            {
                placeholder = ScriptableObject.CreateInstance<ActionData>();
                placeholder.id = "";
                placeholder.displayName = "행동 이름";
                placeholder.durationHours = 1;
                temp = GameUILayoutBuilder.CreateDefaultActionButton(null, placeholder).gameObject;
            }

            temp.name = "ActionButton";
            temp.SetActive(true);
            var rt = (RectTransform)temp.transform;
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = Vector2.zero;
            rt.localScale = Vector3.one;
            if (rt.sizeDelta.x < 10 || rt.sizeDelta.y < 10) rt.sizeDelta = new Vector2(284, 104);

            var view = temp.GetComponent<ActionButtonView>();
            view.actionId = "";
            if (view.label != null) view.label.text = "<b>행동 이름</b>  <size=17>1시간</size>\n<size=15>효과</size>";
            if (view.lockMark == null && view.useLockMark) GameUILayoutBuilder.AddLockMark(view);
            if (view.lockMark != null) view.lockMark.SetActive(false);
            // 실행 중에 붙는 컴포넌트가 들어가지 않게
            var group = temp.GetComponent<CanvasGroup>();
            if (group != null) Object.DestroyImmediate(group);

            var saved = PrefabUtility.SaveAsPrefabAsset(temp, PrefabPath);
            Object.DestroyImmediate(temp);
            if (placeholder != null) Object.DestroyImmediate(placeholder);
            return saved != null ? saved.GetComponent<ActionButtonView>() : null;
        }
    }
}
