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

        static bool _disabledHintShown;

        static void UpgradeOpenScenes()
        {
            if (EditorApplication.isPlaying) return;
            if (!Enabled)
            {
                // 꺼져 있으면 프리팹이 자동으로 만들어지지 않는다. 한 번만 알려 준다.
                if (!_disabledHintShown && AssetDatabase.LoadAssetAtPath<GameObject>(EventPopupPrefabTool.PrefabPath) == null)
                {
                    _disabledHintShown = true;
                    Debug.Log("[DepressionDefense] 씬 UI 자동 업데이트가 꺼져 있어 알림 창 프리팹을 자동으로 만들지 않았어요. " +
                              "메뉴 Tools > 취준생 우울증 디펜스 > 알림 창 프리팹 만들기·적용 을 실행하거나 자동 업데이트를 켜 주세요.");
                }
                return;
            }
            if (EditorApplication.isCompiling || EditorApplication.isUpdating)
            {
                EditorApplication.delayCall += UpgradeOpenScenes;
                return;
            }

            var allUis = Object.FindObjectsByType<GameUI>(FindObjectsInactive.Include, FindObjectsSortMode.None)
                .Where(u => u != null && u.gameObject.scene.IsValid() && !EditorUtility.IsPersistent(u))
                .ToList();
            if (allUis.Count == 0) return;

            // TextMeshPro 준비 (TMP Essential Resources 를 가져오는 중이면 끝난 뒤 다시 실행)
            if (!TmpSetup.EnsureReady(UpgradeOpenScenes)) return;

            // 예전 Text → TextMeshPro. HasLayout 판단 전에 해야 GameUI 의 글자 참조가 다시 연결된다.
            int prefabTexts = TmpSetup.ConvertActionButtonPrefab();
            foreach (var scene in allUis.Select(u => u.gameObject.scene).Distinct())
            {
                if (!TmpSetup.HasLegacyText(scene) && prefabTexts == 0) continue;
                int converted = TmpSetup.ConvertScene(scene);
                if (converted == 0 && prefabTexts == 0) continue;
                EditorSceneManager.MarkSceneDirty(scene);
                bool saved = !string.IsNullOrEmpty(scene.path) && EditorSceneManager.SaveScene(scene);
                Debug.Log($"[DepressionDefense] 씬 '{scene.name}'의 글자 {converted}개(행동 버튼 프리팹 {prefabTexts}개)를 TextMeshPro 로 바꿨어요{(saved ? " (씬 저장됨)" : "")}.");
                var empty = TmpSetup.FindEmptyTextSlots(scene);
                if (empty.Count > 0)
                    Debug.LogWarning("[DepressionDefense] 변환 뒤 비어 있는 글자 칸이 있어요 (연결이 끊겼으면 해당 패널을 메뉴로 다시 만들어 주세요):\n" + string.Join("\n", empty));
            }

            // 변환 때 끊긴 행동 버튼 라벨 연결을 다시 잇는다
            foreach (var scene in allUis.Select(u => u.gameObject.scene).Distinct())
            {
                int repaired = TmpSetup.RepairActionButtonLabels(scene);
                if (repaired == 0) continue;
                EditorSceneManager.MarkSceneDirty(scene);
                bool saved = !string.IsNullOrEmpty(scene.path) && EditorSceneManager.SaveScene(scene);
                Debug.Log($"[DepressionDefense] 행동 버튼 라벨 연결 {repaired}개를 다시 이었어요{(saved ? " (씬 저장됨)" : "")}.");
            }

            var uis = allUis.Where(u => u != null && u.HasLayout).ToList();
            if (uis.Count == 0)
            {
                Debug.LogWarning("[DepressionDefense] 씬의 GameUI 에서 글자 연결을 찾지 못했어요. 메뉴 'UI 다시 만들기'로 새로 만들어 주세요.");
                return;
            }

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

            // 씬의 알림 창이 프리팹 인스턴스가 아니면: 프리팹을 만들거나 갱신하고 인스턴스로 바꾼다
            if (EventPopupPrefabTool.NeedsSetup(ui))
            {
                if (EventPopupPrefabTool.Apply(ui, out bool createdPrefab))
                    changes.Add($"알림 창 프리팹({EventPopupPrefabTool.PrefabPath}{(createdPrefab ? ", 새로 만듦" : "")})");
                else
                    Debug.LogWarning($"[DepressionDefense] 알림 창 프리팹을 만들지 못했어요 ({EventPopupPrefabTool.PrefabPath}). " +
                                     "메뉴 '알림 창 프리팹 만들기·적용'을 실행해 콘솔 메시지를 확인해 주세요.", ui);
            }
            else if (AssetDatabase.LoadAssetAtPath<GameObject>(EventPopupPrefabTool.PrefabPath) == null)
            {
                Debug.LogWarning("[DepressionDefense] GameUI 에 알림 창(Event Popup)이 연결되어 있지 않아 알림 창 프리팹을 만들지 못했어요. " +
                                 "GameUI 의 Event Popup 칸에 씬의 EventPopup 을 넣고 메뉴 '알림 창 프리팹 만들기·적용'을 실행해 주세요.", ui);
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
