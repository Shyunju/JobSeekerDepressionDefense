using System.IO;
using UnityEditor;
using UnityEngine;

namespace DepressionDefense.EditorTools
{
    /// <summary>
    /// 방 애니메이션 에셋과 연결표(RoomAnimationSet)를 만든다. 이미 있는 에셋과 연결은 그대로 두고 빠진 것만 채우므로,
    /// 행동을 새로 추가한 뒤 다시 실행하면 그 행동의 줄이 표에 생긴다. 기본 연결은 기획서 7-5-5 를 따른다.
    /// </summary>
    public static class RoomAnimationAssetTool
    {
        const string Folder = "Assets/Resources/DepressionDefense/Room";
        const string MenuPath = "Tools/취준생 우울증 디펜스/방 애니메이션 에셋 만들기·채우기";

        [MenuItem(MenuPath, priority = 32)]
        static void Menu() => Selection.activeObject = CreateMissing();

        public static RoomAnimationSet CreateMissing()
        {
            Directory.CreateDirectory(Folder);
            // 자리(도트)는 Assets/Art/Room/RoomLayers.json 의 char_* 과 같다
            var bed = Ensure("Bed_Sit", true, new RectInt(18, 62, 22, 32), new Color(1f, 0.85f, 0.45f));
            var desk = Ensure("Desk_Back", true, new RectInt(80, 62, 24, 36), new Color(0.45f, 0.75f, 1f));
            var grip = Ensure("Desk_HeadGrip", true, new RectInt(78, 62, 28, 36), new Color(1f, 0.5f, 0.45f));
            var talk = Ensure("Desk_Talk", true, new RectInt(80, 62, 24, 36), new Color(0.55f, 0.9f, 0.55f));
            var outside = Ensure("Outside", false, new RectInt(0, 0, 0, 0), Color.clear);

            string path = $"{Folder}/RoomAnimationSet.asset";
            var set = AssetDatabase.LoadAssetAtPath<RoomAnimationSet>(path);
            if (set == null)
            {
                set = ScriptableObject.CreateInstance<RoomAnimationSet>();
                set.planning = bed;
                set.eventBlock = outside;
                AssetDatabase.CreateAsset(set, path);
            }

            var db = GameDatabase.Load();
            int added = 0;
            void Add(ActionData action)
            {
                if (action == null || set.actions.Exists(e => e.actionId == action.id)) return;
                RoomAnimation animation;
                switch (action.id)
                {
                    case "idle": case "meditation":
                        animation = bed; break;
                    case "project": case "coding_test":
                        animation = grip; break;
                    case "interview":
                        animation = talk; break;
                    case "cafe_study": case "friend": case "exercise": case "cinema": case "parttime": case "hair_salon":
                        animation = outside; break;
                    default:
                        animation = desk; break;
                }
                set.actions.Add(new RoomAnimationSet.Entry { actionId = action.id, note = action.displayName, animation = animation });
                added++;
            }
            foreach (var action in db.Actions) Add(action);
            Add(db.IdleAction);

            EditorUtility.SetDirty(set);
            AssetDatabase.SaveAssets();
            Debug.Log($"[DepressionDefense] 방 애니메이션 연결표에 행동 {added}개를 추가했어요. ({path})", set);
            return set;
        }

        static RoomAnimation Ensure(string name, bool visible, RectInt area, Color color)
        {
            string path = $"{Folder}/{name}.asset";
            var animation = AssetDatabase.LoadAssetAtPath<RoomAnimation>(path);
            if (animation != null) return animation;
            animation = ScriptableObject.CreateInstance<RoomAnimation>();
            animation.visible = visible;
            animation.area = area;
            animation.placeholderColor = color;
            AssetDatabase.CreateAsset(animation, path);
            return animation;
        }
    }
}
