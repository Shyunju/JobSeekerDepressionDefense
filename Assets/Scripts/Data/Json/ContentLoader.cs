using System;
using System.Collections.Generic;
using UnityEngine;

namespace DepressionDefense
{
    /// <summary>
    /// Resources/DepressionDefense/Data/ 의 JSON(actions, events, endings)을 읽어 ScriptableObject 로 바꾼다.
    ///  - 항목마다 따로 읽어서, 틀린 항목이 있으면 콘솔에 경고를 띄우고 그 부분만 건너뛴다.
    ///  - existing 을 넘기면 id 가 같은 기존 오브젝트의 내용을 새로 채운다 (플레이 중 "JSON 다시 불러오기").
    /// </summary>
    public static class ContentLoader
    {
        public const string DataFolder = GameDatabase.ResourceRoot + "/Data/";
        public const string ActionsFile = "actions";
        public const string EventsFile = "events";
        public const string EndingsFile = "endings";

        // ───────── 공통 ─────────

        /// <summary>파일을 읽어 listKey 배열의 항목들을 돌려준다. 파일이 없거나 문법이 틀리면 null.</summary>
        static List<Dictionary<string, object>> ReadItems(string file, string listKey)
        {
            var asset = Resources.Load<TextAsset>(DataFolder + file);
            if (asset == null)
            {
                Debug.LogError($"[DepressionDefense] Resources/{DataFolder}{file}.json 파일이 없어요.");
                return null;
            }
            try
            {
                if (!(MiniJson.Parse(asset.text) is Dictionary<string, object> root))
                {
                    Debug.LogError($"[DepressionDefense] {file}.json: 전체가 {{ }} 로 감싸져 있어야 해요.");
                    return null;
                }
                var obj = new JsonObj(root);
                var items = obj.ObjList(listKey);
                foreach (var e in obj.Errors) Debug.LogError($"[DepressionDefense] {file}.json: {e}");
                foreach (var k in obj.UnusedKeys) Debug.LogWarning($"[DepressionDefense] {file}.json: 쓰지 않는 항목 \"{k}\" (오타인지 확인하세요)");
                return items;
            }
            catch (JsonParseException e)
            {
                Debug.LogError($"[DepressionDefense] {file}.json 문법 오류 · {e.Message}");
                return null;
            }
        }

        static void Report(string file, int index, string id, JsonObj obj)
        {
            string where = $"{file}.json {index + 1}번째 항목{(string.IsNullOrEmpty(id) ? "" : $" ({id})")}";
            foreach (var e in obj.Errors) Debug.LogWarning($"[DepressionDefense] {where}: {e}");
            foreach (var k in obj.UnusedKeys) Debug.LogWarning($"[DepressionDefense] {where}: 쓰지 않는 항목 \"{k}\" (오타인지 확인하세요)");
        }

        /// <summary>항목마다 id 로 기존 오브젝트를 찾거나 새로 만들어 fill 로 채운다.</summary>
        static List<T> LoadList<T>(string file, string listKey, string namePrefix, IList<T> existing,
            Func<T, string> getId, Action<JsonObj, T> fill) where T : ScriptableObject
        {
            var result = new List<T>();
            var items = ReadItems(file, listKey);
            if (items == null) return result;

            var ids = new HashSet<string>();
            for (int i = 0; i < items.Count; i++)
            {
                var obj = new JsonObj(items[i]);
                string id = obj.Str("id").Trim();
                if (string.IsNullOrEmpty(id))
                {
                    Debug.LogWarning($"[DepressionDefense] {file}.json {i + 1}번째 항목: \"id\" 가 없어서 건너뛰어요.");
                    continue;
                }
                if (!ids.Add(id))
                {
                    Debug.LogWarning($"[DepressionDefense] {file}.json {i + 1}번째 항목: id \"{id}\" 가 앞에도 있어서 건너뛰어요.");
                    continue;
                }

                T target = null;
                if (existing != null)
                    foreach (var e in existing)
                        if (e != null && getId(e) == id) { target = e; break; }
                if (target == null)
                {
                    target = ScriptableObject.CreateInstance<T>();
                    target.name = namePrefix + id;
                }

                fill(obj, target);
                Report(file, i, id, obj);
                result.Add(target);
            }
            return result;
        }

        // ───────── 행동 ─────────

        public static List<ActionData> LoadActions(IList<ActionData> existing = null)
        {
            int order = 0;
            return LoadList(ActionsFile, "actions", "Action_", existing, a => a.id, (o, a) =>
            {
                a.id = o.Str("id").Trim();
                a.displayName = o.Str("name", a.id);
                a.category = ContentParser.ParseCategory(o.Str("category"), o.Errors);
                a.durationHours = Mathf.Max(1, o.Int("hours", 1));
                a.description = o.Str("description");
                a.effects = ContentParser.ParseEffects(o.Str("effects"), o.Errors);
                a.requiredMoney = Mathf.Max(0, o.Int("requiredMoney"));
                a.merchantName = o.Str("merchant");
                a.sleepStaminaBonus = o.Int("sleepBonus");
                a.enablesFreshMorning = o.Bool("freshMorning");
                a.flavorTexts = o.StrArray("logs");

                // 확률 결과 (선택): "chance" 가 있으면 실패했을 때 "fail" 의 효과와 로그를 쓴다
                a.successChance = Mathf.Clamp01(o.Float("chance", 1f));
                a.successLabel = o.Str("successLabel");
                var fail = o.Obj("fail");
                a.failLabel = fail.Str("label");
                a.failEffects = ContentParser.ParseEffects(fail.Str("effects"), o.Errors, "fail.effects");
                a.failFlavorTexts = fail.StrArray("logs");
                var alert = o.Obj("successAlert");
                a.successAlertSender = alert.Str("sender");
                a.successAlertMessage = alert.Str("message");
                a.sortOrder = order++;
            });
        }

        // ───────── 이벤트 ─────────

        public static List<GameEventData> LoadEvents(IList<GameEventData> existing = null)
        {
            return LoadList(EventsFile, "events", "Event_", existing, e => e.id, (o, e) =>
            {
                var err = o.Errors;
                e.id = o.Str("id").Trim();
                e.title = o.Str("title", e.id);
                e.kind = ContentParser.ParseEventKind(o.Str("kind"), err);
                e.calendarLabel = o.Str("calendarLabel");
                e.placeholderColor = ContentParser.ParseColor(o.Str("color"), new Color(0.8f, 0.45f, 0.7f), err);
                e.description = o.Str("description");

                // 발생
                e.fixedDays = o.IntArray("days");
                var defaultOccurrence = e.fixedDays.Length > 0 ? EventOccurrence.FixedDays : EventOccurrence.RandomDayOnce;
                e.occurrence = ContentParser.ParseOccurrence(o.Str("occurrence"), defaultOccurrence, err);
                e.dailyChance = Mathf.Clamp01(o.Float("chance"));
                e.maxOccurrences = Mathf.Max(1, o.Int("maxCount", 1));
                e.earliestDay = o.Int("earliestDay", 2);
                e.latestDay = o.Int("latestDay", 30);
                e.triggerConditions = ContentParser.ParseConditions(o.Str("trigger"), err, "trigger");
                e.cooldownDays = Mathf.Max(0, o.Int("cooldownDays"));
                if (e.occurrence == EventOccurrence.FixedDays && e.fixedDays.Length == 0)
                    err.Add("\"occurrence\" 가 날짜 고정인데 \"days\" 가 없어요");
                if (e.occurrence == EventOccurrence.DailyChance && e.dailyChance <= 0f)
                    err.Add("\"occurrence\" 가 매일 확률인데 \"chance\" 가 없어요 (예: 0.1)");

                // 예고 (날짜 고정 이벤트, 며칠 전 아침)
                var notice = o.Obj("notice");
                e.noticeDaysBefore = Mathf.Max(0, notice.Int("daysBefore"));
                e.noticeSender = notice.Str("sender");
                e.noticeMessage = notice.Str("message");

                // 발생 알림 (돌발 이벤트가 생길 때 휴대폰 메시지)
                var alert = o.Obj("alert");
                e.startSender = alert.Str("sender");
                e.startMessage = alert.Str("message");

                // 시간
                e.startHour = o.Int("startHour", 18);
                e.durationHours = Mathf.Max(0, o.Int("hours"));
                e.failIfLateForStart = o.Bool("failIfLate");
                e.missedMessage = o.Str("missedMessage");

                // 판정과 결과
                e.conditions = ContentParser.ParseConditions(o.Str("condition"), err);
                e.checkTiming = ContentParser.ParseCheckTiming(o.Str("checkAt"), err);
                var success = o.Obj("success");
                e.successLabel = success.Str("label");
                e.successEffects = ContentParser.ParseEffects(success.Str("effects"), err, "success.effects");
                e.successMessage = success.Str("message");
                var fail = o.Obj("fail");
                e.failLabel = fail.Str("label");
                e.failEffects = ContentParser.ParseEffects(fail.Str("effects"), err, "fail.effects");
                e.failMessage = fail.Str("message");
                e.resultSender = o.Str("resultSender");

                // 특수 효과
                e.lateWakeHours = Mathf.Max(0, o.Int("lateWakeHours"));
                e.sleepRecoveryMultiplier = Mathf.Clamp01(o.Float("sleepRecovery", 1f));
            });
        }

        // ───────── 엔딩 ─────────

        public static List<EndingData> LoadEndings(IList<EndingData> existing = null)
        {
            return LoadList(EndingsFile, "endings", "Ending_", existing, e => e.id, (o, e) =>
            {
                e.id = o.Str("id").Trim();
                e.title = o.Str("title", e.id);
                e.body = o.Str("body");
                e.timing = ContentParser.ParseEndingTiming(o.Str("timing"), o.Errors);
                e.priority = o.Int("priority");
                e.isGood = o.Bool("good");
                e.placeholderColor = ContentParser.ParseColor(o.Str("color"), Color.gray, o.Errors);
                e.statConditions = ContentParser.ParseConditions(o.Str("condition"), o.Errors);
                e.actionConditions = ContentParser.ParseActionConditions(o.Str("actionCondition"), o.Errors);
            });
        }
    }
}
