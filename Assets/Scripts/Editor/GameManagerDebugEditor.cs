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

            // JSON(행동, 이벤트, 엔딩, 문구)을 고친 뒤 Play 를 멈추지 않고 바로 확인
            if (GUILayout.Button(new GUIContent("JSON 다시 불러오기",
                    "Resources/DepressionDefense/Data 의 JSON 을 다시 읽는다. 문구와 수치는 바로 바뀌고, 새로 추가한 행동은 Play 를 다시 시작해야 나타난다.")))
                gm.DebugReloadData();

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
                if (state.SleepRecoveryMultiplier < 1f)
                    EditorGUILayout.LabelField("오늘 밤 수면 회복", $"{Mathf.RoundToInt(state.SleepRecoveryMultiplier * 100)}% (감기 몸살)");

                using (new EditorGUI.DisabledScope(gm.Phase != GamePhase.Planning))
                {
                    EditorGUI.BeginChangeCheck();
                    int day = EditorGUILayout.IntSlider(new GUIContent("날짜 (일차)", "계획 중에만 바꿀 수 있어요"), state.Day, 1, cfg.totalDays);
                    if (EditorGUI.EndChangeCheck()) gm.DebugSetDay(day);
                    EditorGUILayout.LabelField(" ", $"{cfg.FormatDate(state.Day)} · D-{cfg.totalDays - state.Day}");

                    // 달력 이벤트가 있는 날로 바로 가기 (그날 아침 이벤트를 다시 판정한다)
                    if (gm.Events != null)
                    {
                        using (new EditorGUILayout.HorizontalScope())
                        {
                            EditorGUILayout.PrefixLabel("이벤트 날로");
                            for (int d = 1; d <= cfg.totalDays; d++)
                            {
                                var evs = gm.Events.GetAnnouncedOn(d);
                                if (evs.Count == 0) continue;
                                string label = string.IsNullOrEmpty(evs[0].calendarLabel) ? evs[0].title : evs[0].calendarLabel;
                                if (GUILayout.Button($"{d}일 {label}")) gm.DebugSetDay(d);
                            }
                        }

                        // 모든 이벤트를 지금 바로 일으키기 (events.json 의 모든 이벤트가 종류별로 자동으로 나온다)
                        foreach (GameEventKind kind in System.Enum.GetValues(typeof(GameEventKind)))
                            DrawEventButtons(gm, kind);
                    }
                }

                // 일정 도중 전화 (calls.json). 진행 중에는 다음 시간에, 계획 중에는 하루를 시작하자마자 온다.
                using (new EditorGUI.DisabledScope(gm.Phase == GamePhase.Ended || gm.IsRinging))
                using (new EditorGUILayout.HorizontalScope())
                {
                    EditorGUILayout.PrefixLabel(new GUIContent("전화", "진행 중이면 다음 시간에, 계획 중이면 하루를 시작하자마자 전화가 온다"));
                    if (GUILayout.Button(gm.IsRinging ? "울리는 중..." : "전화 오게 하기")) gm.DebugQueueCall();
                }

                DrawRoomPreview(gm);

                // 꿈 미니게임. 우울도 기준과 상관없이 지금 스탯으로 바로 시작한다.
                using (new EditorGUI.DisabledScope(gm.Phase != GamePhase.Planning))
                using (new EditorGUILayout.HorizontalScope())
                {
                    EditorGUILayout.PrefixLabel(new GUIContent("꿈 미니게임", "계획 중에 누르면 지금 스탯으로 바로 꿈을 꾼다. 보호막은 체력, 난이도는 우울도, 탄환은 의욕·자존감·유대감, 칭찬 카드는 시간표에 놓은 행동을 따른다. 결과도 바로 적용된다."));
                    if (GUILayout.Button(DreamRunner.IsRunning ? "꿈꾸는 중..." : "꿈 꾸게 하기")) gm.DebugStartDream();
                }

                var todayEvents = new System.Text.StringBuilder();
                foreach (var item in state.Schedule)
                    if (item.IsEvent) todayEvents.Append($"{item.DisplayName} {GameConfig.FormatHour(item.StartHour)}~{GameConfig.FormatHour(item.EndHour)}  ");
                foreach (var r in state.GetEventRecords(state.Day))
                    todayEvents.Append($"{GameEventData.TitleWithResult(r.Event.title, r.ResultLabel)}  ");
                EditorGUILayout.LabelField("오늘 이벤트", todayEvents.Length > 0 ? todayEvents.ToString() : "없음");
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

        /// <summary>방 안의 주인공 모습을 행동별로 바로 확인한다 (진행 상황과 스탯에는 영향 없음).</summary>
        static void DrawRoomPreview(GameManager gm)
        {
            var room = Object.FindAnyObjectByType<RoomCharacterView>();
            if (room == null) return;
            var names = new System.Collections.Generic.List<string> { "진행 상황대로" };
            var ids = new System.Collections.Generic.List<string> { "" };
            foreach (var a in gm.Database.Actions)
            {
                names.Add(a.displayName);
                ids.Add(a.id);
            }
            names.Add(gm.Database.IdleAction.displayName);
            ids.Add(gm.Database.IdleAction.id);

            int now = Mathf.Max(0, ids.IndexOf(room.PreviewActionId));
            int next = EditorGUILayout.Popup(new GUIContent("방 미리보기", "고른 행동의 주인공 모습을 방에 보여준다"), now, names.ToArray());
            if (next != now) room.Preview(ids[next], gm);
        }

        /// <summary>
        /// 한 종류의 이벤트 버튼 줄 (한 줄에 4개). 누르면 그 이벤트를 지금 바로 일으킨다.
        /// 발생 조건(날짜·확률·횟수·trigger)은 무시하고, 수행 조건은 지금 스탯으로 판정한다.
        /// </summary>
        static void DrawEventButtons(GameManager gm, GameEventKind kind)
        {
            var list = new System.Collections.Generic.List<GameEventData>();
            foreach (var ev in gm.Events.All)
                if (ev != null && ev.kind == kind) list.Add(ev);
            const int perRow = 4;
            for (int i = 0; i < list.Count; i += perRow)
            {
                using (new EditorGUILayout.HorizontalScope())
                {
                    EditorGUILayout.PrefixLabel(i == 0
                        ? new GUIContent($"{kind.DisplayName()} 이벤트", "지금 바로 일으킨다. 날짜·확률·횟수는 무시하고, 수행 조건은 지금 스탯으로 판정한다. 시간을 쓰는 이벤트면 시간표를 비운다.")
                        : new GUIContent(" "));
                    for (int j = i; j < Mathf.Min(i + perRow, list.Count); j++)
                    {
                        var ev = list[j];
                        string label = string.IsNullOrEmpty(ev.calendarLabel) ? ev.title : ev.calendarLabel;
                        string tip = ev.HasTime ? $"{ev.title} ({ev.TimeLabel})" : ev.title;
                        if (GUILayout.Button(new GUIContent(label, tip))) gm.DebugTriggerEvent(ev);
                    }
                }
            }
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
