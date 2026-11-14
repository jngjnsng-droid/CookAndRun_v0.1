# 배달 결과와 학교 UI 정리 (2026-11-14)

## 적용 범위

- 튜토리얼·Stage1·Stage2의 공통 배달 결과를 요약/상세로 분리했다. 처음에는 음식 상태, 배달 조건 상태, 기본 보상, 적용 감액, 최종 정산액을 보여 준다. `상세 보기`에서 실제 재료·호출·전달·현금 결제 사유를 확인하고 `요약 보기`로 돌아온다. 긴 상세만 스크롤하며 다음 행동 버튼은 고정한다.
- 현금 오류만 있는 결과도 배달 조건 실패로 표시한다. 상세에는 현금 결제 항목을 별도로 표시한다. 정산은 이미 확정된 A 기록을 읽고, 화면 전환으로 재정산하거나 봉투를 다시 소비하지 않는다.
- Stage2의 배달 방법/노크 선택/현금 결제/포장 반 메모 버튼을 공용 크림색·금색 원화로 맞췄다. 행동 버튼은 제공된 참고 이미지처럼 왼쪽 숫자 키캡, 가운데 행동 이름, 오른쪽 기존 아이콘으로 배치한다.
- 문 앞 F/C 안내, 은신 패널, 수익 표시, 경고등에도 같은 원화를 사용한다. C 키캡은 기존 포장 안내에서 재사용하며 씬의 리소스 정리 후에도 유지된다. ‘학교 주문 준비하기’와 ‘학교에서 배달하기’ 설명창 두 개는 사용자 제공 사진의 기존 테두리·확인 버튼·그림 카드 배치를 유지한다.
- 학교 배경, 학생/선생님, 타이머, 발각 규칙, 주문 생성, 결제/감액 규칙은 그대로다. 후속 요청으로 학교 씬의 순찰 방향 추첨 간격만 5~8초로 조정했다. 기존 프리팹·PNG 원본은 수정하지 않았다.

## 연결

`TutorialDeliveryView.resultDetails`는 기존 버튼 참조를 그대로 사용한다. View의 클릭 리스너는 표시 상태만 전환한다. `ShowResult`/`ShowDeliveryOutcome`로 새 결과를 받으면 요약으로 돌아온다. 결과 확인 버튼은 기존 Controller 경로를 호출한다.

`DeliverySharedArtwork.Button`은 프론트가 생성한 버튼의 이미지·SpriteSwap·문구 스타일만 적용한다. 기존 클릭 리스너와 활성 상태를 유지한다. 학교 전용 연결은 기존 `SchoolGuideArt` 리소스에 있는 공용 원화 참조를 사용한다.

## 검증

사용자 프로젝트와 다른 productName의 `UserSettings/AudioValidation2` 복사본에서 다음 7개 게임 테스트가 통과했다. 실제 저장 프로필은 테스트 도우미가 백업·복구한다.

1. `DeliveryUiRefinementTests.DeliveryGuideReceiptMinimapAndResultsUseAvailableSpace`
2. `Stage2SchoolTests.CashStudentReceivesCorrectChangeAndCancellationKeepsBag`
3. `Stage2SchoolTests.CashStudentWrongChangeDeductsThirtyAndShowsAngryReaction`
4. `Stage2SchoolTests.SchoolDoorstepPlanCanCancelAndKnockChoiceControlsPenalty`
5. `Stage2SchoolTests.SchoolCookingBriefingAndPackingNotesPreserveActualFood`
6. `TutorialDeliveryRetryTests.ExactFoodWrongDeliveryRetriesAtMapThenCompletesWithoutCooking`
7. `TutorialDeliveryRetryTests.MainStageKeepsConsumptionSettlementAndHidesTutorialGuide`

요약/상세 전환 전후 재화·봉투 수·완료 주문 수 불변, 현금 오류 30% 감액, 버튼 클릭 도달, 금액의 ‘원’ 단위 잘림, C 키캡 리소스 유지, 튜토리얼 재도전, Stage1 정산 보존을 확인했다. 1280×720 및 960×540 결과/결제 화면을 캡처하여 제목·본문·상세 버튼·확인 버튼 간격을 확인했다.

로컬 검증 XML/로그는 `UserSettings/Stage2UiRefresh`, 실제 화면 캡처는 `UserSettings/AudioValidation2/UserSettings/Stage2Review/Captures`에 있다. 미디어 추출용 절차는 검증 복사본에서만 실행했으며 게임에 테스트용 화면을 추가하지 않았다.

후속 5~8초 조정은 순찰·일시정지·경고 계산·씬 설정 관련 5개 테스트가 통과했다(`patrol-5-8.xml`). 사진의 설명창을 복원한 뒤 조리 안내/포장 및 배달 선택 테스트 2개도 통과했으며(`restored-guides.xml`), 실제 두 설명창 캡처로 기존 테두리·버튼·그림 배치를 확인했다.

## 발표 영상

기존 75초 하이라이트의 UI를 수정된 게임 UI로 합성한다. 원본 플레이·배달 결과·보상·현금 입력값·자막 타임라인·오디오는 유지한다. 별도 재촬영 영상이 아니며 원본 파일도 보존한다. 영상 작업 파일과 합성 스크립트는 `UserSettings/Stage2UiRefresh`에 보관한다.

사용자의 2026-11-14 후속 요청으로 선생님 방향 추첨 간격을 5~8초로 조정하고, 이 UI 변경과 함께 `stage2` 브랜치에 반영한다.
