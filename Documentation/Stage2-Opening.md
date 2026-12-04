# 2스테이지 오프닝 연결

## 실행과 범위

- 해금된 선택 화면의 2번 버튼 → A `TrySelectStage(2)` → 학교 설정이 있는 `Stage2_Start`의 공유 Run/HUD → Kitchen → `Stage2Opening` 자동 설치.
- 에디터에서 기존 `Stage2_Start`를 직접 Play해도 같은 준비 경로로 진입한다. 이전 엔딩 오브젝트는 필요 없다. 기존 씬과 프리팹은 재저장하지 않는다.
- 2번 세션은 `ProgressionSettings.BuildRules()`의 챕터 2를 사용한다. 학교 작업에서 확정한 180초/목표 30,000원과 주문당 10,000원을 유지한다.
- 실제 첫 주문은 컷신 종료/스킵 후 학교 주문 세 건 한 묶음만 생성한다. 일반 문장 2건/서툰 한국어 1건과 다양한 음식·수량, 노크 후/노크 없이 문 앞 배달을 유지한다. 상세 규칙은 [Stage2-School.md](Stage2-School.md)를 따른다.

## 연출

1. 검정 로딩 아래 기존 주방과 인물을 준비한 뒤 0.6초 페이드인.
2. 1~2번 수면 프레임을 1.5초 반복.
3. 기존 주문 알림음 한 번 → 3~4번을 0.16/0.22초로 빠르게 재생.
4. 5~6번 후 눈 비비는 자세에서 “아이쿠…” 1.6초.
5. 7~8번 후 뒷머리 긁는 자세에서 “가게에서 깜빡 잠들어버렸네…” 2.8초.
6. 9~12번 후 “오늘은 뭔가 특별한 주문이 들어올 것만 같은 느낌이 드는 걸?” 4.5초.
7. 마지막 자세 0.5초 → 기존 카메라로 1.2초 복귀 → 플레이어 기본 자세로 0.35초 교차 페이드.
8. 제공 `STAGE 2 특별한 주문` 배너를 1번과 같은 크기/위치에서 3초 표시, 1초 페이드 아웃.
9. A 완료 이벤트에서 B 첫 주문 준비 → 입력·타이머 복구. 기존 주문 버튼 강조/영수증을 사용한다. 기상 때 알린 첫 묶음에는 HUD 알림음을 다시 재생하지 않는다.

대사는 튜토리얼 하단 대사창과 공용 한글 폰트를 사용하며, 기상·머쓱함·기대에 맞는 초상화를 자동으로 표시한다. Space를 1.5초 길게 눌러 스킵하면 남은 연출을 정리하고 같은 완료 경로를 한 번만 실행한다. 모든 연출은 unscaledDeltaTime으로 진행하며, 오프닝 중 timeScale은 0이다.

## Inspector와 자동 연결

`Assets/Resources/Stage2OpeningSettings.asset`에 12프레임, 배너, 기존 말풍선, 폰트, `22-order-arrived` 알림음을 연결했다. 씬 수동 부착은 필요 없다.

- 프레임 시간: `frameSeconds`, 수면: `sleepSeconds / sleepFrameSeconds`.
- 대사/유지 시간: `wakeLine / embarrassedLine / expectationLine` 및 대응 `*DialogueSeconds`.
- 전환: `fadeSeconds / returnCameraSeconds / actorBlendSeconds / bannerHoldSeconds / bannerFadeSeconds`.
- 구도/크기: `cameraPadding / referenceHeightPixels / characterScale`, 배너: `bannerSize / bannerPosition`.
- `notificationSound`는 None이어도 진행한다. `allowSpaceSkip`로 스킵을 설정한다.
- 참조 재연결은 `CookAndRun > Stage 2 > Connect Opening Assets`. 기존 시간/대사/선택 효과음 설정은 유지한다.

## 원본과 정렬

캐릭터 시트는 1448×1086, 4×3의 362px 셀이다. 실제 이미지를 확인해 좌상단부터 행 우선으로 12장을 연결했다. 모든 프레임은 100 PPU, 같은 X/Y 배율이며 각 셀을 화면에 꽉 채우는 크기 보정은 하지 않는다. 반투명 주변 노이즈를 제외한 원본 몸체 접지선(y=309/318/315/316 등)과 자세별 몸체 중심을 Pivot으로 사용해 바닥 높이를 맞춘다. 원본 RGBA 픽셀은 수정하지 않았다.

배너는 2172×724 원본의 실제 배너 영역 (Unity 좌하단 기준 58,122,2056,505)을 사용한다. Point/None/Mipmap 끔/NPOT 보존/최대 4096으로 원본 해상도를 유지한다.

## 검증

`Assets/Tests/BackendA/Editor/Stage2OpeningTests.cs`에서 에셋 설정, 선택 진입, 직접 진입, 전체 대사/배너 재생, timeScale=0 진행, 입력/시계 잠금, 스킵/재진입, 이전 토큰 거부, 첫 주문 단일 생성과 카메라/플레이어 복원을 검사한다. 결과와 실제 렌더 캡처는 `Documentation/Stage2OpeningValidation`에 보관한다.

Unity 6000.0.65f1 별도 복사본에서 2번 전용 테스트 **4/4 통과**. 실제 렌더 캡처에서 눈 비빔·머쓱함·기대 대사, 배너와 주문 준비 화면을 확인했다.

위 검증 수치는 병합 전 오프닝 브랜치 기록이다. 학교 통합 후 검증은 [StageOpEd-Merge.md](StageOpEd-Merge.md)를 따른다. 스피커 청취나 수동 전체 플레이를 자동 검증으로 대신했다고 보지 않는다.

## 변경 파일

- 연출: `Assets/Codes/Opening/Stage2Opening.cs`, `Stage2OpeningSettings.cs` 신규; `KitchenOpening.cs`는 튜토리얼 연출 중복 방지 조건만 추가.
- 에셋 연결: `Assets/Codes/Editor/Stage2OpeningSetup.cs`, `Assets/Resources/Stage2OpeningSettings.asset`, 제공된 `Assets/Sprites/Stage2/Cinematics` 두 PNG의 임포트 메타.
- A: `Assets/Codes/BackendA/Core/GameSession.cs`, `Assets/Codes/BackendA/Runtime/GameFlowController.cs`, `GameplayLoadingBridge.cs` — 기존 규칙으로 챕터 2 준비, 잠금/완료/토큰 검증.
- B: `Assets/Codes/BackendB/Runtime/Stage1Entry.cs`, `Stage1Run.cs`, `Stage1HUD.cs` — 공통 준비 경로, 첫 주문 이벤트, 실제 챕터 번호 정산, 첫 알림음 중복 방지.
- 테스트: `Assets/Tests/BackendA/Editor/Stage2OpeningTests.cs` 신규; `Stage1OpeningTests.cs`와 `StageSelectionTests.cs`의 2번 진입 기대 목적지를 주방으로 갱신. 선택 회귀 테스트는 처음부터 시작 검증 뒤 삭제된 해금 프로필을 재방문 검사용으로 다시 준비한다.
- 문서: `Documentation/BackendA-Integration.md`, 이 문서, `Stage2OpeningValidation` 테스트 결과/캡처.

회귀 검사: 최초 14개 중 12개 통과(`RegressionInitial.xml`). 선택 재방문 테스트는 변경 전 코드에서도 같은 실패를 확인했다(`SelectionBaseline.xml`). 처음부터 시작이 해금 기록을 지운다는 현재 동작에 맞춰 테스트 프로필 준비와 2번 진입 기대 경로를 수정한 뒤 해당 테스트가 통과했다(`SelectionRegression.xml`). 따라서 최종 회귀 항목은 재실행 포함 13/14 통과이며, 남은 1개는 기존 1번 오프닝 테스트의 주문창 폭 기대값 276과 실제 820 불일치다. 이전 작업의 `Stage1EndingValidation/BaselineFailures.xml`에도 동일한 실패가 기록되어 있다. 이 작업에서 주문창 배치나 폭은 변경하지 않았다. `git diff --check` 통과.
