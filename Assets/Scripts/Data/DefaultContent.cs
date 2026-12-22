using System.Collections.Generic;
using UnityEngine;

namespace DepressionDefense
{
    /// <summary>
    /// 코드에 내장된 기본 데이터 (기획서 v0.2 6-2, 6-3, 9장 기준).
    /// Resources 에 에셋이 없을 때 사용되며,
    /// 에디터 메뉴(Tools > 취준생 우울증 디펜스 > 기본 데이터 에셋 생성)로 에셋화할 수 있다.
    /// </summary>
    public static class DefaultContent
    {
        public const string IdleActionId = "idle";

        static int _order;

        // ───────── 행동 정의 헬퍼 ─────────

        static ActionData A(string id, string name, ActionCategory cat, int hours, string desc, params string[] flavor)
        {
            var a = ScriptableObject.CreateInstance<ActionData>();
            a.name = "Action_" + id;
            a.id = id;
            a.displayName = name;
            a.category = cat;
            a.durationHours = hours;
            a.description = desc;
            a.sortOrder = _order++;
            a.flavorTexts = flavor;
            return a;
        }

        static void Fx(ActionData a, StatType t, int v)
        {
            if (v != 0) a.effects.Add(new StatDelta(t, v));
        }

        /// <summary>상태 스탯 변화: 우울, 의욕, 포만, 체력, 재력(음수면 비용)</summary>
        static ActionData State(this ActionData a, int dep = 0, int mot = 0, int full = 0, int sta = 0, int money = 0)
        {
            Fx(a, StatType.Depression, dep);
            Fx(a, StatType.Motivation, mot);
            Fx(a, StatType.Fullness, full);
            Fx(a, StatType.Stamina, sta);
            Fx(a, StatType.Money, money);
            return a;
        }

        /// <summary>역량 스탯 변화: 개발력, 포트폴리오, 서류, 지식</summary>
        static ActionData Ability(this ActionData a, int dev = 0, int portfolio = 0, int documents = 0, int knowledge = 0)
        {
            Fx(a, StatType.DevSkill, dev);
            Fx(a, StatType.Portfolio, portfolio);
            Fx(a, StatType.Documents, documents);
            Fx(a, StatType.Knowledge, knowledge);
            return a;
        }

        /// <summary>마음 스탯 변화: 자존감, 유대감</summary>
        static ActionData Mind(this ActionData a, int selfEsteem = 0, int bond = 0)
        {
            Fx(a, StatType.SelfEsteem, selfEsteem);
            Fx(a, StatType.Bond, bond);
            return a;
        }

        /// <summary>해금 조건 (최소 재력)</summary>
        static ActionData Require(this ActionData a, int money)
        {
            a.requiredMoney = money;
            return a;
        }

        /// <summary>휴대폰 은행 알림에 표시할 상호</summary>
        static ActionData Merchant(this ActionData a, string merchant)
        {
            a.merchantName = merchant;
            return a;
        }

        static ActionData SleepBonus(this ActionData a, int bonus)
        {
            a.sleepStaminaBonus = bonus;
            return a;
        }

        /// <summary>다음 날 상쾌한 아침(일찍 일어나기) 조건</summary>
        static ActionData FreshMorning(this ActionData a)
        {
            a.enablesFreshMorning = true;
            return a;
        }

        // ───────── 행동 목록 ─────────

        public static List<ActionData> CreateActions()
        {
            _order = 0;
            return new List<ActionData>
            {
                // ── 취업 준비 ──
                A("study", "공부", ActionCategory.Career, 3, "CS 지식과 엔진 공부를 한다.",
                        "자료구조 책을 폈다. 트리가 머릿속에서 자란다.", "셰이더 강의를 들었다. 반은 이해한 것 같다.")
                    .State(dep: 4, mot: -6, sta: -12).Ability(dev: 2, knowledge: 3),
                A("cafe_study", "카페에서 공부하기", ActionCategory.Career, 3, "카페에 가서 공부한다. 집보다 집중이 잘 된다.",
                        "옆자리 사람도 노트북을 두드린다. 괜히 힘이 난다.", "아메리카노 한 잔으로 세 시간을 버텼다.")
                    .State(dep: 2, mot: -4, sta: -10, money: -5000).Ability(dev: 3, knowledge: 3)
                    .Require(100000).Merchant("동네 카페"),
                A("project", "프로젝트", ActionCategory.Career, 3, "개인 게임 프로젝트를 개발한다.",
                        "버그를 하나 고쳤더니 버그가 두 개 생겼다.", "드디어 캐릭터가 점프를 한다!")
                    .State(dep: 5, mot: -8, sta: -15).Ability(dev: 2, portfolio: 2, knowledge: 1).Mind(selfEsteem: 1),
                A("job_search", "공고 찾아보기", ActionCategory.Career, 1, "채용 공고를 확인한다. 현실을 마주하는 일.",
                        "'신입(경력 3년 이상)'... 이게 뭐지?", "괜찮아 보이는 공고를 북마크했다.")
                    .State(dep: 5, mot: -2, sta: -2).Ability(documents: 2).Mind(selfEsteem: -2),
                A("resume", "이력서 쓰기", ActionCategory.Career, 2, "이력서와 자기소개서를 다듬는다.",
                        "'성실함'을 다른 말로 표현하는 법을 30분째 고민 중.", "자소서 한 문항을 완성했다.")
                    .State(dep: 4, mot: -5, sta: -6).Ability(documents: 8),
                A("portfolio", "포트폴리오 작성", ActionCategory.Career, 3, "작업물을 정리해 포트폴리오를 만든다.",
                        "플레이 영상을 녹화하고 편집했다.", "기술 문서를 정리하다 보니 내가 꽤 많이 했다.")
                    .State(dep: 4, mot: -7, sta: -12).Ability(portfolio: 5).Mind(selfEsteem: 1),
                A("coding_test", "코딩 테스트 연습", ActionCategory.Career, 1, "알고리즘 문제를 푼다. 짧은 시간에 끼워 넣기 좋다.",
                        "한 문제 풀었다. 시간 초과지만.", "테스트 케이스 하나가 끝까지 안 맞는다.")
                    .State(dep: 1, sta: -4).Ability(dev: 1),
                A("interview", "면접 준비", ActionCategory.Career, 1, "예상 질문에 대한 답을 소리 내어 연습한다.",
                        "\"자기소개 1분 안에 해보세요.\" 거울 앞에서 열 번째.", "가장 힘들었던 경험... 지금인가?")
                    .State(dep: 2, sta: -3).Ability(documents: 3),
                A("news", "뉴스 보기", ActionCategory.Career, 1, "게임 업계 뉴스를 챙겨 본다. 가끔은 마음이 무겁다.",
                        "신작 발표 소식에 가슴이 뛰었다.", "구조조정 기사... 창을 닫았다.")
                    .State(dep: 2).Ability(knowledge: 1),

                // ── 휴식 ──
                A("friend", "친구 만나기", ActionCategory.Rest, 3, "친구를 만나 밥도 먹고 수다를 떤다.",
                        "친구가 '너 잘하고 있어'라고 말해줬다.", "웃다 보니 시간이 금방 갔다.")
                    .State(dep: -12, mot: 6, full: 15, sta: -8, money: -30000).Mind(selfEsteem: 2, bond: 15)
                    .Require(50000).Merchant("고깃집 (친구랑)"),
                A("book", "책 읽기", ActionCategory.Rest, 2, "마음을 채우는 책을 읽는다.",
                        "좋은 문장을 노트에 옮겨 적었다.")
                    .State(dep: -4, mot: 3, sta: -2).Ability(dev: 1, knowledge: 2),
                A("hobby", "취미 생활", ActionCategory.Rest, 2, "좋아하는 취미에 몰두한다.",
                        "오랜만에 그림을 그렸다. 마음이 조용해진다.")
                    .State(dep: -8, mot: 5, sta: -4, money: -10000).Mind(selfEsteem: 1).Merchant("동네 화방"),
                A("game", "게임하기", ActionCategory.Rest, 2, "게임을 한다. 기획 공부라고 우겨본다.",
                        "이 게임의 UI는 왜 이렇게 편할까? 메모해둔다.", "한 판만 하려 했는데...")
                    .State(dep: -7, mot: 2, sta: -2),
                A("youtube", "유튜브 보기", ActionCategory.Rest, 1, "아무 생각 없이 영상을 본다.",
                        "알고리즘에 이끌려 고양이 영상만 한 시간...")
                    .State(dep: -3, mot: -2, sta: 2),
                A("exercise", "운동하기", ActionCategory.Rest, 1, "몸을 움직인다. 오늘 밤 잠이 잘 온다.",
                        "땀을 흘리니 머리가 맑아졌다.")
                    .State(dep: -5, mot: 4, full: -5, sta: -8).Mind(selfEsteem: 1).SleepBonus(15).FreshMorning(),
                A("home_movie", "집에서 영화 보기", ActionCategory.Rest, 2, "OTT로 영화를 본다. 무료지만 영화관만큼은 아니다.",
                        "이불 속에서 본 영화도 나쁘지 않다.", "엔딩 크레딧에 내 이름이 올라가는 상상을 했다.")
                    .State(dep: -6, mot: 2, sta: -1),
                A("cinema", "영화관에서 영화 보기", ActionCategory.Rest, 3, "영화관 큰 화면으로 영화를 본다. 시간과 돈이 든다.",
                        "사운드가 온몸을 울렸다. 잠깐 모든 걸 잊었다.")
                    .State(dep: -12, sta: -4, money: -20000).Require(50000).Merchant("영화관"),
                A("meditation", "명상하기", ActionCategory.Rest, 1, "눈을 감고 호흡에 집중한다. 짧지만 체력도 회복된다.",
                        "숨을 들이쉬고, 내쉬고. 생각이 조금 가라앉았다.")
                    .State(dep: -3, sta: 3),
                A("shopping", "쇼핑하기", ActionCategory.Rest, 2, "사고 싶던 것을 산다. 돈으로 기분을 산다.",
                        "택배가 오기만을 기다리는 것도 즐거움이다.")
                    .State(dep: -8, money: -30000).Require(100000).Merchant("온라인 쇼핑몰"),

                // ── 생활 ──
                A("eat", "밥 먹기", ActionCategory.Life, 1, "든든하게 밥을 먹는다.",
                        "따뜻한 국밥 한 그릇.", "편의점 도시락도 나쁘지 않다.")
                    .State(dep: -2, full: 35, sta: 5, money: -8000).Merchant("동네 백반집"),
                A("parttime", "알바하기", ActionCategory.Life, 4, "아르바이트로 생활비를 번다. 사람도 만난다.",
                        "손님이 '수고하세요'라고 해줬다.", "시급만큼만 일했다. 아니, 그 이상 한 것 같다.")
                    .State(dep: 5, mot: -5, full: -5, sta: -20, money: 60000).Mind(bond: 2).Merchant("편의점 알바 급여"),
                A("diary", "일기 쓰기", ActionCategory.Life, 1, "오늘의 감정을 글로 정리한다.",
                        "쓰고 나니 별일 아니었던 것 같다.")
                    .State(dep: -5, mot: 2).Mind(selfEsteem: 2).FreshMorning(),
            };
        }

        /// <summary>시간표의 빈 1시간마다 자동으로 실행되는 페널티 행동 (우울↑ 의욕↓).</summary>
        public static ActionData CreateIdleAction()
        {
            return A(IdleActionId, "멍때리기", ActionCategory.Life, 1, "빈 시간. 아무것도 하지 않았다.",
                    "천장을 바라보며 시간을 보냈다.")
                .State(dep: 2, mot: -2);
        }

        // ───────── 이벤트 (기획서 8-3) ─────────

        static GameEventData Ev(string id, string title, GameEventKind kind, string calendarLabel, Color color, string desc)
        {
            var e = ScriptableObject.CreateInstance<GameEventData>();
            e.name = "Event_" + id;
            e.id = id;
            e.title = title;
            e.kind = kind;
            e.calendarLabel = calendarLabel;
            e.placeholderColor = color;
            e.description = desc;
            return e;
        }

        static void AddFx(List<StatDelta> list, StatType t, int v)
        {
            if (v != 0) list.Add(new StatDelta(t, v));
        }

        /// <summary>효과: 우울, 의욕, 재력, 개발력, 서류, 자존감, 유대감, 포만, 체력</summary>
        static List<StatDelta> EventFx(int dep = 0, int mot = 0, int money = 0, int dev = 0, int documents = 0, int selfEsteem = 0, int bond = 0,
            int full = 0, int sta = 0)
        {
            var list = new List<StatDelta>();
            AddFx(list, StatType.Depression, dep);
            AddFx(list, StatType.Motivation, mot);
            AddFx(list, StatType.Fullness, full);
            AddFx(list, StatType.Stamina, sta);
            AddFx(list, StatType.Money, money);
            AddFx(list, StatType.DevSkill, dev);
            AddFx(list, StatType.Documents, documents);
            AddFx(list, StatType.SelfEsteem, selfEsteem);
            AddFx(list, StatType.Bond, bond);
            return list;
        }

        static GameEventData CertificateExam(string id, string round, int day, int requiredKnowledge)
        {
            var e = Ev(id, $"자격증 시험 {round}", GameEventKind.Required, "시험", new Color(0.55f, 0.42f, 0.85f),
                $"게임 개발 자격증 {round} 시험. 지식 {requiredKnowledge} 이상이면 합격할 수 있다. 09시에 시작하므로 늦잠을 자면 결시 처리된다.");
            e.occurrence = EventOccurrence.FixedDays;
            e.fixedDays = new[] { day };
            e.noticeDaysBefore = 1;
            e.noticeMessage = $"내일 09:00 자격증 시험 {round}이 있습니다. 늦잠 자지 않게 조심하세요.";
            e.startHour = 9;
            e.durationHours = 3;
            e.failIfLateForStart = true;
            e.missedMessage = $"오늘 {round} 자격증 시험을 늦잠으로 인해 치르지 못했다.";
            e.conditions.Add(new StatCondition(StatType.Knowledge, requiredKnowledge));
            e.checkTiming = EventCheckTiming.AtEnd;
            e.successEffects = EventFx(dep: -10, mot: 8, dev: 5, documents: 10, selfEsteem: 8);
            e.failEffects = EventFx(dep: 10, mot: -6, selfEsteem: -8);
            e.successLabel = "합격";
            e.failLabel = "불합격";
            e.successMessage = "합격자 명단에 내 이름이 있다. 그동안 한 공부가 헛되지 않았다.";
            e.failMessage = "아는 문제였는데 머리가 하얘졌다. 다음엔 더 준비해야겠다.";
            e.resultSender = "자격시험 센터";
            return e;
        }

        public static List<GameEventData> CreateEvents()
        {
            var exam1 = CertificateExam("exam_1", "1차", 11, 30);
            var exam2 = CertificateExam("exam_2", "2차", 21, 50);

            var party = Ev("christmas_party", "크리스마스 파티", GameEventKind.Season, "파티", new Color(0.82f, 0.28f, 0.32f),
                "친구 집에서 열리는 크리스마스 파티. 회비 50,000원이 있어야 참석할 수 있다.");
            party.occurrence = EventOccurrence.FixedDays;
            party.fixedDays = new[] { 24 };
            party.noticeDaysBefore = 4;
            party.noticeSender = "친구";
            party.noticeMessage = "24일에 우리 집에서 크리스마스 파티 하자! 저녁 6시까지 와~ 회비는 5만 원!";
            party.startHour = 18;
            party.durationHours = 4;
            party.conditions.Add(new StatCondition(StatType.Money, 50000));
            party.checkTiming = EventCheckTiming.AtStart;
            party.successEffects = EventFx(dep: -20, mot: 8, money: -50000, bond: 25);
            party.failEffects = EventFx(dep: 10, mot: -6, selfEsteem: -5, bond: -10);
            party.successLabel = "참석";
            party.failLabel = "불참";
            party.successMessage = "올해 처음으로 연말 같다는 생각이 들었다.";
            party.failMessage = "회비가 없어 못 간다고 했다. SNS 속 파티 사진을 한참 바라봤다.";

            // ── 돌발 이벤트 ──

            var birthday = Ev("friend_birthday", "친구 생일", GameEventKind.Random, "생일", new Color(0.95f, 0.55f, 0.72f),
                "오늘은 친구 생일이다. 선물과 케이크값으로 30,000원이 있어야 축하하러 갈 수 있다. (시간은 쓰지 않는다)");
            birthday.occurrence = EventOccurrence.DailyChance;
            birthday.dailyChance = 0.10f;
            birthday.maxOccurrences = 3;
            birthday.latestDay = 31;
            birthday.startSender = "친구";
            birthday.startMessage = "오늘 내 생일인 거 알지? 얼굴 좀 보자~";
            birthday.conditions.Add(new StatCondition(StatType.Money, 30000));
            birthday.successEffects = EventFx(dep: -8, mot: 5, money: -30000, selfEsteem: 3, bond: 10);
            birthday.failEffects = EventFx(dep: 6, mot: -4, selfEsteem: -3, bond: -8);
            birthday.successLabel = "축하함";
            birthday.failLabel = "못 감";
            birthday.successMessage = "케이크에 초를 꽂으며 오랜만에 크게 웃었다.";
            birthday.failMessage = "축하 메시지만 보냈다. 지갑 사정이 미안했다.";

            var friendPass = Ev("friend_pass", "친구의 합격 소식", GameEventKind.Random, "합격 소식", new Color(0.55f, 0.7f, 0.95f),
                "친구가 먼저 취업에 성공했다. 유대감이 60 이상이면 진심으로 축하해 줄 여유가 있다.");
            friendPass.occurrence = EventOccurrence.RandomDayOnce;
            friendPass.earliestDay = 5;
            friendPass.latestDay = 28;
            friendPass.startSender = "대학 동기 단톡방";
            friendPass.startMessage = "[합격 인증] 나 드디어 최종 합격했다!! 다들 고마워 ㅠㅠ";
            friendPass.conditions.Add(new StatCondition(StatType.Bond, 60));
            friendPass.successEffects = EventFx(dep: 2, mot: 3, selfEsteem: -5);
            friendPass.failEffects = EventFx(dep: 5, selfEsteem: -5);
            friendPass.successLabel = "진심으로 축하";
            friendPass.failLabel = "씁쓸함";
            friendPass.successMessage = "축하 전화를 걸었다. 나도 곧 그럴 수 있을 것 같았다.";
            friendPass.failMessage = "축하한다고 쓰고 한참 화면을 꺼두었다.";

            var comment = Ev("portfolio_comment", "포트폴리오 칭찬 댓글", GameEventKind.Random, "칭찬 댓글", new Color(0.45f, 0.82f, 0.6f),
                "포트폴리오 완성도가 50 이상이 되면 가끔 생긴다.");
            comment.occurrence = EventOccurrence.DailyChance;
            comment.dailyChance = 0.10f;
            comment.maxOccurrences = 1;
            comment.latestDay = 31;
            comment.triggerConditions.Add(new StatCondition(StatType.Portfolio, 50));
            comment.successEffects = EventFx(dep: -3, mot: 5, selfEsteem: 5);
            comment.successLabel = "";
            comment.successMessage = "올려둔 플레이 영상에 댓글이 달렸다. '이거 혼자 만드신 거예요? 대단해요!'";

            var parentCall = Ev("parent_call", "부모님의 전화", GameEventKind.Random, "엄마 전화", new Color(0.95f, 0.75f, 0.45f),
                "엄마에게서 전화가 왔다. 통장 잔고가 50,000원보다 적으면 용돈을 보내 주시고, 넉넉하면 잔소리를 듣는다.");
            parentCall.occurrence = EventOccurrence.RandomDayOnce;
            parentCall.earliestDay = 3;
            parentCall.latestDay = 28;
            parentCall.conditions.Add(new StatCondition(StatType.Money, 0, 49999));
            parentCall.successEffects = EventFx(dep: -3, money: 100000);
            parentCall.failEffects = EventFx(dep: 4, mot: -2);
            parentCall.successLabel = "용돈";
            parentCall.failLabel = "잔소리";
            parentCall.successMessage = "\"밥은 잘 챙겨 먹니? 조금 보냈다.\"";
            parentCall.failMessage = "\"그래서 취업은 언제 하니?\"";

            var cover = Ev("parttime_cover", "알바 대타 요청", GameEventKind.Random, "알바 대타", new Color(0.85f, 0.6f, 0.3f),
                "알바 사장님의 급한 대타 요청. 거절할 수 없다. 18~22시에 일하고, 효과는 '알바하기'와 같다. 체력이 낮으면 쓰러질 수 있다.");
            cover.occurrence = EventOccurrence.RandomDayOnce;
            cover.earliestDay = 3;
            cover.latestDay = 28;
            cover.startSender = "사장님";
            cover.startMessage = "오늘 저녁만 좀 부탁해… 정말 급해서 그래.";
            cover.startHour = 18;
            cover.durationHours = 4;
            cover.successEffects = EventFx(dep: 5, mot: -5, money: 60000, bond: 2, full: -5, sta: -20);
            cover.successLabel = "근무 완료";
            cover.failLabel = "중도 포기";
            cover.successMessage = "정신없이 일하다 보니 마감 시간이었다. 사장님이 고맙다며 웃었다.";
            cover.failMessage = "일하다 쓰러졌다. 사장님께 너무 죄송하다.";

            var cold = Ev("cold", "감기 몸살", GameEventKind.Random, "감기", new Color(0.6f, 0.75f, 0.8f),
                "체력이 바닥나 감기에 걸렸다. 1시간 늦게 일어나고, 오늘 밤 수면 체력 회복이 절반이 된다.");
            cold.occurrence = EventOccurrence.DailyChance;
            cold.dailyChance = 0.30f;
            cold.maxOccurrences = 99;
            cold.cooldownDays = 3;
            cold.latestDay = 31;
            cold.triggerConditions.Add(new StatCondition(StatType.Stamina, 0, 30));
            cold.successEffects = EventFx(dep: 3);
            cold.lateWakeHours = 1;
            cold.sleepRecoveryMultiplier = 0.5f;
            cold.successLabel = "";
            cold.successMessage = "목이 따갑고 온몸이 쑤신다. 오늘은 무리하면 안 될 것 같다.";

            var snow = Ev("first_snow", "첫눈 오는 날", GameEventKind.Random, "첫눈", new Color(0.85f, 0.92f, 1f),
                "올겨울 첫눈이 내렸다.");
            snow.occurrence = EventOccurrence.RandomDayOnce;
            snow.earliestDay = 5;
            snow.latestDay = 28;
            snow.successEffects = EventFx(dep: -5, mot: 2);
            snow.successLabel = "";
            snow.successMessage = "창밖에 첫눈이 내린다. 잠깐 아무 생각 없이 바라봤다.";

            return new List<GameEventData> { exam1, exam2, party, birthday, friendPass, comment, parentCall, cover, cold, snow };
        }

        // ───────── 엔딩 ─────────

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

        static EndingData Min(this EndingData e, StatType t, int min)
        {
            e.statConditions.Add(new StatCondition(t, min));
            return e;
        }

        static EndingData Max(this EndingData e, StatType t, int max)
        {
            e.statConditions.Add(new StatCondition(t, 0, max));
            return e;
        }

        public static List<EndingData> CreateEndings()
        {
            return new List<EndingData>
            {
                // ── 즉시 엔딩 ──
                E("swallowed", "우울에 잠식되다",
                        "어느 날부터 침대에서 일어날 수 없었다.\n노트북은 먼지가 쌓여갔다.\n\n…괜찮아요. 쉬어가도 돼요. 다시 시작할 수 있어요.",
                        EndingTiming.Immediate, 100, false, new Color(0.12f, 0.12f, 0.2f))
                    .Min(StatType.Depression, 100),

                // ── 최종 엔딩 (12월 31일 밤, priority 높은 순 판정) ──
                E("dream_company", "꿈의 게임사 합격",
                        "모두가 아는 그 게임사에서 연락이 왔다.\n\"함께 일하게 되어 기쁩니다.\"\n버텨온 날들이 전부 의미가 있었다.",
                        EndingTiming.Final, 50, true, new Color(0.95f, 0.8f, 0.3f))
                    .Min(StatType.DevSkill, 80).Min(StatType.Portfolio, 80).Min(StatType.Documents, 80)
                    .Max(StatType.Depression, 40).Min(StatType.SelfEsteem, 60),

                E("mid_company", "게임 회사 합격",
                        "작지만 단단한 게임 회사에 합격했다.\n첫 출근 날, 사원증을 몇 번이고 다시 봤다.",
                        EndingTiming.Final, 40, true, new Color(0.55f, 0.8f, 0.5f))
                    .Min(StatType.DevSkill, 60).Min(StatType.Portfolio, 50).Min(StatType.Documents, 50)
                    .Max(StatType.Depression, 70),

                E("indie", "인디 개발자의 길",
                        "취업 대신 만들던 게임을 스토어에 올렸다.\n리뷰 하나가 달렸다. \"재밌어요!\"\n그걸로 충분했다. 아직은.",
                        EndingTiming.Final, 30, true, new Color(0.6f, 0.5f, 0.85f))
                    .Min(StatType.DevSkill, 50).Min(StatType.Portfolio, 70).Max(StatType.Documents, 49),

                E("burnout", "번아웃",
                        "실력은 늘었지만, 아무것도 느껴지지 않았다.\n이게 내가 원하던 건가?",
                        EndingTiming.Final, 20, false, new Color(0.45f, 0.35f, 0.35f))
                    .Min(StatType.DevSkill, 60).Min(StatType.Depression, 71),

                E("slow_life", "쉬어가는 청춘",
                        "취업은 아직이다. 하지만 마음은 꽤 건강하고, 곁에 사람들이 있다.\n조급해하지 않기로 했다. 내 속도로 가면 된다.",
                        EndingTiming.Final, 10, false, new Color(0.5f, 0.75f, 0.85f))
                    .Max(StatType.Depression, 30).Min(StatType.Bond, 60),

                E("retry", "다시, 내년 봄",
                        "이번 시즌은 아쉽게 끝났다.\n그래도 작년의 나보다는 확실히 성장했다.\n다음엔 꼭.",
                        EndingTiming.Final, 0, false, new Color(0.55f, 0.55f, 0.6f)), // 조건 없음 = 기본 엔딩
            };
        }
    }
}
