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
                a.praises = o.StrArray("praise");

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
                e.startApp = alert.Str("app");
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

                // 거절 (선택): "declinable": true 면 알림 창에서 거절할 수 있다. "decline" 이 없으면 실패 효과를 받는다.
                var decline = o.Obj("decline");
                e.declinable = o.Bool("declinable");
                e.declineLabel = decline.Str("label");
                string declineEffects = decline.Str("effects");
                e.hasDeclineEffects = !string.IsNullOrWhiteSpace(declineEffects);
                e.declineEffects = ContentParser.ParseEffects(declineEffects, err, "decline.effects");
                e.declineMessage = decline.Str("message");
                e.acceptButton = decline.Str("acceptButton");
                e.declineButton = decline.Str("declineButton");

                // 특수 효과
                e.lateWakeHours = Mathf.Max(0, o.Int("lateWakeHours"));
                e.sleepRecoveryMultiplier = Mathf.Clamp01(o.Float("sleepRecovery", 1f));
            });
        }

        // ───────── 전화 (일정 도중 돌발) ─────────

        public const string CallsFile = "calls";

        /// <summary>calls.json 의 전체 설정 (전화가 올 확률, 대화 줄 간격) 과 전화 상대 목록.</summary>
        public class CallBook
        {
            public float DailyChance;
            public float LineSeconds = 0.9f;
            public List<PhoneCallerData> Callers = new List<PhoneCallerData>();
        }

        /// <summary>calls.json 을 읽는다. existing 을 넘기면 이름이 같은 상대의 내용을 새로 채운다.</summary>
        public static CallBook LoadCalls(IList<PhoneCallerData> existing = null)
        {
            var book = new CallBook();
            var asset = Resources.Load<TextAsset>(DataFolder + CallsFile);
            if (asset == null)
            {
                Debug.LogWarning($"[DepressionDefense] Resources/{DataFolder}{CallsFile}.json 파일이 없어서 일정 도중 전화가 오지 않아요.");
                return book;
            }

            Dictionary<string, object> rootDict;
            try
            {
                rootDict = MiniJson.Parse(asset.text) as Dictionary<string, object>;
            }
            catch (JsonParseException e)
            {
                Debug.LogError($"[DepressionDefense] {CallsFile}.json 문법 오류 · {e.Message}");
                return book;
            }
            if (rootDict == null)
            {
                Debug.LogError($"[DepressionDefense] {CallsFile}.json: 전체가 {{ }} 로 감싸져 있어야 해요.");
                return book;
            }

            var root = new JsonObj(rootDict);
            book.DailyChance = Mathf.Clamp01(root.Float("dailyChance", 0.3f));
            book.LineSeconds = Mathf.Max(0f, root.Float("lineSeconds", 0.9f));
            var items = root.ObjList("callers");
            foreach (var e in root.Errors) Debug.LogError($"[DepressionDefense] {CallsFile}.json: {e}");
            foreach (var k in root.UnusedKeys) Debug.LogWarning($"[DepressionDefense] {CallsFile}.json: 쓰지 않는 항목 \"{k}\" (오타인지 확인하세요)");

            var names = new HashSet<string>();
            for (int i = 0; i < items.Count; i++)
            {
                var o = new JsonObj(items[i]);
                string name = o.Str("name").Trim();
                if (string.IsNullOrEmpty(name))
                {
                    Debug.LogWarning($"[DepressionDefense] {CallsFile}.json {i + 1}번째 상대: \"name\" 이 없어서 건너뛰어요.");
                    continue;
                }
                if (!names.Add(name))
                {
                    Debug.LogWarning($"[DepressionDefense] {CallsFile}.json {i + 1}번째 상대: \"{name}\" 이 앞에도 있어요. 통화 내용은 한 사람 안의 \"calls\" 에 모아 주세요.");
                    continue;
                }

                PhoneCallerData caller = null;
                if (existing != null)
                    foreach (var c in existing)
                        if (c != null && c.callerName == name) { caller = c; break; }
                if (caller == null)
                {
                    caller = ScriptableObject.CreateInstance<PhoneCallerData>();
                    caller.name = "Caller_" + name;
                }

                caller.callerName = name;
                caller.weight = Mathf.Max(0f, o.Float("weight", 1f));
                caller.declineLog = o.Str("declineLog");
                caller.declineEffects = ContentParser.ParseEffects(o.Str("declineEffects"), o.Errors, "declineEffects");
                caller.calls = new List<PhoneCallScript>();
                var calls = o.ObjList("calls");
                for (int j = 0; j < calls.Count; j++)
                {
                    var c = new JsonObj(calls[j], o.Errors);
                    var script = new PhoneCallScript
                    {
                        lines = c.StrArray("lines"),
                        effects = ContentParser.ParseEffects(c.Str("effects"), o.Errors, $"calls[{j + 1}].effects"),
                    };
                    if (script.lines.Length == 0) o.Errors.Add($"{j + 1}번째 통화에 \"lines\" 가 없어요");
                    foreach (var k in c.UnusedKeys) o.Errors.Add($"{j + 1}번째 통화: 쓰지 않는 항목 \"{k}\" (오타인지 확인하세요)");
                    caller.calls.Add(script);
                }
                if (caller.calls.Count == 0) o.Errors.Add("\"calls\" 에 통화 내용이 하나도 없어요");

                Report(CallsFile, i, name, o);
                book.Callers.Add(caller);
            }
            return book;
        }

        // ───────── 꿈 미니게임 ─────────

        public const string DreamFile = "dream";

        /// <summary>dream.json: 불안한 말과 짝이 되는 응원의 말, 응원 카드 문장, 결과 로그. 파일이 없거나 틀리면 빈 책 (꿈을 꾸지 않는다).</summary>
        public static DreamBook LoadDream()
        {
            var book = new DreamBook();
            var asset = Resources.Load<TextAsset>(DataFolder + DreamFile);
            if (asset == null)
            {
                Debug.LogWarning($"[DepressionDefense] Resources/{DataFolder}{DreamFile}.json 파일이 없어서 꿈 미니게임이 나오지 않아요.");
                return book;
            }
            Dictionary<string, object> rootDict;
            try
            {
                rootDict = MiniJson.Parse(asset.text) as Dictionary<string, object>;
            }
            catch (JsonParseException e)
            {
                Debug.LogError($"[DepressionDefense] {DreamFile}.json 문법 오류 · {e.Message}");
                return book;
            }
            if (rootDict == null)
            {
                Debug.LogError($"[DepressionDefense] {DreamFile}.json: 전체가 {{ }} 로 감싸져 있어야 해요.");
                return book;
            }

            var root = new JsonObj(rootDict);
            var worries = root.ObjList("worries");
            for (int i = 0; i < worries.Count; i++)
            {
                var w = new JsonObj(worries[i], root.Errors);
                var worry = new DreamWorry { Text = w.Str("text").Trim(), Comfort = w.Str("comfort").Trim() };
                if (worry.Text.Length == 0 || worry.Comfort.Length == 0)
                    root.Errors.Add($"{i + 1}번째 불안한 말에 \"text\" 나 \"comfort\" 가 없어서 건너뛰어요");
                else book.Worries.Add(worry);
                foreach (var k in w.UnusedKeys) root.Errors.Add($"{i + 1}번째 불안한 말: 쓰지 않는 항목 \"{k}\" (오타인지 확인하세요)");
            }
            book.Cheers.AddRange(root.StrArray("cheers"));
            book.FriendLines.AddRange(root.StrArray("friend"));
            book.Thanks = root.Str("thanks");
            var logs = root.Obj("logs");
            book.SuccessLogs = logs.StrArray("success");
            book.FailLogs = logs.StrArray("fail");
            foreach (var e in root.Errors) Debug.LogError($"[DepressionDefense] {DreamFile}.json: {e}");
            foreach (var k in root.UnusedKeys) Debug.LogWarning($"[DepressionDefense] {DreamFile}.json: 쓰지 않는 항목 \"{k}\" (오타인지 확인하세요)");
            return book;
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
