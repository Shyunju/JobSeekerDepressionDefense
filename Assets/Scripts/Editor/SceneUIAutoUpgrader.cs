using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace DepressionDefense.EditorTools
{
    /// <summary>
    /// 씬 UI 자동 업데이트.
    /// 코드가 바뀌어 씬의 UI 가 예전 구성이 되면(스탯 배치, 시간표, 휴대폰 등),
    /// 메뉴를 따로 실행하지 않아도 에디터에서 씬에 새 구성을 만들어 넣고 저장한다.
    ///  - 실행 시점: 스크립트 컴파일 후, 씬을 열 때, Play 를 누르기 직전
    ///  - 예전 구성인 패널만 다시 만든다. 이미 새 구성인 패널(직접 꾸민 것 포함)은 건드리지 않는다.
    ///  - 씬에 버튼이 없는 행동은 버튼을 만들어 같은 카테고리 묶음의 순서에 맞는 자리에 넣는다.
    ///  - Ctrl+Z 로 되돌릴 수 있다. 메뉴 Tools > 취준생 우울증 디펜스 > 씬 UI 자동 업데이트 로 끄고 켤 수 있다.
    /// </summary>
    [InitializeOnLoad]
    public static class SceneUIAutoUpgrader
    {
        const string MenuPath = "Tools/취준생 우울증 디펜스/씬 UI 자동 업데이트";
        const string PrefKey = "DepressionDefense.AutoUpgradeSceneUI";

        static bool Enabled
        {
            get => EditorPrefs.GetBool(PrefKey, true);
            set => EditorPrefs.SetBool(PrefKey, value);
        }

        static SceneUIAutoUpgrader()
        {
            EditorApplication.delayCall += UpgradeOpenScenes;
            EditorSceneManager.sceneOpened += (scene, mode) => EditorApplication.delayCall += UpgradeOpenScenes;
            EditorApplication.playModeStateChanged += state =>
            {
                if (state == PlayModeStateChange.ExitingEditMode) UpgradeOpenScenes();
            };
        }

        [MenuItem(MenuPath, priority = 20)]
        static void ToggleEnabled()
        {
            Enabled = !Enabled;
            Debug.Log($"[DepressionDefense] 씬 UI 자동 업데이트: {(Enabled ? "켬" : "끔")}");
            if (Enabled) UpgradeOpenScenes();
        }

        [MenuItem(MenuPath, true)]
        static bool ToggleEnabledValidate()
        {
            Menu.SetChecked(MenuPath, Enabled);
            return true;
        }

        static void UpgradeOpenScenes()
        {
            if (!Enabled || EditorApplication.isPlaying) return;
            if (EditorApplication.isCompiling || EditorApplication.isUpdating)
            {
                EditorApplication.delayCall += UpgradeOpenScenes;
                return;
            }

            var uis = Object.FindObjectsByType<GameUI>(FindObjectsInactive.Include, FindObjectsSortMode.None)
                .Where(u => u != null && u.HasLayout && u.gameObject.scene.IsValid() && !EditorUtility.IsPersistent(u))
                .ToList();
            if (uis.Count == 0) return;

            GameDatabase db = null;
            foreach (var ui in uis)
            {
                if (db == null) db = GameDatabase.Load();
                Upgrade(ui, db);
            }
        }

        static void Upgrade(GameUI ui, GameDatabase db)
        {
            Undo.SetCurrentGroupName("씬 UI 자동 업데이트");
            int group = Undo.GetCurrentGroup();
            Undo.RecordObject(ui, "씬 UI 자동 업데이트");

            var changes = ui.UpgradeOutdatedParts(db.Config, db.Actions,
                go => Undo.DestroyObjectImmediate(go),
                go => Undo.RegisterCreatedObjectUndo(go, "씬 UI 자동 업데이트"));

            // 행동 버튼 프리팹이 연결되지 않은 씬: 프리팹을 만들고 씬의 행동 버튼을 인스턴스로 바꾼다 (한 번만)
            if (ActionButtonPrefabTool.NeedsSetup(ui))
            {
                int replaced = ActionButtonPrefabTool.Apply(ui, out bool createdPrefab);
                if (createdPrefab || replaced > 0)
                    changes.Add($"행동 버튼 프리팹({ActionButtonPrefabTool.PrefabPath}, 버튼 {replaced}개 연결)");
            }

            Undo.CollapseUndoOperations(group);
            if (changes.Count == 0) return;

            EditorUtility.SetDirty(ui);
            Scene scene = ui.gameObject.scene;
            EditorSceneManager.MarkSceneDirty(scene);
            bool saved = !string.IsNullOrEmpty(scene.path) && EditorSceneManager.SaveScene(scene);

            Debug.Log($"[DepressionDefense] 씬 '{scene.name}'의 UI 를 새 구성으로 업데이트했어요{(saved ? " (씬 저장됨)" : "")}: " +
                      string.Join(", ", changes) + "\n되돌리려면 Ctrl+Z. 자동 업데이트는 메뉴 Tools > 취준생 우울증 디펜스 > 씬 UI 자동 업데이트 에서 끌 수 있어요.", ui);
        }
    }
}
