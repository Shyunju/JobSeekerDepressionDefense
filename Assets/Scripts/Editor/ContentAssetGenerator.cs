using System.IO;
using UnityEditor;
using UnityEngine;

namespace DepressionDefense.EditorTools
{
    /// <summary>
    /// 밸런스 수치(GameConfig)를 에셋으로 만들어 인스펙터에서 조정할 수 있게 한다.
    /// 행동·이벤트·엔딩·문구는 Resources/DepressionDefense/Data/ 의 JSON 파일에서 관리한다.
    /// </summary>
    public static class ContentAssetGenerator
    {
        const string Root = "Assets/Resources/" + GameDatabase.ResourceRoot;

        [MenuItem("Tools/취준생 우울증 디펜스/게임 설정 에셋 생성 (GameConfig)")]
        public static void Generate()
        {
            Directory.CreateDirectory(Root);
            AssetDatabase.Refresh();
            string path = $"{Root}/GameConfig.asset";
            if (AssetDatabase.LoadAssetAtPath<GameConfig>(path) != null)
            {
                Debug.Log($"[DepressionDefense] 이미 있어요 → {path}");
                Selection.activeObject = AssetDatabase.LoadAssetAtPath<GameConfig>(path);
                return;
            }
            var config = GameConfig.CreateDefault();
            AssetDatabase.CreateAsset(config, path);
            AssetDatabase.SaveAssets();
            Selection.activeObject = config;
            Debug.Log($"[DepressionDefense] GameConfig 에셋 생성 → {path}");
        }

        [MenuItem("Tools/취준생 우울증 디펜스/데이터 폴더 열기 (JSON)")]
        public static void RevealDataFolder()
        {
            var asset = AssetDatabase.LoadAssetAtPath<Object>($"{Root}/Data");
            if (asset != null)
            {
                Selection.activeObject = asset;
                EditorGUIUtility.PingObject(asset);
            }
            else Debug.LogWarning($"[DepressionDefense] {Root}/Data 폴더가 없어요.");
        }
    }
}
