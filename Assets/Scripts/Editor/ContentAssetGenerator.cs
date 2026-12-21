using System.IO;
using UnityEditor;
using UnityEngine;

namespace DepressionDefense.EditorTools
{
    /// <summary>
    /// DefaultContent 의 기본 데이터를 ScriptableObject 에셋으로 만들어
    /// 인스펙터에서 밸런스를 조정할 수 있게 한다. 이미 있는 에셋은 덮어쓰지 않는다.
    /// </summary>
    public static class ContentAssetGenerator
    {
        const string Root = "Assets/Resources/" + GameDatabase.ResourceRoot;

        [MenuItem("Tools/취준생 우울증 디펜스/기본 데이터 에셋 생성")]
        public static void Generate()
        {
            Directory.CreateDirectory(Root + "/Actions");
            Directory.CreateDirectory(Root + "/Endings");
            Directory.CreateDirectory(Root + "/Events");
            AssetDatabase.Refresh();

            int created = 0;
            created += CreateIfMissing(GameConfig.CreateDefault(), $"{Root}/GameConfig.asset");

            foreach (var a in DefaultContent.CreateActions())
                created += CreateIfMissing(a, $"{Root}/Actions/Action_{a.id}.asset");
            var idle = DefaultContent.CreateIdleAction();
            created += CreateIfMissing(idle, $"{Root}/Actions/Action_{idle.id}.asset");

            foreach (var e in DefaultContent.CreateEndings())
                created += CreateIfMissing(e, $"{Root}/Endings/Ending_{e.id}.asset");

            foreach (var ev in DefaultContent.CreateEvents())
                created += CreateIfMissing(ev, $"{Root}/Events/Event_{ev.id}.asset");

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log($"[DepressionDefense] 에셋 {created}개 생성 완료 → {Root}");
        }

        static int CreateIfMissing(ScriptableObject obj, string path)
        {
            if (AssetDatabase.LoadAssetAtPath<ScriptableObject>(path) != null)
            {
                Object.DestroyImmediate(obj);
                return 0;
            }
            AssetDatabase.CreateAsset(obj, path);
            return 1;
        }
    }
}
