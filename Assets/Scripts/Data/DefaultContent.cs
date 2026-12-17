using System.Collections.Generic;
using UnityEngine;

namespace DepressionDefense
{
    /// <summary>
    /// 코드에 내장된 기본 데이터. Resources 에 에셋이 없을 때 사용되며,
    /// 에디터 메뉴(Tools > 취준생 우울증 디펜스 > 기본 데이터 에셋 생성)로 에셋화할 수 있다.
    /// 수치 순서: 우울, 의욕, 포만, 체력, 재력, 성장
    /// </summary>
    public static class DefaultContent
    {
        public const string IdleActionId = "idle";

        static int _order;

        // 행동별 소요 시간(시간)과 은행 알림용 상호. 기획서 v0.2 6-2 기준.
        static readonly Dictionary<string, int> Durations = new Dictionary<string, int>
        {
            { "study", 3 }, { "project", 3 }, { "job_search", 1 }, { "resume", 2 }, { "portfolio", 3 },
            { "friend", 3 }, { "book", 2 }, { "hobby", 2 }, { "game", 2 }, { "youtube", 1 },
            { "exercise", 1 }, { "movie", 2 }, { "eat", 1 }, { "parttime", 4 }, { "diary", 1 },
            { IdleActionId, 1 },
        };

        static readonly Dictionary<string, string> Merchants = new Dictionary<string, string>
        {
            { "friend", "고깃집 (친구랑)" }, { "hobby", "동네 화방" }, { "movie", "영화관" },
            { "eat", "동네 백반집" }, { "parttime", "편의점 알바 급여" },
        };

        static ActionData A(string id, string name, ActionCategory cat, string desc,
            int dep, int mot, int full, int sta, int money, int growth,
            int sleepBonus = 0, params string[] flavor)
        {
            var a = ScriptableObject.CreateInstance<ActionData>();
            a.durationHours = Durations.TryGetValue(id, out var hours) ? hours : 1;
            a.merchantName = Merchants.TryGetValue(id, out var merchant) ? merchant : null;
            a.name = "Action_" + id;
            a.id = id;
            a.displayName = name;
            a.category = cat;
            a.description = desc;
            a.sortOrder = _order++;
            a.sleepStaminaBonus = sleepBonus;
            a.flavorTexts = flavor;
            void Add(StatType t, int v) { if (v != 0) a.effects.Add(new StatDelta(t, v)); }
            Add(StatType.Depression, dep);
            Add(StatType.Motivation, mot);
            Add(StatType.Fullness, full);
            Add(StatType.Stamina, sta);
            Add(StatType.Money, money);
            Add(StatType.Growth, growth);
            return a;
        }

        public static List<ActionData> CreateActions()
        {
            _order = 0;
            return new List<ActionData>
            {
                //                                                                  우울  의욕  포만  체력   재력    성장
                A("study", "공부", ActionCategory.Career, "CS 지식과 엔진 공부를 한다.",
                    3, -5, 0, -10, 0, 4, 0,
                    "자료구조 책을 폈다. 트리가 머릿속에서 자란다.", "셰이더 강의를 들었다. 반은 이해한 것 같다."),
                A("project", "프로젝트", ActionCategory.Career, "개인 게임 프로젝트를 개발한다.",
                    4, -8, 0, -15, 0, 6, 0,
                    "버그를 하나 고쳤더니 버그가 두 개 생겼다.", "드디어 캐릭터가 점프를 한다!"),
                A("job_search", "공고 찾아보기", ActionCategory.Career, "채용 공고를 확인한다. 현실을 마주하는 일.",
                    6, -3, 0, -3, 0, 1, 0,
                    "'신입(경력 3년 이상)'... 이게 뭐지?", "괜찮아 보이는 공고를 북마크했다."),
                A("resume", "이력서 쓰기", ActionCategory.Career, "이력서와 자기소개서를 다듬는다.",
                    5, -6, 0, -8, 0, 3, 0,
                    "'성실함'을 다른 말로 표현하는 법을 30분째 고민 중.", "자소서 한 문항을 완성했다."),
                A("portfolio", "포트폴리오 작성", ActionCategory.Career, "작업물을 정리해 포트폴리오를 만든다.",
                    4, -7, 0, -12, 0, 5, 0,
                    "플레이 영상을 녹화하고 편집했다.", "기술 문서를 정리하다 보니 내가 꽤 많이 했다."),

                A("friend", "친구 만나기", ActionCategory.Rest, "친구를 만나 밥도 먹고 수다를 떤다.",
                    -10, 6, 15, -8, -30000, 0, 0,
                    "친구가 '너 잘하고 있어'라고 말해줬다.", "웃다 보니 시간이 금방 갔다."),
                A("book", "책 읽기", ActionCategory.Rest, "마음을 채우는 책을 읽는다.",
                    -4, 3, 0, -3, 0, 2, 0,
                    "좋은 문장을 노트에 옮겨 적었다."),
                A("hobby", "취미 생활", ActionCategory.Rest, "좋아하는 취미에 몰두한다.",
                    -8, 5, 0, -5, -10000, 0, 0,
                    "오랜만에 그림을 그렸다. 마음이 조용해진다."),
                A("game", "게임하기", ActionCategory.Rest, "게임을 한다. 기획 공부라고 우겨본다.",
                    -7, 2, 0, -3, 0, 1, 0,
                    "이 게임의 UI는 왜 이렇게 편할까? 메모해둔다.", "한 판만 하려 했는데..."),
                A("youtube", "유튜브 보기", ActionCategory.Rest, "아무 생각 없이 영상을 본다.",
                    -4, -2, 0, 2, 0, 0, 0,
                    "알고리즘에 이끌려 고양이 영상만 3시간..."),
                A("exercise", "운동하기", ActionCategory.Rest, "몸을 움직인다. 오늘 밤 잠이 잘 온다.",
                    -6, 5, -10, -8, 0, 0, 15,
                    "땀을 흘리니 머리가 맑아졌다."),
                A("movie", "영화 보기", ActionCategory.Rest, "영화관에서 영화를 본다.",
                    -9, 4, 0, -2, -15000, 0, 0,
                    "엔딩 크레딧에 내 이름이 올라가는 상상을 했다."),

                A("eat", "밥 먹기", ActionCategory.Life, "든든하게 밥을 먹는다.",
                    -2, 0, 40, 5, -8000, 0, 0,
                    "따뜻한 국밥 한 그릇.", "편의점 도시락도 나쁘지 않다."),
                A("parttime", "알바하기", ActionCategory.Life, "아르바이트로 생활비를 번다.",
                    5, -5, -10, -20, 60000, 0, 0,
                    "손님이 '수고하세요'라고 해줬다.", "시급만큼만 일했다. 아니, 그 이상 한 것 같다."),
                A("diary", "일기 쓰기", ActionCategory.Life, "오늘의 감정을 글로 정리한다.",
                    -6, 2, 0, 0, 0, 0, 0,
                    "쓰고 나니 별일 아니었던 것 같다."),
            };
        }

        /// <summary>시간표의 빈 1시간마다 자동으로 실행되는 페널티 행동 (우울↑ 의욕↓).</summary>
        public static ActionData CreateIdleAction()
        {
            return A(IdleActionId, "멍때리기", ActionCategory.Life, "빈 시간. 아무것도 하지 않았다.",
                2, -2, 0, 0, 0, 0, 0,
                "천장을 바라보며 시간을 보냈다.");
        }

        static EndingData E(string id, string title, string body, EndingTiming timing, int priority, bool good, Color color)
        {
            var e = ScriptableObject.CreateInstance<EndingData>();
            e.name = "Ending_" + id;
            e.id = id;
            e.title = title;
            e.body = body;
            e.timing = timing;
            e.priority = priority;
            e.isGood = good;
            e.placeholderColor = color;
            return e;
        }

        public static List<EndingData> CreateEndings()
        {
            var list = new List<EndingData>();

            // ── 즉시 엔딩 ──
            var swallowed = E("swallowed", "우울에 잠식되다",
                "어느 날부터 침대에서 일어날 수 없었다.\n노트북은 먼지가 쌓여갔다.\n\n…괜찮아요. 쉬어가도 돼요. 다시 시작할 수 있어요.",
                EndingTiming.Immediate, 100, false, new Color(0.12f, 0.12f, 0.2f));
            swallowed.statConditions.Add(new StatCondition(StatType.Depression, 100));
            list.Add(swallowed);

            // ── 최종 엔딩 (priority 높은 순 판정) ──
            var dream = E("dream_company", "꿈의 게임사 합격",
                "모두가 아는 그 게임사에서 연락이 왔다.\n\"함께 일하게 되어 기쁩니다.\"\n버텨온 날들이 전부 의미가 있었다.",
                EndingTiming.Final, 50, true, new Color(0.95f, 0.8f, 0.3f));
            dream.statConditions.Add(new StatCondition(StatType.Growth, 80));
            dream.statConditions.Add(new StatCondition(StatType.Depression, 0, 40));
            dream.actionConditions.Add(new ActionCountCondition("job_search", 5));
            dream.actionConditions.Add(new ActionCountCondition("resume", 5));
            dream.actionConditions.Add(new ActionCountCondition("portfolio", 8));
            list.Add(dream);

            var mid = E("mid_company", "게임 회사 합격",
                "작지만 단단한 게임 회사에 합격했다.\n첫 출근 날, 사원증을 몇 번이고 다시 봤다.",
                EndingTiming.Final, 40, true, new Color(0.55f, 0.8f, 0.5f));
            mid.statConditions.Add(new StatCondition(StatType.Growth, 60));
            mid.statConditions.Add(new StatCondition(StatType.Depression, 0, 70));
            mid.actionConditions.Add(new ActionCountCondition("job_search", 3));
            mid.actionConditions.Add(new ActionCountCondition("resume", 3));
            mid.actionConditions.Add(new ActionCountCondition("portfolio", 4));
            list.Add(mid);

            var indie = E("indie", "인디 개발자의 길",
                "취업 대신 만들던 게임을 스토어에 올렸다.\n리뷰 하나가 달렸다. \"재밌어요!\"\n그걸로 충분했다. 아직은.",
                EndingTiming.Final, 30, true, new Color(0.6f, 0.5f, 0.85f));
            indie.statConditions.Add(new StatCondition(StatType.Growth, 50));
            indie.actionConditions.Add(new ActionCountCondition("project", 15));
            list.Add(indie);

            var burnout = E("burnout", "번아웃",
                "취업은 했지만, 아무것도 느껴지지 않았다.\n이게 내가 원하던 건가?",
                EndingTiming.Final, 20, false, new Color(0.45f, 0.35f, 0.35f));
            burnout.statConditions.Add(new StatCondition(StatType.Growth, 60));
            burnout.statConditions.Add(new StatCondition(StatType.Depression, 71));
            list.Add(burnout);

            var rest = E("slow_life", "쉬어가는 청춘",
                "취업은 아직이다. 하지만 마음은 꽤 건강하다.\n조급해하지 않기로 했다. 내 속도로 가면 된다.",
                EndingTiming.Final, 10, false, new Color(0.5f, 0.75f, 0.85f));
            rest.statConditions.Add(new StatCondition(StatType.Depression, 0, 30));
            list.Add(rest);

            var retry = E("retry", "다시, 내년 봄",
                "이번 시즌은 아쉽게 끝났다.\n그래도 작년의 나보다는 확실히 성장했다.\n다음엔 꼭.",
                EndingTiming.Final, 0, false, new Color(0.55f, 0.55f, 0.6f));
            list.Add(retry); // 조건 없음 = 기본 엔딩

            return list;
        }
    }
}
