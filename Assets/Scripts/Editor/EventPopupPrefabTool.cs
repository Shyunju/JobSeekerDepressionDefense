using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace DepressionDefense.EditorTools
{
    /// <summary>
    /// 알림 창 프리팹 (Assets/Prefabs/UI/EventPopup.prefab).
    ///  - 씬의 알림 창(EventPopup)을 본떠 프리팹을 만들고, GameUI 의 eventPopupPrefab 에 연결한다.
    ///  - 씬의 알림 창을 그 프리팹의 인스턴스로 바꾸고 GameUI 의 eventPopup 연결도 새 인스턴스로 옮긴다.
    ///  - 알림 창 구성이 바뀌어(layoutVersion) 씬에서 새로 만들어지면, 그 새 창으로 프리팹을 덮어쓴다.
    /// 프리팹을 열어 모양(스프라이트, 글꼴, 크기, 위치)을 바꾸면 게임의 알림 창에 그대로 반영된다.
    /// 씬 UI 자동 업데이트가 켜져 있으면 씬의 알림 창이 프리팹 인스턴스가 아닐 때 자동으로 실행된다.
    /// </summary>
    public static class EventPopupPrefabTool
    {
        public const string PrefabPath = "Assets/Prefabs/UI/EventPopup.prefab";
        const string MenuPath = "Tools/취준생 우울증 디펜스/알림 창 프리팹 만들기·적용";

        [MenuItem(MenuPath, priority = 31)]
        static void MenuApply()
        {
            var ui = Object.FindAnyObjectByType<GameUI>(FindObjectsInactive.Include);
            if (ui != null && ScenePopup(new SerializedObject(ui)) == null)
            {
                // GameUI 에 알림 창 연결이 없으면 씬에서 찾아 연결한다
                var found = Object.FindAnyObjectByType<EventPopupView>(FindObjectsInactive.Include);
                if (found != null && !EditorUtility.IsPersistent(found))
                {
                    var so = new SerializedObject(ui);
                    so.FindProperty("eventPopup").objectReferenceValue = found;
                    so.ApplyModifiedProperties();
                }
            }
            if (ui == null || !ui.HasLayout || ScenePopup(new SerializedObject(ui)) == null)
            {
                EditorUtility.DisplayDialog("알림 창 프리팹", "씬에 GameUI 나 알림 창이 없어요. 먼저 '씬 구성하기'를 실행하세요.", "확인");
                return;
            }

            Undo.SetCurrentGroupName("알림 창 프리팹 적용");
            int group = Undo.GetCurrentGroup();
            bool changed = Apply(ui, out bool createdPrefab);
            Undo.CollapseUndoOperations(group);

            var scene = ui.gameObject.scene;
            if (changed)
            {
                EditorSceneManager.MarkSceneDirty(scene);
                if (!string.IsNullOrEmpty(scene.path)) EditorSceneManager.SaveScene(scene);
            }
            Debug.Log($"[DepressionDefense] 알림 창 프리팹: {(createdPrefab ? "새로 만들거나 갱신함, " : "")}" +
                      $"{(changed ? "씬의 알림 창을 프리팹 인스턴스로 연결했어요" : "이미 연결되어 있어요")}. ({PrefabPath})");
            Selection.activeObject = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
        }

        static EventPopupView ScenePopup(SerializedObject so) =>
            so.FindProperty("eventPopup").objectReferenceValue as EventPopupView;

        static bool IsInstanceOfPrefab(EventPopupView popup) =>
            popup != null && PrefabUtility.IsPartOfPrefabInstance(popup) &&
            PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(popup.gameObject) == PrefabPath;

        /// <summary>씬의 알림 창이 프리팹 인스턴스가 아니거나 프리팹이 GameUI 에 연결되지 않았는지.</summary>
        public static bool NeedsSetup(GameUI ui)
        {
            var so = new SerializedObject(ui);
            var popup = ScenePopup(so);
            if (popup == null) return false;
            return !IsInstanceOfPrefab(popup) || so.FindProperty("eventPopupPrefab").objectReferenceValue == null;
        }

        /// <summary>
        /// 프리팹을 준비(없거나 씬의 창보다 오래됐으면 씬의 창으로 만들기/덮어쓰기)해 GameUI 에 연결하고,
        /// 씬의 알림 창을 프리팹 인스턴스로 바꾼다. 무언가 바뀌었으면 true.
        /// </summary>
        public static bool Apply(GameUI ui, out bool createdPrefab)
        {
            createdPrefab = false;
            var so = new SerializedObject(ui);
            var popupProp = so.FindProperty("eventPopup");
            var prefabProp = so.FindProperty("eventPopupPrefab");
            var popup = popupProp.objectReferenceValue as EventPopupView;
            if (popup == null) return false;

            // 1) 프리팹 준비
            var asset = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
            var prefab = asset != null ? asset.GetComponent<EventPopupView>() : null;
            bool sceneIsInstance = IsInstanceOfPrefab(popup);
            if (prefab == null || (!sceneIsInstance && popup.layoutVersion > prefab.layoutVersion))
            {
                prefab = SavePrefab(popup);
                createdPrefab = prefab != null;
            }
            if (prefab == null) return false;

            bool changed = createdPrefab;
            if (prefabProp.objectReferenceValue != prefab)
            {
                prefabProp.objectReferenceValue = prefab;
                changed = true;
            }

            // 2) 씬의 알림 창을 프리팹 인스턴스로 바꾸기
            if (!sceneIsInstance)
            {
                var old = popup.gameObject;
                var parent = old.transform.parent;
                int index = old.transform.GetSiblingIndex();
                var instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab.gameObject, parent);
                Undo.RegisterCreatedObjectUndo(instance, "알림 창 프리팹 적용");
                instance.transform.SetSiblingIndex(index);
                instance.name = old.name;
                instance.SetActive(false);
                popupProp.objectReferenceValue = instance.GetComponent<EventPopupView>();
                Undo.DestroyObjectImmediate(old);
                changed = true;
            }

            so.ApplyModifiedProperties();
            return changed;
        }

        /// <summary>source(씬의 알림 창)를 본떠 프리팹을 만들거나 덮어쓴다 (덮어써도 GUID 는 유지).</summary>
        static EventPopupView SavePrefab(EventPopupView source)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(PrefabPath));
            var temp = Object.Instantiate(source.gameObject);
            temp.name = "EventPopup";
            // 화면 전체를 덮는 어두운 배경 + 가운데 창. 평소에는 꺼져 있다.
            var rt = (RectTransform)temp.transform;
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = rt.offsetMax = Vector2.zero;
            rt.localScale = Vector3.one;
            temp.SetActive(false);

            var saved = PrefabUtility.SaveAsPrefabAsset(temp, PrefabPath);
            Object.DestroyImmediate(temp);
            return saved != null ? saved.GetComponent<EventPopupView>() : null;
        }
    }
}
