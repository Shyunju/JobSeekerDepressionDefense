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
   - 씬에 UI가 없어도 Play하면 실행 중에 기본 UI가 만들어진다.
3. **Play**를 누른다.
4. (선택) 메뉴 `Tools > 취준생 우울증 디펜스 > 기본 데이터 에셋 생성`을 실행한다.
   `Assets/Resources/DepressionDefense/`에 행동·엔딩·설정 에셋이 만들어지고, 그 뒤로는 인스펙터에서 수치를 조정할 수 있다.

## 조작
- 왼쪽 행동 버튼을 클릭하면 오늘 일정의 빈 칸에 들어간다. 버튼에 마우스를 올리면 설명이 나온다.
- 오른쪽 일정 칸을 클릭하면 그 칸이 비워진다.
- **하루 시작 ▶**을 누르면 하루가 진행된다.

## UI 편집 (스프라이트 / 프리팹)
씬 구성 메뉴로 만든 `GameCanvas` 아래 오브젝트들은 자유롭게 편집해도 된다.
- 이미지 교체: 각 오브젝트의 `Image` 컴포넌트에 스프라이트를 넣는다. 스프라이트 색을 그대로 보이게 하려면 해당 View 컴포넌트의 `Auto Color`를 끈다 (주인공은 GameUI의 `Tint Character By Depression`).
- 행동 패널: 카테고리 탭(전체/취업 준비/휴식/생활)과 스크롤 목록으로 되어 있다. 목록은 카테고리별 묶음(`Section_*`, `ActionCategorySectionView`)으로 나뉜다.
  - 행동 버튼은 `ActionButtonView`의 `Action Id`로 행동 데이터와 연결된다. 순서를 바꾸거나 위치를 옮겨도 된다. `Auto Label`을 끄면 라벨을 직접 꾸밀 수 있다.
  - 새 행동을 데이터에 추가하면, 씬에 버튼이 없어도 실행 시 같은 카테고리 묶음에 버튼이 자동으로 생성된다. GameUI의 `Action Button Prefab`에 프리팹을 넣으면 그 프리팹으로 만들고, 비어 있으면 기본 도형 버튼으로 만든다.
- 스탯: `StatView`의 `Fill`(막대)과 `Label`. 막대는 RectTransform의 너비 비율로 표시된다.
- 일정 칸: `ScheduleSlotView`의 `Index`(0=오전 ~ 3=밤), 실행 중 표시 `Highlight`.
- 엔딩: `EndingPanel`(평소 비활성).
- 한글 폰트: 편집 화면에서는 Unity 기본 폰트로 표시된다. 실행 시에는 GameUI의 `Korean Font`(비어 있으면 맑은 고딕)로 바뀐다.

## 구조
```
Assets/Scripts
├─ Core/     StatType, StatBlock(스탯 보관·제한), Josa(을/를 처리)
├─ Data/     ActionData, EndingData, GameConfig (ScriptableObject), DefaultContent(기본값)
├─ Systems/  GameManager(흐름), GameState(진행 상황), ActionResolver(규칙), GameDatabase(로딩)
├─ UI/       GameUI(메인 화면), GameUILayoutBuilder(기본 레이아웃), UIFactory(도형 생성 헬퍼)
│  └─ Views/ StatView, ActionButtonView, ActionCategoryTabView, ActionCategorySectionView,
│            ScheduleSlotView, EndingPanelView
└─ Editor/   ContentAssetGenerator(기본 에셋 생성 메뉴), SceneSetupMenu(씬 구성 메뉴)
```

한글 텍스트는 OS 폰트(맑은 고딕)를 동적으로 불러와 표시한다. 정식 아트를 적용할 때 TextMeshPro와 한글 폰트 에셋으로 바꿀 예정이다.

기획 내용은 `Docs/기획서.md`를 참고한다.
