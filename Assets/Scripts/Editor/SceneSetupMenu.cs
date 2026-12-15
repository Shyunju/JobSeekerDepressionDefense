using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace DepressionDefense.EditorTools
{
    /// <summary>
    /// 씬 구성 메뉴.
    ///  - 현재 씬에 GameManager 배치: 열려 있는 씬에 GameManager(+GameUI) 오브젝트를 만들고 저장한다.
    ///  - 메인 씬 새로 만들기: Assets/Scenes/Main.unity 를 만들고 빌드 설정의 첫 번째 씬으로 등록한다.
    /// UI 는 Play 시 GameUI 가 코드로 생성하므로 씬에는 GameManager 오브젝트만 있으면 된다.
    /// </summary>
    public static class SceneSetupMenu
    {
        const string MenuRoot = "Tools/취준생 우울증 디펜스/";
        const string MainScenePath = "Assets/Scenes/Main.unity";
        static readonly Color BackgroundColor = new Color(0.12f, 0.13f, 0.17f);

        [MenuItem(MenuRoot + "씬 구성하기 (현재 씬에 GameManager 배치)", priority = 0)]
        public static void SetupCurrentScene()
        {
            var scene = SceneManager.GetActiveScene();
            if (string.IsNullOrEmpty(scene.path))
            {
                if (!EditorUtility.DisplayDialog("씬 구성하기",
                        "현재 씬이 아직 저장되지 않았어요.\n대신 메인 씬(Assets/Scenes/Main.unity)을 새로 만들까요?",
                        "메인 씬 만들기", "취소"))
                    return;
                CreateMainScene();
                return;
            }

            var gm = EnsureGameManager();
            EnsureCamera();
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);

            Selection.activeGameObject = gm.gameObject;
            EditorGUIUtility.PingObject(gm.gameObject);
            Debug.Log($"[DepressionDefense] '{scene.name}' 씬 구성 완료. Play 를 누르면 게임이 시작됩니다.");
        }

        [MenuItem(MenuRoot + "메인 씬 새로 만들기", priority = 1)]
        public static void CreateMainScene()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(MainScenePath) != null &&
                !EditorUtility.DisplayDialog("메인 씬 새로 만들기",
                    $"{MainScenePath} 가 이미 있어요. 덮어쓸까요?", "덮어쓰기", "취소"))
                return;

            System.IO.Directory.CreateDirectory(System.IO.Path.GetDirectoryName(MainScenePath));

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            EnsureCamera();
            var gm = EnsureGameManager();
            EditorSceneManager.SaveScene(scene, MainScenePath);
            AddSceneToBuildSettingsFirst(MainScenePath);

            Selection.activeGameObject = gm.gameObject;
            Debug.Log($"[DepressionDefense] 메인 씬 생성 완료 → {MainScenePath} (빌드 설정 첫 번째 씬으로 등록됨)");
        }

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

            if (gm.GetComponent<GameUI>() == null)
                Undo.AddComponent<GameUI>(gm.gameObject);
            return gm;
        }

        static void EnsureCamera()
        {
            var cam = Object.FindObjectsByType<Camera>(FindObjectsSortMode.None).FirstOrDefault();
            if (cam == null)
            {
                var go = new GameObject("Main Camera");
                Undo.RegisterCreatedObjectUndo(go, "Create Camera");
                go.tag = "MainCamera";
                cam = Undo.AddComponent<Camera>(go);
                go.transform.position = new Vector3(0, 0, -10);
            }

            Undo.RecordObject(cam, "Setup Camera");
            cam.orthographic = true;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = BackgroundColor;
        }

        static void AddSceneToBuildSettingsFirst(string path)
        {
            var scenes = EditorBuildSettings.scenes.Where(s => s.path != path).ToList();
            scenes.Insert(0, new EditorBuildSettingsScene(path, true));
            EditorBuildSettings.scenes = scenes.ToArray();
        }
    }
}
