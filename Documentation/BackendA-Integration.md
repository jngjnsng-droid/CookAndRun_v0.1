# 백엔드 A 작동 코드 연결 안내

## 2026-11-12 햄버거 수동 완성·스테이지3 주문창 확대

- 조립에서는 주문창 오른쪽으로 기존 완성/뒤로/초안 버튼을 재배치하며, Canvas 좌표 원점과 배율 차이를 변환한다. 하단 재료명/수량을 한 줄로 묶어 뷰포트 안에 담는다. 시간/재고/정산 규칙은 동일하다. 실제 F 입력과 완성 버튼, 화면 내 버튼 영역 및 주문창·재료 통 비겹침을 BackendA 자동화 검사에서 확인했다.

- 조립 F는 윗번 위치와 무관하게 재료만 추가한다. 저장/패티 소비는 기존 ‘햄버거 완성하기’ 버튼의 `OnFinishClicked`→`TryCompleteBurger` 경로에서만 요청한다. 윗번 다음 F로 자동 완성하던 입력 분기를 제거했다. 튜토리얼의 완성 안내/화살표도 버튼을 가리킨다. 기존 문서의 ‘윗번 뒤 F 저장’ 안내는 이 규칙으로 대체한다.
- B `Stage1OrderBoard.SetKitchenLayout(true)`는 스테이지3 주방/조립에서 기존 세 열+전체 재료 형식을348 UI 단위 높이로 확장한다. 배달/다른 스테이지는 기존 크기를 쓴다. 쌓는 순서와 재료 수량 글자/행간을 키우며 주문·재료·정산 데이터를 변경하지 않는다. HUD가 화면 크기에 맞춰 배율을 제한한다.

## 2026-11-12 경쟁사 방해 주문·첩자 정체 공개

- 반응 최신 길이: `NeighborhoodTugState.SurpriseSeconds`는 1.8 게임 초다. B는 이 길이를 읽어 16포즈 넘어짐/회복을 재생한다. 동일한 표시 보정 키를 조우 전체에 사용하며 A에는 화면/에셋 코드를 추가하지 않는다. 정체 공개의 첫 문구는 `너, 누구야?`로 변경했다.

- B `DeliveryStageData.NeighborhoodProfiles()`는 원본 에셋을 보존한 복사본에 특수 버거와 집 단서 요청을 넣는다. 회차 시작에 기존 세 주문 추첨을 한 번 적용한다. 주소/수량/층 순서는 같은 Batch.Delivery에서 주방·포장·배달이 읽으며 회차 중 재추첨하지 않는다. 좌우 배달 순서는 자유롭다.
- B `Burger.layers`는 아래→위 재료 ID 목록이다. 빈 목록은 기존 수량 판정, 값이 있으면 순서도 판정한다. `top-bun`/`bottom-bun`은 구분하며 수량 목록에서는 `bun`으로 합산한다. 실제 `PackedBagAdapter.Convert`가 BurgerRecipe의 층을 복사한다. 정상 수량이어도 특수 주문의 층 순서가 다르면 기존 음식 실패/100% 감액 경로를 쓴다. 기존 스테이지의 순서 없는 주문 판정은 유지한다.
- B는 줄다리기 승리 뒤 비니를 벗기는 프레임에서 `GameFlowController.TryRevealStage3Spy(run.AttemptToken)`을 호출한다. 현재 3번 회차의 Playing·승리·비정지·비전환 상태에서 한 번만 true다. 실패/중복은 무변경이다. `Session.Stage3Tug.IdentityRevealed`는 읽기 전용이며 씬 왕복에 유지하고 재도전의 새 상태에서 false로 초기화한다.
- 공개 수락은 기존 `Changed`로 알린다. B는 OnEnable에서 구독하고 OnDisable에서 해제하며 구독 직후 현재 IdentityRevealed를 읽는다. 이벤트에서 수익·봉투·해금을 다시 지급/소비하지 않는다. 연습은 기존 별도 Session을 사용하며 정체 공개만으로 일반 저장이나 해금을 변경하지 않는다.
- 모자 벗김/대사 동안 B 소유자가 `SetBusinessClockSuspended(this,true)`를 유지하고 조작/여행/클리어 버튼을 막는다. 종료/비활성에서 false로 해제한다. 공개 뒤 기존 `BeginStage3Exit`로 실제 가까운 맵 끝 퇴장을 시작한다. 기존 주문·봉투 ID·진행·수익을 보존한다. 연출 길이/조리 수량/요청 문구는 플레이 조정값이다.

## 2026-11-12 담벽 도약과 오른쪽 현관 무응답 수정

기존 A 호출 경로를 유지한다. Wall의 `ClimbPhase.Descending`은 이제 좌/우 무작위 도약이며, `ThiefX`와 `JumpHeight`가 함께 이동하고 `IsJumping=true`다. B는 이때 기존 지형 접점 `ClimbX`에 고정하지 않고 실제 ThiefX/JumpHeight로 점프를 표시한다. 전봇대는 손 접점에 고정한 채 연속 오르기/내려오기 포즈를 쓴다. 정지/로딩은 도약과 모든 대기 시간도 보존한다.

B 현관 담당은 좌우 배달 순서를 제한하지 않는다. 플레이어는 오른쪽부터 실제 전달/정산할 수 있다. `ShowStage3InteractionHint`는 완료 이유 등을 표시하며 배달 없는 집에서는 빈 문자열로 숨긴다. A 정산 요청은 기존 GameFlowController 경로만 사용한다. 세 주문 배정/봉투/수익을 화면에서 다시 만들거나 중복 변경하지 않는다.

최신 추격 수정: 광장 최초 통과 조우는 배달 진행과 독립적이다. B는 매 프레임 `TickStage3Encounter`에 현재 플레이어 월드 X를 전달한다. A는 직전 위치에서 도둑 쪽으로 이동했는지 검사하므로 정지 플레이어에게 도둑이 접근하는 것만으로 잡히지 않는다. 지상은 플레이어 반대 방향으로 도주하며 간헐적 감속에서 추격으로 잡을 수 있다. 공개 API와 이벤트 연결은 유지하며 Session은 읽기 전용으로 사용한다. 탈취 반응 시간은 1.35초로 조정했으며 B의 8포즈 넘어짐 재생과 맞춘다.

새 반응/작은 말풍선/상단 안내는 B 표현만 바꾼다. Canvas 표시 콜백은 OnEnable 등록/OnDisable 해제하고, 종료/씬 전환에서는 말풍선과 입력 잠금을 정리한다. 상태 이벤트는 기존처럼 OnEnable 구독/OnDisable 해제하며 새 화면은 Session.Stage3Tug를 즉시 읽는다. 오른쪽 세 주소의 실제 F와 배달 판정은 `Assets/Tests/BackendA/Editor/Stage3RightDeliveryTests.cs`에서 일반/연습 모두 검증한다.

## 2026-11-12 무작위 경로·지형 회피·승리 퇴장 연결

B 지도 담당은 새 씬 연결에서 `ConfigureStage3Climbs(runId, spots)`에 실제 전봇대/담벽의 접촉 X와 보도 기준 높이(월드 단위)를 전달한다. `ThiefClimbSpot.Kind=Pole`은 손으로 매달리는 곳, `Wall`은 발로 서는 상단이다. 조우 전만 true이며 중복 씬 재진입/이전 토큰/잘못된 지형은 false로 기존 회차를 보존한다. 원본 지도 밖이나 높이가 없는 표면을 등록하지 않는다.

기존 `TickStage3Encounter`가 무작위 목표·속도·방향과 `ClimbPhase/ClimbKind/ClimbX/ClimbSeconds`를 함께 진행한다. 오르기/2초 머무르기/내려오기에는 잡기를 막고 정지/로딩에는 시간을 보존한다. B는 해당 값을 읽고 손/발을 실제 지형에 등록하며 시간을 따로 가산하지 않는다. F 난이도는 시작 50, 새 입력 +5, 초당 -20으로 보완했다.

승리 표현 담당은 `BeginStage3Exit(runId, actualThiefFootX)`로 가까운 맵 끝 퇴장을 시작하고 `TickStage3Exit(runId, seconds)`를 프레임마다 호출한다. 결과 전/중복/오래된 토큰은 거부한다. `IsExiting/ExitDirection/ThiefX`는 읽기용이며 이 퇴장은 일반 배달 입력/시간을 잠그지 않는다. B가 가방 회수를 끝내면 기존 소유 타이머 잠금을 해제한다. 상태 이벤트 구독은 OnEnable, 해제는 OnDisable이며 재진입 화면은 Session.Stage3Tug를 즉시 읽는다. 음식/봉투/재화는 퇴장에서 변경하지 않는다.

## 2026-11-12 추격 난이도와 지속 도주 보완

기존 `TickStage3Encounter` 연결을 유지한다. `Session.Stage3Tug.JumpHeight`는 도둑 발의 월드 높이, `IsJumping`은 공중 회피 여부다. B는 X/높이/방향을 표시만 하며, 회피·착지·지도 경계 선회·잡기 판정은 A가 같은 회차에서 진행한다. 점프 중에는 잡기를 받지 않고 착지 후에는 회복/재회피 간격을 두어 잡을 수 있다. 임의 거리에서 정지하는 기존 4.8 단위 제한은 제거했다. 맵 경계 인자는 집 주소 위치 대신 실제 지도 양끝의 안전 여백을 전달한다.

정지/로딩에는 점프와 회피 대기/회복도 함께 보존한다. UI는 기존 Changed를 OnEnable 구독/OnDisable 해제하고, 재진입 시 Phase/ThiefX/JumpHeight를 즉시 읽는다. 재화/음식/봉투는 이 표현 단계에서 변경하지 않는다.

## 2026-11-12 벤치 탈취·놀람·직접 추격으로 변경

이 절이 문서 하단의 최초 통과 즉시 줄다리기 연결보다 우선한다. B는 최초 통과에 `TryBeginStage3Encounter(runId, benchX, playerX, leftEdge, rightEdge)`를 호출하고 `TickStage3Encounter(runId, seconds, playerX, fHeld)`로 탈취→놀람→추격을 진행한다. 좌표는 월드 단위, 시간은 게임 초다. 토큰/단계/정지/중복을 A가 검증하며 잘못된 시작은 false로 무변경이다.

현재 단계는 `Session.Stage3Tug.Phase`, 도둑 발 좌표는 `ThiefX`, 전체 조우 잠금은 `InProgress`, 줄다리기 점수 진행만은 `Active`로 읽는다. 추격 중 플레이어 이동은 B가 허용하고 일반 배달 상태 변경과 배달 시간은 A가 막는다. 접근해 잡힌 순간 A가 Active로 바꾸고, 그때부터 기존 `TickStage3Tug`를 호출한다. F 입력은 새 안내 뒤 release→press만 수락한다.

Changed 구독은 OnEnable, 해제는 OnDisable에서 한다. 새 화면은 이벤트 재발행을 기다리지 않고 위 상태를 즉시 읽는다. B OnDisable은 소유 타이머 정지와 이동 표시 잠금을 정리한다. 단계/좌표/봉투/주문은 씬 왕복에 보존하고 재도전에서 새 회차를 준비한다. 연습은 기존 저장/해금 분리를 유지한다.

## 2026-11-11 주택가 전용 배달 연습과 HUD

- B의 새 회차 시작 요청 `StartDeliveryStageSession(stageNumber, target, practice)`에 선택 인자 practice(기본 false)를 추가했다. true는 3번 전용 연습 씬에서만 사용한다. 현재 Session을 보존하고 별도 회차를 준비하며, `IsDeliveryPractice`를 새 화면/OnEnable에서 조회한다. Changed는 기존처럼 구독/해제하고 시간·재화를 중복 변경하지 않는다.
- 연습에서는 SaveProgress와 클리어 해금 기록을 차단한다. 선택/메뉴 복귀 또는 연습 외 씬 전환 때 보존된 Session으로 복원하며, 연습 Run/봉투는 기존 선택 복귀의 폐기 경로로 정리한다. 연습 실패/클리어 수익을 일반 저장에 합산하지 않는다.
- Stage1Run은 주택가 practiceMode=true의 최초/명시적 회차 재시작에만 SupplyPracticeBags를 호출한다. 주문마다 한 봉투, 회차 토큰+일련번호 ID, 공통 DeliverySession의 깊은 복사를 사용한다. 연습의 주방 복귀 요청은 선택 화면으로 나가며, 일반 모드에는 연습 공급이 없다.
- 1인칭에서 HUD를 숨기는 것은 CanvasGroup 표시 조정이다. 현재 집 주문 카드만 주소로 조회하며, 시간 진행/영업 제한/정산은 기존 관리자가 소유한다. 표시 코드는 Session의 값만 읽는다.

## 2026-11-10 3스테이지 주택가 기본 배달

- Stage_Select의 기존 해금 조건을 통과한 3번 선택은 Stage3_Start → 공통 Kitchen → Stage3_Delivery로 이어진다. 상태 변경은 기존 공통 Run에서 `GameFlowController.StartDeliveryStageSession(3, target)`으로 요청한다. target은 원 단위이며 기존 기본 검증 목표를 재사용한 값으로 최종 밸런스가 아니다. Session은 표시용 읽기만 한다.
- 공통 DeliverySession/Stage1Batch/Stage1Run의 실제 포장·봉투·호출 기록·판정·정산을 공유한다. 3번 회차의 OrderOutcome.ChapterNumber는 3이다. 화면에서 돈·시간·소비를 중복 변경하지 않는다.
- `Stage3BasicOrders.asset`의 기본 주문 대상은 10/12/16번지의 3건이다. 12-2/14번지도 주민 프로필과 상호작용 지점을 갖지만 주문 대상/완료 조건과는 별개다. 기존 지원 음식·요청만 사용하며 비건 기준·새 조리 규칙·추격/쟁탈 규칙은 정하지 않았다.
- `Stage1Run.stageData`는 새 회차 전에 연결하고 왕복 중 변경하지 않는다. `Address(slot)`은 내부 0~4 슬롯을 실제 문자열 주소로 바꾸며 범위 밖은 빈 문자열이다. `DestinationLabel(address)`는 표시만 한다. 기존 튜토리얼/아파트는 stageData가 null이므로 종전 연결을 유지한다.
- `Changed`는 OnEnable 구독/OnDisable 해제한다. 새 화면은 이벤트 재실행 없이 Batch/Session을 즉시 읽는다. 호출 기록은 창 닫기/왕복으로 지우지 않으며, 실제 포장 인계와 최종 전달은 기존 회차 토큰/Revision 검증을 따른다. 상세 표시 연결은 [Stage3-Delivery-Integration.md](Stage3-Delivery-Integration.md)를 참조한다.

## 2026-11-09 튜토리얼 햄버거 완성 후 나가기 안내

- 튜토리얼 F/완성 버튼은 같은 저장 경로를 사용한다. 버거 한 개를 저장한 뒤 도마를 초기화하지 않고 `TutorialExitReady`를 유지한다. 본편은 기존처럼 다음 버거를 계속 조립한다.
- `GuidedKitchenTutorial`은 `TutorialExitReady`가 true일 때 다음 재료 대신 “햄버거 준비 완료!”와 “뒤로 가기 또는 ESC로 나가세요.”를 표시한다. `TutorialBackButton`은 기존 뒤로 가기 버튼 참조이며 안내 화살표가 이를 가리킨다.
- 완료 뒤 재료 추가/취소/재확정은 차단하고 뒤로 가기와 ESC로 종료한다. 종료 시 저장된 버거와 차감 결과를 유지한다. 화면에서 재화·재료를 중복 변경하지 않는다.


## 2026-11-09 배달 영수증 제거 · 현관 주문 자동 표시

이 절은 아래 과거 기록의 영수증 선택/호수 불일치 안내 연결을 대체한다.

- 튜토리얼/본편 배달 화면에서 영수증 버튼·목록·상세 및 선택 영수증 배너는 표시하지 않는다. 기존 씬 참조는 보존하며 이전 버튼 콜백도 영수증을 다시 열지 않는다.
- 본편 `Stage1DeliveryController.OpenInteraction()`은 실제 현관과 일치하는 현재 묶음의 주문을 자동 선택한다. 음식/봉투/호출 이력/정산은 그대로 유지한다. 완료된 집을 다시 열어도 다른 집의 주문으로 잘못 정산하지 않는다.
- 가로 펼침 피드백 반영: 주방·조립·배달에서 같은 가로 주문창을 사용한다. 구성 요소/조리/배달을 나란히 두고, 주문 탭과 닫기는 위쪽 줄에 둔다. 기존 아이콘·기본 대비 변경 문구를 유지하며 본편 전체 재료는 아래 스크롤에서 읽는다.
- 가로 주문창은 왼쪽 위에서 오른쪽으로 펼치며 화면 폭에 맞춰 비율을 유지한다. 타이머 아래에 배치하고, 조립대의 왼쪽 패티 영역을 가리지 않는지 실제 좌표와 화면 캡처로 검증한다.
- 추가 피드백 반영: 배달 이동 중에도 왼쪽 위 **주문 요청사항 버튼**을 유지한다. 클릭하면 전체 주문을 수동 조회하고 탭/닫기를 사용할 수 있다. 조회만으로 실제 전달 주문은 바뀌지 않는다.
- 현관 상호작용 중에만 자동 표시 모드를 사용한다. 주문 없는 집은 패널을 숨기고, 상호작용을 닫으면 패널을 닫은 뒤 수동 조회 버튼을 복원한다. 수동 조회 중 시간은 흐르며 ESC는 요청사항만 닫는다.
- HUD는 `ActiveDestinationId`와 `Stage1OrderBoard.SetDestinationMode()`를 사용해 상호작용·봉투·확정 중 해당 주문만 왼쪽 위에 표시한다. 다른 주문 탭/닫기 버튼은 숨기며, 주문 없는 현관·이동·결과·일시정지에서는 닫는다. 주방 수동 주문 조회는 유지한다.
- 요청사항 표시 자체는 시간·재화·주문을 변경하지 않는다. 기존 가방/확정 단계의 시간 정지와 전달 연출/결과 확인 중 시간 진행을 유지한다. 시간 상태 변경은 GameFlowController 경로를 사용한다.
- 튜토리얼은 자동 요청사항을 실제 표시했을 때 읽음으로 기록한다. 영수증 열기/닫기 안내 없이 배달 행동 안내로 이어진다.

## 2026-11-09 Stage1 손님 수령·반응·문 닫기 표시

- 사용자 요청으로 Stage1의 할머니/회사원/여성 주민 3명에 새 포즈를 제작하고 `Stage1_Delivery`, `Stage1_Delivery_Practice`에 1인칭 표시를 연결했다. [원화·포즈·프롬프트·연결](../Assets/Sprites/stage1/DeliveryInteractionV1/README_KO.md)을 참고한다.
- `Stage1DeliveryController`는 실제 `targetRoom`과 `Batch.Rooms`의 고객 인덱스를 표시 담당에게 전달한다. 선택 영수증과 현관을 따로 관리하는 기존 계약 및 오배달 안내/판정은 유지한다. 영상 피드백 반영: 주문 없는 두 호수에도 기존 주민 외형을 `(호수-101)%3`으로 재사용해 노크/벨에 응대한다. 기존 주문 세 명의 호수 배정은 유지하며 주민 표시를 위해 주문을 만들거나 선택 영수증을 바꾸지 않는다.
- 현관에 처음 진입하거나 닫았다 다시 진입하면 항상 노크/벨/문 앞의 세 행동을 표시한다. 해당 집의 완료 여부로 호출 버튼을 숨기지 않는다. 나온 주민은 상호작용을 닫으면 들어가지만, 이미 수락된 벨/노크 이력은 지우지 않으며 오배달 100% 감액도 유지한다.
- 추가 검증: 영상 피드백 반영 후 고유 26개 항목의 최종 결과가 통과했다. 5개 호수와 재진입/완료 주문 호수의 세 행동, 주문 없는 호수의 주민 응대/오배달, 커진 문 옆 봉투, 정면 포즈를 확인했다. 새 저장 상태에서 튜토리얼 완료는 0번만 기록하고 Stage1의 기본 밝기는 유지된다. 사용자 PC에 이미 있던 두 단계의 클리어 기록은 사용자 선택에 따라 보존했다. `revision-summary.json`과 `RevisionCaptures`는 로컬 `UserSettings/Stage1InteractionReview`에 있다.
- 호출은 기존 `Batch.Call`이 수락한 후에만 손동작/효과음/문 열림을 재생한다. 등장 중에는 입력을 잠그고, 종료 후 직접 전달 메뉴를 표시한다. 실제 호출 기록은 취소로 되돌리지 않는다.
- 전달 확정은 기존 `TryDeliverAccepted` → `Stage1Run.Settle` → `PublishStage1Settlement` 경로에서 한 번만 수행한다. `DeliveryFirstPersonPresentation`은 확정된 `DeliveryResult`만 읽어 수령/손 회수/성공 또는 실패 반응/문 닫기를 보여준다. 원화와 별도 봉투를 같은 프레임에 교대하고, 표시 프레임마다 봉투를 소비하거나 돈을 더하지 않는다.
- 문 닫힘 후 기존 결과창의 실제 정산을 확인하고 다음 배달을 진행한다. 세 주문 후 새 묶음, 수익 목표/감액/시간 규칙은 유지한다. 일시정지는 scaled 시간으로 표시도 멈추며 비활성화/스테이지 종료는 표시·음성·이동 잠금을 정리한다.
- 기존 튜토리얼은 `stage1Art == null` 경로를 유지한다. Stage1 팩은 표시 프리팹에 저장되어 있으며 런타임에 새 Canvas/테스트 화면을 만들지 않는다. 검증은 `Assets/Tests/BackendA/Editor/Stage1CustomerInteractionTests.cs`를 사용한다.
- 검증: Unity 6000.0.65f1에서 관련 고유 23개 항목의 최종 결과가 모두 통과했다. 세 NPC의 양쪽 감정/봉투 교대/문 닫힘, 실제 주문의 단일 소비·정산·다음 묶음, 일시정지·비활성화 시 잠금 복원, 기존 튜토리얼·105호 무감액 판정을 포함한다. 기존 결과창 테스트의 고정 1초 대기는 실제 `ReactionFinished` 대기로 변경했다. 로컬 `UserSettings/Stage1InteractionReview/summary.json`과 `Captures` 28장에 기록했으며 모든 실행은 무음이다.

## 2026-11-09 main·Stage1 병합 및 사용자 선택

- `main`의 `660d1bd`(BGM·조립 단축키/주문 조회 중 조립)와 `Stage1`의 `893d60a`(월세 오프닝·작은 주문서·클리어 저장/선택 화면)를 Deliver2에 병합했다. 충돌 내용은 사용자에게 확인했으며 아래 선택이 이전 기록보다 우선한다.
- 클리어 기록과 화면은 **Stage1 방식**이다. `CookAndRun.ClearedStages` PlayerPrefs 비트 마스크로 앱 재실행 후에도 유지하고, 번호·이름표의 밝기/호버와 작은 튜토리얼 리본을 사용한다. Deliver2의 실행 중 HashSet과 본편 큰 리본 복제는 제거했다. 성공 판정 조건은 동일하며 `StageClearsChanged`/`Changed`의 구독·즉시 조회·해제 계약은 아래 Stage1 연결 설명을 따른다.
- 본편은 **Stage1의 중앙 픽셀 타이머와 왼쪽 작은 주문창**을 사용한다. 주문 탭별 실제 재료와 요청은 세로 스크롤로 확인한다. Deliver2의 큰 주문창/5열 표시를 본편에 강제하지 않는다. 기존 105호 판정·선택 영수증과 현관의 불일치 안내는 유지한다.
- 주문 버튼 아래 `OrderArrivalNotice` 안내 칸은 생성하지 않고 기존 숨김 Text도 표시하지 않는다. 주문 묶음별 도착음과 주문 버튼의 짧은 강조는 유지한다. 주문 열람·포장·씬 왕복·일시정지 해제로 알림음을 반복하지 않으며 영업 시계/주문 상태도 별도로 변경하지 않는다.
- 조립은 **main 방식**으로 1~3/숫자패드의 작업 전환, 윗번 뒤 F 저장, 주문창을 펼친 상태의 조립을 허용한다. 튜토리얼도 F 저장 후 조립창에 남는다. 창 위의 클릭 차단과 기존 완성 버튼/뒤로 경로, Deliver2의 버튼 정렬·재료 착지/효과음은 보존한다.
- 추가 사용자 선택: Stage1의 작은 타이머 UI에서는 떠오르는 정산 금액 효과를 생략한다. `SessionFeedback.Bind`의 재화 영역을 null로 전달하며 실제 A의 Wallet/ChapterRevenue/CompletedOrders와 결과창은 정상 갱신한다. 재화 패널을 사용하는 다른 HUD의 금액 효과는 유지한다.
- 검증용 복사본은 productName을 분리해 새 영구 저장 테스트가 사용자 게임의 PlayerPrefs를 바꾸지 않게 한다. 클리어 상태를 검사하는 기존 테스트도 저장값을 초기화한 뒤 원래 값으로 복구한다.
- 검증: Unity 6000.0.65f1에서 고유 **53개 항목 최종 통과**. 새 오프닝·저장/호버·숫자키/F·주문 조회 중 조립, 첫 주문의 빈칸 제거/알림 단일 재생, 105호 정상 음식의 무감액, 조리·포장·배달·튜토리얼 재도전·시간 경고/정산을 확인했다. 조립은 6개 해상도×10개 재료 선택의 버튼 겹침/입력도 검사했다. 오래된 큰 리본/5열 표시/주방 안내 숨김 기대와 재료 비행 중 위치 스냅샷을 승인된 병합 동작에 맞췄다. 결과·실패 수정 이력·렌더 16장은 로컬 `UserSettings/MergeReview-20261109/summary.json`, XML/로그와 `Screenshots`에 있다. 전부 무음 검사이며 별도 실행 파일 빌드는 하지 않았다.

## 2026-11-09 본편 클리어 기록·조립 화면 정렬 보완

- 선택 화면 담당은 `GameFlowController.IsStageCleared(stageNumber)`로 0~5번의 완료 여부를 읽는다. `Changed`를 OnEnable에서 구독하고 즉시 현재 값을 읽으며 OnDisable에서 해제한다. 범위 밖/미완료는 false다. `TutorialCleared`는 0번 조회의 호환 프로퍼티다.
- 기존 성공 판정을 기록한다. 튜토리얼은 반응 확인 후 완료 요청이 수락됐을 때, 본편은 `TryClearStage1` 성공 또는 시간 종료의 `LastResult.Passed`일 때 기록한다. 기록을 먼저 갱신하고 결과/상태 이벤트를 발행하므로 새 선택 화면도 현재 값을 즉시 표시한다. 목표 미달·실패로 새 클리어를 기록하지 않는다. 시간·수익 목표나 클리어 조건은 변경하지 않는다.
- 기존 튜토리얼과 같은 실행 중 메모리 보관 방식이다. 메뉴 왕복·같은 스테이지 재플레이에도 유지하며 앱 종료 뒤 디스크 저장은 추가하지 않았다. `StageSelectionScreen`은 기존 리본 에셋을 해당 숫자 위에 표시하고 클릭을 통과시킨다. 2~5번 콘텐츠/해금 규칙은 추가하지 않는다.
- `BurgerAssemblyHud`가 주문/헤더 아래의 초안·되돌리기·완성·뒤로 버튼과 입력 안내 위치를 함께 관리한다. 넓은 화면은 가운데 정렬한 한 줄, 좁은 화면은 초안과 행동 버튼을 두 줄로 배치한다. F/마우스 안내는 그 아래 별도 줄이다. `BurgerIngredientPrompt`는 이 HUD가 있으면 표시 여부만 관리하고 렌더 직전에 위치를 덮어쓰지 않는다. 기존 스프라이트·마우스/F 조립 경로를 유지한다.
- 시작 메뉴와 누락 효과음의 연결은 [Audio-Integration.md](Audio-Integration.md)의 2026-11-09 항목을 따른다.
- 검증: 관련 고유 테스트 33개 최종 통과. 본편 수동/시간 종료 성공·실패, 표시 위치·재플레이 유지, 조립 6개 해상도×10개 재료 선택의 겹침/첫 raycast 대상을 확인했다. 기존 튜토리얼 완료·105호 판정·배달 UI·사운드 회귀도 포함한다. 로컬 결과와 렌더 11장은 `UserSettings/StageClearLayout-20261109/summary.json` 및 `Screenshots`에 있다.

## 2026-11-08 음향·클리어 표시·주문 UI 점검

- A의 시간·재화·클리어 수락 조건은 변경하지 않았다. `StageSelectionScreen`은 기존 `TutorialCleared`를 구독 직후와 `Changed` 때 읽는다. 기존 클리어 리본을 0번 숫자 위로 키워 배치하고 그림자/앞쪽 순서로 강조하며 클릭은 통과시킨다. 다른 스테이지의 저장 정책을 새로 만들지 않는다.
- `BurgerAssemblyHud`는 기존 HUD 헤더와 실제 주문 버튼 영역을 Canvas 간 변환해 완료/뒤로 버튼을 아래에 배치한다. 마우스/F가 사용하는 조립 함수와 데이터 변경 경로는 그대로다. 조립 중 주문 도착 보조 카드는 접고 주문 버튼은 유지한다.
- 본편 주문서는 버거 재료를 최대 5열로 표시해 현재 생성되는 재료 5종을 스크롤 없이 함께 확인할 수 있게 한다. 실제 `DeliveryOrder.expected`가 표시/판정의 공통 원본이다. 주방 주문 조회 탭은 전달 주문을 바꾸지 않으며, 실제 전달 주문 변경은 기존 배달 영수증 선택 경로를 유지한다.
- 본편의 기존 `selectedReceiptLabel`/배경을 상호작용·가방·확정 단계에 표시한다. 현재 현관과 선택 영수증이 다르면 두 호수와 안내를 함께 표시한다. 영수증 버튼은 공용 헤더 아래로 피하고, 좁은 화면의 호수 안내는 영수증/주문 버튼 아래로 배치한다. 결과의 오배달 설명에도 두 호수를 적는다. 호수를 자동 선택하거나 감액 규칙을 변경하지 않는다.
- 음향 API와 소스 분리는 [Audio-Integration.md](Audio-Integration.md)의 추가 점검 항목을 따른다. 화면은 소리 재생을 위해 주문·버튼 동작을 중복 실행하지 않는다.
- 검증(2026-11-09): 서로 다른 32개 자동 검사 항목의 최종 결과가 모두 통과했다. 조립 버튼은 960×540/1280×720/1920×1080/523×807에서 겹침과 실제 첫 raycast 대상을 검사했다. 기본 주문의 재료 5종 동시 표시, 105호의 양상추 없는 실제 음식 전달/0% 감액, 기존 클리어 수락·재방문, 넓고 좁은 배달 화면의 호수 경고도 확인했다. 9개 화면 렌더와 결과 요약은 로컬 `UserSettings/AudioUiReview-20261108`에 있다.

> 2026-11-08 표현 연결: [Audio-Integration.md](Audio-Integration.md)의 조립·조리·포장·배달 피드백을 추가했다. `SessionFeedback`은 `Session.RunId`, `RemainingSeconds`, `CompletedOrders`, `ChapterRevenue`, `LastResult`와 `TutorialGuide.Step`을 읽기만 한다. 본편 30초/10초 경고는 회차마다 각 한 번, 튜토리얼에는 없다. HUD는 현재 표시 영역만 `Bind`로 전달한다. 정산 금액 표시는 실제 수익 증가분이며 UI에서 재화나 시간을 추가 변경하지 않는다. 새 효과 API는 표시 담당용으로 기존 조리/포장/배달 성공 뒤에만 호출하고 복원/실패에는 실행하지 않는다. BGM·NPC 음성 원본·A 판정·시간·재고 규칙은 유지한다.
> 관련 고유 테스트 37개 최종 통과. 세부 결과와 무음 렌더 검증 범위는 위 사운드 문서 및 `UserSettings/FeedbackValidation-20261108/summary.json`을 따른다. 새 회차의 표현 정리는 이미 확정된 모델 데이터를 되돌리지 않는다.

> 2026-11-07 배달 안내/튜토리얼 완료 보완: `GuidedKitchenTutorial`은 Kitchen/Making_Burger에서만 표시한다. 음료 챙기기 등 이전 단계가 남아 있어도 배달 씬에 주방 안내/화살표를 띄우지 않으며 실제 F 상호작용 안내는 유지한다. `GameFlowController.TutorialCleared`는 성공 반응 확인 뒤 `CompleteTutorialStage`가 선택 화면 복귀를 수락한 경우에만 true다. 실패/잘못된 토큰/반응 미확인/전환 거절은 완료로 기록하지 않는다. `StageSelectionScreen`은 OnEnable에서 Changed 구독 후 현재 값을 읽고 OnDisable에서 해제하며, 기존 아틀라스의 클리어 리본 표시만 갱신한다. 재선택은 계속 가능하다.
> 저장 계약은 2026-11-09 항목으로 갱신했다. 클리어·재화·구매 기록을 앱 종료 후에도 보존한다.
> 검증: Unity 6000.0.65f1 분리 복사본에서 관련 고유 테스트 12개 최종 통과. 음료 단계가 남은 배달 진입, 실제 조리/실패/재도전/성공, 실패·미확인·잘못된 토큰의 클리어 거절, 완료 리본/재선택 유지, 노크 두 접촉과 음원을 검사했다. 결과와 화면 렌더는 `UserSettings/TutorialCompletionValidation-20261107`에 있으며 테스트는 무음이다.

> 2026-11-07 사용자 피드백: 튜토리얼 조립은 Input System의 F로 다음 안내 재료 추가/완성, Backspace로 한 재료 취소, ESC로 닫는다. 완성은 기존 버튼과 같은 확정 경로를 사용한다. 튜토리얼 배달 씬은 영수증만 표시하며 주방용 주문 탭은 숨긴다. 본편의 오른쪽 전체 주문 조회는 유지한다. 영수증·행동 메뉴·배달 연출 중에는 안내 카드와 화살표를 숨겨 겹침을 막는다. 모두 표시/입력 연결이며 A의 시간·금액·판정 규칙은 변경하지 않는다.
> 피드백 검증: 관련 고유 테스트 26개 최종 통과. [STAGE1 감액 점검](Stage1/README_KO.md)에서 정상 구성 120건의 성공/0% 감액을 확인했다. 음식/호수 불일치 100%, 전달 방식 50%, 호출 30%의 기존 규칙은 유지한다.

> 2026-11-07 Deliver2 통합: Test 2fba349(주방) + Deliver 790f435(배달). 사용자 확인에 따라 튜토리얼 성공 후 Stage_Select로 이동한다. [현재 사운드 연결](Audio-Integration.md)은 효과음 20개와 남녀 NPC 옹알이 4개이며 1인칭 반응 시점에 연결한다. BGM은 변경하지 않았다. 아래 날짜별 기록보다 이 통합 및 현재 코드를 우선한다.
> 통합 검증: Unity 6000.0.65f1 분리 복사본에서 관련 고유 테스트 17개 최종 통과. 조리/배달/재도전/스테이지 선택, 실제 NPC 음색, 음성 중복 방지와 일시정지·중단을 무음으로 확인했다. 상세 결과는 위 사운드 문서를 따른다.

> 2026-11-05 사운드 연결: [Audio-Integration.md](Audio-Integration.md). 사용자 요청 효과음 13종(패티/감자튀김 조리 시작 포함)과 남녀 NPC 성공/실패 대사를 추가했다. 취소음은 사용자 선택 C4, 재료음은 I4를 적용했다. 음성/말풍선은 기존 확정 결과를 읽으며 A 시간·재화·진행 API와 씬/화면 에셋은 변경하지 않는다. NPC 반응 확인은 대사 길이까지 기다리되 기존 영업 시간 진행 규칙을 유지한다.
> 검증: Unity 6000.0.65f1 분리 복사본에서 관련 고유 테스트 23개를 검증했고, 신규 테스트의 로딩/도메인 재로드 대기 보완 후 최종 모두 통과했다. 상세 실행 결과와 음성 시안의 생성 방식은 위 사운드 문서를 따른다.

> 2026-11-05 v4 표시: 직접 전달은 수령 → 빈손 회수 → 실제 결과 반응 → NPC가 손잡이를 잡고 닫기 → 완전 닫힘 뒤 같은 씬의 이동 화면 복귀다. 문 앞 배달은 별도 시선/내려놓기/접지/손 놓기/시선 복귀를 사용한다. `DeliveryFirstPersonMotionPack`은 장면별 표시 기준점이며 A 판정·시간·재화·수락 계약은 바꾸지 않는다. `RestoreCompletedWorldVisual(LastResult)`는 저장 결과의 문 앞 봉투 표시만 복원하고 소비·정산·결과 통지를 호출하지 않는다. 기존 A 반응 완료 승인과 수동 주방 복귀 계약을 유지한다.

> 2026-11-04 튜토리얼 표시 V2: 수락된 기존 결과만 B의 전신 수령 → 팔 회수 → 실내 보행 → 실제 닫힘 완료로 표시한다. `DeliveryFirstPersonPresentation.CloseDoor()`는 닫힘 누락의 표시 복구만 담당한다. 그 뒤 기존 A 반응 종료 승인과 수동 주방 복귀 계약을 사용한다. 표시 단계마다 소비/정산하지 않으며, A 승인 대기가 이동 잠금을 영원히 유지하지 않게 했다. 완료된 월드 NPC는 표시/Collider를 정리한다. A 시간·금액·판정 규칙은 변경하지 않았다.

> 2026-11-03 튜토리얼 1인칭 표시: 기존 `DeliverySession.TryDeliverAccepted` → `GameFlowController.ReportTutorialDelivery` 수락 계약을 유지한다. 시각 연출 종료 후 B는 `Stage1Run.AcknowledgeTutorialResult`로 기존 `TryFinishCustomerReaction`만 요청하고 이동 잠금을 해제한다. 자동 복귀는 같은 `Tutorial_delivery`의 이동 화면이며 Kitchen 전환/스테이지 완료/재도전은 기존 복귀 버튼 요청에서만 실행한다. 표시는 시간·재화·정산·봉투를 추가 변경하지 않는다. 상세 연결은 [FirstPerson-Delivery.md](FirstPerson-Delivery.md)를 참고한다.

> 튜토리얼 음료 연결 보완: 실제 0번은 `TutorialZeroCola.asset`의 기존 `zero-cola`(제로 콜라 캔)를 사용한다. `Stage1_Start.tutorialSource`와 `Tutorial_delivery.data`가 같은 전용 데이터를 참조한다. 본편 `recipeSource`의 `TutorialPractice.asset` 일반 캔 원본은 변경하지 않는다. A 시간·수익·스테이지 전환 API는 그대로 사용한다.

> 최신 MainPlay 경로는 아래 **2026-11-01 MainPlay 스테이지 0 / 단일 영업 타이머**를 따른다. 이전 날짜의 300초·튜토리얼 건너뛰기·배달 반응 정지 기록은 현재 동작이 아니다.

## 2026-10-30 STAGE1 전용 추가 연결

STAGE1은 `Stage1_Start` 진입 → 기존 Kitchen → `Stage1_Delivery` 왕복을 사용한다. 기존 단건 모드의 기본 챕터 설정과 상점은 보존하고, `StartStage1Session`에서만 300초 규칙을 복사한다.

- STAGE1 UI는 `SetBusinessClockSuspended(owner, true/false)`로 영업 시계만 중첩 정지한다. OnDisable에서 반드시 해제하며 돈/시간을 화면에서 직접 변경하지 않는다.
- 실제 주문 판정은 `Stage1Run.Settle`이 `TrySettleStage1Order`에 전달한다. 봉투/완료까지 확정한 뒤 `PublishStage1Settlement`를 호출해 정산 이벤트를 발행한다. 금액을 두 번 더하지 않는다.
- 수동 클리어는 `TryClearStage1`, 실패한 같은 스테이지 재도전은 `RetryStage1`이다. 재도전은 이미 번 보유금을 유지하고 해당 시도의 수익/완료 건수만 초기화한다. 회차 토큰을 바꿔 이전 콜백을 거부한다.
- 기존 별도 동명 GameFlowController의 페이드 로딩은 `GameplayLoadingBridge`를 통해 A의 로딩 토큰에도 연결한다. 기존 조리 기능은 보존한다.
- STAGE1의 결과/상점은 영업 시간 밖이며 개별 영수증·가방·확인·배달 결과도 타이머가 멈춘다. 기존 단건 모드의 시간 정책을 전역으로 바꾸지 않는다.
- [실행·설정·실제 포장 API와 남은 연결](Stage1/README_KO.md)

이하 설명은 기존 단건 모드 연결 기록이다.


## 작업 저장소와 담당 범위

- 저장소: https://github.com/jngjnsng-droid/CookAndRun_v0.1
- 공유 브랜치: main. Unity Hub와 VS Code에서 같은 CookAndRun_v0.1 폴더를 연다.
- A: 챕터·3분 시간·정산·보유금·구매 상태·결과 판정.
- B: 주문 생성, 조리·목적지·전달 조건·현금 결제 판정, 구매한 장비 효과.
- 프론트: 에셋 제작·배치, Canvas/버튼/텍스트/연출 제작과 아래 작동 코드 연결.

**백엔드 A는 앞으로 작동 코드와 연결 설명을 작성한다. 화면·에셋·테스트용 화면을 만들지 않는다.**
공개 함수에는 호출 시점, 인자 단위, 반환값/실패 처리, 담당을 주석으로 남긴다. UI를 만들 필요가 생기면 프론트가 이 안내와 함수 주석을 기준으로 연결한다.

## 2026-10-13 변경

main의 기존 주방 씬/음식 에셋 변경을 유지하고, visang에 있던 백엔드 A 작동 코드를 복구했다.
자동으로 그리던 ProgressionHud(타이머·로딩·일시정지·정산·상점·엔딩 화면), 해당 자동 부착 코드, showBasicHud 옵션을 제거했다.
별도 개발용 BackendATestWindow 화면과 설정 생성 메뉴도 제거했다. 계산/진행 코드와 자동화 테스트는 유지한다.
기존 팀원의 MainMenuManager/PlayerMovement/SceneFadeIn 및 씬·에셋은 이번 변경에서 수정하지 않는다.

따라서 Play만 눌러도 A가 만든 상점/일시정지/결과 패널은 나타나지 않는다. Esc로 정지는 가능하지만 정지 패널/재개 버튼은 프론트가 제작한다.
B의 주문 연결 전에는 실제 수익이 생기지 않으며, 정산에서 다음 상태로 넘어가는 버튼도 프론트 연결이 필요하다.

## 어디에서 무엇을 연결하나

| 파일 | 사용 방법 |
| --- | --- |
| Assets/Codes/BackendA/Runtime/GameFlowController.cs | 프론트/B의 동작 요청 창구. public 함수와 이벤트 주석을 먼저 읽는다. |
| Runtime/ProgressionSettings.cs | 제한시간·목표금액·상품 설정 구조. 그림이나 화면 에셋이 아니다. |
| Core/GameSession.cs | 화면에 표시할 값과 순수 계산. 프론트/B는 읽기만 하고 변경 함수는 관리자를 통한다. |
| Core/SessionState.cs | 정산/상점/엔딩 등 프론트 화면 선택에 사용할 상태. |
| Core/OrderOutcome.cs | B가 제출할 주문 결과와 A가 계산한 주문별 영수증. |
| Core/ChapterResult.cs | 정산/엔딩에서 읽는 변경되지 않는 챕터 결과. |
| Assets/Tests/BackendA | EditMode 규칙 테스트, PlayMode 연결 테스트. 가짜 배달은 테스트에서만 생성한다. |

## 1. 관리자 참조와 화면 갱신

GameFlowController는 게임 실행 시 자동으로 생성되고 씬 전환에도 유지된다. 씬에 수동으로 여러 개 붙이지 않는다.
런타임에 생성되므로 프론트 컴포넌트는 Inspector에서 관리자 오브젝트를 드래그하는 대신 아래 방식으로 참조를 얻는다.
프론트가 만든 버튼·텍스트·이미지는 프론트 스크립트의 Inspector 필드에 연결하면 된다.

아래 코드는 프론트의 기존 MonoBehaviour 안에 넣는 연결 예시다. 화면이나 에셋을 생성하지 않는다.

```csharp
using CookAndRun.Progression;

private GameFlowController flow;

private void OnEnable()
{
    flow = GameFlowController.EnsureExists();
    flow.Changed += RefreshFromBackend;
    RefreshFromBackend(); // 이미 시작/종료 알림이 지난 뒤 켜진 화면도 즉시 동기화
}

private void OnDisable()
{
    if (flow != null) flow.Changed -= RefreshFromBackend;
}

private void RefreshFromBackend()
{
    if (flow == null) return;
    var session = flow.Session;
    // 기존 UI에 아래 표의 값을 표시/숨김 처리한다.
    // 이 함수에서는 StartNewGame/TryBuy/TryBeginOrder 등을 호출하지 않는다.
    // Changed는 시간 표시를 위해 매 프레임도 발생한다.
}
```

| 표시할 정보/화면 | 읽을 값 |
| --- | --- |
| 본편 UI 활성 여부 | flow.HasRun. false이면 영업 화면을 숨긴다. |
| 챕터/남은 시간 | Session.ChapterNumber / RemainingSeconds(초). 표시할 때만 올림해 분:초로 변환. |
| 현재 보유금 | Session.Wallet(원). 음수도 정상 데이터다. |
| 이번 챕터 수익/목표 | Session.ChapterRevenue / CurrentRules.RevenueTarget. 보유금으로 통과를 재판정하지 않는다. |
| 정확도 | Session.AccuracyPercent(0~100). 표시만 반올림하고 통과는 LastResult.Passed 사용. |
| 일시정지 패널 | Session.IsPaused. Playing 상태와 함께 확인. |
| 로딩 연출 | flow.IsSwitchingScene 또는 Session.LoadingDepth > 0. |
| 조리/배달 입력 | flow.CanAcceptActions. false이면 입력을 거절한다. |
| 정산 화면 | Session.State == SessionState.Result, LastResult가 null이 아닌지 확인. |
| 상점 화면 | Session.State == SessionState.Shop. 상품은 flow.Settings.shopItems. |
| 성공/실패 엔딩 | Session.State == SessionState.Ending, LastResult.Passed로 구분. |
| 구매 단계 | Session.GetPurchaseLevel(itemId). 미보유는 0. |

로딩을 표시할 때는 중복 행동을 막는다. 정산/상점/엔딩은 timeScale=0이므로 프론트 UI 연출에는 unscaled time을 사용한다.
상점/정산 버튼은 CanAcceptActions가 false인 상태에서도 필요한 버튼이다. 상태별로 활성화하고 모든 버튼을 이 한 값으로 막지 않는다.

## 2. 프론트 버튼에서 요청할 동작

| 버튼/상황 | 호출 | 결과 처리 |
| --- | --- | --- |
| 게임 시작/CH 1 재시작 | StartNewGame() | Kitchen 로딩 완료 후 자동 시작. 회차·주문만 초기화하고 저장 재화·구매는 유지. |
| 일시정지 / 계속하기 | SetPaused(true) / SetPaused(false) | IsPaused에 맞춰 패널 표시. Esc도 같은 상태를 변경한다. |
| 정산 확인 | ContinueFromResult() | true 후 State를 읽는다. CH 1~4 통과는 Shop, 나머지는 Ending. |
| 상점 구매 | TryBuy(itemId) | true일 때만 구매 완료 표시. 잔액 차감/단계 증가는 A가 처리. |
| 상점에서 다음 챕터 | StartNextChapter() | true이면 로딩 후 다음 챕터. 보유금·구매 유지, 챕터 수익 초기화. |
| 메인 메뉴 | ReturnToMenu() | 현재 회차 초기화 후 시작 메뉴(MenuSceneName: MainPlay 또는 MainMenuScene) 로드. |
| 주방/배달 구역 이동 | LoadGameplayScene(sceneName) | 등록된 씬 이름을 전달. false이면 전환되지 않는다. |

관리자의 bool 반환 함수는 프론트의 void 버튼 핸들러에서 호출하여 성공 여부를 처리한다. 런타임 관리자를 Inspector의 OnClick에 직접 끌어놓을 필요는 없다.

```csharp
// 프론트 컴포넌트의 이 함수를 구매 버튼 OnClick에 연결하고 상품 id를 전달한다.
public void OnClickBuy(string itemId)
{
    bool purchased = flow.TryBuy(itemId);
    // purchased에 따라 기존 UI의 성공/실패 메시지를 표시한다.
    // 돈을 직접 차감하거나 장비 단계를 다시 증가시키지 않는다.
}
```

상품 ID는 displayName이나 배열 번호가 아니라 ShopItemDefinition.id다.
현재 TryBuy는 bool만 반환한다. 실패 시 상점 상태/로딩/잔액/최대 단계/상품 설정을 확인할 수 있으나 상세 실패 사유 코드는 아직 없다.
아이템 목록이 비어 있으면 프론트는 빈 목록을 처리한다. 임의 가격의 상품이나 임시 화면을 자동 생성하지 않는다.

## 3. 이벤트: 구독 위치와 담당

| 이벤트 | 호출 시점 / 연결할 작업 |
| --- | --- |
| Changed | 상태·금액 변경 및 매 프레임 표시 갱신. 현재 값을 읽는 용도. |
| ChapterStarted | 로딩 완료 후 영업 시작. B는 주문 준비, 프론트는 영업 표시. |
| ChapterEnded(result) | 0초 종료 시 한 번. B는 미완료 조리·주문 중단, 프론트는 result를 표시. |
| OrderSettled | 주문 정산 성공 후. Session.SettledOrders의 마지막 영수증을 읽고 NPC 반응 연출. |
| ItemPurchased(itemId) | 구매 상태 반영 후. B/프론트는 구매 단계를 읽어 장비 효과/표시 갱신. |
| RunReset | 새 회차/메뉴 진입 초기화. B의 음식·주문 데이터와 프론트의 이전 선택·표시 정리. |

OnEnable에서 구독하고 OnDisable에서 반드시 해제한다. 해제할 수 있도록 이름 있는 함수나 저장한 delegate를 사용한다.
관리자는 씬 사이에도 유지된다. 새 화면이 늦게 열렸다면 이벤트만 기다리지 말고 현재 Session을 즉시 읽는다.
이벤트 콜백에서는 표시/담당 데이터 정리를 수행하고, 진행을 바꾸는 요청은 해당 버튼/게임 동작 시점에 보낸다.

## 4. B의 주문 결과 연결

```csharp
using CookAndRun.Progression;

// 주문 생성 시: 이 세 값은 주문 데이터에 보관한다.
var flow = GameFlowController.EnsureExists();
int runId = flow.Session.RunId;
int chapter = flow.Session.ChapterNumber;
string orderId = "order-001"; // 같은 챕터 안에서 유일한 ID
if (!flow.TryBeginOrder(orderId)) return;

// 나중에 조리·포장이 완료된 시점
if (!flow.TryBeginDelivery()) return;
// flow.LoadGameplayScene("Apartment"); // 실제 배달 씬 등록 후 연결

// 나중에 음식 전달 + 요청된 결제의 판정이 확정된 시점
var outcome = new OrderOutcome(runId, chapter, orderId, 10000,
    new[] { new OrderViolation("NO_BELL", 50), new OrderViolation("RECIPE", 70) },
    changeLoss: 0, timePenaltySeconds: 0);
bool accepted = flow.TryCompleteOrder(outcome); // 최대 70% 감액 → 3,000원
// false이면 결과가 거부됐다. 성공 연출/추가 지급을 하지 않는다.

// 결과 확정 뒤 NPC 반응이 끝나면 호출. 연출을 생략해도 다음 주문을 위해 호출한다.
flow.TryFinishCustomerReaction();
```

위 코드는 시점별 호출을 모은 설명이며 한 프레임에 전부 실행하는 예제가 아니다.
미완료 주문에는 TryCompleteOrder를 호출하지 않는다. 정상 주문은 violations를 생략한다.
모든 위반을 기록하며 감액 0% 위반도 정확도에서 제외한다. 환불 해당 조건은 100%를 전달한다.
현금 차액은 플레이어가 부담할 0 이상의 금액이다. 기본 보상에서 최대 감액률 하나를 적용한 뒤 별도로 뺀다.
벨은 '누르기 요청'과 '누르지 않기 요청'을 B가 구분해 판정한다. 누르기 누락의 감액률은 미정이며 A에서 금지 위반의 50%를 임의 적용하지 않는다.

### 종료·시간·로딩 약속

- B는 결과가 확정된 프레임의 Update/입력 콜백에서 TryCompleteOrder를 호출한다.
- A의 실행 순서 10000 LateUpdate가 그 프레임의 완료를 반영한 뒤 시간을 마감한다. 다음 프레임 유예는 없다.
- 시간 종료 시 진행 중 주문은 즉시 중단하고 수익·완료 건수에서 제외한다. NPC 반응 중 종료된 이미 정산한 주문은 유지한다.
- B는 ChapterEnded에서 조리/입력/코루틴을 정리한다. timeScale=0만으로 모든 Update/클릭 콜백이 차단되지는 않는다.
- 조리 시간은 Time.deltaTime 또는 같은 일시정지 상태를 따른다. 정지/로딩에는 멈추고 조립/배달/NPC 반응에는 진행한다.
- 실제 이동은 LoadGameplayScene을 사용한다. SceneManager.LoadScene을 직접 호출하면 A가 로딩 시작을 알 수 없다.
- 추가 페이드/비동기 준비는 BeginLoading()의 반환 토큰을 저장하고 finally/OnDisable에서 EndLoading(token)을 한 번 호출한다.
- NPC 반응을 로딩으로 등록하지 않는다. 결과/상점/엔딩에서는 영업 시간이 흐르지 않는다.

## 5. 설정 데이터

설정 파일 없이도 기본값으로 작동한다. 팀이 값을 편집하려면 Unity Project 창에서 Create > CookAndRun > Progression Settings를 선택하고,
파일을 Assets/Resources/ProgressionSettings.asset에 둔다. 이는 팀이 만드는 설정 데이터이며 A는 파일을 자동 생성하지 않는다.
설정 변경 후 Play를 다시 시작한다.

- 제한시간 180초, 목표 수익 20,000 / 30,000 / 45,000 / 60,000 / 80,000원, CH 5 정확도 80%.
- 초기 보유금 0원, 손실은 음수까지 기록. 상점 구매는 보유금만 변경하며 통과 판정용 수익은 바꾸지 않는다.
- 실제 상품 가격은 미정이라 shopItems 기본값은 빈 목록이다.
- 상품마다 중복되지 않는 id, displayName, effectDescription, price, maxLevel을 팀이 등록한다.
- 같은 상품은 현재 단일 가격으로 maxLevel까지 구매한다. 구매 상태는 새 게임·재도전·앱 재실행에도 유지된다.
- UI 표현과 장비의 실제 조리 효과는 프론트/B가 연결한다. A는 가격 검증·차감·소유 상태만 처리한다.
- 튜토리얼 CH 0 화면/씬은 프론트/B가 준비하고 완료 시 StartNewGame으로 본편과 연결한다.

## 6. 테스트와 공유

Unity Window > General > Test Runner에서 EditMode/PlayMode를 실행한다.
PlayMode는 실제 Kitchen/MainMenuScene을 로드하므로 별도 검증 복사본에서 실행한다. 테스트가 씬/에셋을 저장하지는 않는다.
테스트는 UI 버튼 없이 관리자를 호출하여 시작·일시정지·로딩·정산·상점·다음 챕터·재시작을 확인한다.
2026-10-13 Unity 6000.0.65f1 별도 복사본 검증: EditMode 21/21, PlayMode 8/8 통과. 화면 생성 제거 외에 visang 원본의 작동 코드를 유지했는지도 비교 확인했다.
C#과 .meta를 함께 공유하며 프론트가 작업한 씬/이미지는 변경하지 않는다.

## 근거

### 2026-10-28 튜토리얼 배달 B 연결

Tutorial_delivery의 B 결과는 독립 튜토리얼 결과다. CH1 시작/OrderOutcome 제출이나 돈·시간 변경을 하지 않는다.
TutorialDeliveryController.DeliveryCompleted를 OnEnable 구독/OnDisable 해제하고 늦게 연 화면은 LastResult를 읽는다.
본편 연결은 주문 등록·결제·감액률·시간 종료 중단 계약이 필요하다. 본편 실행 중 복귀는 LoadGameplayScene에 위임한다.
인계 API, 씬 참조, 검증은 [BackendB-TutorialDelivery.md](BackendB-TutorialDelivery.md)를 참조한다.

- 사용자 제공 쿡앤런 요구사항 명세서 및 최종 게임기획서의 시간·정산·상점·재시작 규칙.
- 직접 확정: 즉시 주문 종료, 정산 수익으로 통과 판정, 일시정지/로딩 중 시간 정지, 초기 0원·음수 기록.
- 2026-10-13: 화면은 프론트 담당. 백엔드 A는 작동 코드와 연결용 주석만 작성.


## 2026-10-31 STAGE1 영수증 시간 정책

- STAGE1의 영수증 목록·상세 및 전체 주문 조회에서는 `SetBusinessClockSuspended` 정지 토큰을 잡지 않는다. UI 입력/이동 잠금과 시간 정지는 별도다.
- 가방 선택·전달 확인·일시정지·로딩은 기존 정지 정책을 유지한다. 2026-11-01부터 본편 NPC 전달·반응·결과 확인은 시간을 정지하지 않는다. STAGE1 제한시간은 기존 180초다.
- UI가 ESC로 창을 닫을 때 `ConsumePauseShortcut()`을 같은 프레임의 Update에서 먼저 호출한다. 실행 순서 10000인 A 관리자가 같은 ESC로 일시정지를 켜지 않게 한다. 이 API는 시간을 정지하지 않는다.
- 조회 중 시간 종료 시 영수증과 전체 주문 창을 닫고 기존 정산/재도전 처리를 사용한다.
## Kitchen 오프닝 연결 (2026-10-30)

프론트 연출 `KitchenOpening`을 추가했다. 연결은 [Tutorial-Opening.md](Tutorial-Opening.md)를 따른다. 연출의 '동전 몇 개' 표시는 실제 Session 재화가 아니다. 10월 31일 연결 이후 첫 주문서 클릭은 `OrderChecked` 알림과 함께 현재 STAGE1 전체 주문을 표시한다. 주문 생성 자체는 Stage1_Start가 담당한다.

`Assets/Codes/GameFlowController.cs`와 `BackendA/Runtime/GameFlowController.cs`에 같은 전체 이름의 관리자가 별도로 존재한다. 오프닝과 기존 조리 코드는 Assembly-CSharp의 화면 로딩 관리자 `BeginLoading/EndLoading/IsLoading`을 사용한다. 현재 이 관리자는 GameplayLoadingBridge를 통해 A의 영업 시간도 정지/복원한다. 호출자는 자신이 받은 토큰을 같은 관리자에 반환하며 중복 해제하지 않는다. 관리자 통합은 포함하지 않았다.

## 포장 화면 연결 (2026-10-30)

포장 기능의 프론트/B 연결은 [Packing-Integration.md](Packing-Integration.md)를 따른다. 포장은 완성 음식을 이동·묶어 기록만 보존하며 주문/재화/시간을 변경하거나 배달 성공을 판정하지 않는다. 포장 창은 기존 Assembly-CSharp 화면 로딩 관리자의 토큰으로 입력을 막고 닫을 때 해제한다. BackendA 런타임의 같은 이름 관리자와 혼용하지 않는다.

## 2026-10-31 시작 화면·튜토리얼·주방·STAGE1 연결

전체 실행 방법과 인계 계약은 [GameFlow-Integration.md](GameFlow-Integration.md)를 따른다. 튜토리얼은 정확히 배달해야 통과하고, 실패 시 연습을 다시 시작한다. 성공 후 본편 주문과 180초 세션을 만들고 Cooking의 기존 포장/오프닝을 연결한다. 포장 창은 타이머를 정지하되 내부 선택은 허용하고, 영수증/전체 주문에서는 시간이 흐른다. 본편 재도전은 주방으로 복귀해 이전 시도 음식 데이터를 비운다. 일반 왕복은 그대로 보존한다.

### 2026-10-31 메뉴 분리 / 요리 HUD
전체 흐름 시작 씬은 MainPlay, 기존 MainMenuScene은 Kitchen 직접 진입을 유지합니다. GameFlowController.MenuSceneName이 시작 메뉴를 기억하여 복귀합니다. Stage1HUD는 조립 완료 버튼과 CookInven 영역을 피해서 표시합니다. 상세 실행 방법은 GameFlow-Integration.md를 참고하세요.

### STAGE1 주문 조합 / 주문 창 자동 표시 수정
- 주방 최초 진입(또는 새 재도전)의 주문 안내만 자동 표시한다. 조립 완료나 배달 후 주방 복귀 때는 전체 주문 확인 버튼으로 직접 연다.
- 한 묶음의 첫 주문은 기존 기본 조합(빵 2개, 패티·치즈·양상추·토마토 각 1개)이다.
- 나머지 두 주문은 기본 재료 중 빵을 제외한 1~2종을 각각 1개 추가/제외한다. 패티는 최소 1개를 유지한다. 0개인 재료는 목록에서 제외한다.
- 새 묶음 생성 시 조합을 추첨하며, 영수증 조회·조립·배달 왕복 중에는 변경하지 않는다. 기존 튜토리얼 레시피와 음식/사이드 수량은 유지한다.

### 공통 씬 전환 연출

- 일반 Kitchen 진입은 오토바이 이미지만 먼저 페이드 아웃하고 검정 배경을 한 프레임 유지한 뒤, 검정 배경을 2초 동안 걷어 주방을 표시한다. 튜토리얼 시작은 아래 최신 3초 어두워짐·3초 밝아짐 규칙을 따른다. 오프닝 대사는 밝아지기 시작할 때 진행한다. 다음 전환에서는 오토바이 불투명도를 복원한다.

- 씬 연결은 `GameplayLoadingBridge.LoadScene(sceneName)` 열거자를 통해 실행한다. GameFlowController의 기존 전환 요청도 이 경로를 사용한다. 프론트 `SceneTransition`이 로더를 등록하며, 미등록 환경에서는 기본 비동기 로드로 작동한다. 백엔드는 화면을 생성하지 않는다.
- `Assets/Resources/LoadingAnimation.asset`은 기존 `Assets/Sprites/loading.png`를 참조한다. 자동 슬라이스의 파편을 사용하지 않고 4열×2행을 좌상단부터 재생한다. 원본 이미지/임포트/팀원 씬은 수정하지 않는다.
- 일반 씬 전환의 기존 0.6초 설정과 최소 3초(실시간)는 유지한다. 튜토리얼 게임 시작은 아래 최신 3초 어두워짐·3초 밝아짐 규칙을 따른다. 로드가 늦으면 검은 화면에서 대기하므로 길어질 수 있다. 일반 전환의 크기/프레임 속도/시간은 LoadingAnimation 에셋에서 프론트가 조정한다.
- `Making_Burger` 진입과 복귀는 연출을 생략한다. 기존 Kitchen SceneFadeIn은 공통 전환 중 중복 실행하지 않는다. 에디터에서 Kitchen을 직접 실행할 때는 기존 페이드가 유지된다.
- MainPlay는 `StartOrResumeMainPlay()`를 통해 A의 주방 스테이지 0 시작/재개를 요청한다. 실제 주방 조리·포장 이후 튜토리얼 배달을 진행하며, 성공 후 선택 화면을 연다.
- 공통 연출은 BeginLoading/EndLoading 토큰을 보유하고 새 회차 초기화 시 다시 확보한다. 프론트는 연출 중 재화/남은 시간/주문을 별도로 변경하지 않는다. 오프닝 대사도 공통 연출 종료 후 진행한다.
- 별도 이벤트 구독은 필요 없다. 기존 페이드/오프닝은 `GameplayLoadingBridge.IsTransitionActive`를 현재 상태로 읽는다. 새 씬 연결도 이 브리지를 통해야 연출이 적용된다.

### Kitchen 내부 햄버거 조립 화면

- 조립대의 F/버튼은 `BurgerCookingStation.TryEnterBurger()`로 기존 화면을 Kitchen 위에 연다. `Making_Burger` 씬을 로드하지 않으며 그릴/튀김기 오브젝트와 조리 시간이 유지된다.
- 프론트 입력 담당은 `BurgerAssemblyOverlay.BlocksKitchenInput`을 읽어 주방 이동·조리 상호작용·포장 입력만 막는다. 조립 동안 영업 시간과 굽기/튀기기는 계속 진행하므로 로딩 토큰이나 일시정지를 추가하지 않는다.
- ESC는 미완성 조립을 취소하고 주방 화면으로 복귀한다. 미완성 패티는 소비하지 않으며 같은 ESC로 일시정지가 열리지 않는다. 완성 버튼은 기존 저장·차감을 한 번 확정한 후 화면을 닫는다.
- `Resources/BurgerAssemblyOverlay.prefab`은 기존 `Making_Burger` 화면을 재사용한다. 원본 화면 편집을 반영할 때 `CookAndRun/Burger/Rebuild Assembly Overlay From Existing Scene`을 실행한다. 원본 씬은 저장/변경하지 않는다.
## 2026-11-01 MainPlay 스테이지 0 / 단일 영업 타이머 (당시 기준)

- MainPlay는 메뉴를 유지한다. 새 회차의 시작 버튼은 A `StartTutorialGame` → `Stage1_Start`의 기존 Run/HUD → 실제 0번 `Kitchen`으로 진입한다. 기존 회차가 있으면 `ResumeMainPlay`로 같은 단계의 주방을 다시 연다. MainPlay sceneLoaded만으로 회차를 초기화하지 않는다.
- A `GameSession`/`ChapterRules`가 실제 `ChapterNumber == 0`을 지원한다. 현재 튜토리얼에는 제한 시간 설정이 없어 `ChapterRules(0,0,0)`과 `HasTimeLimit == false`로 표현하며 임의 시간 초과 실패를 추가하지 않는다. 이때 `RemainingSeconds == 0`은 만료가 아니다. 같은 A LateUpdate에서 진행하는 `ElapsedSeconds`(초)를 주방/배달 HUD가 읽는다. 본편은 기존 `RemainingSeconds`를 읽는다. 표시에서 시간을 복사/차감하지 않는다.
- 배달 출발과 주방 복귀는 `Stage1Run.Travel` → A `LoadGameplayScene`을 사용한다. 일반 복귀에 새 게임/스테이지 준비/음식 초기화를 호출하지 않는다. 실패 재도전은 기존 `RetryStage1`에서 새 회차 토큰과 해당 스테이지 시간을 준비한다. 다음 챕터/정산/상점 규칙은 유지한다.
- 일시정지는 A `SetPaused`, 씬/페이드 로딩은 기존 `BeginLoading`/`EndLoading(token)`으로 제어한다. 조리 측 기존 로딩 관리자는 `GameplayLoadingBridge`를 통해 같은 A 세션을 정지한다. 중첩 로딩이 모두 해제된 뒤 재개한다. NPC 반응에는 로딩/영업 정지 토큰을 잡지 않는다.
- HUD/기존 프론트의 구독은 OnEnable에서 연결하고 OnDisable에서 해제한다. 새 화면은 A `Session`/`HasRun`을 읽어 즉시 표시한다. `ChapterEnded`에서 별도로 타이머를 끝내거나 재화를 중복 정산하지 않는다. 영업 종료는 A LateUpdate의 상태 전이에서 한 번 통지한다.
- 자동 검증: `Assets/Tests/BackendA/Editor/BusinessClockTests.cs`. 기존 화면/에셋은 추가하지 않으며 새 스테이지 콘텐츠나 미정 기획 수치는 확정하지 않는다.

- 0번 배달 목적지는 `Stage1Run.tutorialDeliveryScene = Tutorial_delivery`, 1번은 기존 `stage1DeliveryScene = Stage1_Delivery`다. 기존 `Stage1_Start`에 두 참조를 명시했으며 별도 씬/Canvas/프리팹은 만들지 않는다. 포장 인계·가방 용량·봉투 고유 ID 검증은 같은 Run 경로를 사용한다. 실제 0번에서는 연습 봉투를 공급하지 않는다.
- 튜토리얼 B는 공유 DeliverySession의 실제 판정 확정 시 `ReportTutorialDelivery(token, success)`를 A에 요청한다. 이 호출은 보상·영수증·본편 완료 건수를 만들지 않는다. 결과는 성공/실패 모두 보존하고 NPC 반응 동안에도 A 시간은 흐른다.
- NPC 반응 종료 후 확인 버튼이 `Stage1Run.AcknowledgeTutorialResult` → A `TryFinishCustomerReaction`을 호출한다. 이후 복귀 버튼만 `CompleteTutorial` → A `CompleteTutorialStage(token,target)`를 요청한다. 실제 공유 성공 결과/확인 여부/현재 회차를 검증하고 한 번만 본편 초기 세션을 생성한다. 스테이지 1은 기존 180초/초기 보유금/수익 0/완료 0으로 시작하고 튜토리얼 음식·봉투·기록을 이월하지 않는다.
- 잘못된 배달은 확인 후 `RetryTutorialDelivery`로 재시도한다. 음식이 틀리면 봉투 복원 없이 같은 0번 주방으로 복귀한다. 음식이 정확하면 아래 2026-11-08의 배달 전용 체크포인트 경로를 사용한다. 같은 A 세션/경과 시간과 미소비 음식은 유지한다. 본편 실패 규칙은 유지한다. 영구 튜토리얼 스킵 저장은 없다.
- `Stage0JourneyTests`는 그릴 Update로 실제 굽기, 튀김기·냉장고·버거 조립/완성 버튼·포장 API, 튜토리얼 실패/재조리/성공, NPC 확인 전 진행 차단, 단일 전환, 데이터 분리, 같은 단계 왕복·MainPlay 재호출을 검증한다. 이벤트 구독자는 기존처럼 OnEnable 구독/OnDisable 해제 후 현재 A Session/Run 상태를 즉시 읽고 추가 보상/시간 변경을 하지 않는다.


## 2026-11-02 배달 UI 연결 변경 (Deliver2 검토용)

- 최신 main의 요리·포장·튜토리얼 연결을 기반으로 배달 표시/입력만 개선한다.
- `IDeliveryViewContext.InteractionTarget`은 표시 전용이다. Deliver 통합에서는 기존 F 진입 기준인 현관을 반환한다. NPC 등장 후의 직접 전달 거리와 기존 진입/입력 잠금은 Deliver 규칙을 유지한다.
- `SettlementSummary`는 STAGE1에서 `GameSession.SettledOrders`의 실제 주문 정산을 읽는다. UI가 보상이나 감액을 다시 계산하지 않는다. 튜토리얼에는 재화 정산 없음으로 표시한다.
- STAGE1 실패는 기존대로 감액 후 주문 완료다. 재조리 안내는 표시하지 않는다. 튜토리얼은 정확히 배달할 때까지 재도전한다. 본 게임 연결 튜토리얼의 음식 오류만 주방 재조리·포장으로 연결하고, 음식이 맞는 전달 요청 오류는 배달부터 재시도한다.
- STAGE1 결과는 성공/실패 사유, 기본 보상, 실제 감액률과 차감액, 최종 정산액을 즉시 표시한다. 튜토리얼은 Deliver의 1인칭 수령/회수/반응/퇴장/문 닫힘/자동 복귀를 유지하고 큰 결과 창을 열지 않는다.
- 봉투 클릭 선택 시 내용물 창을 고정한다. 다른 봉투의 단순 hover는 선택을 바꾸지 않는다. `DeliveryFoodHover`가 음식 행의 hover/클릭을 `DeliveryItemList.InspectFood`로 연결한다. 햄버거는 실제 재료, 음료·사이드는 실제 종류/수량을 표시한다.
- `TutorialDeliveryView`가 고정 HUD 아래에 영수증·미니맵·선택 주문을 배치하고 결과 창과 대사 위치를 조정한다. 결과 창의 임시 크기 변경은 닫을 때 복원한다.
- 영수증과 배달 결과/반응 중 영업 시간은 계속 흐른다. 봉투 선택/전달 확인의 기존 시간 규칙은 유지한다.
- 2026-11-04 Deliver 작업 트리에 통합했다. Deliver2의 NPC 중심 진입 거리/완료 현관 차단/배달 연출 교체는 제외했다. 커밋·푸시·병합 커밋은 만들지 않았다.


- 2026-11-02 포장/튀김 연결: `GameplayLoadingBridge.CanAdvanceBackgroundCooking`은 포장 소유 잠금과 실제 일시정지/로딩/정산을 구분하는 읽기 전용 판정이다. 튀김 런타임만 사용하며 A 타이머·재화·입력 상태를 변경하지 않는다. 상세 규칙은 `Packing-Integration.md` 참고.

### 공통 씬 전환 연출

- 일반 Kitchen 진입은 오토바이 이미지만 먼저 페이드 아웃하고 검정 배경을 한 프레임 유지한 뒤, 검정 배경을 2초 동안 걷어 주방을 표시한다. 튜토리얼 시작은 아래 최신 3초 어두워짐·3초 밝아짐 규칙을 따른다. 오프닝 대사는 밝아지기 시작할 때 진행한다. 다음 전환에서는 오토바이 불투명도를 복원한다.

- 씬 연결은 `GameplayLoadingBridge.LoadScene(sceneName)` 열거자를 통해 실행한다. GameFlowController의 기존 전환 요청도 이 경로를 사용한다. 프론트 `SceneTransition`이 로더를 등록하며, 미등록 환경에서는 기본 비동기 로드로 작동한다. 백엔드는 화면을 생성하지 않는다.
- `Assets/Resources/LoadingAnimation.asset`은 기존 `Assets/Sprites/loading.png`를 참조한다. 자동 슬라이스의 파편을 사용하지 않고 4열×2행을 좌상단부터 재생한다. 원본 이미지/임포트/팀원 씬은 수정하지 않는다.
- 일반 씬 전환의 기존 0.6초 설정과 최소 3초(실시간)는 유지한다. 튜토리얼 게임 시작은 아래 최신 3초 어두워짐·3초 밝아짐 규칙을 따른다. 로드가 늦으면 검은 화면에서 대기하므로 길어질 수 있다. 일반 전환의 크기/프레임 속도/시간은 LoadingAnimation 에셋에서 프론트가 조정한다.
- `Making_Burger` 진입과 복귀는 연출을 생략한다. 기존 Kitchen SceneFadeIn은 공통 전환 중 중복 실행하지 않는다. 에디터에서 Kitchen을 직접 실행할 때는 기존 페이드가 유지된다.
- MainPlay는 `StartOrResumeMainPlay()`를 호출한다. 새 회차는 실제 스테이지 0의 조리·포장 → 배달 성공 → STAGE1 순서이며, 기존 회차는 같은 주방으로 재개한다. 전환 연출만 공통 로더를 사용한다.
- 공통 연출은 BeginLoading/EndLoading 토큰을 보유하고 새 회차 초기화 시 다시 확보한다. 프론트는 연출 중 재화/남은 시간/주문을 별도로 변경하지 않는다. 오프닝 대사도 공통 연출 종료 후 진행한다.
- 별도 이벤트 구독은 필요 없다. 기존 페이드/오프닝은 `GameplayLoadingBridge.IsTransitionActive`를 현재 상태로 읽는다. 새 씬 연결도 이 브리지를 통해야 연출이 적용된다.

### Kitchen 내부 햄버거 조립 화면

- 조립대의 F/버튼은 `BurgerCookingStation.TryEnterBurger()`로 기존 화면을 Kitchen 위에 연다. `Making_Burger` 씬을 로드하지 않으며 그릴/튀김기 오브젝트와 조리 시간이 유지된다.
- 프론트 입력 담당은 `BurgerAssemblyOverlay.BlocksKitchenInput`을 읽어 주방 이동·조리 상호작용·포장 입력만 막는다. 조립 동안 영업 시간과 굽기/튀기기는 계속 진행하므로 로딩 토큰이나 일시정지를 추가하지 않는다.
- ESC는 미완성 조립을 취소하고 주방 화면으로 복귀한다. 미완성 패티는 소비하지 않으며 같은 ESC로 일시정지가 열리지 않는다. 완성 버튼은 기존 저장·차감을 한 번 확정한 후 화면을 닫는다.
- `Resources/BurgerAssemblyOverlay.prefab`은 기존 `Making_Burger` 화면을 재사용한다. 원본 화면 편집을 반영할 때 `CookAndRun/Burger/Rebuild Assembly Overlay From Existing Scene`을 실행한다. 원본 씬은 저장/변경하지 않는다.


## 2026-11-03 main 통합 기준

- Deliver2 `2c35187`과 Cooking `4b7304e`의 게임 변경사항을 통합한다. 사용자 확인에 따라 MainPlay의 새 게임은 실제 튜토리얼 조리·포장 → 배달 성공 → STAGE1 순서를 유지한다. 실패 튜토리얼은 재도전한다.
- Cooking의 주방 내부 조립/취소·재료 선택/공통 오토바이 전환과 Deliver2의 포장 상세 조회·튀김 상태 보존·배달 정산 표시를 함께 유지한다. STAGE1 시작은 180초다.
- `Stage1Entry`와 `Stage1Run`은 공통 전환 완료를 기다린 뒤 초기화한다. 이미 생성된 0번 세션을 1번으로 덮어쓰지 않는다. MainPlay는 기존 회차를 재개할 때 음식·주문을 초기화하지 않는다.
- STAGE1의 ‘전달할 주문: ○○호’ 안내 줄과 배경을 숨긴다. 호수 조회와 주문 선택은 영수증에서 유지한다. 이전 씬의 selectedReceiptLabel 참조는 호환용으로 남기고 생성 도구도 안내 줄을 다시 표시하지 않는다.
- Cooking에 잘못 포함된 키 파일과 해당 커밋 이력은 가져오지 않는다. 공통 조상에 게임 변경 스냅샷만 적용하여 통합하며 원본 Cooking 브랜치는 수정하지 않는다. 이후 Cooking 작업은 정리된 main을 기준으로 새 브랜치를 만드는 것이 좋다.
- 같은 폴더에 중복된 테스트 asmdef는 기존 BusinessClock 테스트 어셈블리로 통합한다. 튜토리얼 통합 검증은 실제 Kitchen 내부 조립 진입을 사용하며 재료 순환 선택 방식에 맞춰 입력한다.

- 통합 검증: Unity 6000.0.65f1 EditMode 전체 136개 중 최초 134개 통과. 삭제된 안내 줄 검사와 프레임 수 기반 전환 대기를 수정한 뒤 해당 2개를 재실행하여 모두 통과했다(총 136개 항목 검증). 실제 조리·포장 → 튜토리얼 재도전/성공 → STAGE1, 포장 상세 조회, 튀김 유지, 배달 정산 및 화면 배치를 포함한다. 별도 플레이어 빌드는 실행하지 않았다.


## 2026-11-04 요리 조립 슬롯·배달 가독성 개선 (Deliver2)

- `BurgerDraftWorkspace`가 같은 스테이지의 미완성 햄버거 3개를 보존한다. `BurgerAssemblyController.SelectDraft(0~2)`로 선택하고 `TryUndoLastIngredient()`로 선택한 버거의 마지막 재료만 되돌린다. 화면 닫기/다시 열기/같은 스테이지 배달 왕복에서는 초안을 지우지 않는다. 앞선 문서의 “조립 취소 시 초안 삭제” 설명은 이 규칙으로 대체한다.
- 패티는 조립 시 예약하고 **완성에 성공했을 때만** 기존 재고에서 소비한다. 다른 슬롯이 예약한 패티는 중복 사용하지 못한다. 취소 시 예약만 해제하므로 실제 재고에 패티를 추가하지 않는다. 나머지 재료는 기존 무제한 선택 규칙을 유지한다. 완성품의 `BurgerRecipe`는 슬롯별 실제 구성을 담아 기존 인벤토리/포장에 전달된다.
- 선택 슬롯을 완성하면 남아 있는 미완성 슬롯으로 전환한다. 모두 완성하면 기존처럼 주방으로 복귀한다. 새 게임/스테이지/재도전의 `KitchenPattyInventory.ResetForNewAttempt()`만 초안을 초기화한다. 조립 오버레이와 기존 튀김/그릴 진행 방식은 유지한다.
- 주방·튜토리얼의 출발 버튼은 모두 “배달 시작”이며 목적지 판정은 기존 `Stage1Run` 경로를 사용한다. `DeliveryReadableStyle`은 버튼의 기존 onClick을 보존하고 색상·글꼴·테두리만 적용한다. `DeliveryPixelButton`은 CanvasRenderer가 필요한 UI Graphic이다. 원본 버튼 PNG를 변형하지 않는다.
- `Assets/Resources/Fonts`의 NanumGothic Regular/Bold는 동봉한 SIL OFL 라이선스로 배포한다. 출처는 같은 폴더의 SOURCE.txt다. 그림에 이미 들어 있는 제목은 보존하고 실제 데이터 본문만 스타일을 적용한다.
- 봉투 GUID는 연결·판정에만 사용한다. 화면에는 “봉투 N”을 표시한다. 선택된 봉투 상세는 고정되며 음식에 마우스를 올리면 실제 재료/음료 종류를 조회한다. 음식·재료는 각 마스크 안에서 스크롤하고 여러 버거는 이전/다음으로 구분한다.
- Deliver 통합에서는 STAGE1의 기존 현관 진입/완료 현관 처리와 직접 전달 거리·타이밍을 유지한다. 호출 전 노크/벨/문 앞 두기와 호출 후 직접 전달 선택지는 기존 판정에 연결한다. 금지 행동은 기존 감액 규칙으로 판정하며 정답만 표시하지 않는다.
- 월드 음식봉투 크기/위치도 Deliver 값을 유지한다. 가방 UI의 내용물 고정·짧은 봉투 이름·한글 가독성 개선만 결합했다.
- 배달 결과·스테이지 결과의 숫자는 기존 정산 데이터에서 읽는다. 타이머/감액/튜토리얼 성공 후 STAGE1 진행 규칙은 변경하지 않는다.

- Deliver2 원본에서 실행했던 검증(이번 Deliver 통합 결과가 아님): Unity 6000.0.65f1 전체 136개를 실행해 133개 통과했고, 변경 전 UI/완료 현관 동작을 기대하던 3개 검증을 새 규칙에 맞춘 뒤 관련 12개를 재실행해 모두 통과했다. 이후 목록 마스크/글꼴 캡처/표시 이름 변경은 해당 UI 테스트를 추가 재실행했다. 실제 Play Mode에서 슬롯 전환·되돌리기·완성·포장 연결, 튀김/그릴 진행, 튜토리얼 성공/재도전, STAGE1 전달과 정산을 확인했다. 1920×1080 및 960×540 렌더 캡처를 점검했다. 별도 실행 파일 빌드와 장시간 수동 플레이는 수행하지 않았다.
- 최종 봉투 표시 이름/클리핑 회귀 검증: DeliveryArtworkTests와 튜토리얼 상호작용 Play Mode 테스트 5개 모두 통과. 가방 슬롯과 상세 창에서 동일한 표시 이름을 사용하며 내부 ID는 노출하지 않는다.

## 2026-11-04 카페24 써라운드 적용

- 사용자 제공 Cafe24Ssurround-v2.0.ttf를 공용 본문 글꼴로 사용한다. 배달 가방/확인/결과/주문·상태·대사, 조립 버튼, 포장/재료 상세/오프닝의 일반 글꼴을 통일했다. 이미지 안에 그려진 제목은 그대로 유지한다.
- 공용 Resources 글꼴은 화면 종료 시 Destroy하지 않는다. 라이선스와 출처는 Assets/Resources/Fonts/License-Ssurround.pdf 및 Cafe24-SOURCE.txt에 보관한다. 기존 나눔고딕 파일은 이전 참조 보존을 위해 유지하지만 본문 스타일은 카페24를 사용한다.
- 조립 슬롯은 선택 표시와 햄버거 번호만 표시한다. 층수 데이터나 실제 재료 기록은 변경하지 않고 화면의 층수 문구만 제거했다.

- Deliver2 원본의 검증 기록(이번 통합 결과가 아님): 분리된 Unity 프로젝트에서 전달 레이아웃·햄버거 조립 테스트 3/3 통과. 1920×1080 및 960×540 캡처로 새 글꼴과 슬롯 층수 제거 확인. 전달 확인 목록은 글꼴 높이 반올림에 대비해 스크롤 내용 높이에 여유를 추가함.


## 2026-11-04 주문서/주방 안내 UI 정리
- KitchenOpening: 첫 주문 안내를 우측 주문서 버튼 위로 이동. 버튼은 ‘주문서 확인’ 한 문구와 공용 픽셀 테두리 사용. 대사의 가운데 말줄임표를 일반 마침표 3개로 교체.
- Stage1HUD: 상태 패널/주문/계속하기 버튼은 기존 크림색·금색 스타일 사용. 기존 시간/목표/정산 데이터와 동작은 유지.
- Stage1OrderBoard: HUD Start가 기존 주문 패널에 연결. 실제 DeliveryOrder.expected에서 음식·수량·개별 햄버거 재료를 읽어 아이콘 카드로 표시. 탭은 조회 전용이며 배달 대상은 변경하지 않음. 변경 revision에서만 다시 그리며 긴 내용은 ScrollRect 안에 제한.
- 기존 ordersText는 호환용 데이터만 유지하고 화면에서는 숨김. 전체 주문을 열어도 영업 시간은 계속 흐름. 폰트는 사용자 제공 카페24 써라운드 유지.
- FramePanel은 패널의 기존 Image를 투명하게 남겨 클릭 차단 보존. 원화 버튼으로 복귀할 때 targetGraphic도 원래 Image로 복원.

- Deliver2 원본의 최종 검증 기록(이번 통합 결과가 아님): 분리된 Unity 6000.0.65f1 프로젝트에서 Stage0JourneyTests 및 DeliveryInteractionLayoutTests 5/5 통과. 튜토리얼 조리·포장·실패 재도전·성공 후 STAGE1 연결, 주문서 조회 중 시간 진행 및 주문 데이터 불변을 검증했다. 1920×1080과 960×540 Play Mode 렌더 캡처로 주문서 제목/음식/재료 수량과 결과창의 잘림·겹침을 확인했다. 테스트 결과: work/casual-orders-verified.xml(작업공간). 별도 실행 파일 빌드 및 장시간 수동 플레이는 수행하지 않았다.

### 2026-11-06 · 이전 v4.1 표시 연결 (최신은 아래 v4.2)

튜토리얼은 `AnimationV41/TutorialMotionV41.asset`을 사용한다. 원본 v4 프로필/PNG와 STAGE1 연결은 보존한다. 배경은 overlay 전체를 채우고, 인물/행동 메뉴는 기존 1280×720 구도를 유지한다. 문짝은 NPC 출입구 마스크와 독립된 연속 투영 메시이며 NPC/실내의 가림은 유지한다.

`CallV41`/`HandoffV41`/`CloseDoorV41`는 표시만 재생한다. 기존 Controller의 세션 수락/봉투 소비/정산/완료 통지를 다시 호출하지 않는다. 전달 3→4에서 별도 봉투를 숨기는 계약도 유지한다. 표시 코루틴은 기존 scaled deltaTime/명시적 일시정지 정책을 따른다. 종료/중단/재개 처리는 기존 Controller와 `Close`/`ResetV4`를 사용한다.

NPC가 문을 닫을 때 `handleGrip`의 복제 손을 표시하지 않는다. `npcDoorReach`가 원래 NPC 이미지의 연결된 팔을 안쪽 가장자리로 잇고, NPC 이미지 전체는 문 뒤에서 가려진다. `calmInsideGrip`/`angryInsideGrip`/`closeShoulderOffset`/`insideGripLimit`/`insideEdgeInset`은 장면별 프로필 값이다. 기존 `DoorHandleError`는 이전 v4 복제 손 좌표 검사값으로, v4.1의 접촉/팔 연결/가림 판정에 사용하지 않는다. 0이라는 수치가 외형 검증을 대신하지 않는다.

### 2026-11-06 · 최신 v4.2 원본 포즈와 바깥 문

튜토리얼의 저장 프로필은 `AnimationV42/TutorialMotionV42.asset`이다. `preservePosePixels=true`이며 플레이어 팔과 NPC 팔/몸 메시 변형을 사용하지 않는다. 원본 셀 전체를 균일 배율로 표시하고 이동으로 접점을 연결한다. 이전 v4.1의 소매 끌어당기기와 NPC 팔 변형 계약은 최신 프로필에 적용하지 않는다. `doorOpensOutward`/`DeliveryDoorProjection.opensOutward`가 켜져 문이 바깥으로 열리고 NPC는 문 뒤에서 원본 시트 그대로 가려진다.

`HandoffRigidV42`와 `PlaceRigidV42`는 기존 세션이 수락한 결과의 표시만 담당한다. 판정·봉투 소비·정산·완료 통지를 호출하지 않는다. 별도 봉투→NPC 4번 내장 봉투 전환, 접지→손 놓기, 문 완전 닫힘→같은 씬 이동 화면 복귀를 유지한다. 명시적 일시정지는 기존 scaled deltaTime, 중단/재개는 기존 Controller와 Close/Reset 처리다. STAGE1과 주방 연결은 바꾸지 않는다.

### 2026-11-06 · 최신 컷신 팩 연결

현재 튜토리얼 프로필은 `CutsceneV1/TutorialCutsceneMotion.asset`이며 선택적 `DeliveryCutscenePack`을 참조한다. 벨의 접촉/눌림/소리와 manifest의 5단계 문, 기존 NPC의 닫기만 교체했다. 기존 v4 노크/직접 전달/내려놓기와 Controller/Core의 주문·호출·소비·정산·시간 경로는 유지한다. `CloseCutsceneDoor`는 기존 수락 결과의 성공/실패 분기를 읽고 문이 완전히 닫힌 뒤 기존 표시 완료 콜백으로 돌아간다. 연출에서 정산이나 소비를 호출하지 않는다.

### 2026-11-07 · 조리 음량과 STAGE1 주문 도착 표시

- `GameAudio.Play`는 `GrillStart`/`FryerStart`만 기존 재생 음량의 45%로 출력한다(약 -7 dB). 나머지 효과음과 BGM 음량은 유지한다.
- `SoundCue.OrderArrived`는 기존 `KitchenOpening`의 2음 주문 알림을 공용 클립 `22-order-arrived`로 옮긴 것이다. 튜토리얼 오프닝과 본편 HUD가 같은 클립을 사용한다. `Documentation/AudioTools/generate_character_audio.py`의 `order_chime`으로 재생성할 수 있다.
- `Stage1HUD`는 현재 Run의 Batch 객체/BatchNumber를 읽어 본편 새 주문 묶음마다 한 번 알린다. 로딩·일시정지·배달 모달 동안에는 보류하며, 표시 가능한 때 주문 알림음과 기존 HUD 안내 Text/픽셀 프레임을 표시한다. 주문 버튼은 처음 2초 동안만 살짝 강조하고, 안내는 `OpenOrders()`에서 확인하면 사라진다. 포장 인계·주문 창 재열기·주방 왕복·일시정지 복귀는 알림음을 반복하지 않는다. 튜토리얼은 기존 오프닝/안내를 유지한다.
- 이 표시는 별도 이벤트 구독을 요구하지 않는다. HUD Update에서 현재 상태만 읽으며 주문 생성·정산·시간 변경을 요청하지 않는다. 안내와 주문 조회 중 영업 시간은 기존대로 흐른다. 새 시도는 새 Batch로 구분한다.
- `KitchenStage1Link`의 본편 첫 진입 주문창 자동 열기를 제거해, 도착 알림을 보고 사용자가 주문서를 확인하게 한다. 오프닝이 없는 튜토리얼의 기존 자동 열기와 포장 인계/음식 초기화는 유지한다.
- 본편 주문창은 제목 이미지의 원래 비율과 스타일을 유지하면서 폭을 712에서 400으로 줄이고, 확보한 공간을 주문 내용 스크롤 영역에 사용한다. 주문 데이터와 튜토리얼의 작은 주문창은 유지한다.

## 2026-11-08 튜토리얼 배달 안내와 배달 전용 재시도

- 기존 `GuidedKitchenTutorial` 영속 프리팹의 카드·`GuidedTutorialArt.directionArrow`·강조 테두리와 `DeliveryReadableStyle`을 재사용한다. 씬/프리팹의 새 UI 참조 연결은 필요 없다. 실제 0번의 `Tutorial_delivery`에서만 목적지 → 현관 F → 영수증 요청 → 주문별 행동 → 등장 완료 후 직접 전달 → 봉투/내용/확인 순으로 현재 할 일을 표시한다. 요청 상세를 실제 표시한 뒤 확인 이력을 보존하고, 취소/재진입 시 현재 고객·선택 상태를 다시 읽는다. 6초 정체 시 현재 단계의 구체적인 힌트를 표시한다. 호출/전달 연출, 로딩, 시스템 메뉴 중에는 안내를 숨긴다. 화면 밖 집은 가장자리 방향 화살표로 표시한다.
- `DeliveryResult.FoodMatches`는 실제 전달 직전 음식·수량·개별 햄버거 재료 비교 결과다. `Reasons` 문자열은 설명에만 사용한다. 본편의 소비·감액·정산 경로는 바꾸지 않는다.
- B의 `Confirm` 수락 콜백은 `Stage1Run.AcceptTutorialDelivery(result, generation)`을 거쳐 A `ReportTutorialDelivery`를 요청한다. 이때 실제 선택 봉투 ID/내용과 주문을 깊은 복사한 `TutorialDeliveryCheckpoint`를 보관한다. `expected`로 복원 봉투를 만들지 않는다. 화면에서 음식·시간·보상을 별도로 변경하지 않는다.
- 프론트는 결과 확인 후 기존 `ReturnToShop` 버튼 경로만 사용한다. `CanRetryDeliveryOnly`가 true면 버튼은 **배달 다시 하기**, false면 **주방에서 다시 준비하기**다. 판정 이유는 `TutorialResultMessage`로 읽는다. 새 결과 화면은 현재 속성을 즉시 읽으며 별도 이벤트 구독은 필요 없다. 기존 `DeliveryCompleted`는 OnEnable 구독/OnDisable 해제, 구독 직후 `LastResult` 읽기 계약을 유지한다.
- `RetryTutorialDelivery`는 음식이 맞는 실패에서 체크포인트를 단 한 번 복원하고 A `PrepareTutorialRetry(token, true)`로 조리/포장 안내 상태를 유지한다. 실패 주문·호출 기록·결과 확인을 초기화하되 영수증 요청 확인 이력은 유지한다. 배달 씬을 재로드해 저장된 시작 위치, 문/NPC/바닥 봉투/선택창/말풍선/카메라/입력 잠금을 초기 상태로 복구한다. `TutorialDeliveryGeneration`으로 이전 Controller의 수락 요청을 거부한다. 버튼 중복 입력은 결과/재시도 잠금으로 거부한다. 음식 오류는 기존 `PrepareTutorialRetry(token)` → `RestartCooking` → Kitchen 경로이며 소비한 봉투는 복원하지 않는다.
- 일반 메뉴 닫기/씬 왕복은 체크포인트를 복원하거나 실패 기록을 지우지 않는다. 시간·재화·회차·미소비 봉투는 유지하며 튜토리얼 보고/재시도는 본편 보상을 지급하지 않는다. 실제 화면의 요청 상태는 Controller의 읽기 속성으로 관측하고 변경은 Controller → Run → GameFlowController 요청 경로를 사용한다.
- 회귀 검증은 `Assets/Tests/BackendA/Editor/TutorialDeliveryRetryTests.cs`에서 실제 씬의 정상 완료, 정확한 음식의 오배달/복원/중복 입력, 음식 오류의 주방 복귀, 단순 씬 재진입 시 실패 보존을 확인한다. 기존 `Stage0JourneyTests`의 실제 조리·포장 흐름도 배달 전용 재시도 기대값으로 갱신했다.
- 이번 변경의 최종 검증: Unity 6000.0.65f1의 별도 프로젝트에서 새 재시도/안내/본편 씬 검사와 기존 음식·소비·감액·원자적 정산 검사 **25/25 통과**. 결과는 로컬 `UserSettings/DeliveryGuideTests-Focused.xml`에 보관한다. 새 씬 검사는 포장 인계 경계에 테스트 봉투를 수신시켜 배달 이후 경로를 검증하며 조리 조작 전체를 재검증하지 않는다. 수동 화면 검수는 수행하지 않았다.

### 2026-11-08 음식 정보·배달 UI 표시 보완

- 포장대는 `PackingState.GetBurger`의 실제 `BurgerRecipe.Layers`/`CountOf`를 읽어 기존 조립 스프라이트(`IngredientArtwork`)와 재료 이름·개수를 행으로 표시한다. 주문 expected 데이터는 표시 원본으로 사용하지 않는다. 감자튀김/음료도 현재 페이지의 실제 슬롯 사각형을 기준으로 정보창을 배치하고, 포장 인벤토리·버튼·안내 카드를 피한다. 기존 `Changed` 구독/해제 계약을 유지하며 슬롯 선택·페이지·닫힘·비활성화 때 이전 상세를 정리한다.
- `DeliveryUiLayout`은 각 Canvas 사이의 실제 화면 사각형을 변환해 타이머·미니맵·영수증·가방·메뉴·안내 카드의 여유 공간을 계산한다. 공용 픽셀 프레임과 기존 Sprite를 재사용하며 원본 텍스처 비율이나 판정 거리는 바꾸지 않는다. `Stage1HUD.TimerRect`, 포장 View의 읽기 전용 영역 속성은 표시 배치용이다. 이벤트 구독 없이 LateUpdate에서 현재 활성 영역을 읽는다.
- 목적지 화살표는 보정 전 실제 현관 영역의 카메라 가시성을 검사한다. 일부라도 보이는 현관은 지붕 위에서 아래쪽을 가리키고, 실제 화면 밖에 있을 때만 가장자리 방향 표시를 사용한다. 미니맵 회피로 위치가 보정되어도 가시성 판정은 바뀌지 않는다. 기존 현관에 대한 `destinationGuideRoofOffset`은 튜토리얼 씬에 저장한 표시 오프셋이며 F 거리/콜라이더와 무관하다.
- `RequestsRead`는 영수증 목록만 열 때는 false, 실제 상세를 표시한 뒤 true다. 확인 이후에는 영수증을 다시 열어도 읽기 화살표/테두리를 표시하지 않는다. 취소·씬 왕복·배달 재시도에서 유지하고 완전히 새 튜토리얼의 `FreshAttempt`에서만 초기화한다.
- `DeliveryMinimap`은 튜토리얼/본편 구분 없이 활성 `DeliveryFirstPersonPresentation.IsOpen`을 읽어 미니맵 전체 CanvasGroup을 숨기고 3인칭 복귀 시 원래 표시를 복원한다. 컴포넌트/목적지 갱신/완료 판정은 계속 실행한다. 호출·전달·문 닫힘 연출에도 같은 표시 규칙을 적용한다.
- 공용 결과 View는 실제 `DeliveryResult.FoodReasons`와 `DeliveryReasons`를 각각 **음식 — 성공/실패**, **배달 조건 — 성공/실패**로 표시한다. null 결과는 확인하지 않음이다. 두 목록은 기존 비교 함수의 결과를 분리 보관한 것이며 `Reasons`의 합계·성공 여부·소비·정산·재도전 분기는 유지한다. 제목은 한 번만 표시하고 상세/본편 정산만 스크롤한다. 다음 행동 설명과 버튼은 스크롤 밖의 고정 영역에 둔다. 성공/실패 모두 기존 결과 창과 `ReturnToShop` 연결을 사용한다.
- 이번 표시 변경 검사는 `Assets/Tests/BackendA/Editor/DeliveryUiRefinementTests.cs`에 있다. 960×540·1280×720에서 실제 UI 사각형, 실제 재료 아이콘/개수, 페이지/닫힘 정리, 현관 가시성/가장자리 전환과 F 안내 간격, 읽은 영수증 재열기, 1인칭 미니맵 숨김·복원과 숨김 중 좌표 갱신, 분리 결과/긴 상세 스크롤/고정 버튼을 검사해 **7/7 통과**했다. 녹화·이미지 파일 생성 없이 컴파일과 해당 부분 검사만 실행했다. 결과 파일은 로컬 `UserSettings/DeliveryUiRefinement.xml`이다.

### 2026-11-08 원본 에셋 구획과 안내 고정 배치

- 햄버거 조립 안내는 왼쪽을 유지하고 `BurgerAssemblyController.DraftControls`의 실제 하단보다 최소 16 Canvas 단위 아래에 놓는다. 기존 LateUpdate도 같은 기준을 사용하므로 탭/안내 위치가 실행 중 되돌아가지 않는다. 조립·재료 입력에는 영향을 주지 않는다.
- 배달 안내는 대상 위치와 관계없이 우측 상단에 고정한다. 3인칭에서 미니맵이 보이면 그 아래 16 단위 간격을 확보하고, 1인칭에서 미니맵을 숨기면 상단 여백으로 복귀한다. `TutorialDeliveryView`가 다른 창을 배치하기 전에 `DeliveryUiLayout.PositionDeliveryGuide`로 안내 영역을 먼저 확보하고 영수증·가방·봉투 상세를 그 영역 밖에 배치한다. 화살표와 강조만 실제 대상을 추적한다.
- `DeliveryAssetLayout`은 기존 Sprite의 잘림 영역과 실제 표시 비율을 사용해 원본 PNG의 빈 칸을 UI 좌표로 변환한다. 영수증 목록의 개수/상태는 제목 아래 별도 칸에, 항목은 그 아래 마스크/스크롤에 배치한다. 기존 항목과 클릭 콜백을 재사용한다. 상세의 주문 번호·배달지·주문 내역·합계·요청도 각 원본 빈 칸 안에 표시하며 주문 내역과 요청은 독립적으로 스크롤한다.
- 봉투 내용은 원본의 요약 칸, 음식 칸, 햄버거 번호 칸, 재료 칸을 분리한다. 기존 음식/재료 아이콘과 실제 봉투 데이터를 유지하며 이름·개수·체크 열은 서로 겹치지 않는다. 긴 이름은 행 높이를 실제 글자 높이에 맞추고 음식/재료 본문은 각 마스크 안에서 스크롤한다. 에셋에 그려진 제목은 동적 제목으로 반복하지 않는다.
- 튜토리얼/본편 결과는 기존 `DeliveryAssetPack.resultPanel`을 원본 종횡비로 표시한다. 에셋의 결과 제목을 사용하고 동적 제목은 숨긴다. 기존 음식/배달 조건 구역과 실제 판정 사유는 본문 칸 안에서만 스크롤하며, 다음 행동 안내와 기존 빈 버튼 Sprite/실제 동작 문구는 하단의 고정 칸에 둔다. 판정·정산·재도전·배달 애니메이션 경로는 변경하지 않는다.
- 현재 확인: Unity 6000.0.65f1 컴파일 및 `DeliveryUiRefinementTests` **8/8 통과**. 960×540·1280×720에서 조립 탭/안내 여백, 배달 안내 우측 고정과 다른 창의 회피, 원본 에셋의 영수증/봉투 본문 영역, 열 간격, 결과 에셋/제목 중복 제거/긴 본문 스크롤/버튼 글자 높이를 확인했다. 기존 미니맵 숨김·복원과 영수증 재열기 검사도 함께 통과했다. 수동 화면 검수·녹화·이미지 내보내기는 하지 않았다. 결과는 로컬 `UserSettings/DeliveryUiRefinement.xml`이다.

### 2026-11-08 봉투 음료 아이콘과 상시 햄버거 재료

- 주방의 `KitchenFoodSprites.Beverage(config, 0~3)`가 기존 주방 음료 텍스처/영역에서 만든 Sprite를 공용으로 보관한다. 일반 캔/병, 제로 캔/병 순서이며 주방 인벤토리·포장대·배달 `DeliveryArtAssets.Food`가 같은 Sprite 참조를 사용한다. `BeforeSceneLoad` 및 편집기 초기화에서 `SetBeverageProvider`를 연결한다. 공유 음료 Sprite는 View에서 Destroy하지 않으며 공용 캐시가 수명을 관리한다. 원본 이미지나 Importer, 창/아이콘 영역의 위치는 변경하지 않는다.
- 기존 `DeliveryItemList.Show(meal, actual)`는 선택한 실제 봉투의 음식과 모든 햄버거 재료·개수를 즉시 갱신한다. 햄버거가 여러 개면 같은 재료 스크롤 안에 `햄버거 1`, `햄버거 2` 등으로 구분하고 기존 행을 재사용/확장한다. 실제 재료만 합산하며 `catalog`의 없는 재료나 주문 정답을 끼워 넣지 않는다. 햄버거가 없으면 기존 번호 칸에 `햄버거 없음`을 표시한다. 새 봉투에서는 이전 행·호버·스크롤 관성을 초기화한다.
- `InspectFood`/`ClearFoodHover`는 `HoveredFoodId`만 갱신한다. 음식 진입·클릭·이탈은 재료 목록이나 그 스크롤을 갱신하지 않는다. 선택한 봉투의 고정 창은 기존 `ScheduleTooltipHide` 선택 상태 검사를 계속 사용한다. 새 이벤트 구독은 필요 없으며 음식 호버 표시 담당은 현재 `HoveredFoodId`를 읽는다. 음식·봉투 소비/판정은 기존 Controller → Run → GameFlowController 경로를 유지한다.
- 이번 확인은 `Assets/Tests/BackendA/Editor/DeliveryBagContentsTests.cs` 한 건으로 한정해 **1/1 통과**했다. 네 음료의 주방/배달 Sprite 동일 참조와 비율 유지, 주방 씬 해제 후 수명, 세 햄버거의 즉시 표시/연속 스크롤, 음식 호버·클릭·이탈 후 재료/스크롤 유지, 다른 실제 봉투 선택/햄버거 없는 봉투의 이전 행 정리를 확인했다. 컴파일 확인 외 녹화·이미지 파일 생성은 수행하지 않았다. 결과는 로컬 `UserSettings/DeliveryBagContents.xml`이다.


## 2026-11-08 원격 main 병합 연결

- 원격의 공용 HUD·보관함을 조립 오버레이에서도 유지하고, 주문 창/음식 상세가 열려 있으면 ESC로 해당 창부터 닫는다. 기존 시스템 메뉴와 튜토리얼 안내 Canvas는 그대로 보존한다.
- 본편은 햄버거 완성 뒤 현재 초안을 비우고 연속 조리한다. 튜토리얼은 기존처럼 남은 초안이 없으면 조립 오버레이를 닫아 포장 안내로 복귀한다.
- `Stage1HUD.HeaderRect`와 `TimerRect`는 표시 배치 담당이 매 프레임 읽는 현재 헤더/타이머의 RectTransform이다. 본편은 원격의 시간·재화·스테이지 패널을 사용하고, 튜토리얼은 최근 중앙 숫자 타이머와 작은 주문 탭을 유지한다. 초기화 전에는 null일 수 있다. 재화·시간을 변경하는 API가 아니다.
- 공용 HUD는 OnEnable/Start에서 Flow.Changed를 구독하고 OnDisable에서 해제하며, 새 화면은 현재 Session의 값을 읽어 즉시 갱신한다. 화면은 시간이나 재화를 차감하지 않는다.
- 첫 주문 확인은 최근의 공용 주문 탭과 `KitchenOpening.OrderChecked` 경로를 유지한다. 원격의 StageInfo 에셋은 안내 배경으로 재사용하며, 중복 주문 버튼과 임시 생성 음원을 다시 추가하지 않는다. 시작 중간 씬의 검정 카메라는 반영하고 주방까지 이어지는 단일 로딩 연출을 유지한다.

## 2026-11-08 튜토리얼 대상 표시 연결

- 안내 담당은 `TutorialDeliveryController.NeedsReceiptCloseGuide`를 매 프레임 읽는다. 최초 상세 표시 때의 `TutorialDeliveryView.ReceiptVisit`에만 닫기 안내가 이어진다. 같은 열린 창의 상세/목록 왕복은 실제 위치로 이동하는 공용 X 버튼을 가리키며, 닫은 뒤 재열기에는 반복하지 않는다. 이벤트 구독은 없고 새 화면은 현재 프로퍼티를 읽는다. 기존 `RequestsRead`는 취소/배달 재시도에 유지하며 새 튜토리얼에서 초기화한다.
- `DeliveryUiLayout.ImageBounds`는 Sprite 메시와 PreserveAspect의 실제 표시 외곽을, `Bounds(target, localArea, root)`는 원본 정보 구역을 서로 다른 Canvas 좌표로 변환한다. 표시 담당만 호출하며 재화·입력·주문 판정은 변경하지 않는다. 영수증 버튼은 실제 이미지와 개수 배지를 함께 감싸고, X/확정 버튼은 각각의 이미지 외곽만 사용한다.
- `DeliveryItemList.IngredientsGuideBounds(root)`는 원본 봉투 에셋의 아래쪽 햄버거 재료 제목·본문만 반환한다. 실제 음식/재료 데이터와 호버·스크롤 갱신 경로는 유지한다. 안내 Canvas는 250으로 조립 UI/HUD 앞에서 표시하며 기존 루트의 화살표/테두리/문구는 마스크를 상속하거나 클릭을 가로채지 않는다.
- `DeliveryUiRefinementTests`의 조립/배달 두 흐름을 960×540, 1280×720에서 확인했다. 실제 주문의 다음 재료마다 아래 방향 화살표와 위쪽 문구, 완성 버튼 앞쪽 표시/입력 통과, 영수증 버튼·배지 외곽과 짧은 화살촉 간격, 상세→목록의 X 안내/재열기 반복 방지, 햄버거 재료 구역과 확정 버튼의 개별 테두리가 통과했다. 화면 파일·녹화는 생성하지 않았다. 결과는 `UserSettings/TutorialMarkers.xml`의 배달 항목과 `UserSettings/TutorialAssemblyMarkers.xml`의 조립 항목에 있다.


## 2026-11-08 스테이지 1 월세 오프닝 및 튜토리얼 형식 통일

- 기존 `Stage1Button → StageSelectionScreen.SelectStage(1) → GameFlowController.TrySelectStage(1)` 연결을 사용한다. 수락 시 `IsStage1OpeningPending`을 예약하고 기존 중간 씬/공통 페이드와 함께 Kitchen에 `Stage1Opening`을 한 개 자동 연결한다. 기존 씬 파일과 버튼 OnClick은 재저장하지 않는다. 주방 왕복/재도전/0번/2~5번에는 예약하지 않으며 선택 화면에서 1번을 다시 누르면 새 연출을 재생한다.
- 검정 로딩 아래에서 카메라를 준비하고 페이드가 끝난 후 애니메이션을 시작한다. 카메라 구도는 튜토리얼 `KitchenOpening`과 같은 실제 플레이어 bounds 중심 + 월드 Y 0.4, 몸체 키 × 0.9(최소 orthographicSize 1.3)를 사용한다. 걱정/한숨 동안 고정하고 결심 중 주방 전체 Bounds를 보여 주도록 천천히 넓힌 뒤 원래 플레이 구도로 복귀한다. 고지서는 같은 고정 카메라 위의 연출 UI로 표시하고, 종이→인물 전환 때 카메라 위치/확대는 바꾸지 않는다. CinemachineBrain/Animator/이동/물리/보관함 Canvas의 원래 상태를 완료·취소 때 복구하며 플레이어 Transform은 변경하지 않는다.
- 도장 다음 캐릭터 애니메이션은 **10초**다: 인물 도입 1.2초 → 읽기 2초(각 0.5초) → 한숨 2.4초(각 0.6초) → 결심/주방 전체 구도 3.2초(각 0.8초) → 플레이 카메라 복귀 1.2초. 이어서 Stage 1 이미지 **3초 유지 + 1초 페이드아웃** 후 첫 주문/조작/영업 시계를 시작한다. 시작에 고지서/도장 **2.6초**를 추가했으므로 로딩을 제외한 전체는 약 **16.6초**(도장 2.6 + 캐릭터 10 + 배너 3 + 페이드 1)다.
- 대사는 튜토리얼의 `Resources/Opening/SpeechBubble`과 같은 분할 영역/위치/크기 및 기존 `Cafe24Ssurround-v2.0` 글꼴로 표시한다. 기존 `DeliveryReadableStyle.DisplayText`의 말줄임표 처리도 유지한다. 새 아틀라스의 글씨 있는 말풍선은 사용하지 않으며 배너에는 원본 글씨만 표시한다. 도장에는 기존 `21-knock-tap`, 결심에는 기존 `06-burger-ready` 음원을 선택 연결했다. 참조를 제거해도 연출은 끝까지 재생한다.
- `Stage1HUD`는 실제 0번/1번에서 같은 중앙 5자리 픽셀 타이머, 왼쪽 위 작은 주문 요청사항 버튼, 공용 프레임/글꼴/빨간 X의 주문창을 사용한다. 1번에서 별도 재화·시간·스테이지 패널은 표시하지 않는다. 0번은 종전 경과 시간, 1번은 종전 **180초 제한의 남은 시간**을 같은 형식으로 표시하며 시간 규칙은 변경하지 않는다. 배달/클리어 버튼의 기존 기능과 주문 도착 안내는 유지한다.
- 튜토리얼 주문창은 기존 276×234 요약을 유지한다. 본편은 같은 스타일의 276×350 주문창에 실제 세 고객 탭을 추가하고 260×258 영역에서 스크롤한다. 음식 아이콘/수량과 벨·노크 금지/필수/직접 전달/문 앞 놓기 요청을 기존 작은 요청 행으로 표시하고, 실제 선택 주문의 햄버거 재료·개수를 이어 표시한다. 탭은 조회 선택만 바꾸며 실제 배달 대상/주문·음식/재화/시간은 변경하지 않는다. 세 주문의 차이가 작은 요약에서 누락되지 않도록 실제 요청 비트와 expected 재료를 읽는다.
- A의 `CanAcceptActions`, `IsClockSuspended`, `GameplayLoadingBridge.IsLoading`으로 연출 중 이동/달리기/F/보관함/주문/배달과 영업 시계를 차단한다. Time.timeScale을 연출 때문에 0으로 설정하지 않는다. 프론트 완료/취소는 `GameplayLoadingBridge.CompleteStage1Opening(RunId)`를 통해 A에 요청한다. A가 `Stage1OpeningCompleting`으로 B의 첫 묶음 준비를 알린 뒤 잠금을 해제한다. B는 세션 준비 시 구독/OnDestroy 해제하며 이전 회차·중복/재진입 완료는 무시한다. 새 화면은 이벤트를 재실행하지 말고 현재 예약/Batch/Session을 읽는다. 공통 Changed 구독은 OnEnable/해제는 OnDisable을 유지하고 화면에서 재화/시간을 직접 변경하지 않는다.
- `Resources/Stage1OpeningSettings.asset`에서 12개 프레임 유지 시간(초), 도입/복귀 시간, 카메라 배율, 배너 3초/페이드 1초, 기존 말풍선·글꼴·배너·선택 음원을 조절한다. 기본 참조는 저장돼 있어 추가 Inspector 연결이 필요 없다. 새 PNG 두 장은 `Assets/Sprites/stage1/Ani/월세 고지서를 든 햄버거 캐릭터.png`(1448×1086)와 `RentProps.png`(1536×1024)다. 확인한 원본을 바이트 그대로 복사했으며 캐릭터 12개 발 피벗과 불규칙 소품 15개 분할/Point/무압축/밉맵 없음/PPU 100을 저장했다. 공유 에셋 PPU는 변경하지 않는다. `CookAndRun → Stage 1 → Connect Opening Assets`는 재분할/참조 연결용이며 기존 조절 시간·대사를 초기화하지 않는다.
- `Stage1OpeningTests`는 10초 설정/동일 말풍선·글꼴, 실제 버튼 진입, 읽기 중 카메라 고정, 180초/입력 차단, 배너 유지·페이드, 종료/취소 복구, 주문 한 번 생성, 중앙 타이머/왼쪽 버튼/작은 세 주문 탭과 실제 선택 요청을 검사한다. `OrderArrivalTests`의 본편 기대 배치는 새 작은 주문서로 갱신했으며 기존 주문 묶음·정산·도착 알림 계약을 검증한다.

- 이번 형식 수정 최종 검증: Unity 6000.0.65f1 별도 프로젝트에서 `Stage1OpeningTests` 2개와 `OrderArrivalTests` 1개 **3/3 통과**. 10초 설정, 걱정 대사 중 카메라 고정, 연출/배너 중 입력·180초 보존, 종료/중단/재진입 복구, 중앙 타이머/왼쪽 버튼/작은 주문창, 세 주문 조회 선택과 중복 없는 주문 도착을 검사했다. 실제 렌더링한 걱정/결심/배너/HUD/두 고객 주문 화면도 확인했다. 결과 및 화면은 `UserSettings/Stage1OpeningValidation/Revision/`에 보관한다. 수동 키보드 플레이를 수행한 것으로 기록하지 않는다.

- 추가 요청 반영: 새로 제공한 캐릭터 PNG를 실제 파일/GUID로 연결하고 12개 프레임의 발 피벗을 다시 측정했다(윗줄 바닥 27px, 가운데 55px, 아랫줄 64px; 서 있는 기준 키 281px). 새 원본 픽셀은 변경하지 않고 Point/무압축 및 분할 메타만 설정했다. 기존 `RentChef.png`와 해당 `.meta`는 새 참조 저장 후 삭제했고 튜토리얼 캐릭터 시트/소품 아틀라스는 보존했다.
- 시작 연출은 일반 ‘월세 고지서’ → 도장 도구가 짧게 내려와 찍힘 → 원본에 빨간 ‘미납’ 도장이 인쇄된 고지서로 교체 → 도장 도구가 올라간 뒤 미납 표시 유지 → 종이만 페이드 → 기존 10초 인물 연출 순서다. 원본 이미지의 글씨와 겹치는 추가 텍스트는 만들지 않는다. 배경은 기존 주방이며 카메라는 고정한 채 연출 UI만 표시한다. 도장 연출 중에도 기존 입력/타이머 잠금을 유지하고 중간에 주문을 생성하지 않는다.
- 스테이지 배너는 화면 상단 중앙(anchor/pivot 0.5,1), 기준 Canvas 위치 (0,-56), 크기 760×190으로 조정했다. 이전 1200×310보다 작게 표시하며 PreserveAspect와 기존 3초 유지/1초 페이드를 유지한다. 설정 에셋의 `stampSeconds`, `invoiceSize`, `bannerSize`, `bannerPosition`과 도장 Sprite/AudioClip 참조로 조절한다.

- 새 시트/도장/배너 수정 최종 확인: Unity 6000.0.65f1 별도 프로젝트에서 관련 자동 테스트 **3/3 통과**. 새 PNG 참조/발 피벗/기존 PNG 삭제, 시작 고지서→도장 접촉→빨간 미납 표시, 도장 중 180초 보존, 인물 구도 고정, 상단 중앙 760×190 배너와 3초 유지/페이드, 첫 주문 중복 방지·재진입/취소 복구를 확인했다. 일반 고지서/도장 충격/인쇄 후 미납 표시/새 캐릭터/상단 배너를 실제 렌더링한 화면도 확인했다. 결과와 화면은 `UserSettings/Stage1OpeningValidation/Stamp/`에 보관한다.


## 2026-11-08 스테이지 선택 버튼 정렬·클리어 표시

- `Stage_Select`의 기존 여섯 번호 버튼/이름표를 보존하고, 클릭 영역을 모두 154×154로 통일했다. 원본 Sprite마다 다른 투명 여백과 가로세로 비율을 실제 불투명 외곽 기준으로 보정하는 `Artwork` 자식 Image를 사용한다. 보이는 번호 테두리 높이는 154, 이름표 너비는 244 기준 UI 단위이며 원본 비율은 유지한다. 공유 아틀라스의 분할/PPU/픽셀은 변경하지 않았다. 번호는 기존 지도 원형 지점의 정규화 X(0.078/0.25115/0.419/0.585/0.757/0.9215), Y 0.41에, 이름표는 같은 X/Y 0.265에 정렬한다. 기존 지도 스크롤의 높이 배율을 그대로 따른다.
- 기존 Button의 OnClick → SelectStage(0~5), Interactable과 지도/화살표/상점 동작은 유지한다. 기존 이미지의 전체 Rect 대신 보이는 중심만 맞추므로 클릭 영역과 실제 그림의 크기가 일관된다. `StageSelectionButtonStyle`은 번호와 이름표를 함께 어둡게 표시한다. 미클리어 기본 밝기 1, 클리어 0.56, 마우스/키보드 강조는 현재 밝기 × 0.76, 누름은 × 0.6이며 전환은 unscaled 0.12초다. 어두운 표시는 비활성화가 아니며 클리어 단계도 반복 선택할 수 있다. 튜토리얼 클리어 리본은 번호 위로 옮겨 이름표와 겹치지 않게 했다.
- 실제 성공만 A가 기록한다. 튜토리얼은 기존 성공 반응 확인 후 `CompleteTutorialStage`가 수락될 때, 본편은 `TryClearStage1`의 성공 결과 또는 제한 시간 종료의 Passed 결과일 때 기록한다. 실패/목표 미달/단순 선택/재시작은 기록하지 않는다. 기록은 PlayerPrefs의 `CookAndRun.ClearedStages` 비트 마스크로 저장하며 새 게임/선택 화면 왕복/앱 재실행에 유지한다. 2~5번은 여전히 내용 없는 준비 씬이며 임의로 클리어 처리하지 않는다. 선택 해금은 아래 2026-11-09의 순차 규칙을 따른다.
- 프론트는 `GameFlowController.IsStageCleared(int stageNumber)` 또는 동명 `GameplayLoadingBridge` 조회로 0~5의 상태만 읽는다. 범위 오류는 false다. 표시 컴포넌트는 `StageClearsChanged`를 OnEnable에서 구독/OnDisable에서 해제하고 구독 직후 현재 값을 읽는다. 이벤트는 실제 새 성공 기록이 추가될 때만 발생하며 프론트가 진행/재화/시간을 변경하거나 클리어를 직접 요청하지 않는다. 기존 `TutorialCleared`는 같은 저장 기록의 0번을 읽어 기존 리본 연결을 유지한다.
- 저장된 씬에는 각 버튼의 `StageSelectionButtonStyle`에 번호·Button·Artwork·이름표를 연결했다. 추가 Inspector 연결은 없다. 부분 편집 도구 `CookAndRun → Stage Selection → Align Buttons And Clear Feedback`는 기존 선택 씬만 수정하며, 기존 전체 선택 화면 생성 도구도 마지막에 같은 정렬을 적용한다. 런타임 GameFlow 오브젝트를 씬에 저장하지 않는다.
- 검증은 `Assets/Tests/BackendA/Editor/StageSelectionAppearanceTests.cs`에서 실제 씬의 여섯 클릭 영역/보이는 크기/앵커/클릭 연결, 호버/클리어/클리어 호버 색상, 실패 시 미기록, 성공 시 저장, 선택 화면 재연결 후 유지, 어두운 1번 버튼의 실제 재진입을 확인한다. 테스트는 저장값을 백업/복구하며 별도 검증 프로젝트는 다른 productName을 사용해 사용자 게임의 저장 기록과 분리한다.

- 최종 검증: Unity 6000.0.65f1의 별도 프로젝트에서 새 표시 검사 **2/2 통과**, 기존 선택/재진입 검사 **2/2 통과**. 실제 일반/호버/클리어/클리어 호버의 네 렌더링 화면을 확인했고, 클리어한 1번 버튼으로 다시 Kitchen 본편 세션에 진입함을 확인했다. 결과와 화면은 `UserSettings/StageSelectionValidation/`에 보관한다. 사용자 프로젝트의 PlayerPrefs를 테스트에서 변경하지 않도록 검증 복사본의 productName을 분리했다.

- 1번/5번 중심 보정: 지도 원형 영역의 실측 중심에 맞춰 번호·이름표 X를 각각 0.25115/0.9215로, 두 번호의 Y를 0.4088로 조정했다. 다른 번호 배치·버튼 크기·클리어/호버/재선택 동작은 유지한다. 저장 씬과 재생성 도구의 기준 좌표를 함께 갱신했다.
- 중심 보정 후 Unity의 선택 화면 배치/클리어·호버·재진입 검사 **2/2 통과**, 재렌더링 화면에서 1번/5번 원형 지점과 번호 중심을 확인했다. 결과는 `UserSettings/StageSelectionValidation/Centered/`에 보관한다.

- 한숨/도장 속도 수정: 입김을 작은 `Sigh2` → 중간 `Sigh1` → 큰 `Sigh0` 순서로 바꾸고, 원본 크기 비율을 유지하며 오른쪽으로 멀어져 사라지게 했다. 입김만 좌우 반전해 꼬리가 입 쪽을 향하게 하고 결심 반짝임 전에 방향/색을 초기화한다. 도장 연출은 2.6초에서 **1.6초**로 단축했다. 현재 로딩 제외 전체 길이는 약 **15.6초**(도장 1.6 + 캐릭터 10 + 배너 3 + 페이드 1)다. 설정 에셋과 편집 도구의 재연결 순서를 함께 갱신했다.
- 이번 한숨/속도 변경은 Unity 6000.0.65f1 별도 프로젝트에서 관련 검사 **2/2 통과**했다. 역순 입김 참조/도장 1.6초 설정, 실제 진입과 미납 표시, 타이머·입력 보존, 종료 후 주문 시작 및 재진입/취소 복구를 확인했다. 결과는 `UserSettings/Stage1OpeningValidation/Breath/Tests.xml`이다.

- 도장 대기/캐릭터 크기 추가 조정: 연출 캐릭터에 `characterScale=0.97`을 적용해 발 위치와 가로세로 비율을 유지한 채 3% 축소했다. 카메라 확대 기준은 원래 플레이어 키로 유지하므로 줌에 의해 축소가 상쇄되지 않는다. 고지서 UI는 기존 씬 페이드 동안 비활성화하고 인물만 표시하며, 실제 도장 코루틴이 시작될 때 종이를 연다. `stampWaitSeconds=0.05`, `stampDescentSeconds=0.12`를 별도로 두어 종이가 나타난 뒤 약 **0.17초**에 도장이 찍힌다. 전체 `stampSeconds=1.6`은 그대로 두어 찍힌 미납 표시를 읽을 시간을 확보한다. Inspector에서는 종이 대기/하강 시간과 전체 길이를 독립 조절한다.
- 이번 조정은 Unity 6000.0.65f1 별도 프로젝트에서 관련 검사 **2/2 통과**했다. 0.97 크기 설정, 씬 페이드 중 고지서 숨김/인물 표시, 종이 노출 후 0.4초 이내 실제 도장 찍힘, 이후 기존 연출/배너/입력·타이머/주문 시작을 확인했다. 결과는 `UserSettings/Stage1OpeningValidation/StampLead/Tests.xml`이다.

- 도장 대기 최종 조절: 종이 표시부터 찍히기까지 **1초**로 조정했다(`stampWaitSeconds=0.88` + 하강 0.12초). 대기 시간이 전체 길이 비율로 짧아지지 않도록 독립 초 단위로 계산하며, 전체 도장 연출은 2.4초로 두어 미납 표시 확인/페이드 시간을 확보한다.
- 1초 조정 후 Unity 관련 검사 **2/2 통과**. 실제 종이 표시→도장 찍힘을 0.85~1.2초 범위로 확인했고 기존 종료/주문 시작 검사도 통과했다. 결과는 `UserSettings/Stage1OpeningValidation/OneSecondStamp/Tests.xml`이다.

### ESC 메뉴와 조립 중 주문 조회
- `GameplayLoadingBridge.CanOpenSystemMenu`는 회차 플레이/로딩/전환 상태를 읽는 메뉴 열기 사전 검사다. 변경 요청은 기존 `SetSystemMenuOpen`을 사용한다.
- 프론트 `GlobalPauseMenu.OpenMenu()`는 Kitchen의 플레이 중에만 열린다. 햄버거 조립 오버레이/다른 씬/로딩 중에는 요청을 무시한다. 실제 정지·복원은 기존 `GameFlowController` 브리지를 사용한다.
- 조립 중 ESC는 주문서 → 햄버거 상세 → 조립 화면 순서로 기존 닫기를 처리한다. 전역 메뉴가 먼저 ESC를 소비하지 않는다.
- 주문 요청사항 조회는 조립 입력과 영업 시간을 막지 않는다. 주문서 영역의 마우스 클릭은 기존 UI 레이캐스트가 처리한다.
- 메뉴는 기존 `GlobalPauseMenu` 프리팹에 Extra의 일시정지 메뉴 스프라이트를 연결한다. 배경 블러는 전용 가우시안 재질을 사용한다.

## 튜토리얼 소개·규칙·주문 표시 개편
- 실제 0번은 **제한시간·목표금액 없는 한 건 연습**을 유지한다. 본편 시간/목표 수치는 변경하지 않는다. 튜토리얼에는 카운트다운/목표 매출 HUD를 표시하지 않는다.
- `KitchenOpening`의 스토리 직후 기존 오프닝 Canvas에 `TutorialBriefing` 소개를 표시한다. 요리→포장→직접 배달을 안내하며, 확인 전에는 오프닝 로딩 잠금과 A의 소개 미확인 시계 잠금을 유지한다. `GameFlowController.ConfirmTutorialBriefing()`/동명 브리지는 현재 튜토리얼 Kitchen에서 한 번 수락하고 확인 여부는 `TutorialBriefingConfirmed`로 읽는다.
- 이동→달리기 완료 뒤 `TutorialGuideStep.StageRules`를 거쳐 첫 패티 안내로 간다. 규칙은 “스테이지에는 제한시간·목표금액이 있음, 시간 종료 시 게임오버”이며 3분 등 특정 값을 고정해서 안내하지 않는다. 기존 픽셀 타이머·화살표·실패 아이콘으로 시간 종료→게임오버 도식을 표시한다.
- 규칙창 프론트는 `GameplayLoadingBridge.Begin/End`의 같은 회차 토큰으로 조작/시계를 잠시 막고, 확인 버튼에서 `ConfirmTutorialRules()`를 호출한다. 현재 규칙 단계·유효 회차에서만 조리 단계로 진행한다. 닫힘/취소/파괴 때 소유 토큰을 한 번 해제하며, 프론트가 시간·재화·Time.timeScale을 직접 변경하지 않는다.
- 튜토리얼 기본 버거는 번 2개, 패티·치즈·양상추·토마토·양파·올리브·케첩·머스터드·마요네즈 각 1개다. 전용 `TutorialZeroCola` 주문은 양파 빼기/치즈 1개 추가로 두 변경을 연습한다. 본편 데이터 `TutorialPractice`/본편 주문 생성기는 변경하지 않는다.
- `TutorialBurgerConvention`은 기본 재료와 실제 버거의 차이만 읽는 표시 규칙이다. 주방 주문서/영수증/봉투 호버가 같은 규칙으로 빼기·추가를 표시한다. `DeliveryItemList.Show(meal, actual, onlyBurgerChanges)`의 세 번째 값은 튜토리얼 봉투 호버에서만 true이며, 본편과 최종 확인의 기존 전체 재료 표시는 유지한다. 원본 Meal/주문/판정은 수정하지 않는다.
- 튜토리얼 배달 상호작용·봉투 선택·확인 중에는 기존 주문 패널이 왼쪽 위에서 해당 목적지/음식/요청을 자동 표시한다. 전체 영수증 모달은 자동으로 열지 않는다. 상호작용 종료/반응/수동 영수증 열람 때 자동 패널은 숨긴다. 안내·봉투·창 배치는 실제 주문 패널 영역도 피해 배치한다.
- 튜토리얼 조립은 한 주문 안내에 집중하도록 본편의 3개 초안 탭을 표시하지 않고, 안내 카드는 왼쪽 아래로 배치한다. 본편의 연속 조리/3개 초안 기능은 유지한다.

- 검증: `Assets/Tests/BackendA/Editor/TutorialRefreshTests.cs`의 소개 확인 전 시계 잠금, 이동·달리기 뒤 규칙 확인, 무제한/무목표 세션, 실제 11단계 조립, 목적지 요청 자동 펼침, 봉투별 변경 재료/음식 3개 표시가 통과했다. 960×540/1280×720 화면 및 기존 이동·키보드 조립·주문·배달 재시도를 포함한 관련 검사 22개 최종 통과. 세부 결과와 화면은 `Documentation/TutorialRefreshValidation`에 있다.

## 튜토리얼 설명 순서·조리 학습·상단 배치 보완
- 최신 흐름은 **스토리 종료 → Cook & Run! 좌우 안내(왼쪽 연습 소개, 오른쪽 규칙·타이머 도식) → Let's Cook and Run! → 주문 확인 → 이동/달리기 → 조리**다. 이전 절의 “달리기 뒤 규칙 설명” 배치는 대체한다. 튜토리얼 자체에는 시간·금액 제한을 추가하지 않는다.
- 소개의 단일 시작 버튼에서 `GameFlowController.ConfirmTutorialRules()`가 `TutorialGuide.RulesExplained`를 기록한 뒤 `ConfirmTutorialBriefing()`을 요청한다. 새 회차 Reset은 두 확인을 초기화한다. 정상 흐름의 달리기 완료는 곧바로 CookPatty로 진행한다. 종전 StageRules 값은 확인하지 않은 회차의 호환 경로로 유지한다.
- 첫 주문을 펼친 동안에는 기존 안내 카드/닫기 문구/화살표 옆 설명을 숨기고, 빨간 X의 실제 위치를 화살표만 가리킨다. 주문/닫기 버튼 동작과 주문 데이터는 유지한다.
- 이동/달리기 눌림 키는 원본 아틀라스 UV에서 밝은 키 면만 주황색으로 바꾼다. 별도 강조 이미지나 크기 변경 없이 원본 외곽선·글자·알파·가로세로 비율을 유지한다.
- 패티/튀김을 실제 시작한 뒤 `TutorialCookingLesson`이 상단에서 조리 중/완성/탐 이미지와 노란색·빨간색 게이지를 설명한다. 원본 음식/게이지 Sprite는 유지하며 가로세로 비율을 보존한다. 시간은 실제 GrillSystem/FryerSystem 설정을 읽는다. 현재 설정은 패티 8초, 튀김 12초, 완성 후 탐까지 각각 5초다.
- 각 조리기구 위의 설명은 이동/시간/클릭을 잠그지 않는다. 문구는 `Space · 스킵하기`다. Space를 새로 누르면 `ConfirmTutorialCookingLesson(bool fries)`가 해당 튜토리얼 조리 단계의 요청을 한 번 수락한다. 로딩/정지/다른 단계/중복 요청은 false다. 자연 완성 또는 단계 이탈 시 설명을 닫는다.
- B의 기존 조리 시간 소유자는 Cooking 슬롯 Tick 전에 `ConsumeTutorialCookingSkip(bool fries)`를 호출한다. true일 때 해당 슬롯을 완성 시점까지 한 번만 진행하고 false면 정상 deltaTime을 사용한다. 읽기 플래그는 스킵 요청 기록일 뿐 지속적인 자동 완성 조건이 아니다. F 회수/음식 지급/탄 음식 폐기 및 본편 시간 설정은 유지한다.
- 안내 카드는 화면 상단을 우선 사용하며 실제 주문·포장 영역과 활성 버튼 영역을 피한다. 조립 안내의 종전 왼쪽 아래 배치를 대체한다. 조리 상태 설명도 상단에서 표시하고 실제 그릴/튀김기를 가리지 않는다.

- `KitchenOpening`은 BeforeSceneLoad에서 `GameplayLoadingBridge.RunReset`에 재생 허용 핸들러를 한 번 연결한다(같은 핸들러 제거 후 재등록). 새 0번 회차 재선택 때도 스토리/규칙/연습 예고를 다시 표시하며 일반 씬 왕복은 재생을 초기화하지 않는다.
- 조리 설명은 이미 포장 창이 소유한 잠금과 중첩하지 않고 일반 조작 허용 상태에서만 시작한다. 포장 창이 열려 있다면 닫은 뒤 설명을 표시한다. 버튼 설명의 중복 작은 말풍선은 줄이고, 월드 대상 설명은 상단에서 실제 활성 버튼을 피해 표시한다.
- 최종 검증은 `TutorialLessonRevisionTests`의 실제 조리·조립·포장 및 상단 배치 검사, 기존 주문·키보드·조립 안내 검사 등 고유 11개 통과다. 패티 8초/튀김 12초 설정 표시, 설명 중 정지, 확인 뒤 즉시 완성, 완성 뒤 5초 후 탐, F 회수/폐기와 무중복 지급, 1280×720/960×540 배치를 확인했다. 결과와 화면은 `Documentation/TutorialLessonValidation`에 있다.

- 키 강조는 TutorialKeyTint 셰이더가 원본 아틀라스의 키 면 색만 바꾸므로 별도 눌림 Sprite 확대/축소가 없다. 화면 밖 조리기구/배달지는 좌우 끝 중앙의 깜빡이는 화살표로 안내한다. 튜토리얼 주문서는 조리/배달 요청을 아이콘으로 분리하며 실제 주문 데이터를 읽는다. 포장 음식 클릭은 즉시 ToggleSelection을 요청하고 선택만 바뀔 때 상세 UI를 재생성하지 않는다. 포장 후 동일 슬롯의 버거/음식이 달라지면 실제 기록을 다시 읽어 상세 아이콘과 수량을 즉시 갱신한다. 포장 버튼은 ColorTint 전환을 사용하지 않아 선택 가능 여부가 바뀌어도 반투명해지지 않는다.

- 최신 표시·입력 검증(2026-11-09): `Documentation/TutorialPolishValidation/Verification.json` 기준 고유 11개 통과. 단일 소개 창, Space 실제 입력, 키 강조, 좌우 화면 밖 화살표, 포장 첫 클릭 및 같은 슬롯 음식 교체 후 상세 갱신을 포함한다. 이전 절의 검증 기록은 당시 버전에 대한 기록이며 최신 캡처는 이 폴더를 따른다.

## 사용자 제공 규칙판·포장 입력 보완
- `GuidedTutorialArt.rulesBoard`와 `beginButtonAtlas`는 Sprites/Tutorial에 추가한 원본 규칙판·시작 버튼을 참조한다. 이미지 안의 문구를 다시 Text로 겹치지 않는다. 시작 버튼의 확인 요청과 시간 잠금은 기존 A 경로를 유지한다.
- 포장대 DepositFoods/PackBag 안내는 기존 F/C 월드 프롬프트를 모두 숨기며, 안내를 벗어나거나 종료하면 기존 표시 상태를 복구한다.
- 월드 안내 말풍선은 글자 크기 20을 유지하고 좌우 32·상하 16 Canvas 단위 여백을 둔다. 최소 크기는 180×64, 최대 폭은 420이다.
- 주방 F/C 상호작용 버튼(그릴 조리/회수/폐기, 튀김, 패티 트레이, 햄버거 조립, 포장 이동/열기)은 `KitchenFoodSprites.InteractionPromptScale`로 높이 0.52 월드 단위와 원본 비율을 유지한다. 기존 개별 가로폭 설정 대신 이 표시 기준을 따른다. 음식 선택 메뉴·게임 데이터는 변경하지 않는다.
- 포장 인벤토리 배치는 슬롯 버튼 각각을 장애물로 탐색하지 않고 기존 인벤토리 영역 전체를 사용한다. 음식 상세는 슬롯/화면/주문서/안내 위치·내용 변경 때 재배치하고, 안전한 선호 위치가 있으면 다른 배치 후보 탐색을 생략한다. 선택·포장 상태 변경은 기존 PackingController를 유지한다.
- 튜토리얼 주문서는 '이번 주문'을 제거하고 '배달지: 튜토리얼 주택', '구성 요소', 기존 음식 이미지, 조리/배달 요청 순으로 표시한다.
- 검증: `Documentation/TutorialArtValidation`에 최신 제공 이미지/포장대/주문서 캡처와 고유 11개 통과 결과를 보관한다. 선택 후 안정 상태 UI 배치 200회 평균은 검증 기기에서 약 0.70ms였다(전체 게임 프레임 시간이 아님).

## 조리 안내 비차단 및 버튼 중복 수정
- 기존 조리 설명의 Begin/End 잠금을 제거했다. 패티/튀김을 올린 뒤에도 일반 이동/조리 진행을 유지하고, 안내 그래픽은 클릭을 가로채지 않는다. 실제 일시정지·로딩은 기존 규칙대로 조리를 멈춘다.
- `TutorialPattyLessonRead`/`TutorialFriesLessonRead`는 수락된 Space 입력의 읽기 기록이다. B가 이 값을 지속적인 자동 완성 조건으로 사용하면 안 된다. 새 회차는 기록과 미소비 요청을 모두 초기화한다. Consume 요청은 재화나 음식을 지급하지 않는다.
- PackingPanel 원본에 포함된 포장 버튼을 그대로 사용하며, 별도 PackButton 이미지를 덧씌우지 않는다. 같은 위치의 투명 Image가 클릭만 받는다.
- 소개는 원본 규칙판의 실제 목재 프레임 영역을 Sprite로 표시하고, 프레임 중심에 시작 버튼을 배치한다. 원본 PNG/meta는 보존한다.
- 검증은 `Documentation/TutorialFreeCookingValidation`의 고유 6개 통과 결과와 최신 캡처를 따른다. 조리 중 입력 허용/이동 물리/시간 증가, Space 단발 소비, 자연 완성과 재조리 대기, 실제 일시정지, 버튼 중복 제거를 확인했다. 이전 잠금 기반 조리 설명 검증 기록은 대체된다.


## 2026-11-09 튜토리얼 이후 지도 소개·순차 해금·영구 재화

- 사용자 확인에 따라 소개 문구뿐 아니라 실제 순차 해금과 재화 저장을 연결했다. 0번은 항상 선택 가능하며, 1~5번은 바로 앞 단계 클리어 시 열린다. 이미 클리어한 단계는 재도전할 수 있다. 기존 저장에 중간 단계 클리어가 있으면 해당 단계와 그 다음 단계의 접근을 보존한다. 새로운 목표금액이나 2~5번의 미구현 게임 내용은 확정하지 않는다.
- `IsStageUnlocked(int stageNumber)`는 0~5의 선택 가능 여부를 읽고 범위 오류면 false다. 프론트는 `StageClearsChanged`를 OnEnable에 구독, OnDisable에 해제하고 구독 직후 현재 값을 읽는다. 실제 선택은 `TrySelectStage`에 요청하며 잠금 상태/소개 대기/씬 전환 중이면 false다. 버튼 표시만으로 접근을 통제하지 않는다. Assembly-CSharp 프론트는 기존 동명 컨트롤러 충돌을 피하도록 `GameplayLoadingBridge`를 이용한다.
- `CompleteTutorialStage`가 성공을 수락하면 `StageIntroductionPending`을 설정한다. `Stage_Select`에서 프론트 `StageSelectionIntroduction`이 기존 지도를 오른쪽 끝까지 3.2초, 0.5초 정지, 왼쪽 복귀 2.6초로 보여 준다. 설명 순서는 목표/해금 → 재도전/재화 → 상점 예고 → 응원/계속하기다. 일반 선택 화면 재방문에는 소개를 예약하지 않는다. 튜토리얼을 다시 성공하면 소개도 다시 나온다.
- 소개 프론트는 기존 지도 Canvas의 입력과 수동 스크롤을 보류하고, 마지막 버튼에서 `ConfirmStageIntroduction()`을 요청한다. 올바른 선택 화면/전환 완료/대기 상태에서 한 번 true를 반환하며 다음 스테이지를 자동 시작하거나 돈을 지급하지 않는다. 완료·비활성화·파괴 시 기존 입력 상태를 복원한다. `Changed`는 OnEnable 구독/OnDisable 해제하며 새 화면은 `StageIntroductionPending`을 즉시 읽는다. 소개 시작 코루틴은 씬 전환 완료를 기다린다.
- 프론트 편집은 `Assets/Resources/StageIntroductionContent.asset`에서 한다. `pages` 항목의 ID/제목/본문/버튼 문구/모티프를 수정하거나 순서대로 추가하면 된다. 향후 자세한 상점 설명은 shop 뒤, journey 앞에 페이지를 추가한다. 마지막 배열 항목의 버튼이 소개를 완료하므로 마지막 버튼은 ‘계속하기’를 유지한다. 본문은 현재 카드 기준 3줄 안팎으로 분리한다. 장비 효과·가격·소모 아이템 정책은 이 콘텐츠에서 구현하지 않는다.
- `PlayerProgressStore`는 `CookAndRun.PlayerProgress.v1`에 잔액(원, long의 정밀도를 유지하는 문자열), 클리어 비트, 상품 ID별 보유 단계를 한 JSON으로 저장하고 `PlayerPrefs.Save()`를 호출한다. 기존 `CookAndRun.ClearedStages`를 병합해 이전 진행을 보존한다. 저장 없음/손상/지원하지 않는 버전은 설정 기본 잔액과 기존 클리어 기록으로 시작하며 읽기 자체로 원본을 덮어쓰지 않는다. 기기 로컬 저장이며 클라우드 동기화는 포함하지 않는다.
- A가 수락한 주문 정산·구매·새 클리어 직후 저장한다. 거절된 중복 정산/구매는 저장이나 재지급을 하지 않는다. 프론트/B는 Session의 `Wallet`/`PurchaseLevel`을 표시·효과 복원용으로 읽고 변경은 A 요청으로만 전달한다. `ItemPurchased`는 구매 성공 통지이며 화면 재접속/앱 재실행 시 재발행하지 않으므로 현재 보유 단계를 읽어 복원한다. 이벤트는 OnEnable 구독/OnDisable 해제한다.
- 새 게임·튜토리얼 재선택·메뉴 복귀·본편 재도전은 잔액과 구매를 보존한다. 실패한 시도에서 벌었던 돈도 유지하며 목표 판단용 `ChapterRevenue`/완료 주문/회차 토큰만 새로 만든다. `StartTutorialGame(bool preserveWallet)`의 인자는 기존 연결 호환용이며 어느 값이든 재화를 보존한다. Core의 `RetryChapter` 기본 인자는 이전 단위 테스트 계약을 유지하고, 실제 A 재도전은 `RetryChapter(true)`를 사용한다.
- 프론트는 기존 지도/상점 그림과 공용 픽셀 프레임·글꼴을 재사용한다. 원본 씬·프리팹·그림은 변경하지 않는다. 상점 버튼의 기존 미연결 상태는 유지하며, 이번 작업은 상점 예고와 저장 기반까지만 제공한다.
- 검증과 1280×720 / 960×540 실제 렌더 캡처는 `Documentation/StageIntroductionValidation`에 보관한다. 테스트는 별도 productName의 복사본에서 실행하며 프로필도 백업·복구한다.

## 2026-11-09 Test / Deliver2 병합

- 오늘의 튜토리얼/스테이지 소개·순차 해금·영구 재화 계약 위에 Deliver2 `0f815b6`의 사운드·효과·스테이지 1 고객 연출을 병합했다. 실제 결과/시간/재화 변경은 기존 A 요청을 유지하며 표시 효과에서 중복 정산하지 않는다.
- `ConsumeTutorialCookingSkip`가 수락된 슬롯은 즉시 익지만 기존 Cooking→Cooked 전환 효과음과 시각 효과도 한 번 발생한다. 자연 조리·태움·일시정지는 기존 상태 모델을 따른다.
- Test의 선택 화면 진입 시 조리·조립·포장 작업 초기화는 유지한다. 이는 영구 잔액·구매·클리어 초기화가 아니다.
- 개별 병합 판단과 검증 결과는 [Deliver2MergeValidation](Deliver2MergeValidation/README.md)을 따른다.


## 2026-11-09 일시정지 간격·스테이지 1 주문 가독성

- 프론트 일시정지 프리팹은 제목을 35 UI 단위 내리고 첫 버튼도 35 내렸다. 버튼 중심 간격은 86→78로 줄이고 다섯 버튼에 같은 원본 Sprite를 사용해 환경설정의 짧은 오른쪽 끝을 맞췄다. 글자 크기와 A의 정지·재개 요청은 유지한다.
- B의 `Stage1Batch`는 전 재료 1개(위/아래 빵 합계 2개)를 기본으로 주문을 생성한다. 기존 변형 주문 두 개는 이 기본에서 1~2종을 추가/제외한다. 튜토리얼 원본 에셋을 수정하지 않는다.
- 주방 주문서와 배달 영수증은 같은 실제 `expected`를 읽고 조리 변경과 배달 조건을 구분해 표시한다. 프론트 조회 탭에서 전달 대상/금액/수량을 변경하지 않는다. 실제 포장 → 전달 → A 정산 연결은 유지한다. 상세는 [Stage1 안내](Stage1/README_KO.md)를 따른다.

### 스테이지 실패 화면

- 프론트 `StageFailureScreen`은 매 프레임 현재 `Session.State`와 `LastResult`를 읽어 본편 실패 때 검은 배경, Stage_Ending 원본의 6프레임 애니메이션, 재도전/스테이지 선택 버튼을 표시한다. 이벤트 구독 없이 현재 상태를 읽으므로 늦게 생성되어도 표시할 수 있다. 성공 결과와 튜토리얼 배달 실패의 기존 흐름은 유지한다.
- 재도전은 `Stage1Run.Retry()` → `GameFlowController.RetryStage1()`로 요청하며, 선택 복귀는 `GameFlowController.ReturnToStageSelection()`을 호출한다. 화면은 시간·재화·주문을 직접 초기화하지 않는다. 전환 중 버튼은 비활성화한다.
- `Resources/StageFailureAnimation.asset`은 원본 시트를 참조한다. 원본 이미지·슬라이스·기존 씬은 변경하지 않는다. 재생은 정산 상태에서도 흐르는 unscaled 시간 기준이다.

### 메인 메뉴 처음부터 / 이어하기

- MainPlay/MainMenuScene의 게임 시작은 프론트 `StartGameChoice`를 연다. `GameplayLoadingBridge.CanContinueGame`을 열 때 조회하며 저장/진행이 없으면 이어하기를 비활성화한다. 이벤트 구독 없이 현재 값을 읽는다.
- 처음부터는 기존 기록이 있을 때 화면에서 초기화 내용을 확인한 뒤 `StartFreshTutorial()`을 호출한다. A가 재화·구매·해금을 초기화하고 튜토리얼을 시작한다. true일 때만 프론트가 기존 B Run/HUD와 음식을 정리하고 오프닝 재생을 준비한다.
- 이어하기는 `ContinueSavedGame()`을 호출한다. 실행 중 회차는 기존 주방 재개, 재실행 후 튜토리얼 완료 기록이 있으면 저장 재화·구매·해금을 보존한 Stage_Select, 미완료면 튜토리얼 시작이다. 조리 중 음식·배달 위치·초 단위 진행은 영구 저장 대상이 아니다.
- false 반환은 저장 없음/전환 중/씬 누락으로 현재 메뉴를 유지한다. 기존 저장은 사용자가 처음부터 시작을 확정하기 전에는 변경하지 않는다.

### 스테이지3 현관 표시 갱신

- 스테이지 3의 주방·배달·조립은 공통 `Stage1HUD`의 중앙 타이머와 주문 요청 표시를 사용한다. 플레이 중 보유 재화·수익·목표 금액 패널은 숨긴다.
- 배달 이동 중에도 주방과 같은 확장 요청창을 사용한다. 현관에서는 Stage1OrderBoard.ResidentialOrder가 620×252 UI 단위 카드에 음식·재료 수량·배달 조건을 요약한다. 긴 요청 원문과 조리 순서는 숨기고, 음식/배달을 두 열로 배치한 뒤 실제 재료 아이콘과 수량을 표시한다. 여러 버거의 재료는 내부 스크롤로 조회한다. 일반 아파트와 주택가 현관 모두 같은 요약을 사용하며 조회 내용은 현재 현관의 실제 주문을 읽는다.
- 문 앞 봉투 표시는 1번·3번에서 기존의 75% 크기를 사용한다. 벽 옆에서 문 쪽으로 옮기고 바닥 접점을 앞쪽으로 24 합성 단위 내려 보도 위에 배치한다. 3번의 불투명 표시 영역은 93×97.5 합성 단위다. 기존 `DeliveryContactShadow`를 바닥 접점에 표시하며 현관 열기·닫기 때 숨긴다.
- 도둑 캐릭터와 동작은 사용자가 지정한 2026-11-13 09:45 영상 기준이다. TugAtlas의 고정 악문 표정·기존 추격·CourierUnmaskV1 모자 동작을 유지하고 대사 표시와 음성만 추가한다. 기존 탈취 말풍선을 재사용해 발화자 오른쪽에 문장 전체를 표시한다. 도둑의 가방 저항 대사는 F 안내와 함께 2.4초 표시하고, 승리 후 질문·정체 확인은 상단 안내 박스를 숨겨 말풍선으로 표시한다.
- 모자 동작은 질문 최소 2초(질문 음성+0.8초), 저항 1.5초, 모자 이동 0.8초, 정체 확인 순서로 재생한다. 저항 동안 기존 CourierUnmaskV1의 손 뻗기/들기와 도둑의 버티기/반응 포즈를 번갈아 표시하고, 목·발 기준과 캐릭터 배율을 고정한다. 질문/저항/정체 확인에 기존 stage3-question/resistance/reveal 음성을 재생한다. 정체 확인 문장을 최소 3.8초, 음성 끝까지 최소 1초 여유를 두고 표시한 후 기존 Flow 영업 시계 잠금을 해제하고 BeginStage3Exit(runId, thiefX)로 복귀한다. 정지/메뉴에서 연출과 공통 음성도 멈추며 Cleanup/OnDisable에서 음성 소유권을 해제한다.
- 최초 주방 진입과 재도전에는 기존 스테이지 패널에 `STAGE 3`와 `경쟁사의 견제`를 4초간 표시한다. 표시 시간은 플레이 가능한 동안만 누적하며 같은 회차의 주방 복귀에는 반복하지 않는다. 배너가 닫히면 타이머는 기존 상단 위치로 돌아간다. 제목은 드리우는 그림자이며 Test의 Stage 2 형식과 같은 760×190 상단 중앙 배너와 공용 Cafe24Ssurround 글꼴을 사용한다. stage3 브랜치의 기존 주방 시작 연결에서 3초 표시 후 1초간 페이드한다.
- 이 표시는 HUD가 현재 `Session`과 회차 토큰을 읽어 갱신한다. 새 이벤트 연결이나 시간·재화 변경 요청은 추가하지 않는다. 검증은 `Assets/Tests/BackendA/Editor/Stage3DeliveryTests.cs`의 주방 HUD 자동화 테스트를 사용한다.
- 프론트는 현재 현관의 destinationId로 공통 CompactOrder를 조회한다. 현관 주문 없음도 표시하며 영수증 선택으로 전달 대상이나 정산을 변경하지 않는다.
- 1인칭 HUD 숨김과 공통 메뉴/가방 배치는 표시만 바꾼다. 호출 후 문 열림 완료까지 입력을 막는 기존 Controller 흐름과 Flow의 시간/정산 경로를 유지한다. 상세 등록은 `Stage3-Delivery-Integration.md`를 참고한다.
- 현재 집의 미완료 주문이 없으면 카드 GameObject 전체를 숨긴다. 가방 수량과 무관하며 `GameFlowController`의 판정/정산 상태를 변경하지 않는다. 공통 HUD Update/LateUpdate가 같은 조회 경로를 사용한다.
- 주민 반응은 실제 현관 Art와 최종 `DeliveryResult.Success`를 읽는다. 음식이 맞아도 배달 조건 실패이면 실패 대사다. 이유는 기존 `DeliveryResultDisplay.Sections` 결과 창에서 표시한다. 첫 인칭 대사는 한 번만 표시하고 결과 복귀 때 공용 응답은 비워 중복을 막는다. 이 표시는 소비·정산·호출 기록을 변경하지 않는다.
# 스테이지 3 최초 도둑 조우 연결 (2026-11-12)

- B는 광장 조우 범위 최초 통과 때 `GameFlowController.TryBeginStage3Tug(runId, fHeld)`를 호출한다. 왼쪽 배달 완료·오른쪽 주문·접근 방향·상호작용 키 조건은 없다. 수락 후 잡기 포즈와 안내를 표시한다.
- 안내가 표시된 다음 프레임부터 B가 `TickStage3Tug(runId, deltaSeconds, fHeld)`를 프레임당 한 번 호출한다. A가 release→press를 검출한다. 진입 시 유지 키, OS 반복, 정지 중 입력은 점수로 쓰지 않는다. 시작 50, 새 F +6, 초당 -14는 이번 플레이용 시작 조정값이다.
- `Session.Stage3Tug`는 표시 전용이다. 회차에 최초 조우/게이지/승패를 보존하고 새 재도전에서만 교체한다. `Stage1Run.Tug`도 같은 상태의 읽기 경로다. 승리에는 음식·봉투·주문·정산 변경이 없다.
- A는 Active 동안 배달 타이머와 일반 상태 변경 요청을 잠근다. B의 잡기/마무리 시간은 기존 `SetBusinessClockSuspended(owner, true)`로 보완하고 OnDisable에서 반드시 false로 해제한다. 일시정지/시스템 메뉴/로딩은 쟁탈 진행도 멈춘다.
- 게이지 0은 수익과 무관하게 `LastResult.Passed=false`로 확정하고 기존 `ChapterEnded`를 한 번 발행한다. 기존 Stage1HUD 실패 패널·재도전·스테이지 선택을 그대로 사용한다. 이벤트 사용 화면은 OnEnable 구독/OnDisable 해제하고 새 화면에서는 `Session.LastResult`를 즉시 읽는다. 별도로 수익이나 실패를 재판정하지 않는다.
- 일반/연습은 기존 세션 분리를 유지한다. 연습 해금/일반 저장은 수행하지 않는다. 기능 검증은 `Assets/Tests/BackendA/Editor/Stage3TugTests.cs`, `Stage3TugPlayTests.cs`에 있다.

- 주인공의 줄다리기·질문·모자 장면은 원본 TutorialDelivery_00의 불투명 키245px, 머리137px, 목 아래~발108px를 공통 표시 기준으로 사용한다. ConsistentCourier 셰이더와 목 경계의 메시 행으로 기존 원화의 머리/몸을 각각 균일 보정하며 전체 Transform 배율은245px 기준으로 고정한다. 목 주변4px에서 이어 붙여 같은 Sprite의 연결을 유지한다. 손 접점은 보정 좌표로 계산하고 가방을 손 높이의 중간에 배치한다. 도둑의 줄다리기도 손 높이 대신232px 고정 기준을 사용한다. 새 비트맵 에셋은 추가하지 않는다. 실제 GPU 출력의 줄다리기/질문 키 차이 검증은 Stage3TugPlayTests에서 수행한다.

- 현관 주민 반응은 Stage3ReadingSeconds를 최소 3.5게임 초로 두고 긴 문장은 글자당 0.075초 기준으로 읽기 시간을 늘린다. Stage3SpokenLine과 실제 최종 판정은 그대로 읽으며, 표시 후 닫힘 타이밍만 조정한다. 별도 시간/재화 변경 요청은 추가하지 않는다.

### 2026-11-13 현관/쟁탈 표시 정리
- 실제 StartDeliveryStageSession의 1·2·3번 제한시간을 180초로 통일한다. 본편/연습은 같은 A 시계를 읽고 주방↔배달 왕복 시 초기화하지 않는다.
- 3번 현관 주문창은 배달 조건 원본 아이콘/문구를 별도 렌더한 블러만 표시한다. 주방과 이동 중 조회, 음식·재료 수량, 실제 배달 판정은 그대로 유지한다. DeliveryConditionBlur는 주문창 폐기 시 렌더 자원을 해제한다.
- 결과창은 음식/배달 조건 성공 아이콘과 짧은 요약, 실제 정산을 먼저 보여주며 상세 보기로 전체 판정 사유를 조회한다. 조회로 주문/재화/시간을 다시 변경하지 않는다.
- 쟁탈 말풍선 중심을 발 기준 1.38키, 오른쪽 0.46키로 가까이 둔다. 모자 저항은 기존 들린 팔 자세와 발걸음으로 손/비니 끝을 맞추며 팔 비율이나 색을 변경하지 않는다.
- 3번 문 앞 봉투는 기존 등록점에서 왼쪽 86, 아래 54 UI 단위의 보도 위에 놓고 접지 그림자를 유지한다.

- 결과 요약/상세 버튼은 ColorTint와 빈 공용 버튼 스프라이트를 사용한다. 이전 스킨의 상세결과 글자가 hover/pressed에 중복되지 않도록 SpriteState를 해제한다.
- 모자 벗기기는 1.15초이며 첫 0.18초 잡은 자세 뒤 분리한다. 비니가 그려진 포즈와 별도 비니는 같은 프레임에 전환하고, 이동 호/발걸음/손 내림에 완만한 가감속을 적용한다.

### 2026-11-14 Stage3 시작 규칙 안내
- Stage3RuleBriefing은 BeforeSceneLoad에서 씬 로드 콜백을 중복 없이 등록한다. 실제 Stage1Run.StageNumber와 A의 ChapterNumber가 3인 회차의 첫 Kitchen 진입에서 STAGE 3 / 경쟁사의 견제 이름 배너를 먼저 3초 표시한 뒤 두 안내 페이지를 연속 표시한다. 첫 페이지는 조립 순서 확인·순서대로 쌓기·배달 조건 기억, 다음 페이지는 조건 블러·외운 방법으로 전달·전달 전 확인을 설명한다. 배달 씬 진입에는 안내를 생성하지 않는다.
- 안내는 기존 원화/글꼴/픽셀 프레임과 DeliveryConditionBlur를 재사용한다. 블러 예시도 실제 배달 조건과 같은 렌더 경로다. 도둑 관련 설명이나 그림을 안내에 추가하지 않는다.
- 표시 담당은 GameplayLoadingBridge.Begin으로 자신의 회차 토큰을 보관한다. 실제 씬 전환/페이드와 다른 로딩 토큰이 끝난 뒤 카드를 표시한다. 확인 중에는 A가 제한시간과 조작을 보류하며, 화면은 시간·재화·주문을 직접 변경하지 않는다.
- BeginButton은 카드 생성 뒤에 읽고 Confirm 한 경로로 연결한다. 첫 Confirm은 잠금을 유지한 채 배달 안내로 넘기며, 마지막 Confirm은 자기 토큰을 한 번 해제하고 게임 플레이를 시작한다. 주문창은 닫아 두며 기존 주문 버튼으로 사용자가 직접 연다. 이름 배너부터 두 페이지 끝까지 조작/시간을 재개하지 않는다. 같은 Run/AttemptToken의 전체 안내 완료 여부를 보존하고 주방·배달 왕복 시 반복하지 않는다. 새 회차에는 이름부터 다시 안내한다.
- Stage1HUD.PresentStage3Introduction은 안내 담당이 자신의 A 잠금을 유지한 채 호출하는 표시 전용 코루틴이다. 상단 중앙의 장식 배너만 실시간 3초 표시하고 종료/취소 때 배너 나이를 완료로 정리한다. Stage3IntroductionVisible/Stage3RuleBriefing.IsShowingTitle로 현재 이름 표시 상태를 읽는다. 안내가 끝난 뒤 같은 회차에서 자동 배너를 반복하지 않으며 A의 제한시간/재화는 직접 변경하지 않는다.
- 표시 상태는 IsVisible/IsKitchen을 읽는다. 별도의 외부 이벤트 구독은 없으며 OnDisable/OnDestroy에서 자기 잠금만 해제한다. 이전 회차 토큰은 기존 A의 End 계약으로 무시하고, 확인 전에 파괴한 안내는 확인 완료로 기록하지 않는다.
- Unity 6000.0.65f1 분리 검증 3/3 통과(UserSettings/Stage3RuleBriefingVerifiedTests.xml). 두 안내의 실제 진입·시간/조작 보류·확인 후 복구·동일 회차 왕복·재도전/파괴 해제와 기존 배너/현관 배달을 확인했다. 1280×720 실제 렌더는 UserSettings/Stage3BriefingValidation/UserSettings/Stage3RuleBriefing의 Kitchen.png 및 Delivery.png에 보관한다.

- 통합 진입 안내 검증 3/3 통과(UserSettings/Stage3CombinedBriefingTests.xml). 첫 주방에서 두 페이지를 연속 확인하고 두 페이지 사이 시간/입력 잠금을 유지하며, 첫 배달 진입과 왕복 시 안내가 재표시되지 않음을 확인했다.

- 이름 우선 시작 흐름 검증 3/3 통과(UserSettings/Stage3TitleFirstTests.xml). 이름 → 주방 안내 → 배달 안내 순서, 시작 전 시간/조작 보류, 안내 후 주문창 닫힘과 직접 주문 버튼으로 열기, 왕복/재도전 및 기존 배달 표시를 확인했다. 이름 화면은 Stage3RuleBriefing/Title.png에 보관한다.

- 실제 배너 Canvas 렌더를 포함한 최종 검사 3/3 통과(UserSettings/Stage3TitleFirstVisibleTests.xml). 안내 잠금 중에도 이름 배너 HUD를 표시하도록 조정했고, Title.png에서 요청창이 닫힌 STAGE 3 / 경쟁사의 견제 및 03:00 표시를 확인했다.

- 이름 전용 화면은 기존 프레임 원화/글꼴에 좌우 다이아몬드와 가로선 장식을 배치한다. Stage3TitleCanvas만 활성 렌더하고 주문 버튼·타이머·이동 버튼·인벤토리 등 다른 Canvas의 enabled 상태를 보관해 숨긴다. 이름 표시 종료/취소/파괴 시 원래 Canvas 상태를 복원한다. 조리/음식 보유 데이터는 변경하지 않는다.
- 이름 전용 화면 전체 검사 3/3 통과(UserSettings/Stage3CleanTitleTests.xml), 배너 배치 최종 검사 통과(UserSettings/Stage3CleanTitleFrameTests.xml). 활성 렌더 Canvas가 Stage3TitleCanvas 하나인지, 약 3초 표시와 인벤토리 복원·다음 안내 진행·수동 주문 확인을 검사했다. Title.png에서 주인공/배경/장식 배너만 보이는 결과를 확인했다.

## 2026-11-22: 5스테이지 전용 주방 연결

- `Stage5_Start`와 `Stage5_Kitchen` 모두 저장된 실제 대결 주방이다. `Stage5Session` 프리팹이 공통 `Stage1_Start`의 Run/HUD/주문 원본을 재사용하며 별도 준비 씬이나 보조 씬 로딩 없이 시작한다. 기존 `Kitchen` 씬과 팀원 에셋은 수정하지 않는다. 5번 배달은 현재 공통 아파트 배달 씬(`Stage1_Delivery`)을 재사용한다.
- 최초 시작/재도전은 중앙 양쪽 인물 구도 → 기존 형식의 **STAGE 5 / 경쟁사와 승부** 제목(3초) → 카메라 연결(1.2초) → 기존 주문 도착 알림/주문 확인/조리 흐름이다. 배달 복귀에는 제목을 반복하지 않는다. 이 시간은 연출용이며 기획 확정 수치가 아니다.
- 두 씬의 `Stage5Entry.Awake`가 `GameFlowController.StartStage5Session(true)`를 호출한다. true는 저장된 5번 씬 초기화 전용이며 바깥 A 로딩 소유권과 프론트 전환 토큰을 유지한다. 기본 false 호출은 전환/로딩/기존 회차가 있으면 false로 유지한다. `CompleteStage5Opening(runId)`는 현재 주방/현재 회차의 첫 완료만 true다. 연출의 `BeginLoading`/`EndLoading(token)`은 반드시 짝지으며 화면에서 시계를 따로 증가시키지 않는다.
- 이동 담당은 `Stage1Run.KitchenScene` 또는 A의 `KitchenSceneName`을 사용한다. 기존 `Travel("Kitchen")`/`LoadGameplayScene("Kitchen")` 요청도 현재 5번 회차에서는 전용 주방으로 연결한다. 배달 출발은 공통 포장 인계 검증을 그대로 사용한다.
- 프론트/B는 `Changed`를 OnEnable에서 구독하고 OnDisable에서 해제한다. 새 화면은 구독 직후 `Stage5Mode`, `IsStage5OpeningPending`, `Session.RivalProgress01`을 읽는다. 진행도는 0~1이며 세션의 실제 영업 경과 시간으로 계산한다. 주방/배달/조립/씬 재진입에 유지하고 새 회차/재도전에서만 초기화한다. 일시정지, 시스템 메뉴, 로딩, 시계 보류 중에는 멈춘다. UI에서 재화/시간/진행도를 중복 변경하지 않는다.
- `ProgressionSettings.stage5RivalCookingSeconds` / `stage5RivalDeliverySeconds`는 각각 초 단위의 조절 가능한 임시 페이스다(초기값 108/72). 시작 전에 유효한 양수로 설정한다. `GameSession.ConfigureRivalTiming`은 A 내부 초기화 전용이며 프론트/B는 직접 호출하지 않는다. 100%는 표시만 한다. 사장 완료에 따른 추가 승패 조건은 구현하지 않았으며 기존 영업시간·수익·정확도 판정은 유지한다.
- 사장은 프론트 연출에서 설비 이동/작업/포장/퇴장을 표현하며 실제 조리·재고·포장·정산 API를 호출하지 않는다. 화면 우측 게이지는 기존 프레임/글꼴을 사용한다. 상대 모니터 두 개는 RenderTexture 카메라로 실제 반대 주방을 촬영하고 모니터 표면은 촬영에서 제외한다. 렌더 텍스처/메시/재질과 설정 복제본은 씬 종료 때 해제한다.
- 사용 에셋: 사용자 지정 `stage5_opponent_monitors_preview_4096x682.png`, `stage5_protagonist_white_burger_hat_idle_v2.png`, `stage5_rival_black_burger_hat_simple_player_style.png`. `Assets/Resources/Stage5`에 복사해 원본을 보존했다. 양쪽 주방은 기존 한쪽 주방과 같은 월드 크기다. 5번에만 복제한 조리 설정을 적용한다. 이동은 기존 주방과 동일한 즉시 속도 적용 방식이다. 원화의 크기/발 기준을 유지하며 이동 중에는 전용 달리기 프레임, 정지 작업 중에는 작은 손동작을 사용한다.
- 백엔드 A는 UI를 생성하지 않는다. 이번 사용자 요청의 씬/게이지/캐릭터/모니터는 `Assets/Codes/Stage5` 프론트 코드가 담당한다. Assembly-CSharp의 동명 레거시 관리자를 피하려면 `GameplayLoadingBridge.BusinessFlow`를 사용하고, 해제 시에는 새 객체를 만들지 않는 `ExistingBusinessFlow`를 사용한다.
- 자동화 검증: `Assets/Tests/BackendA/Editor/Stage5DuelTests.cs`. 별도의 테스트 화면은 만들지 않는다.
- 최종 검증: Unity 6000.0.65f1 격리 프로젝트에서 5번 검사 4/4, 기존 조립·포장·선택 왕복 회귀 12/12 통과(서로 다른 실행 결과 합산). `Documentation/Stage5Validation/Stage5Tests.xml`, `RegressionPassedTests.txt`와 실행 캡처를 보관했다. 공통 Kitchen/Stage1_Start 및 다른 스테이지 씬·프리팹·스프라이트는 보존했다.

## 2026-11-22: 5번 달리기 프레임 교체

- 사용자 달리기 예시를 기준으로 이동 중 원화 메시 변형을 제거하고, 확정 흰색/검정색 코스튬의 실제 4×2 달리기 시트를 추가했다. `ProtagonistRunV2.png`, `RivalRunV2.png`는 built-in imagegen으로 생성한 신규 에셋이며 정지 원화는 보존한다.
- 프레임은 실제 수평 이동 속도/거리로 재생하고 좌우 반전을 물리 이동 방향과 맞춘다. 정지하면 원화로 복귀하고, 작업 중 작은 손동작만 기존 메시를 사용한다. 모자 폭과 머리 중심으로 프레임 배율/피벗을 맞추며 행별 바닥 기준으로 발 접지를 고정한다. 공중 프레임의 의도한 발 들림은 유지한다.
- `Stage5CostumeMotion.RunFrameCount`, `IsUsingRunFrames`는 프론트/검증 읽기 전용이며 상태/시간/재고 변경 요청은 A 관리자를 통한다. 일시정지/로딩 중 현재 포즈를 유지한다. 기존 0~4번 애니메이션은 변경하지 않는다.
- 새 달리기 검증 4/4 통과: 8개 프레임의 실제 교체, 루트 배율 유지, 일시정지 포즈 고정, 정지 원화 복귀, 씬 왕복·재도전 유지. 결과는 `Documentation/Stage5Validation/SpriteRunTests.xml`, 실행 화면은 `RunningSpriteV2.png`, 생성 도구/최종 프롬프트는 `RunSpritePrompts.txt`에 보관했다.

## 2026-11-22: 저장된 5번 씬 / 기존 6컷 달리기

- 두 5번 씬에 흰색·검정색 주방, 양쪽 캐릭터 미리보기, 5번 초기화와 공통 주문 세션을 직접 저장했다. 편집기에서도 대결 맵이 보이며 어느 씬을 직접 Play해도 실제 5번으로 시작한다. 준비 중 문구와 보조 Stage1_Start 로딩을 제거했다. `CookAndRun/Stage5/Save Duel Kitchen Scenes`로 두 씬만 재생성한다.
- 주인공/사장의 발 기준을 원본 맵 y=550px의 바닥 윗면에 맞췄다. 원본 비율 보정 후에도 고정 높이로 뜨거나 묻히지 않도록 맵 기준점으로 계산한다. 물리 이동/설비 상호작용은 기존 바닥을 사용하고 캐릭터 표시의 발 기준만 맞춘다.
- 기존 `Player_Sprite_run0.png`의 3×2 여섯 자세를 편집 대상으로 코스튬만 수정한 `ProtagonistRunV3.png`, `RivalRunV3.png`를 추가했다. V2의 새로 그린 8컷 대신 기존 여섯 동작 순서를 사용하고, 속도 10에서 초당 12프레임(한 주기 0.5초)으로 재생한다. 정지/일시정지/방향 반전 연결은 유지한다.

- 3×2 원본이 임포트 시 2048 폭으로 늘어나지 않도록 Stage5 텍스처의 NPOT 크기 보정을 해제했다. 새 6컷은 동일 PPU로 원화 기준 키를 유지하고 원본 자세 변화만 재생한다.
- 최종 검증: 기존 회귀 포함 18/18 통과(`NativeRegression18.xml`), 바닥선 정렬 후 5번 6/6 재검사 통과(`NativeGroundTests6.xml`). 저장 씬의 맵/미리보기/준비 문구 부재, 직접 실행과 실제 선택 전환, 6컷 재생·정지·일시정지, 배달 왕복·재도전을 확인했다. `SavedStage5_KitchenV3.png`, `RunningV3.png`와 `RunCostumeV3Prompts.txt`를 보관했다.
- 원본 비율 재확인: Unity에 로드된 두 V3 시트가 1536×1024인 것도 최종 6개 검사에 포함해 통과했다. NPOT 설정을 .meta에도 저장해 새 체크아웃에서 같은 크기를 사용한다.


## 2026-11-22: 5번 트레이 위치 / 코스튬 비율 / 입력 반응 보정

- 5번의 복제 조리 설정에서 패티 트레이 좌표를 왼쪽 맵의 실제 금속 트레이 중심 `(696, 290)`으로 이동했다(2048×682, 아래 기준 픽셀). F 안내와 패티 적층은 같은 중심을 사용한다. 다른 주방의 설정 에셋은 변경하지 않는다.
- `ProtagonistIdleWalkV4.png`는 기존 `Player_Sprite_0.png`의 6×3 정지/걷기 포즈를 대상으로 흰색 코스튬을 입힌 시트다. 첫 정지 컷을 잘라 저장 씬과 실행 화면에 함께 적용하며, 걸을 때는 중간 줄 여섯 포즈, 달릴 때는 기존 V3 여섯 포즈를 사용한다. 각 상태의 머리 중심과 발 바닥 기준을 맞추고 루트 크기는 유지한다.
- `PlayerMovement`의 5번 전용 가속/감속을 제거했다. 기존 주방과 동일하게 걷기 5, 달리기 10(월드 단위/초)을 물리 틱에 즉시 적용하고 입력 프레임에서 방향을 바꾼다. 코스튬도 원본 Animator의 입력 상태를 읽어 즉시 걷기/달리기/정지로 바뀐다. 시간과 주문 상태는 기존 A/B 흐름으로만 변경한다.
- 신규 시트는 built-in 이미지 편집 기능으로 제작했다. 편집 대상·코스튬 참조와 최종 프롬프트는 `Documentation/Stage5Validation/ProtagonistIdleWalkV4-Prompt.txt`에 보관한다.
- 검증: 기존 조립/인계/선택 회귀 12개 통과(`V4-Regression.xml`). 5번 저장 씬·직접 실행/선택·진행도 관련 5개는 `V4-CoreTests.xml`에서 통과했고, 트레이 실제 2개 내려놓기·F 안내 중앙·입력 즉시 반전/정지·걷기/달리기 6컷·멈춤/일시정지·배달 왕복/재도전을 포함한 여정은 `V4-JourneyFinal.xml`에서 최종 통과했다. 총 18개 고유 검사 항목을 확인했다. 중간 보고서의 여정 실패는 검사에서 조작 컴포넌트를 꺼 둔 채 속도를 한 번만 공급해 발생했으며, 최종 검사는 실제 조작처럼 속도를 계속 공급한다. `TrayV4.png`, `TrayPromptV4.png`, `WalkingV4.png`, `RunningV4.png`, 저장 씬 미리보기를 보관했다.


## 2026-11-22: 5번 사장 주방 방문 / 모니터 안쪽 화면

- 두 5번 저장 씬과 런타임 설치에서 바닥을 양쪽 주방 끝까지 확장하고 오른쪽 끝 벽을 사장 주방 바깥으로 옮긴다. 카메라 추적/렌더 직전 보정도 양쪽 맵 전체 경계를 사용해 오른쪽 모니터까지 볼 수 있다. 기본 Kitchen의 바닥·벽·카메라는 보존한다.
- 프론트 조리 입력 담당은 `Stage5KitchenPresentation.CanUseKitchenAt(플레이어 월드 위치)`를 읽는다. 중앙 경계 오른쪽부터 false, 왼쪽과 다른 씬은 true다. 그릴/튀김기/트레이/냉장고/조립/포장 진입 판정에 적용해 오른쪽에서는 걷거나 뛰기만 가능하다. 시간·음식·주문 상태를 변경하는 새 경로는 만들지 않는다.
- 모니터는 기본 촬영(깊이 -40, 320픽셀) 두 개와 중계 촬영(-20, 640픽셀) 두 개로 구성한다. 기본 카메라는 화면 레이어 30/31을 제외하고, 중계 카메라는 30번 안쪽 화면만 촬영한다. 메인 카메라는 31번 최종 화면만 표시한다. 따라서 중계되는 사장 주방의 모니터에도 실제 주인공 주방 영상이 한 단계 보이며 같은 RenderTexture를 동시에 읽고 쓰지 않는다. 종료 시 타깃/메시/재질을 해제하고 메인 마스크를 복구한다.
- 검증: 조립/인계 회귀와 5번 저장 씬·선택/직접 실행·진행도·실제 경계 왕복·사장 주방 입력 차단·모니터 뷰포트·배달 왕복/재도전 총 17/17 통과. 결과 `Documentation/Stage5Validation/CrossingRegression17.xml`, 실행 화면 `RivalKitchenVisit.png`(1280×720), `RivalKitchenVisitSmall.png`(960×540), `NestedMonitorKitchen.png`를 보관했다. 저장된 두 5번 씬에서도 바닥이 오른쪽 끝까지 이어지고 끝 벽이 사장 주방 바깥에 있는지 확인한다.


## 2026-11-22: 사장의 패티/감자 조리 시늉

- `Stage5RivalCooking`은 5번 프론트 전용 연출이다. 사장은 그릴 투입 → 튀김 투입 → 재료 준비 → 그릴 회수 → 튀김 회수 → 포장 → 냉장고 순서로 달리고 멈춰 작업한다. 도착 후 0.65초 손동작 뒤 음식이 놓이거나 회수된다. 기존 `KitchenCookingConfig`의 패티/튀김 9컷/연기 원화를 읽어 오른쪽 설비에 맞춰 표시한다. 캐릭터보다 뒤에 정렬하고 F 안내나 조리 게이지는 추가하지 않는다.
- 패티는 생패티 → 반쯤 익음 → 완성으로 변하고, 튀김은 빈 바구니 → 조리 1~6컷 → 완성 7컷 → 빈 바구니로 바뀐다. 그릴/튀김에서 연기가 나며, 회수 방문이 이르면 완성 시점까지 기다린 뒤 손동작을 마치고 가져간다. 조리 시간은 공통 설정을 읽지만 실제 조리 판정/회수 함수는 호출하지 않는다.
- 프론트 설치가 `Initialize(오른쪽 맵, 사장 Renderer, 사장 CostumeMotion, 달리기 속도)`를 한 번 호출하고, 표시 갱신에 A의 `Session.ElapsedSeconds`, `RivalCookingSeconds`, 진행 완료 여부만 전달한다. 일시정지/로딩/소개 중에는 갱신을 멈춘다. 동선과 음식 상태를 영업 경과 시간으로 계산하므로 주방 재진입 시 같은 단계로 복원하고 재도전의 새 경과 시간 0에서 처음부터 시작한다.
- 사장용 `GrillSystem`, `FryerCookingRuntime`, `KitchenPattyInventory`, `PattyTrayStock`, 포장/주문 상태는 생성하거나 변경하지 않는다. 기존 사장 게이지의 시간 계산과 미정 승패 조건도 그대로 유지한다. 배달 단계에는 음식과 연기를 비우고 출구로 이동한다. 동적 튀김 Sprite는 씬 해제 때 반환한다.
- 최종 표시에서는 검정 주방 원화의 바구니/손잡이를 보존하기 위해 튀김 프레임에서 감자 부분만 잘라 겹친다. 빈 상태에는 오버레이를 숨겨 원래 바구니를 그대로 보여준다. 검증은 5번 6/6 통과(`RivalCookingTests6.xml`), 감자 표시 보정 후 전체 여정 재검사 1/1 통과(`RivalCookingFinalJourney.xml`). 패티/튀김 투입·익음·재방문 회수·반복, 일시정지, 같은 시간의 상태 복원, 실제 음식/주문/진행도 불변, 모니터/사장 주방 왕복·배달·재도전을 확인했다. `RivalPlacingPatties.png`, `RivalCollectingPatties.png`, `RivalCollectingFries.png`에 실행 화면을 보관했다.


## 2026-11-22: 공통 튀김 표시 / 사장 체격 / 첨부 게이지 원본 적용

- 이전 감자 부분 오버레이를 제거하고, 사장도 주인공 `FryerSystem`이 사용하는 `KitchenFoodSprites.FryerBasket`의 전체 바구니 0~7컷을 그대로 사용한다. 반대 방향으로 배치된 검정 주방에서는 바구니를 좌우 반전해 원래 기기에 맞추고, 같은 크기의 프레임 안에서 감자 투입/조리/완성/회수를 표시한다. 벽을 덮는 패치는 추가하지 않는다. 사장용 실제 튀김 모델이나 음식 지급은 추가하지 않는다.
- `Stage5KitchenPresentation.RivalVisualScale`로 사장의 체격을 1.15배 보정했다. 저장된 두 씬의 미리보기와 실행 화면의 정지/달리기에 동일하게 적용하며 발 기준·이동 속도·물리는 유지한다.
- 사용자가 첨부한 프레임·얼굴·채움 PNG 원본을 변경 없이 `Assets/Resources/Stage5/RivalGaugeFrameV2.png`, `RivalGaugeFaceV2.png`, `RivalGaugeFillV2.png`로 저장했다. 원본 참고 완성 그림은 `Documentation/Stage5Validation/RivalGaugeUserReference.png`다. 생성형 이미지나 대체 도형으로 바꾸지 않았다.
- 게이지는 상단 명패의 실제 정수 퍼센트, 하단에서 차오르는 주황색 이미지, 채움 끝을 따라 올라가는 사장 얼굴로 구성한다. 얼굴은 트랙 안에서 이동해 0/100%에도 명패를 가리지 않는다. 모든 이미지는 입력을 가로채지 않는다. 동적 Sprite는 화면 종료 시 해제한다.
- 기존 A의 `RivalProgress01` 읽기와 Changed 구독/해제를 그대로 사용한다. 주방·배달 이동, 로딩/정지 및 재도전 초기화 규칙과 승패 미정 상태는 변경하지 않는다.
- 검증: 5번 6/6 통과(`GaugeV2Tests6.xml`), 바구니 반전 최종 보정 후 전체 여정 1/1 재검사 통과(`GaugeV2FinalJourney.xml`). 주인공과 같은 튀김 Texture/전체 셀 크기, 보정된 사장 기준 키, 첨부 원본 Sprite 연결, 0/58/100% 채움·퍼센트·얼굴 위치, 주문창 비겹침, 작은 화면과 배달 왕복을 확인했다. 화면은 `RivalGauge0.png`, `RivalGauge58.png`, `RivalGauge100.png`, `RivalGauge58Small.png`, `RivalCommonFryerV2.png`, `GaugeV2Delivery.png`에 보관한다.

- 5번 게이지 위치 보정: 주방·배달 공통 패널의 앵커를 우측 세로 중앙 `(1, 0.5)`, Y 오프셋 0으로 올렸다. 상단 명패의 실제 퍼센트는 글자 크기/영역을 키우고 100%도 잘리지 않게 자동 맞춤을 적용한다. 진행 계산과 씬 간 유지 규칙은 그대로다.

### Stage 3 주택가 진행

Stage3_Start에서 주방 오프닝과 타이틀, 규칙 안내를 차례로 표시한다. 주문 세 건을 정산하면 정확한 주문 수로 판정한다. 성공 확인 후 주방 엔딩을 마치면 클리어를 기록하고 선택 화면으로 복귀한다. 연습 회차는 영구 클리어를 기록하지 않는다.
