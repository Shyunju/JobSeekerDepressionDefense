# 취준생 우울증 디펜스 (Job Seeker Depression Defense)

게임 개발자를 꿈꾸는 취업 준비생을 하루하루 스케줄링하여, 우울에 잠식되지 않게 성장시켜 취업에 성공시키는 2D 육성 시뮬레이션.

- 엔진: Unity 6 (6000.3.27f1), URP 2D
- 플랫폼: Windows PC

## 실행 방법
1. Unity Hub에서 이 프로젝트 폴더를 연다.
2. 메뉴 `Tools > 취준생 우울증 디펜스 > 씬 구성하기`를 실행한다. 현재 씬에 카메라, GameManager, UI(GameCanvas), EventSystem이 만들어지고 씬이 저장된다.
   - `메인 씬 새로 만들기`: 위 구성을 갖춘 `Assets/Scenes/MainScene.unity`를 새로 만들고 빌드 설정의 첫 번째 씬으로 등록한다.
   - `UI 다시 만들기`: GameCanvas를 지우고 기본 레이아웃으로 새로 만든다.
   - `행동 패널만 다시 만들기`: ActionPanel만 기본 구성(카테고리 탭과 스크롤 목록)으로 새로 만든다. 다른 UI는 그대로 둔다.
   - `일정·주인공 패널 다시 만들기 (시간표/휴대폰)`: SchedulePanel(09~24시 시간표)과 CharacterPanel(아래 1/3에 휴대폰)만 새로 만든다. 예전 4칸 일정이 들어 있는 씬은 이 메뉴를 한 번 실행한다.
   - `상단 바·주인공 패널 다시 만들기 (스탯)`: TopBar(D-day, 통장 잔고, 스탯 10개)와 CharacterPanel(캐릭터, 휴대폰)만 새로 만든다. 예전 스탯 배치가 들어 있는 씬은 이 메뉴를 한 번 실행한다.
   - 씬에 UI가 없어도 Play하면 실행 중에 기본 UI가 만들어진다.
   - **씬 UI 자동 업데이트:** 코드가 바뀌어 씬의 UI가 예전 구성이 되면, 스크립트 컴파일 후·씬을 열 때·Play 직전에 예전 구성인 패널만 새로 만들어 씬에 넣고 저장한다. 씬에 없는 행동 버튼도 만들어 넣는다. Ctrl+Z로 되돌릴 수 있고, 메뉴 `씬 UI 자동 업데이트`로 끄고 켤 수 있다.
3. **Play**를 누른다.
4. (선택) 메뉴 `Tools > 취준생 우울증 디펜스 > 기본 데이터 에셋 생성`을 실행한다.
   `Assets/Resources/DepressionDefense/`에 행동·엔딩·설정 에셋이 만들어지고, 그 뒤로는 인스펙터에서 수치를 조정할 수 있다.

## 테스트 (디버그 인스펙터)
- Play 중에 Hierarchy의 `GameManager`를 선택하면(메뉴 `디버그: GameManager 선택`) 인스펙터 아래에 주인공 스탯 11개가 나온다. 슬라이더나 숫자 칸으로 바꾸면 화면에 바로 반영된다.
- 빠른 설정 버튼: 재력 0원~100만 원, 우울도 0/90, 체력 10, 포만도 10, 자존감 20, 유대감 10, 상태 모두 회복, 역량 모두 80/50/0.
- 계획 중에는 날짜(일차)도 바꿀 수 있다. 마지막 날로 옮긴 뒤 하루를 진행하면 엔딩을 바로 확인할 수 있다. `이벤트 날로` 버튼(11일 시험, 21일 시험, 24일 파티)을 누르면 그날로 옮기고 아침 이벤트를 다시 판정한다 (시간표는 비워진다).
- 에디터 전용이라 빌드한 게임에는 들어가지 않는다.

## 조작
- 하루는 09:00 기상 ~ 24:00 취침, 1시간 단위로 계획한다. 게임 기간은 12월 1일 ~ 31일이다.
- 왼쪽 행동 버튼을 오른쪽 시간표로 끌어다 놓으면 그 시각에 배치된다 (초록: 가능, 빨강: 불가). 버튼을 클릭하면 가장 이른 빈 시간에 들어간다. 버튼에 마우스를 올리면 설명과 소요 시간이 나온다.
- 시간표의 블록을 클릭하면 X 버튼이 나오고, X를 누르면 취소된다.
- 기상 이벤트: 전날 밤 체력이 20 이하면 몸살, 우울도가 70 이상이면 불면으로 늦잠을 잔다 (겹치면 누적, 최대 12:00). 늦잠 조건이 없고 전날 운동이나 일기를 했고 우울도가 30 이하면 08:00에 일어난다(상쾌한 아침).
- 비워둔 시간은 '멍때리기'로 처리된다 (시간당 우울도 증가, 의욕도 감소).
- **하루 시작 ▶**을 누르면 한 시간씩 진행된다. 행동 효과는 그 행동이 끝날 때 적용된다.
- 스탯은 11종이고 모두 상단 바에 표시된다. 왼쪽에 D-day와 날짜, 그 아래 통장 잔고(재력)가 있고, 오른쪽에 나머지 10개가 5열 2행으로 놓인다 (1행: 우울도, 의욕도, 포만도, 체력, 자존감 / 2행: 개발력, 포트폴리오 완성도, 서류 완성도, 지식, 유대감). 값이 바뀌면 잠깐 초록(좋아짐)/빨강(나빠짐)으로 깜빡인다.
- 일부 행동은 재력 조건이 있다 (예: 카페에서 공부하기는 재력 100,000원 이상). 조건이 안 되면 버튼이 흐려지고 '잠김' 표시와 조건이 나오며, 클릭하거나 끌어서 놓을 수 없다. 조건을 채우면 자동으로 원래대로 돌아온다.
- 이벤트: 자격증 시험 1차(12/11, 지식 30 이상)·2차(12/21, 지식 50 이상)는 10~13시, 크리스마스 파티(12/24, 재력 50,000원 이상)는 18~22시에 시간표에 고정 블록으로 들어간다. 그날 아침 알림 창이 뜨고, 결과도 알림 창으로 나온다. 시험은 전날, 파티는 12/20에 휴대폰으로 미리 알려준다. 시험 날 10시보다 늦게 일어나면 결시.
- 달력: 상단 바의 날짜(D-day)를 누르면 12월 달력이 열린다. 오늘 강조, 지난 날 흐리게, 이벤트 표시, 날짜를 누르면 조건과 필요한 스탯을 보여준다.
- 주인공 패널 아래 휴대폰에 현재 시각과 최신 알림(카드 결제·입금, 자동이체, 부모님 메시지 등)이 표시된다.

## UI 편집 (스프라이트 / 프리팹)
씬 구성 메뉴로 만든 `GameCanvas` 아래 오브젝트들은 자유롭게 편집해도 된다.
- 이미지 교체: 각 오브젝트의 `Image` 컴포넌트에 스프라이트를 넣는다. 스프라이트 색을 그대로 보이게 하려면 해당 View 컴포넌트의 `Auto Color`를 끈다 (주인공은 GameUI의 `Tint Character By Depression`).
- 행동 패널: 카테고리 탭(전체/취업 준비/휴식/생활)과 스크롤 목록으로 되어 있다. 목록은 카테고리별 묶음(`Section_*`, `ActionCategorySectionView`)으로 나뉜다.
  - 잠김 표시: 버튼 오른쪽 위의 `LockMark`(평소 비활성). 자물쇠 스프라이트로 바꿔도 된다. 잠겼을 때의 불투명도는 `Locked Alpha`.
  - 행동 버튼은 `ActionButtonView`의 `Action Id`로 행동 데이터와 연결된다. 순서를 바꾸거나 위치를 옮겨도 된다. `Auto Label`을 끄면 라벨을 직접 꾸밀 수 있다.
  - 새 행동을 데이터에 추가하면, 씬에 버튼이 없어도 실행 시 같은 카테고리 묶음에 버튼이 자동으로 생성된다. GameUI의 `Action Button Prefab`에 프리팹을 넣으면 그 프리팹으로 만들고, 비어 있으면 기본 도형 버튼으로 만든다.
- 스탯: `StatView`의 `Stat`, `Fill`(막대), `Label`(이름), `Value Text`(값, 비우면 Label에 이름과 값을 함께 표시), `Display Name Override`(이름 바꾸기, 예: 통장 잔고). 막대는 RectTransform의 너비 비율로 표시된다. StatView는 GameCanvas 아래 어디에 두어도 자동으로 연결된다.
- 시간표: `ScheduleTimelineView`(스크롤 뷰). 시간 줄은 `ScheduleHourRowView`, 행동 블록은 `BlockTemplate`(`ScheduleBlockView`)을 복제해서 만든다. 블록 모양을 바꾸려면 `BlockTemplate`을 꾸미면 된다. `Row Height`로 한 시간의 높이를 정한다.
- 휴대폰: `PhoneView`(CharacterPanel > Phone). 상태 표시줄(시각·날짜)과 알림 카드(앱 아이콘, 앱 이름, 시각, 제목, 내용).
- 이벤트 알림 창: `EventPopup`(평소 비활성, `EventPopupView`). 달력: `CalendarPanel`(평소 비활성, `CalendarView`, 날짜 칸은 `CalendarDayCellView`).
- 이벤트 데이터: `GameEventData`(ScriptableObject). `기본 데이터 에셋 생성`을 실행하면 `Resources/DepressionDefense/Events/`에 만들어진다.
- 엔딩: `EndingPanel`(평소 비활성).
- 한글 폰트: 편집 화면에서는 Unity 기본 폰트로 표시된다. 실행 시에는 GameUI의 `Korean Font`(비어 있으면 맑은 고딕)로 바뀐다.

## 구조
```
Assets/Scripts
├─ Core/     StatType, StatBlock(스탯 보관·제한), Josa(을/를 처리)
├─ Data/     ActionData, EndingData, GameConfig (ScriptableObject), DefaultContent(기본값)
├─ Systems/  GameManager(흐름), GameState(진행 상황·시간표), ActionResolver(규칙), GameDatabase(로딩),
│            PhoneNotification(휴대폰 알림)
├─ UI/       GameUI(메인 화면), GameUILayoutBuilder(기본 레이아웃), UIFactory(도형 생성 헬퍼)
│  └─ Views/ StatView, ActionButtonView, ActionCategoryTabView, ActionCategorySectionView,
│            ScheduleTimelineView, ScheduleHourRowView, ScheduleBlockView, PhoneView, EndingPanelView
└─ Editor/   ContentAssetGenerator(기본 에셋 생성 메뉴), SceneSetupMenu(씬 구성 메뉴)
```

한글 텍스트는 OS 폰트(맑은 고딕)를 동적으로 불러와 표시한다. 정식 아트를 적용할 때 TextMeshPro와 한글 폰트 에셋으로 바꿀 예정이다.

기획 내용은 `Docs/기획서.md`를 참고한다.
