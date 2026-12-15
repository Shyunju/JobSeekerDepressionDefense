# 취준생 우울증 디펜스 (Job Seeker Depression Defense)

게임 개발자를 꿈꾸는 취업 준비생을 하루하루 스케줄링하여, 우울에 잠식되지 않게 성장시켜 취업에 성공시키는 2D 육성 시뮬레이션.

- 엔진: Unity 6 (6000.3.27f1), URP 2D
- 플랫폼: Windows PC

## 실행 방법
1. Unity Hub에서 이 프로젝트 폴더를 연다.
2. `Assets/Scenes/SampleScene`(또는 아무 씬)을 열고 **Play**를 누른다. GameManager, 카메라, UI가 자동으로 생성된다.
   - 씬에 GameManager를 고정해 두고 싶으면 메뉴 `Tools > 취준생 우울증 디펜스 > 씬 구성하기`를 실행한다.
   - `Tools > 취준생 우울증 디펜스 > 메인 씬 새로 만들기`를 실행하면 `Assets/Scenes/Main.unity`가 생기고, 빌드 설정의 첫 번째 씬으로 등록된다.
3. (선택) 메뉴 `Tools > 취준생 우울증 디펜스 > 기본 데이터 에셋 생성`을 실행한다.
   `Assets/Resources/DepressionDefense/`에 행동·엔딩·설정 에셋이 만들어지고, 그 뒤로는 인스펙터에서 수치를 조정할 수 있다.

## 조작
- 왼쪽 행동 버튼을 클릭하면 오늘 일정의 빈 칸에 들어간다. 버튼에 마우스를 올리면 설명이 나온다.
- 오른쪽 일정 칸을 클릭하면 그 칸이 비워진다.
- **하루 시작 ▶**을 누르면 하루가 진행된다.

## 구조
```
Assets/Scripts
├─ Core/     StatType, StatBlock(스탯 보관·제한), Josa(을/를 처리)
├─ Data/     ActionData, EndingData, GameConfig (ScriptableObject), DefaultContent(기본값)
├─ Systems/  GameManager(흐름), GameState(진행 상황), ActionResolver(규칙), GameDatabase(로딩)
├─ UI/       UIFactory(임시 도형 생성), GameUI(메인 화면)
└─ Editor/   ContentAssetGenerator(기본 에셋 생성 메뉴), SceneSetupMenu(씬 구성 메뉴)
```

한글 텍스트는 OS 폰트(맑은 고딕)를 동적으로 불러와 표시한다. 정식 아트를 적용할 때 TextMeshPro와 한글 폰트 에셋으로 바꿀 예정이다.

기획 내용은 `Docs/기획서.md`를 참고한다.
