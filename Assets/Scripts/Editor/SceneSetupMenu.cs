using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace DepressionDefense.EditorTools
{
    /// <summary>
    /// 씬 구성 메뉴 (Tools > 취준생 우울증 디펜스)
    ///  - 씬 구성하기: 현재 씬에 카메라, GameManager, UI(GameCanvas), EventSystem 을 만들고 저장한다.
    ///    이미 있는 것은 그대로 둔다.
    ///  - UI 다시 만들기: 씬의 GameCanvas 를 지우고 기본 레이아웃으로 새로 만든다.
    ///  - 행동 패널만 다시 만들기: ActionPanel 만 지우고 새로 만든다. (다른 UI 는 유지)
    ///  - 일정·주인공 패널 다시 만들기: SchedulePanel(시간표)과 CharacterPanel(휴대폰 포함)만 새로 만든다.
    ///  - 상단 바·주인공 패널 다시 만들기: TopBar(스탯 10개 + 통장 잔고)와 CharacterPanel(캐릭터, 휴대폰)만 새로 만든다.
    ///  - 메인 씬 새로 만들기: 위 구성을 갖춘 MainScene 을 만들고 빌드 설정의 첫 번째 씬으로 등록한다.
    /// 만들어진 UI 오브젝트는 스프라이트 교체, 위치 조정, 프리팹화 등을 자유롭게 해도 된다.
    /// </summary>
    public static class SceneSetupMenu
    {
        const string MenuRoot = "Tools/취준생 우울증 디펜스/";
        const string MainScenePath = "Assets/Scenes/MainScene.unity";

        /// <summary>UI 를 만들기 전에 TextMeshPro(한글 폰트 에셋 포함)가 준비됐는지 확인한다.</summary>
        static bool TmpReady()
        {
            if (TmpSetup.EnsureReady()) return true;
            EditorUtility.DisplayDialog("TextMeshPro 준비 중", "TMP Essential Resources 를 가져오는 중이에요. 끝난 뒤 메뉴를 다시 실행해 주세요.", "확인");
            return false;
        }

        [MenuItem(MenuRoot + "씬 구성하기 (GameManager + UI 배치)", priority = 0)]
        public static void SetupCurrentScene()
        {
            if (!TmpReady()) return;
            var scene = SceneManager.GetActiveScene();
            if (string.IsNullOrEmpty(scene.path))
            {
                if (EditorUtility.DisplayDialog("씬 구성하기",
                        $"현재 씬이 아직 저장되지 않았어요.\n대신 메인 씬({MainScenePath})을 새로 만들까요?",
                        "메인 씬 만들기", "취소"))
                    CreateMainScene();
                return;
            }

            Undo.SetCurrentGroupName("씬 구성하기");
            int group = Undo.GetCurrentGroup();

            EnsureCamera();
            var gm = EnsureGameManager();
            var ui = EnsureGameUI(false);
            Undo.CollapseUndoOperations(group);

            SaveScene(scene);
            Selection.activeGameObject = ui != null ? ui.gameObject : gm.gameObject;
            Debug.Log($"[DepressionDefense] '{scene.name}' 씬 구성 완료. Hierarchy 의 GameCanvas 아래에서 UI 를 편집할 수 있어요.");
        }

        [MenuItem(MenuRoot + "UI 다시 만들기 (기존 GameCanvas 삭제)", priority = 1)]
        public static void RebuildUI()
        {
            if (!TmpReady()) return;
            var scene = SceneManager.GetActiveScene();
            Undo.SetCurrentGroupName("UI 다시 만들기");
            int group = Undo.GetCurrentGroup();

            EnsureGameManager();
            var ui = EnsureGameUI(true);
            Undo.CollapseUndoOperations(group);

            if (!string.IsNullOrEmpty(scene.path)) SaveScene(scene);
            if (ui != null) Selection.activeGameObject = ui.gameObject;
        }

        [MenuItem(MenuRoot + "행동 패널만 다시 만들기 (스크롤/카테고리)", priority = 2)]
        public static void RebuildActionPanel()
        {
            if (!TmpReady()) return;
            var ui = Object.FindObjectsByType<GameUI>(FindObjectsInactive.Include, FindObjectsSortMode.None)
                .FirstOrDefault(u => u.HasLayout);
            if (ui == null)
            {
                EditorUtility.DisplayDialog("행동 패널만 다시 만들기", "씬에 GameCanvas(UI)가 없어요. 먼저 '씬 구성하기'를 실행해 주세요.", "확인");
                return;
            }

            var oldPanel = ui.transform.Find("ActionPanel");
            if (!EditorUtility.DisplayDialog("행동 패널만 다시 만들기",
                    "ActionPanel 을 지우고 스크롤 뷰 + 카테고리 탭 구성으로 새로 만들까요?\n" +
                    "다른 UI(상단, 주인공, 일정, 로그, 엔딩)는 그대로 둡니다.\n" +
                    "ActionPanel 안에 넣어둔 스프라이트나 위치 조정은 사라집니다. (Ctrl+Z 로 되돌릴 수 있어요)",
                    "다시 만들기", "취소"))
                return;

            Undo.SetCurrentGroupName("행동 패널만 다시 만들기");
            int group = Undo.GetCurrentGroup();
            Undo.RecordObject(ui, "Rebuild Action Panel");

            int siblingIndex = -1;
            if (oldPanel != null)
            {
                siblingIndex = oldPanel.GetSiblingIndex();
                Undo.DestroyObjectImmediate(oldPanel.gameObject);
            }

            var db = GameDatabase.Load();
            var panel = GameUILayoutBuilder.BuildActionPanel(ui, ui.transform, db.Actions);
            Undo.RegisterCreatedObjectUndo(panel.gameObject, "Create Action Panel");
            if (siblingIndex >= 0) panel.SetSiblingIndex(siblingIndex);
            EditorUtility.SetDirty(ui);
            Undo.CollapseUndoOperations(group);

            var scene = ui.gameObject.scene;
            if (!string.IsNullOrEmpty(scene.path)) SaveScene(scene);
            Selection.activeGameObject = panel.gameObject;
            Debug.Log("[DepressionDefense] 행동 패널을 스크롤 뷰 + 카테고리 탭 구성으로 다시 만들었어요.");
        }

        [MenuItem(MenuRoot + "일정·주인공 패널 다시 만들기 (시간표/휴대폰)", priority = 3)]
        public static void RebuildScheduleAndCharacterPanels()
        {
            if (!TmpReady()) return;
            var ui = Object.FindObjectsByType<GameUI>(FindObjectsInactive.Include, FindObjectsSortMode.None)
                .FirstOrDefault(u => u.HasLayout);
            if (ui == null)
            {
                EditorUtility.DisplayDialog("일정·주인공 패널 다시 만들기", "씬에 GameCanvas(UI)가 없어요. 먼저 '씬 구성하기'를 실행해 주세요.", "확인");
                return;
            }

            if (!EditorUtility.DisplayDialog("일정·주인공 패널 다시 만들기",
                    "SchedulePanel 과 CharacterPanel 을 지우고 새 구성으로 만들까요?\n" +
                    " - 일정: 09~24시 시간표 스크롤 뷰 (드래그로 배치, 블록 클릭 시 X 로 취소)\n" +
                    " - 주인공: 아래 1/3 에 휴대폰 (현재 시각 + 최신 알림)\n" +
                    "다른 UI(상단, 행동, 로그, 엔딩)는 그대로 둡니다.\n" +
                    "두 패널 안에 넣어둔 스프라이트나 위치 조정은 사라집니다. (Ctrl+Z 로 되돌릴 수 있어요)",
                    "다시 만들기", "취소"))
                return;

            Undo.SetCurrentGroupName("일정·주인공 패널 다시 만들기");
            int group = Undo.GetCurrentGroup();
            Undo.RecordObject(ui, "Rebuild Schedule/Character Panels");

            var db = GameDatabase.Load();
            var root = ui.transform;

            var character = ReplacePanel(root, "CharacterPanel", () => GameUILayoutBuilder.BuildCharacterPanel(ui, root));
            ReplacePanel(root, "SchedulePanel", () => GameUILayoutBuilder.BuildSchedulePanel(ui, root, db.Config));

            var oldGhost = root.Find("DragGhost");
            if (oldGhost != null) Undo.DestroyObjectImmediate(oldGhost.gameObject);
            GameUILayoutBuilder.BuildDragGhost(ui, root);
            var ghost = root.Find("DragGhost");
            if (ghost != null)
            {
                Undo.RegisterCreatedObjectUndo(ghost.gameObject, "Create Drag Ghost");
                ghost.SetAsLastSibling();
            }

            EditorUtility.SetDirty(ui);
            Undo.CollapseUndoOperations(group);

            var scene = ui.gameObject.scene;
            if (!string.IsNullOrEmpty(scene.path)) SaveScene(scene);
            Selection.activeGameObject = character.gameObject;
            Debug.Log("[DepressionDefense] 일정 패널(시간표)과 주인공 패널(휴대폰)을 새로 만들었어요.");
        }

        static RectTransform ReplacePanel(Transform root, string panelName, System.Func<RectTransform> build)
        {
            var old = root.Find(panelName);
            int siblingIndex = -1;
            if (old != null)
            {
                siblingIndex = old.GetSiblingIndex();
                Undo.DestroyObjectImmediate(old.gameObject);
            }
            var panel = build();
            Undo.RegisterCreatedObjectUndo(panel.gameObject, "Create " + panelName);
            if (siblingIndex >= 0) panel.SetSiblingIndex(siblingIndex);
            return panel;
        }

        [MenuItem(MenuRoot + "상단 바·주인공 패널 다시 만들기 (스탯)", priority = 4)]
        public static void RebuildStatPanels()
        {
            if (!TmpReady()) return;
            var ui = Object.FindObjectsByType<GameUI>(FindObjectsInactive.Include, FindObjectsSortMode.None)
                .FirstOrDefault(u => u.HasLayout);
            if (ui == null)
            {
                EditorUtility.DisplayDialog("상단 바·주인공 패널 다시 만들기", "씬에 GameCanvas(UI)가 없어요. 먼저 '씬 구성하기'를 실행해 주세요.", "확인");
                return;
            }

            if (!EditorUtility.DisplayDialog("상단 바·주인공 패널 다시 만들기",
                    "TopBar 와 CharacterPanel 을 지우고 새 구성으로 만들까요?\n" +
                    " - 상단 바: 왼쪽에 D-day와 통장 잔고, 오른쪽에 스탯 10개 (5열 2행)\n" +
                    " - 주인공 패널: 캐릭터, 기분, 행동 설명, 휴대폰\n" +
                    "다른 UI(행동, 일정, 로그, 엔딩)는 그대로 둡니다.\n" +
                    "두 패널 안에 넣어둔 스프라이트나 위치 조정은 사라집니다. (Ctrl+Z 로 되돌릴 수 있어요)",
                    "다시 만들기", "취소"))
                return;

            Undo.SetCurrentGroupName("상단 바·주인공 패널 다시 만들기");
            int group = Undo.GetCurrentGroup();
            Undo.RecordObject(ui, "Rebuild Stat Panels");

            var root = ui.transform;
            ReplacePanel(root, "TopBar", () => GameUILayoutBuilder.BuildTopBar(ui, root));
            var character = ReplacePanel(root, "CharacterPanel", () => GameUILayoutBuilder.BuildCharacterPanel(ui, root));

            EditorUtility.SetDirty(ui);
            Undo.CollapseUndoOperations(group);

            var scene = ui.gameObject.scene;
            if (!string.IsNullOrEmpty(scene.path)) SaveScene(scene);
            Selection.activeGameObject = character.gameObject;
            Debug.Log("[DepressionDefense] 상단 바(스탯 10개 + 통장 잔고)와 주인공 패널을 새로 만들었어요.");
        }

        [MenuItem(MenuRoot + "디버그: GameManager 선택 (스탯 보기·바꾸기)", priority = 30)]
        public static void SelectGameManager()
        {
            var gm = Object.FindAnyObjectByType<GameManager>();
            if (gm == null)
            {
                EditorUtility.DisplayDialog("GameManager 선택", "씬에 GameManager 가 없어요. Play 중이거나 '씬 구성하기'를 실행한 뒤에 다시 시도해 주세요.", "확인");
                return;
            }
            Selection.activeGameObject = gm.gameObject;
            EditorGUIUtility.PingObject(gm.gameObject);
        }

        [MenuItem(MenuRoot + "메인 씬 새로 만들기", priority = 5)]
        public static void CreateMainScene()
        {
            if (!TmpReady()) return;
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(MainScenePath) != null &&
                !EditorUtility.DisplayDialog("메인 씬 새로 만들기",
                    $"{MainScenePath} 가 이미 있어요. 덮어쓸까요?\n(그 씬에서 작업한 내용은 사라집니다)", "덮어쓰기", "취소"))
                return;

            System.IO.Directory.CreateDirectory(System.IO.Path.GetDirectoryName(MainScenePath));

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            EnsureCamera();
            EnsureGameManager();
            var ui = EnsureGameUI(false);
            EditorSceneManager.SaveScene(scene, MainScenePath);
            AddSceneToBuildSettingsFirst(MainScenePath);

            if (ui != null) Selection.activeGameObject = ui.gameObject;
            Debug.Log($"[DepressionDefense] 메인 씬 생성 완료 → {MainScenePath} (빌드 설정 첫 번째 씬으로 등록됨)");
        }

        // ───────────────────────── 구성 요소 ─────────────────────────

        static GameManager EnsureGameManager()
        {
            var managers = Object.FindObjectsByType<GameManager>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            GameManager gm;
            if (managers.Length > 0)
            {
                gm = managers[0];
                for (int i = 1; i < managers.Length; i++)
                    Debug.LogWarning($"[DepressionDefense] GameManager 가 여러 개 있어요: '{managers[i].name}'. 하나만 남겨주세요.", managers[i]);
            }
            else
            {
                var go = new GameObject("GameManager");
                Undo.RegisterCreatedObjectUndo(go, "Create GameManager");
                gm = Undo.AddComponent<GameManager>(go);
            }

            // 이전 버전 메뉴가 GameManager 에 붙여둔 빈 GameUI 는 제거 (UI 는 GameCanvas 가 담당)
            var stale = gm.GetComponent<GameUI>();
            if (stale != null && !stale.HasLayout)
                Undo.DestroyObjectImmediate(stale);

            return gm;
        }

        /// <param name="rebuild">true 면 기존 UI 를 지우고 새로 만든다.</param>
        static GameUI EnsureGameUI(bool rebuild)
        {
            var existing = Object.FindObjectsByType<GameUI>(FindObjectsInactive.Include, FindObjectsSortMode.None)
                .FirstOrDefault(u => u.HasLayout);

            if (existing != null)
            {
                if (!rebuild) return existing;
                if (!EditorUtility.DisplayDialog("UI 다시 만들기",
                        $"'{existing.name}' 오브젝트와 그 아래 UI 를 모두 지우고 기본 레이아웃으로 새로 만들까요?\n" +
                        "넣어둔 스프라이트나 위치 조정은 사라집니다. (Ctrl+Z 로 되돌릴 수 있어요)",
                        "다시 만들기", "취소"))
                    return existing;
                Undo.DestroyObjectImmediate(existing.gameObject);
            }

            var db = GameDatabase.Load();

            var canvas = UIFactory.CreateCanvas("GameCanvas");
            Undo.RegisterCreatedObjectUndo(canvas.gameObject, "Create Game UI");
            var ui = canvas.gameObject.AddComponent<GameUI>();
            GameUILayoutBuilder.Build(ui, db.Actions, db.Config);
            // 행동 버튼·알림 창을 프리팹 인스턴스로 (프리팹이 있으면 그것을 쓰고, 없으면 새로 만든다)
            ActionButtonPrefabTool.Apply(ui, out _);
            EventPopupPrefabTool.Apply(ui, out _);
            EditorUtility.SetDirty(ui);

            var eventSystem = UIFactory.EnsureEventSystem();
            if (eventSystem != null) Undo.RegisterCreatedObjectUndo(eventSystem, "Create EventSystem");

            return ui;
        }

        static void EnsureCamera()
        {
            var cam = Object.FindObjectsByType<Camera>(FindObjectsSortMode.None).FirstOrDefault();
            if (cam == null)
            {
                var go = new GameObject("Main Camera");
                Undo.RegisterCreatedObjectUndo(go, "Create Camera");
                go.tag = "MainCamera";
                go.transform.position = new Vector3(0, 0, -10);
                cam = Undo.AddComponent<Camera>(go);
            }

            Undo.RecordObject(cam, "Setup Camera");
            cam.orthographic = true;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = GameUILayoutBuilder.BgColor;
        }

        static void SaveScene(Scene scene)
        {
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
        }

        static void AddSceneToBuildSettingsFirst(string path)
        {
            var scenes = EditorBuildSettings.scenes.Where(s => s.path != path).ToList();
            scenes.Insert(0, new EditorBuildSettingsScene(path, true));
            EditorBuildSettings.scenes = scenes.ToArray();
        }
    }
}
