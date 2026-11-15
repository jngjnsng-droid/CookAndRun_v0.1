## 2026-11-15 stage2 독립 회귀 검증

- Test와 병합하지 않고 이 브랜치의 코드·에셋으로 별도 Unity 검증을 실행했다. 게임 코드, 씬, 시작·엔딩과 학생 애니메이션은 변경하지 않았다.
- 튜토리얼 재시도 검사는 현관 진입 뒤 실제 주문 버튼을 눌러 요청사항을 확인한다. 이 브랜치는 F만 눌렀을 때 주문서를 자동으로 열지 않으므로, 이전의 자동 열림 가정을 제거하고 읽음 기록과 재시도 보존을 확인한다.
- 점검 대상 21개가 통과했다. 튜토리얼 실패·재시도, 포장 시간, 숨기·발각·재도전, 놓기·노크 감액, 선결제·현금·거스름돈 감액, 경고등, 마지막 학생 수령 연출 이후 엔딩과 저장을 포함한다. 전체 저장소 테스트 실행은 아니다. 로컬 결과는 `UserSettings/TestStage2Merge/stage2-independent-clean.xml`과 `stage2-cash-final.xml`에 남긴다.

## 2026-11-15 학교 문 앞 키 안내

학교 문 앞 F 안내는 Stage1과 동일한 공용 `prompt.normal` 원화를 340×64 UI 크기로 사용한다. `C 숨기`도 동일한 340×64 크기로 맞추고 아래에 8px 간격으로 표시한다. C 키캡과 문구도 안내 크기에 맞춰 확대하며, 전체 안내를 위로 올려 캐릭터 머리를 가리지 않는다. 표시와 위치만 바뀌고 F 배달 상호작용·C 즉시 숨기/나오기·순찰·발각 규칙은 유지한다. `stage2`와 `Test`는 이 표시 변경만 각 브랜치에 따로 반영한다.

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

## 후속: 튜토리얼과 같은 학교 배달 과정

사용자 제공 `2026-11-14 22-24-27.mp4`와 “F부터 전체 과정” 답변을 기준으로, Stage2는 F를 누르면 닫힌 교실 문 앞 1인칭 화면에서 시작한다. 기존 방식 3개와 노크 O/X, 봉투를 선택하고 튜토리얼의 전달 확인창을 거친다. 확인창은 배달지·실제 봉투 내용·선택한 행동을 보여 주며, 직접 전달은 선결제/현금 구분도 한 줄로 표시한다. 다시 선택하거나 닫으면 봉투를 소비하지 않는다.

문 앞 놓기는 두 손으로 봉투를 내리고 접지한 다음 손을 놓고 거둔 뒤 시선을 복귀한다. 기존 튜토리얼 손·봉투 포즈를 재사용하며, 노크를 골라도 학생이 나오거나 문이 열리지 않는다. 선결제/현금 전달은 확인 후 기존 학생 등장·봉투 수령·결제 경로로 이어진다. 순찰·발각·시간 흐름·C 은신 및 기존 설명창 원화는 유지한다. F부터 복도가 가려지므로 접근 경고등은 선택/확인 단계부터 표시한다.

검증 복사본의 다음 게임 테스트 10개가 통과했다. 확인 취소와 뒤늦은 콜백의 무정산, 접지 후 봉투 위치 유지, 노크 유무 감액, 정상 현금/30% 감액, 등장 중 발각·시간 종료, 튜토리얼 재도전과 Stage1 회귀를 포함한다.

- `SchoolDoorstepPlanCanCancelAndKnockChoiceControlsPenalty`
- `SchoolReviewKeepsPatrolAndCanCancelBeforeDelivery`
- `CashStudentReceivesCorrectChangeAndCancellationKeepsBag`
- `CashStudentWrongChangeDeductsThirtyAndShowsAngryReaction`
- `DoorStudentWithoutKnockHasNoTapAndClosesAfterDeduction`
- `TeacherCanCatchDuringDoorOpeningBeforeAnySettlement`
- `DeadlineDuringDoorOpeningCannotReopenPayment`
- `ExactFoodWrongDeliveryRetriesAtMapThenCompletesWithoutCooking`
- `MainStageKeepsConsumptionSettlementAndHidesTutorialGuide`
- `DoorstepBagIsLargerBesideTheDoorAndPersistsInCorridor`

XML/로그는 `UserSettings/Stage2TutorialMatch`에 있다. 새 게임 화면에서 전달 확인·손 내려놓기·손 회수·결과 복귀를 캡처해 확인했다. 미디어 추출 절차는 게임 테스트 수에 포함하지 않는다.

발표용 수정본은 `UserSettings/Stage2TutorialMatch/CookAndRun_Stage2_Highlights_Tutorial_Delivery.mp4`다. 새 게임에서 캡처한 배달 과정과 마지막 배달 시도 화면을 기존 75초 영상에 합성하고 해당 자막을 수정했다. 기존 배달 성패·보상·마지막 시간 초과·오디오는 유지한다. 원본 녹화 자체가 새 기능으로 바뀐 것은 아니며, 원본 파일을 보존한다. 합성 스크립트·사용 프레임 기록도 같은 폴더에 둔다.

출력은 1920×1080, 30fps, 75.43초(2,263프레임)이며 전체 디코딩 검사를 통과했다. 오디오 스트림은 기존 UI 수정본과 SHA-256이 같다. 바탕 화면의 `스테이지2_발표용_하이라이트_75초_배달연출수정본.mp4`로 복사하고 파일 해시를 확인했다. 이번 후속 변경은 로컬 작업으로 두며 푸시하지 않는다.

## 후속 보정: 선택 순서와 튜토리얼 크기·배치

앞 수정본에서는 F부터 1인칭으로 전환했지만 방식/노크 메뉴와 가방을 함께 표시한 부분이 남아 있었다. 사용자 지적에 따라 F → 방식만 선택 → 노크 O/X만 선택 → 가방 → 전달 확인으로 화면을 완전히 분리했다. 방식/노크 단계의 봉투 선택과 가방 단계의 오래된 행동 선택 콜백은 거부한다. 확인창에서 다시 선택하면 방식/노크를 유지하고 가방으로 돌아간다. 실제 봉투 소비·정산 시점은 바꾸지 않는다.

학교 행동 버튼은 튜토리얼 공용 버튼의 RectTransform 위치·크기를 읽고 같은 메뉴 배치 함수를 쓴다. 가방·확인창·내용창의 학교 전용 배율과 오른쪽 고정 배치를 제거했다. 튜토리얼과 같은 공용 크기·배치 계산을 사용하고, 학교 주문창도 피해야 할 영역으로 등록해 제목이나 버튼이 가려지지 않게 한다. 1280×720과 960×540 화면을 캡처해 확인했다.

새 영상은 `UserSettings/Stage2TutorialMatch/CookAndRun_Stage2_Highlights_Tutorial_Delivery_Sequence.mp4`이며, 방식/노크 선택 화면에는 가방이 없고 노크 선택 후에만 가방이 열린다. 해당 단계의 자막도 ‘배달 방식 → 노크 여부 → 봉투 선택’으로 수정했다. 이전 영상 파일은 보존한다.

후속 검증은 문 앞 배달/취소/노크 감액, 선결제 전달, 현금 전달, 확인 중 순찰/발각, 튜토리얼 재도전의 게임 테스트 5개가 통과했다(`sequence.xml`, `sequence-layout.xml`, `sequence-check.xml`의 해당 테스트 최신 결과). 해상도 캡처가 되돌린 Canvas를 다시 갱신한 뒤 주문창·가방·내용창·확인창의 겹침도 검사했다. 영상 전체 디코딩 검사와 오디오 동일성 검사를 통과했으며, 75.43초 수정본을 바탕 화면의 `스테이지2_발표용_하이라이트_75초_배달순서수정본.mp4`에 저장하고 복사 해시를 확인했다. 커밋·푸시는 하지 않았다.
