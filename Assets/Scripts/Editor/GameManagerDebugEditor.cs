using UnityEditor;
using UnityEngine;

namespace DepressionDefense.EditorTools
{
    /// <summary>
    /// 테스트용 GameManager 인스펙터.
    /// Play 중에 GameManager 를 선택하면 스탯 11개를 보고 바로 바꿀 수 있다 (화면에도 바로 반영).
    /// 에디터 전용이라 빌드한 게임에는 들어가지 않는다.
    /// </summary>
    [CustomEditor(typeof(GameManager))]
    public class GameManagerDebugEditor : Editor
    {
        static readonly int[] MoneyPresets = { 0, 10000, 50000, 100000, 300000, 1000000 };

        public override bool RequiresConstantRepaint() => Application.isPlaying;

        public override void OnInspectorGUI()
        {
            DrawDefaultInspector();

            EditorGUILayout.Space(8);
            EditorGUILayout.LabelField("디버그 (테스트용)", EditorStyles.boldLabel);

            var gm = (GameManager)target;
            if (!Application.isPlaying || gm.State == null)
            {
                EditorGUILayout.HelpBox("Play 중에 이 오브젝트를 선택하면 주인공 스탯을 보고 바꿀 수 있어요.", MessageType.Info);
                return;
            }

            var state = gm.State;
            var cfg = gm.Config;

            // 진행 상황
            using (new EditorGUILayout.VerticalScope(EditorStyles.helpBox))
            {
                EditorGUILayout.LabelField("단계", PhaseName(gm.Phase));
                EditorGUILayout.LabelField("현재 시각", GameConfig.FormatHour(gm.CurrentHour));
                string wakeInfo = GameConfig.FormatHour(state.WakeHour);
                if (!string.IsNullOrEmpty(state.WakeNote)) wakeInfo += $" ({state.WakeNote})";
                else if (state.WakeHour < state.NormalWakeHour) wakeInfo += " (상쾌한 아침)";
                EditorGUILayout.LabelField("오늘 기상", wakeInfo);
                EditorGUILayout.LabelField("내일 상쾌한 아침 조건", state.FreshMorningActionDone ? "운동/일기 함" : "아직 안 함");
                EditorGUILayout.LabelField("오늘 취업 준비", $"{state.CareerHoursToday}시간");

                using (new EditorGUI.DisabledScope(gm.Phase != GamePhase.Planning))
                {
                    EditorGUI.BeginChangeCheck();
                    int day = EditorGUILayout.IntSlider(new GUIContent("날짜 (일차)", "계획 중에만 바꿀 수 있어요"), state.Day, 1, cfg.totalDays);
                    if (EditorGUI.EndChangeCheck()) gm.DebugSetDay(day);
                    EditorGUILayout.LabelField(" ", $"{cfg.FormatDate(state.Day)} · D-{cfg.totalDays - state.Day}");
                }
            }

            using (new EditorGUI.DisabledScope(gm.Phase == GamePhase.Ended))
            {
                // 스탯 (분류별)
                foreach (StatGroup group in System.Enum.GetValues(typeof(StatGroup)))
                {
                    EditorGUILayout.Space(4);
                    EditorGUILayout.LabelField(group.DisplayName(), EditorStyles.miniBoldLabel);
                    using (new EditorGUILayout.VerticalScope(EditorStyles.helpBox))
                    {
                        foreach (var t in StatTypeExtensions.All)
                        {
                            if (t.Group() != group) continue;
                            int value = state.Stats[t];
                            EditorGUI.BeginChangeCheck();
                            int newValue = t.IsCapped()
                                ? EditorGUILayout.IntSlider(t.DisplayName(), value, StatBlock.Min, StatBlock.Max)
                                : EditorGUILayout.IntField($"{t.DisplayName()} (원)", value);
                            if (EditorGUI.EndChangeCheck()) gm.DebugSetStat(t, newValue);
                        }
                    }
                }

                // 빠른 설정
                EditorGUILayout.Space(4);
                EditorGUILayout.LabelField("빠른 설정", EditorStyles.miniBoldLabel);
                using (new EditorGUILayout.VerticalScope(EditorStyles.helpBox))
                {
                    EditorGUILayout.LabelField("재력");
                    using (new EditorGUILayout.HorizontalScope())
                        foreach (int m in MoneyPresets)
                            if (GUILayout.Button(m == 0 ? "0원" : m >= 10000 ? $"{m / 10000}만" : $"{m:N0}"))
                                gm.DebugSetStat(StatType.Money, m);

                    EditorGUILayout.LabelField("상태");
                    using (new EditorGUILayout.HorizontalScope())
                    {
                        if (GUILayout.Button("우울도 0")) gm.DebugSetStat(StatType.Depression, 0);
                        if (GUILayout.Button("우울도 90")) gm.DebugSetStat(StatType.Depression, 90);
                        if (GUILayout.Button("체력 10")) gm.DebugSetStat(StatType.Stamina, 10);
                        if (GUILayout.Button("포만도 10")) gm.DebugSetStat(StatType.Fullness, 10);
                    }
                    using (new EditorGUILayout.HorizontalScope())
                    {
                        if (GUILayout.Button("자존감 20")) gm.DebugSetStat(StatType.SelfEsteem, 20);
                        if (GUILayout.Button("유대감 10")) gm.DebugSetStat(StatType.Bond, 10);
                        if (GUILayout.Button("상태 모두 회복"))
                        {
                            gm.DebugSetStat(StatType.Depression, 0);
                            gm.DebugSetStat(StatType.Motivation, 100);
                            gm.DebugSetStat(StatType.Fullness, 100);
                            gm.DebugSetStat(StatType.Stamina, 100);
                        }
                    }

                    EditorGUILayout.LabelField("역량 (엔딩 확인용)");
                    using (new EditorGUILayout.HorizontalScope())
                    {
                        if (GUILayout.Button("역량 모두 80")) SetAbilities(gm, 80);
                        if (GUILayout.Button("역량 모두 50")) SetAbilities(gm, 50);
                        if (GUILayout.Button("역량 모두 0")) SetAbilities(gm, 0);
                    }
                }
            }

            if (gm.Phase == GamePhase.Ended)
                EditorGUILayout.HelpBox("엔딩이 나서 스탯을 바꿀 수 없어요. 엔딩 화면에서 다시 시작하면 다시 쓸 수 있어요.", MessageType.None);
        }

        static void SetAbilities(GameManager gm, int value)
        {
            foreach (var t in StatTypeExtensions.All)
                if (t.IsAbility()) gm.DebugSetStat(t, value);
        }

        static string PhaseName(GamePhase phase)
        {
            switch (phase)
            {
                case GamePhase.Planning: return "계획 중";
                case GamePhase.Executing: return "하루 진행 중";
                case GamePhase.Ended: return "엔딩";
                default: return phase.ToString();
            }
        }
    }
}
