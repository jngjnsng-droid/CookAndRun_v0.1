# 4스테이지 엔딩 — Test 통합

본편 흐름은 **배달 3건 모두 정확히 완료 + 비서 포획 → 공원/대표실 엔딩 → 기존 결산 → 확인 버튼 → 스테이지 선택**이다. 기존 `GameSession.TryFinishEarly` 성공 판정을 유지한다. 포획만 했거나 세 건 배달 후 아직 미포획이면 엔딩을 시작하지 않는다. 실패는 기존 실패/재도전 경로, 배달 연습은 기존 결산 경로를 유지한다.

`PrepareStageClear`는 4번 본편 성공 시 `IsStage4EndingPending`을 예약한다. 이때 `IsStageClearPending`은 false이며 결산을 숨긴다. 엔딩 정상 종료 또는 Space 스킵의 암전 중 `CompleteStage4Ending(token)`이 결산을 열고 `ChapterEnded`와 해금을 한 번 확정한다. 오래된 토큰·중복 완료는 false다. 이미 정산한 보상은 추가 지급하지 않는다.

공원은 Test의 `Assets/Sprites/Stage4/Delivery/park_delivery.png`를 재사용하며 중앙 분수와 벤치가 보이는 앞쪽 산책로에서 대화한다. 대표실은 통유리 도시 전망과 오른쪽 붉은 러그 배경이다. `Assets/Sprites/Stage4/ending`의 배달복 주인공 8컷, 최초 묶인 비서 8컷, 대표·의자·책상 통합 6컷을 사용한다. 대표는 끝까지 앉아 있으며 별도 가구를 추가하지 않는다. 휴대폰 4~5번과 5번 사회자 소개는 재생하지 않는다.

튜토리얼 하단 대사창에서 배달복 셰프, 비서, 라이벌 대표의 초상화와 이름을 표시한다. 대사는 자동으로 진행되고 Space를 1.5초 길게 눌러 스킵할 수 있다. 시간·게임 조작을 잠그고 정상 종료/스킵/취소 후 기존 카메라·Canvas·음향 상태를 복구한다. 스프라이트 시트는 고정 PPU/Point 필터와 발 또는 가구 하단 피벗으로 분할한다.

## 에디터 메뉴

- `CookAndRun > 플레이 > 4 공원`: Test의 실제 스테이지 진입 흐름.
- `CookAndRun > 연출 미리보기 > 4 공원 > 엔딩`: 공원부터 대표실, 결산까지 재생. 테스트용 세 건 성공/포획 상태를 메모리에만 구성하고 저장/해금을 기록하지 않는다.
- `CookAndRun > 개발 도구 > 4 공원 > 엔딩 에셋 연결`: 기존 설정과 원본 PNG 연결. 씬·프리팹은 저장하지 않는다.

`Resources/Stage4EndingSettings`에서 배치·고정 크기·페이드 시간을 조절한다. 기존 Test 한글 메뉴와 플레이/미리보기 분리, 원래 씬 복구 규칙을 유지한다.

## 변경 범위

- `Stage4Ending.cs`, `Stage4EndingSettings.cs`, `Stage4EndingSetup.cs`, 설정 에셋과 엔딩 원본 PNG/분할 메타 추가.
- `GameFlowController.cs`, `GameplayLoadingBridge.cs`, `SceneTransition.cs`: 엔딩 예약/완료와 결산 연결.
- `StageCutscenePreview.cs`: 기존 공원 결산 프리뷰를 엔딩 프리뷰로 변경.
- `Stage4EndingTests`, `LaterStageClearTests`, `Stage4RivalEventsTests`, `StageCutscenePreviewTests`: 정상 재생/스킵, 실제 성공 조건, 포획 순서, 결산 및 프리뷰 저장 격리 검증.

기존 Test 씬과 게임 규칙, 다른 스테이지 구현은 덮어쓰지 않았다.

## 검증 결과

Unity 6000.0.65f1 별도 Test 체크아웃에서 대상 8개 테스트가 최종 통과했다.

- 전체 엔딩 재생·원본 시트·스킵/중복 완료 방지 3개.
- 본편 세 건 배달 후 포획 → 엔딩 → 결산 → 확인/해금 1개.
- 기존 1~5 엔딩 프리뷰 및 오프닝/튜토리얼 프리뷰 저장 격리 3개.
- 실제 공원 배달 UI의 오배달, 배달 후 포획, 포획 후 마지막 배달 시나리오 1개.

초기 통합 실행은 7개 통과, 공원 UI 테스트 1개 실패였다. 해당 테스트가 결과 페이드 중 확인 버튼을 직접 호출한 원인을 수정하고 재실행하여 통과했다. `Stage4EndingValidation/InitialIntegrationTests.xml`과 `ParkDeliveryTests.xml`에 원본 결과를 보존한다. `Park.png`, `Office.png`, `Settlement.png`는 실제 재생 렌더 캡처다.
