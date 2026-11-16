# Test에 Stage2 통합 · 2026-11-15

**후속 판정 수정:** 이후 사용자 확인에 따라 Test의 Stage1·2·3은 세 주문 **모두 정확하게 성공해야** 클리어한다. 실패가 하나라도 있으면 세 건 정산 후 실패·재도전이며 성공 엔딩과 해금은 실행하지 않는다. 아래 ‘3건 정산만으로 클리어’는 최초 병합 당시 기록이다. 현재 연결 계약은 [BackendA-Integration.md](BackendA-Integration.md)의 ‘세 주문 모두 정확해야 클리어’를 따른다.

기준은 `Test`의 `04b14e9`, 학교 원본은 `stage2`의 `286336e`다. 사용자는 Test를 최신으로 받은 뒤 학교만 가져오고 튜토리얼·Stage1·Stage3은 Test에 있는 구현을 유지하도록 요청했다.

## 포함한 학교 동작

- 일반 주문은 음식·전체 재료·배달/결제 그림을 표시하고 교환학생 주문은 서툰 한국어 원문을 표시한다. 해당 주문은 기존 교환학생 원화로 연결한다.
- 학교 포장은 월드 입력만 잠그며 시간과 조리는 진행한다. C로 즉시 숨기/나오기, F로 문 앞 1인칭에 진입한다.
- 배달 방식 → 노크 O/X → 봉투 → 전달 확인 순서를 사용한다. 학교 행동 버튼 5종은 튜토리얼 원화 기반의 일반/강조/눌림 상태를 사용한다.
- 문 앞 내려놓기, 학생의 봉투 수령/현금 결제, 결과 요약/상세와 기존 감액을 유지한다. 경고는 거리 ÷ 속도 기준 노랑 7초/빨강 5초다. 순찰 방향 추첨은 5~8초다.

## 사용자에게 확인한 차이

학교의 30,000원 자동 엔딩 대신 **Test의 주문 3건 정산 → 클리어 확인 → 학교 엔딩**을 사용한다. 수익이 낮아도 세 건 정산으로 통과하며 실제 감액과 지갑 정산은 유지한다. 마지막 봉투·학생 연출을 끝낸 후 클리어 확인창을 열고, 연출 도중 확인/중복 정산을 거절한다. 화면의 목표 안내도 3건으로 맞춘다.

## 다른 스테이지 보존

`Stage1OrderBoard`는 학교에서만 `SchoolOrderBoard`에 표시를 위임한다. 비학교 주문창의 Test 코드와 레이아웃은 유지한다. `DeliveryFirstPersonSchool` 부분 클래스에 원본 학교의 문·손·봉투 코루틴을 분리하고, 공용 Stage1 메서드는 학교 옵션일 때만 이 경로로 전달한다. Stage1 주민 손/봉투 연출과 Stage3 현관·도둑 기능은 Test 구현을 사용한다.

공용 결과창도 학교에서만 학교 요약·상세 배치를 사용한다. 공용 에셋 팩에는 학교 버튼 참조만 추가하며 기존 버튼 참조는 유지한다. 주방·상점의 새 기구, 튜토리얼 안내, Stage1/Stage3 오프닝·엔딩, 선택 지도, 프로젝트 설정은 Test 원본을 유지한다.

변경 씬은 `Assets/Scenes/Stage2_Delivery.unity` 하나다. 보호 대상 경로 비교 결과는 로컬 `UserSettings/TestStage2Merge/preservation-audit.json`에 기록한다. 검증은 별도 Unity 복사본에서 기존 게임 화면과 `Assets/Tests/BackendA` 테스트를 사용하고 사용자의 진행 저장값을 직접 변경하지 않는다.

## 검증 결과

학교 현금/놓기 전달, 감액, 포장 시간, 숨기/발각/재도전, 주문 생성, 경고등, 마지막 수령 연출 후 3건 클리어 확인·엔딩·선택 화면 자동 복귀·저장 등과 Test 주민 손/봉투 연출·Stage3 문 원화·상점 기구를 포함한 검사 15개가 통과했다.

선택한 기존 검사 중 아래 3개는 병합본과 원본 Test `04b14e9`에서 동일한 위치로 실패했다. 해당 다른 스테이지의 동작이나 검사는 이번 학교 병합에서 변경하지 않았다.

- `Stage1VideoFormatTests.RequestsKeyboardCancelAndThreeDeliveryMethods`: `SpecialRequest` 오브젝트 기대값, 171행.
- `Stage3RightDeliveryTests.NormalAllThreeRightDoorsAcceptFAndRealBags`: 초기 상태 대기 시간 초과, 23행.
- `TutorialDeliveryRetryTests.ExactFoodWrongDeliveryRetriesAtMapThenCompletesWithoutCooking`: 주문 읽음 기대값, 105행.

로컬 상세 결과는 `UserSettings/TestStage2Merge/verification-summary.json` 및 각 Unity XML에 있다. 컴파일 오류와 Git 공백 오류는 없다.
