# 세레니티 아일랜드 (Serenity Island)

> 낮에는 섬 주민과 대화하며 관계를 쌓고, 밤에는 120초 안에 섬의 비밀을 추적하는 **2.5D 비주얼 노벨 + 3D 1인칭 추리** 게임

> **이 저장소는 포트폴리오용 코드 공개본입니다.** 게임의 모든 C# 코드, 테스트, 셰이더, 에디터 툴을 담았습니다.
> 에셋스토어 리소스(모델·셰이더·사운드 등)는 라이선스 때문에 포함하지 않아, 이 저장소만으로는 Unity에서 실행되지 않습니다.
> 플레이 모습은 아래 영상과 [TA 작업 정리](Docs/TA-Portfolio.md)에서 볼 수 있습니다.

## ▶ 플레이

| | |
|---|---|
| **영상** | [전체 플레이 영상 (약 7분, 720p)](Media/serenity-play.mp4) — 낮 대화 → 밤 탐색 → 엔딩 · 갤러리 |
| **다운로드 (Windows)** | [Releases](../../releases/latest) 에서 `SerenityIsland-Windows.zip`을 받아 압축을 풀고 `Serenity Island` 폴더의 `Serenity Island.exe` 실행 |

**조작법**
- **낮 (대화):** 클릭으로 대사 넘기기, 선택지 클릭
- **밤 (탐색):** 방향키 / WASD로 둘러보기 · 가구 클릭으로 확대 · 확대한 상태에서 아이템 클릭 · **우클릭으로 뒤로**
- **아이템 획득:** 마우스로 끌어서 돌려보기 → 예 / 아니오
- **태블릿:** 화면의 태블릿 버튼 → 메모 탭에서 아이템 보기 · 버리기 · 합치기
- 밤 탐색은 **120초 제한**입니다. 체크포인트 책을 클릭하면 하루가 끝납니다.

[![플레이 영상 보기](Media/play-thumb.jpg)](Media/serenity-play.mp4)

| 항목 | 내용 |
|---|---|
| 장르 | 비주얼 노벨 + 1인칭 추리 탐색 |
| 엔진 | Unity 6 (6000.3.10f1), URP 17.3 |
| 플랫폼 | Windows |
| 형태 | 팀 프로젝트 <!-- TODO: 인원, 기간 --> |
| 담당 | **프로그래밍 전체** (게임 코드 · 테스트 · 에디터 툴) · **TA** (연출 · 이펙트 · 셰이더 · 최적화) |

---

## 게임 흐름

```mermaid
flowchart LR
    Title --> Day["낮 · VN<br/>대화 / 선택지 / 호감도"]
    Day --> Pill{"영양제를 먹을까?"}
    Pill -- "예 (바로 잠듦)" --> Result["하루 결과"]
    Pill -- "아니오" --> Night["밤 · DG<br/>120초 1인칭 탐색"]
    Night -- "체크포인트 책" --> Result
    Night -- "시간 초과" --> Ending
    Night -- "배 수리 도구로 배 고치기" --> Ending
    Result -- "자동 저장" --> Day
    Result -- "Day 3 / 호감도 조건" --> Ending
    Ending --> Gallery["타이틀 · 엔딩 갤러리"]
```

- **낮 (VN 씬):** 캐릭터와 대화하고 선택지를 고릅니다. 선택에 따라 호감도가 오르내리고, 캐릭터가 표정·애니메이션·파티클로 반응합니다.
- **밤 (DG 씬):** 방(Room) / 해변(Beach) / 하우스(Hause)를 1인칭으로 조사합니다. 가구를 클릭해 확대하고, 아이템을 집어 화면 가운데에서 돌려본 뒤 가져갑니다. 태블릿 UI(지도·멤버·메모)는 별도 씬을 Additive로 불러옵니다.
- **메모 탭:** 모은 아이템을 보고, 버리고, **합칠** 수 있습니다. 쪽지 4장 → 완성된 쪽지, 판자 2개 + 알 수 없는 부품 + 나침반 → 배 수리 도구.
- **3일 구성**이며, 호감도·탐색 여부·쪽지·배 수리 도구에 따라 **11개의 엔딩**으로 갈립니다. 본 엔딩은 타이틀의 갤러리에서 다시 볼 수 있고, 하루가 끝날 때마다 자동 저장되어 최근 4개 중 골라 이어할 수 있습니다.

### 엔딩 분기

| # | 엔딩 | 조건 | 판정 시점 |
|---|---|---|---|
| 1 | VN만 진행 | Day 3 종료, 밤 탐색 없음, 쪽지 0개 | Day 3 VN 종료 |
| 2 | 쪽지 완성 | Day 3 종료 시 쪽지 4개 | Day 3 VN 종료 / DG 체크포인트 |
| 3 | 시간 초과 | 밤 탐색 120초 초과 | DG 타이머 |
| 4 | 호감도 Bad | 호감도 0 이하 | 매일 VN 종료 |
| 5 | 호감도 Good | 호감도 최대(10) 도달 | 매일 VN 종료 |
| 6 | 쪽지 미완성 | Day 3 종료, 탐색했지만 쪽지 4개 미만 | Day 3 VN 종료 / DG 체크포인트 |
| 7 | 영원한 항해 | 배를 고침 + 쪽지 미완성 | 해변의 배 클릭 |
| 8 | 평화롭지 않은 세레니티 | 배를 고침 + 쪽지 4개 | 해변의 배 클릭 |
| 9 | 호감도 + 쪽지 | 호감도 최대 + 쪽지 4개 | 매일 VN 종료 |
| 10 | 호감도 + 배 | 호감도 최대 + 배 수리 도구 | 매일 VN 종료 / 배 클릭 |
| 11 | 호감도 + 쪽지 + 배 | 호감도 최대 + 쪽지 4개 + 배 수리 도구 | 매일 VN 종료 / 배 클릭 |

판정과 씬 전환은 모두 [`EndingManager`](Assets/Scripts/Core/EndingManager.cs) 한 곳에서 처리합니다.

---

## 주요 시스템

| 시스템 | 핵심 스크립트 | 설명 |
|---|---|---|
| 일차 진행 | [`StageManager`](Assets/Scripts/Core/StageManager.cs) | Day 관리, 하루 대사 시작, 결과창 → 다음 날 전환 |
| 대화 | [`DialogueManager`](Assets/Scripts/Dialogue/DialogueManager.cs), [`DialogueDatabase`](Assets/Scripts/Dialogue/DialogueDatabase.cs) | 타이핑 출력, 선택지 분기, 플레이어 이름 치환, 체크포인트(영양제) 선택 |
| 호감도 | [`AffectionManager`](Assets/Scripts/AffectionSystem/AffectionManager.cs), [`CharacterData`](Assets/Scripts/AffectionSystem/CharacterData.cs) | 선택지 점수 반영, 하루 단위 변화량 집계, 결과창 연동 |
| 캐릭터 반응 | [`AffectionButtonEffect`](Assets/Scripts/Effects/AffectionButtonEffect.cs), [`CharacterExpressionController`](Assets/Scripts/AffectionSystem/CharacterExpressionController.cs) | 점수에 따라 Animator 트리거(Happy/Bad/None) + 얼굴 블렌드셰이프(happy/bad/none) + 파티클 + 효과음 |
| 밤 탐색 | [`InspectCameraController`](Assets/Scripts/Investigation/InspectCameraController.cs), [`FurnitureTarget`](Assets/Scripts/Investigation/FurnitureTarget.cs) | 레이어 기반 레이캐스트로 가구 확대 → 아이템 클릭, 시야 각도 제한 |
| 타이머 | [`GameTimer`](Assets/Scripts/Core/GameTimer.cs) | 120초 제한, 20초 경고(비네트·심장 소리), 시간 초과 연출 후 엔딩 |
| 인벤토리 | [`InventorySystem`](Assets/Scripts/InventorySystem/Runtime/InventorySystem.cs), [`ItemPickupPopup`](Assets/Scripts/InventorySystem/Runtime/ItemPickupPopup.cs) | 획득 기록, 쪽지 수 집계, 획득 후 한 줄 혼잣말 |
| 아이템 획득 연출 | [`ItemShowcase`](Assets/Scripts/InventorySystem/Runtime/ItemShowcase.cs), [`ItemShowcaseStage`](Assets/Scripts/InventorySystem/Runtime/ItemShowcaseStage.cs) | 3D 아이템이 화면 가운데로 떠올라 드래그로 회전. URP 카메라 스태킹, 크기 정규화, 씬 조명에 맞춘 밝기 보정 |
| 메모 탭 | [`InventoryPanelUI`](Assets/Scripts/InventorySystem/Runtime/InventoryPanelUI.cs), [`CombineRecipes`](Assets/Scripts/InventorySystem/Data/CombineRecipes.cs) | 아이템 보기 · 버리기 · 합치기, 수집 진행도("모은 쪽지 2 / 4"), 긴 설명 스크롤 |
| 배 수리 | [`ShipRepairPrompt`](Assets/Scripts/Investigation/ShipRepairPrompt.cs) | 배 수리 도구를 가진 채 배를 클릭하면 질문 → 엔딩 7·8·10·11 |
| 엔딩 | [`EndingManager`](Assets/Scripts/Core/EndingManager.cs) | 11개 엔딩 판정, 비동기 씬 로드 |
| 저장 / 이어하기 | [`SaveSystem`](Assets/Scripts/Core/SaveSystem.cs), [`LoadPanelUI`](Assets/Scripts/UI/LoadPanelUI.cs) | 결과창에서 자동 저장, 최근 4개 보관, 골라서 다음 날부터 이어하기 |
| 엔딩 갤러리 | [`EndingRecords`](Assets/Scripts/Core/EndingRecords.cs), [`GalleryPanelUI`](Assets/Scripts/UI/GalleryPanelUI.cs) | 본 엔딩 기록(회차와 무관하게 유지), 타이틀에서 카드로 다시 보기 |
| 연출 | [`SleepEffect`](Assets/Scripts/Effects/SleepEffect.cs), [`PillPickupMotion`](Assets/Scripts/Effects/PillPickupMotion.cs) | 잠들 때 눈 깜빡임 + 초점 흐림(DoF), UI 위에 3D 파티클을 올린 알약 획득 모션 |
| 회차 초기화 | [`GameSession`](Assets/Scripts/Core/GameSession.cs) | 새 게임 시작 시 모든 매니저 상태를 한 번에 초기화 |

연출 · 이펙트 · 셰이더 작업은 [TA 작업 정리](Docs/TA-Portfolio.md)에 문제 → 해결 → 기술 포인트 순서로 자세히 적었습니다.

---

## 코드 품질 개선 작업

팀 프로젝트를 마친 뒤 포트폴리오용으로 구조를 정리하고 버그를 수정했습니다. (작업 기록은 원본 비공개 저장소에 작업 단위별 커밋으로 남겨 두었습니다.)

### 안전망: 스모크 테스트
리팩터링으로 씬 연결이 끊기는 것을 막기 위해, 먼저 PlayMode 테스트를 만들었습니다. ([`SceneSmokeTests`](Assets/Tests/PlayMode/SceneSmokeTests.cs))

- 빌드에 포함된 씬 7개를 하나씩 로드하고 다음을 검사합니다.
  - Error 로그나 예외가 없는지
  - **Missing Script**(연결이 끊긴 컴포넌트)가 없는지
  - **Button / Toggle / Slider 이벤트**의 대상 오브젝트와 메서드가 실제로 있는지 (리플렉션으로 확인)
- 실행: 유니티를 닫은 상태에서 `powershell -ExecutionPolicy Bypass -File Tools\run-smoke-tests.ps1`
- 이 테스트로 이미 끊겨 있던 OnClick 연결(존재하지 않는 메서드 호출)을 찾아 고쳤습니다.

### 구조 개선
- **역할에 맞는 이름과 폴더:** 역할이 드러나지 않던 스크립트 10개의 이름을 바꿨습니다. (예: `StageClear` → `CheckpointBookTrigger`, `PopupManager` → `ItemPickupPopup`) 이름을 바꿀 때 씬·프리팹 연결이 유지되도록 `.meta`(GUID)도 함께 옮겼습니다.
- **중복 로직 일원화:** 엔딩 판정이 여러 곳에 흩어져 있던 것을 `EndingManager`로, 회차 초기화를 `GameSession.ResetAll()`로, 패널 열기를 `PanelSpawner`로 모았습니다.
- **사용하지 않는 코드 제거:** 어디에도 연결되지 않은 스크립트와 메서드를 정리했습니다.

### 버그 수정
| 증상 | 원인 | 수정 |
|---|---|---|
| 하루 대사가 두 번 시작됨 | `StageManager`와 이름 입력창이 각자 대사를 시작 | 대사 시작을 `StageManager` 한 곳으로 |
| Day 3 밤 탐색 후 엔딩이 안 나오고 Day 4로 넘어감 | DG 체크포인트에서 엔딩 판정 함수를 아무도 호출하지 않음 | 체크포인트 "예"에서 최종 엔딩 판정 |
| 에디터에서 VN부터 플레이하면 엔딩이 전혀 안 나옴 | `EndingManager`가 Title 씬에만 있음 | 없으면 자동 생성 (`RuntimeInitializeOnLoadMethod`) |
| 플레이할 때마다 호감도가 이전 값(0 등)에서 시작 | 호감도를 ScriptableObject 에셋에 직접 저장 → 에디터에서 값이 남음 | 시작값만 에셋에 저장하고 현재값은 런타임 전용 필드로 분리 |
| 선택지 표정이 점수와 무관하게 버튼 위치로 결정됨 | 버튼마다 Animator 트리거가 고정 연결됨 | 점수 기반 반응으로 교체 |
| 표정 파티클이 중간에 끊김 | 클릭 직후 꺼지는 선택지 패널에서 코루틴 실행 | 항상 켜져 있는 오브젝트로 이동 |
| 가구를 확대하지 않아도 멀리서 아이템 획득 가능 | `OnMouseDown`과 카메라 레이캐스트가 이중으로 처리 | 클릭 처리를 카메라 한 곳으로 |
| 예/아니오를 눌렀는데 두 버튼 모두 선택 이미지로 남음 | 이전에 선택된 버튼의 선택 상태가 그대로 남음 | [`ExclusiveButtonGroup`](Assets/Scripts/UI/ExclusiveButtonGroup.cs)로 누른 버튼만 선택, 열릴 때 초기화 |
| 이어하기 후 불러오기 창이 다음 씬에 계속 떠 있음 | 패널이 씬 전환에도 남는 페이드 캔버스(DontDestroyOnLoad)에 붙음 | [`PanelSpawner`](Assets/Scripts/UI/PanelSpawner.cs)가 현재 씬의 캔버스를 고르도록 |
| 해변에서 아이템이 너무 밝게 보임 | 카메라 손전등만 어둡게 하고 햇빛 · 강한 포인트 라이트는 그대로 | 원래 자리 대비 받는 빛을 추정해 아이템 색만 보정 (MaterialPropertyBlock) |
| 아이템이 확대될 때 순간 엄청 커졌다가 가운데로 감 | 피벗이 모델과 떨어진 아이템을 피벗 기준으로 이동 | 모델의 보이는 중심을 기준으로 이동 |
| 합치기 결과 팝업이 아이템 슬롯 뒤에 깔림 | 슬롯 하위 Canvas의 정렬 순서가 껐다 켤 때 바뀜 | 열 때마다 순서를 다시 지정 |
| 전체화면 → 창모드로 돌아가지 않음 | 두 토글이 연동되지 않아, 창모드를 누르면 '꺼짐'으로만 바뀜 | [`ScreenModeToggle`](Assets/Scripts/UI/ScreenModeToggle.cs)에서 항상 하나만 켜지도록 |

### 신규 연출
- **아이템 획득:** 3D 아이템이 화면 가운데로 떠올라 둥실거리고, 드래그로 돌려본 뒤 가져가거나 제자리로 돌려놓습니다.
- **잠드는 연출:** 눈꺼풀이 무겁게 깜빡이는 동안 URP Depth of Field Volume의 weight를 같은 곡선으로 올려 초점이 흐려집니다.
- **알약 획득 모션:** Screen Space Overlay UI 위에 3D 파티클을 보여주려고, 전용 카메라로 RenderTexture에 찍어 UI 안에 넣었습니다.
- **체크포인트 외곽선:** 밤을 끝내는 침대가 어두운 방에서 잘 안 보여서, 직접 만든 URP 셰이더 [`Serenity/GlowOutline`](Assets/Resources/SerenityGlowOutline.shader)로 숨 쉬듯 빛나는 외곽선을 넣었습니다. 메쉬를 부드러운 법선(UV3에 저장) 방향으로 부풀린 Inverted Hull이며, 카메라 거리에 비례해 두께를 맞춰 화면에서 일정하게 보입니다. ([`CheckpointOutline`](Assets/Scripts/Effects/CheckpointOutline.cs))
- **캐릭터 표정:** 팀원이 제작한 얼굴 모퍼(블렌드셰이프)를 연결했습니다. 선택지 결과에 따라 표정이 부드럽게 바뀌었다가 돌아옵니다. 교체 전에 새 메쉬와 기존 메쉬의 바인드포즈·바운드가 일치하는지 검증했습니다.

### 테스트
- 스모크 테스트 외에 기능 테스트를 추가했습니다: 합치기 흐름, 저장 · 이어하기, 엔딩 갤러리, 대사의 플레이어 이름 · 조사 치환.
- 테스트 어셈블리가 게임 코드를 직접 참조하지 않는 구조라, 리플렉션으로 타입과 필드를 찾아 검증합니다.

### 에셋 정리
- 빌드 씬에서 시작해 GUID 참조를 따라가는 방식으로, 실제로 쓰지 않는 에셋을 찾아 정리했습니다.
  - `Resources` 폴더의 미사용 모델·텍스처 약 26MB (Resources 폴더는 사용 여부와 상관없이 항상 빌드에 포함됨)
  - 미사용 스프라이트 196개, 약 131MB
- 작업 날짜별로 흩어져 있던 스프라이트 폴더를 화면 단위로 재구성했습니다. (`AssetDatabase.MoveAsset`으로 이동해 모든 참조 유지)

### 빌드 용량
Windows 빌드의 Build Report로 에셋별 용량을 확인하고 줄였습니다.

| 항목 | 변경 전 | 변경 후 |
|---|---|---|
| **Windows 빌드 전체** | **534.9MB** | **516.7MB** (−18.2MB) |
| `waves.wav` (배경 파도 소리) | 15.8MB | 5.3MB |

- `waves.wav`: 긴 반복 배경음인데 "로드 시 전체 압축 해제 + 품질 100%"로 되어 있어, **Streaming + Vorbis 50%**로 변경했습니다. 빌드 용량과 함께 실행 중 메모리 사용도 줄었습니다.
- 모델·사운드·텍스처·영상을 `Resources` 밖으로 옮겨, 씬에서 실제로 참조하는 에셋만 빌드에 들어가게 했습니다. `Resources`에는 코드에서 불러오는 데이터(캐릭터, 선택지)만 남겼습니다.
- `Resources.LoadAll("")`(Resources 전체 로드)을 필요한 폴더만 읽도록 수정했습니다.
- 남은 큰 항목은 UI 텍스처(PNG 약 260MB), 인트로 영상(47MB), 한글 폰트 아틀라스(17MB)입니다. 텍스처 압축 설정과 폰트 아틀라스 크기 조정이 다음 개선 후보입니다.

---

## 저장소 구조

```
Assets/
├─ Scripts/           게임 코드 전체 (C#)
│  ├─ Core/           진행·엔딩·타이머·세이브·세션 등 게임 전체 흐름
│  ├─ Dialogue/       대화 출력, 대사 데이터, 캐릭터 연출
│  ├─ AffectionSystem/ 호감도, 선택지, 표정
│  ├─ Investigation/  밤 탐색 카메라, 가구, 체크포인트, 배 수리
│  ├─ InventorySystem/ 아이템 데이터·획득 연출(Showcase)·합치기
│  ├─ Effects/        수면·알약 연출 등
│  ├─ Tablet/ Map/ Result/ Sound/ UI/
├─ MyFX/              이펙트 빌더 에디터 툴, Shader Graph 불꽃
├─ Shaders/           UI용 RenderTexture 합성 셰이더
├─ Resources/         체크포인트 발광 외곽선 셰이더
└─ Tests/PlayMode/    스모크 테스트 + 기능 테스트
Tools/                테스트 실행 스크립트
Docs/                 TA 작업 정리
```

## 포함하지 않은 것
- 에셋스토어 리소스: 툰 셰이더(Toon Shaders Pro), 배경 에셋, VFX 팩, DOTween 등
- 씬·프리팹·모델·사운드·이미지 등 리소스 파일 (코드와 셰이더만 공개)

원본 Unity 프로젝트는 비공개 저장소로 관리합니다. 플레이는 위의 [Releases](../../releases/latest) 빌드로 할 수 있습니다.

## 사용 기술
- Unity 6, URP, C#
- DOTween (UI 애니메이션), TextMeshPro, Timeline, Video
- Unity Test Framework (PlayMode)
