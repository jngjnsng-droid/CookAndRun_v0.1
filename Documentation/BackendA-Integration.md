# 백엔드 A 작동 코드 연결 안내

## Stage1~4 두 건 성공 후 마감 선택

- 두 번째 성공 배달의 결과에서 ‘여기서 클리어’ 또는 ‘계속 배달’을 고를 수 있다. 계속하면 세 번째 주문의 성공 수익 또는 기존 감액이 반영된 뒤 마감한다. 바로 끝내면 앞선 두 건의 수익과 클리어 보상만 확정한다.
- 배달 결과 담당은 `Session.CanChooseEarlyClear`를 읽고, 마감 버튼에서 현재 회차 ID를 `GameFlowController.TryFinishAfterMinimumOrders`에 전달한다. `Changed`는 OnEnable에서 구독하고 OnDisable에서 해제한다. 결과 창을 열 때 현재 값을 바로 읽는다. UI는 주문이나 시계, 재화를 직접 변경하지 않는다.
- Stage4는 포획 조건을 포함한다. 포획이 남아 있다면 ‘직원 잡고 종료’를 누른 뒤 `Stage4AwaitingCourierCapture`를 읽어 기존 추격을 진행한다. 이때 `Stage4EarlyClearRequested`가 true이며 남은 주문 정산은 거절한다. 포획에 성공하면 `TryClearStage4`가 마감하고, 포획 전에 시간이 끝나면 실패한다.
- 두 번째 실패의 조기 마감, 세 번째 주문까지 진행할 때의 시간 초과와 기존 강제 실패, Stage5의 세 방 성공 조건은 아래 규칙을 따른다.

## 2026-12-09 두 번째 주문 실패 시 즉시 종료

- Stage1~4는 두 번째 실패 정산이 확정되면 남은 한 주문을 기다리지 않고 실패 화면으로 전환한다. 한 건 실패는 계속 진행하며, 두 건 성공 시에는 위의 마감 선택을 적용한다.
- B는 기존대로 봉투 소비/완료를 확정한 뒤 `PublishStage1Settlement`를 한 번 호출한다. A가 `TryClearStage1~4`와 `Session.TryFinishEarly`로 최소 성공 달성 불가능을 판정하고 결과·`ChapterEnded`를 한 번 확정한다. `Session.OrderSuccessTargetUnreachable`은 읽기 전용이며 화면에서 직접 마감·재화·시간을 변경하지 않는다.
- 조기 실패 결과의 `CompletedOrderTarget`은 여전히 3건이지만 실제 `CompletedOrders`/영수증 수는 2건이다. 이미 정산한 수익은 유지하고 클리어 보상은 지급하지 않는다. 추가 주문·중복 종료는 거절하며 재도전은 기존 지갑 보존 규칙을 사용한다.
- 학교는 두 번째 실패 시 학생 반응/문 닫힘의 표시 대기를 즉시 해제한다. B의 뒤늦은 대기 해제 요청은 기존대로 false·무변경이며 재정산하지 않는다. 새 화면은 현재 LastResult/대기 상태를 즉시 읽고, Changed/ChapterEnded는 OnEnable 구독·OnDisable 해제한다.
- 검증: 격리 Unity 프로젝트에서 최소 성공·두 실패 조기 종료 검사 16개, 기존 5번 판정 검사 8개, 실제 아파트·학교의 조기 실패 화면/재도전 검사 2개가 통과했다(26/26). 결과는 `UserSettings/TestLatestStageValidation/UserSettings/EarlyFailureTests.xml`에 있다.

## 2026-12-09 Stage1~4 최소 성공 건수 완화

이 절이 아래의 ‘세 주문 모두 정확해야 클리어’ 규칙보다 우선한다. Stage1~4에서는 **세 건 중 두 건 이상을 성공하면** 통과할 수 있다. 두 건을 먼저 성공한 경우에는 위의 조기 마감 선택을 사용한다. 두 번째 실패도 위의 조기 종료 규칙을 따른다. 시간 초과·발각·가방 탈취의 실패 규칙과 Stage4의 직원 포획, Stage5의 세 방 성공·경쟁 판정은 그대로 적용한다.

- 프론트/B는 `Session.CurrentRules.CompletedOrderTarget`(처리 목표 3건), `RequiredAccurateOrders`(최소 성공 2건), `Session.CompletedOrders`(처리 수), `Session.AccurateOrders`(성공 수)를 읽는다. 결과에서는 `LastResult`의 같은 목표 값과 `Passed`를 읽는다. 사용자 후속 요청에 따라 기존 결과 화면의 클리어 항목과 하단 성공 안내도 실제 성공 수로 연결했다. 두 건 성공은 ‘3건 중 2건 성공’, 세 건 성공은 ‘3건 모두 성공’으로 표시한다. 새 화면·씬·에셋은 만들지 않는다.
- 달리기 표시는 기존 원화의 자세와 프레임별 발 보정을 사용한다. 표시 코드에서 추가로 더하던 사인파 상하 이동을 제거해 몸이 반복해서 들렸다 내려가는 현상을 줄였다. 이동 속도·물리·애니메이션 순서는 유지한다.
- 후속 표시 수정: 결과 화면의 확인/재도전 버튼은 원화 표와 같은 갈색 테두리·양피지색·작은 계단 모서리를 사용한다. 1~4번 주방/배달 달리기는 5번과 같은 0→5 정순, 이동 5유닛당 한 바퀴로 맞췄다. 앞선 역순 재생 안내보다 이 규칙이 우선하며 기존 스테이지 의상은 유지한다.
- 최종 결과 배치: 단색 ‘원화 버튼 덮개’를 원화의 빈 종이 설명 칸으로 교체했다. 안내와 버튼을 같은 원화 테두리 안에 담고, 성공 시 초록색 ‘계속하기’ 원화를 하단 중앙에 하나만 표시한다. 원화의 오른쪽 ‘메뉴로’는 가린다. 기존 `menu.onClick`의 클리어 확인·엔딩/선택 복귀 처리는 유지한다.
- 달리기 통합: `CourierRunFrames`를 일반 의상과 `Stage5CostumeMotion`이 함께 사용한다. `CourierRunPresentation`은 PlayerMovement가 연결하며 결승에서는 기존 코스튬 표시를 그대로 사용한다. 일반 스테이지는 결승 원화의 프레임 영역·머리 중심·행별 바닥·일정한 배율·거리당 컷 선택을 사용하고 원래 의상 텍스처만 입힌다. 정지/걷기는 원래 표시로 복귀하며 이동 물리는 바꾸지 않는다. 기존 프레임별 키/발 재보정은 달리기 중 사용하지 않는다.
- 추격 재생 수정: 일반 주문 입력의 `GameFlowController.CanAcceptActions`는 도둑 추격 중 false이므로 달리기 재생 조건으로 사용하지 않는다. 모든 스테이지는 공통 `CourierRunFrames.CanAdvance`/`AdvanceDistance`로 세션·일시정지·로딩·메뉴·연출 정지와 거리 누적을 처리한다. 추격 중에는 6컷이 계속 재생되며, 가방 제거 셰이더도 실제 표시 중인 공통 컷 영역을 읽는다. PlayerMovement가 현재 이동 속도를 표시 컴포넌트에 전달한다. 씬 진입부터 달리고 있어도 기본 키/발 기준을 캡처하며 정지 상태를 기다리지 않는다.
- 달리기 검증: 격리 Unity 프로젝트에서 0~5번 공통 박자·정지 검사 6개, 추격 상태 재생 검사 1개, 의상 간 결승 프레임 정렬 검사 1개, 실제 Stage3 추격 씬 검사 1개가 통과했다(총 9개). 실제 씬에서는 `CanAcceptActions=false`인 추격 중에도 기존 의상으로 6컷 전부 재생됨을 확인했다. 결과는 `UserSettings/CourierRunValidation.json`에 모았으며 원래 작업 중인 씬은 변경하지 않았다.
- 상태 변경은 기존 `GameFlowController`의 정산·마감·포획 함수를 사용한다. `TryClearStage1~4`의 true는 마감 수락이며 성공 여부는 `LastResult.Passed`다. `Changed`/`OrderSettled`/`ChapterEnded`는 OnEnable에서 구독하고 OnDisable에서 해제한다. 새 화면에서는 이벤트를 기다리지 않고 현재 Session/LastResult를 즉시 읽는다.
- 주문별 정산과 성공 시 별도 4,000원 보상은 그대로다. 세 건 모두 성공하면 세 건의 정상 주문 수익을 받는다. 두 건 성공·한 건 실패 때는 해당 실패의 기존 감액을 적용한다. 화면에서 돈·시간·보상을 중복 변경하지 않는다. 연습의 저장 분리와 보상 제외도 유지한다.
- `ChapterRules`의 선택 인자 `requiredAccurateOrders`는 최소 성공 건수이며 생략 시 기존처럼 처리 목표 전체를 요구한다. 0~처리 목표 범위 밖이면 구성 예외다. 주문 수 목표가 없는 수익·정확도 모드에는 기존 판정을 사용한다.
- 결과 판정 검증: BackendA의 `TwoOfThreeStageClearTests` 12개와 `StudioRaceSessionTests` 8개를 UI 없이 .NET에서 직접 실행해 통과했다. 실패 주문 위치·0~3건 성공·보상·시간 초과·강제 실패·5번 기존 판정을 포함한다. 당시 결과 화면·클리어 연동의 Unity 검증은 라이선스 연결 오류로 실행하지 못했다. 후속 달리기의 Unity 검증 결과는 위 항목과 구분한다.

## 스테이지 연출 스킵

- 1~5번 오프닝과 엔딩은 기존 튜토리얼의 원형 게이지를 재사용한다. Space를 1.5초 연속으로 누르면 연출이 끝나고, 도중에 키를 놓거나 시스템 메뉴를 열면 게이지가 초기화된다. 기존 `allowSpaceSkip`을 끄면 해당 연출의 키보드 스킵과 안내가 비활성화된다.
- 프론트와 자동화 테스트에서 연출 객체의 `Skip()`을 직접 호출하면 즉시 스킵을 요청한다. 각 연출은 정상 재생과 같은 완료 경로를 사용하며, 시간·재화·결과는 기존 GameFlowController 흐름에서 처리한다.

## 2026-11-30 상점·클리어 보상과 배달 시계

- 본편 Stage1~5의 성공 결과가 확정되면 주문별 수익과 별도로 4,000원을 지급한다. 튜토리얼과 배달 연습은 0원이다. 결과 화면은 `LastResult.ClearBonus`에 기록된 실제 지급액과 `WalletAtFinish`를 읽는다. 판정 수익은 `NetRevenue`를 읽는다.
- 상점의 패티 자동 조리·이송은 62,000원, 감자튀김 자동 조리·이송은 58,000원이다. 보유 장비와 현재 적용 단계는 기존 저장값에서 읽는다.
- Stage3의 가방 탈취, 추격, 쟁탈과 후속 대화 중에도 영업 시계가 흐른다. 실제 일시정지와 로딩은 공용 시계 잠금을 사용한다.
- 주방에서는 주문 음식과 조리 조건을, 배달에서는 호출·전달·결제 조건을 함께 읽는다. 포장 화면의 배달지 메모와 봉투 해체는 [포장대 연결](Packing-Integration.md)을 참조한다.

## 2026-11-15 발표용 주문창 배치 개선

- 튜토리얼과 Stage1의 주방·조립 요청사항은 학교의 상단 요약 배치를 재사용한다. 음식/버거별 전체 재료/배달 조건을 구분하고 재료는 조립대 왼쪽부터 표시한다. 이름과 실제 수량은 한 줄에 묶는다.
- 조립 중에는 상단 도구막대 아래, 재료 통 위에 주문창을 배치한다. 도구막대가 바뀐 같은 프레임에 주문창 위치도 갱신하고 겹치는 중복 입력 안내만 접는다. 마우스/F 조립 입력, 주문·봉투·판정·시간·재화는 변경하지 않는다.
- 학교의 서툰 한국어 원문/기본 레시피 도움말은 유지한다. 문 앞 응대와 포장은 해당 화면의 공간에 맞춘 기존 읽기 배치를 사용한다.
- Test와 stage2는 별도 작업 트리에서 수정한다. Test의 Stage3 주문·레이어 순서·배달 단서/연출 코드는 유지한다. 새 공유 API나 상태 변경 경로는 없다.


## 2026-11-15 Test: 세 주문 모두 정확해야 클리어

이 절이 이전의 ‘세 건 정산이면 클리어’ 규칙보다 우선한다. Stage1·2·3은 세 건을 처리하면 마감하며 **세 건 모두 정확할 때만** 통과한다. 음식·수량·주소·배달 요청·현금 결제 오류 중 하나라도 있으면 실패 결과와 재도전을 표시하고 성공 엔딩·클리어 기록·다음 단계 해금을 실행하지 않는다. 정산한 금액과 기존 재도전의 지갑 보존 규칙은 유지한다. 튜토리얼의 재시도 규칙과 주문 수 목표가 없는 수익·정확도 규칙은 그대로다.

- `Session.CompletedOrders`는 처리한 수, `AccurateOrders`는 정확히 성공한 수다. UI는 두 수를 구분해 읽으며 직접 판정하지 않는다. `ChapterResult.CompletedOrderTarget`은 결과 확정 당시의 처리 목표(건)다. 기존 `TryFinishEarly`/`TryClearStage1·2·3`의 true는 **마감 수락**이고, 통과 여부는 반드시 `LastResult.Passed`로 읽는다.
- `GameFlowController.IsStageClearPending`은 성공 때만 true다. 실패에는 기존 공통 실패 화면·재도전을 사용한다. 실제 정산·중복 차단·마감 이벤트는 A가 담당하며 화면은 시간·재화를 다시 변경하지 않는다.
- 학교의 `Stage2ResultPresentationPending`은 세 번째 봉투가 정산된 뒤 학생 반응·문 닫힘이 남아 있을 때 성공/오배달 실패 모두 true다. B는 기존 `SetStage2DeliveryPresentation(owner, token, false)`로 연출 완료/중단을 해제한다. Changed는 OnEnable 구독·OnDisable 해제하며 새 화면은 현재 프로퍼티를 읽는다. 이 동안 배달 시계와 게임 입력은 종료하고 표시 애니메이션만 진행한다. 발각·일반 시간 초과는 보류하지 않는다.
- 성공 수/처리 수와 ‘3건 모두 성공’ 목표 문구를 기존 HUD·결과·학교/주택가 안내에 반영한다. 실패 화면은 성공 건수와 처리 건수를 보여주며, 더 이상 사용하지 않는 수익 목표가 실패 원인인 것처럼 표시하지 않는다.
- 격리 Unity 프로젝트에서 관련 자동화 테스트 30개가 최신 결과 기준 통과했다. 세 단계의 정상 클리어·엔딩, 마지막 버거 재료 오류 후 실패·재도전, 학교의 마지막 현금 오류 반응, 시간 초과·발각과 주택가 연습 저장 분리를 포함한다. 핵심 판정 테스트는 오류 종류 6개 × 주문 위치 3곳 × 스테이지 3개(54개 조합)를 검사한다. 전체 테스트 실행은 아니며 결과 집계는 `UserSettings/TestStage2Merge/accuracy-final-results.json`에 남긴다.

## 2026-11-15 Test 튜토리얼 주문 카드 회귀 수정

- 튜토리얼도 내부 `StageNumber`가 1이므로 `Stage1HUD.SyncDestinationOrders`의 아파트 전용 표시 조건은 `!run.IsTutorial`일 때만 적용한다. 현관에서 주문 카드가 매 프레임 닫히던 문제를 수정했으며, 기존 `TutorialRequestsRead` 기록과 배달 재시도 흐름을 유지한다. 시간·정산·클리어 규칙과 공개 API는 변경하지 않는다.
- 현관 회귀 검사는 도둑의 승리 후 정체 공개·가방 회수 연출이 끝난 다음 입력한다. 일반/연습의 오른쪽 세 집을 실제 봉투로 배달하고, 세 번째 정산 뒤에는 이 브랜치의 클리어 확인을 검증한다. 문 배치 검사는 고정 주소의 최신 레시피를 사용하고 실제 회차의 무작위 추첨은 변경하지 않는다.
- 주택가의 좁은 화면에서는 기존 주문 카드 배율을 주민 얼굴과 겹치지 않도록 제한한다. 같은 현관의 깜빡임에는 배율을 키웠다 줄이지 않는다. 1인칭 현관을 연 동안 바깥 도둑 원화만 숨기고 실제 퇴장 시간·이동은 계속한다. 원본 에셋과 조우/정산 규칙은 보존한다.
- 격리 Unity 프로젝트에서 튜토리얼·Stage1~3 진행 흐름의 점검 대상 44개가 최신 결과 기준 모두 통과했다. 실제 조리·포장, 배달 실패/재시도, 학교 결제·발각, 주택가 일반/연습과 다섯 현관, 세 건 클리어·엔딩을 포함한다. 저장소 전체 테스트를 실행했다는 뜻은 아니다. 로컬 결과는 `UserSettings/TestFullReview/final-Test-results.json`과 `UserSettings/TestStage2Merge/remaining-*.xml`에 남긴다.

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
## 2026-11-12 학교 상호작용 중 순찰 유지

- 최신 사용자 선택이 아래 ‘배달·결제 중 순찰 정지’를 대체한다. `SchoolDeliveryController`는 모달이 열렸다는 이유로 순찰을 정지하지 않는다. 후속 요청으로 속도는 원래 값인 1.4 단위/초로 되돌렸으며 방향 추첨도 계속된다. 명시적 일시정지·로딩·단계 종료/성공 엔딩 예약은 기존 A 잠금으로 정지한다.
- 발각은 **복도에 있을 때만** 적용한다. 복도의 F 행동 선택, 문 앞 배달 방법/봉투 선택, 자동 연출이 끝난 결과 확인 중에도 기존 경계를 판정한다. 이때 기존 접근 경고를 숨기지 않는다.
- `Stage1DeliveryController.ProtectsFromSchoolDetection`은 학생 등장, 학생을 만나는 1인칭 화면(응대·봉투 선택·현금 계산 포함), 자동 전달 연출에서만 true다. 표시 담당이 상태를 읽는 속성이며 별도 이벤트 구독 없이 매 프레임 현재 값을 조회한다. 창을 닫아 복도로 돌아오면 보호가 끝난다. 숨기 수락/은신 보호는 별도로 유지한다.
- 보호는 순찰/시계를 멈추지 않는다. 발각 요청은 기존 `ReportSchoolDetection`을 거치며 실패 이후 확인/현금 버튼은 추가 정산하지 않는다. 이미 확정된 주문 보상은 기존 실패 정책대로 보존한다. 목표 달성으로 성공 엔딩을 예약한 뒤의 마지막 학생 반응은 다시 실패로 바꾸지 않는다.
- 검증: 격리 Unity에서 관련 10개 테스트 통과. 복도 봉투 선택 중 발각·경고, 학생 등장/현금 계산 중 이동과 보호, 문 앞 전달 연출 보호와 결과 확인 시 보호 해제, 일시정지, 발각/마감 뒤 늦은 정산 차단, 은신 및 마지막 현금 배달 엔딩을 확인했다. 무음 실행 결과는 `UserSettings/Stage2ExperienceReview/interaction-patrol1.xml`이다.

## 2026-11-12 학교 학생 직접 전달 · 현금 결제

- 최신 사용자 요청이 아래 ‘문 앞 놓기만 사용’ 기록을 대체한다. 학교의 세 주문에는 조용히 놓기 / 노크 후 놓기 / 노크 후 학생에게 직접 전달을 하나씩 배치한다. 직접 전달 주문은 생성 시 선결제 또는 현금 결제로 지정한다. 벨은 생성/입력하지 않는다. 음식 조합·일반 문장 2건/서툰 한국어 1건 정책은 유지한다.
- `DeliveryOrder.payment`는 기본값 `Prepaid`이며 기존 Tutorial/Stage1 에셋은 그대로 선결제다. 현금의 `cashReceived`는 생성 시 **10,000~50,000원(양끝 포함), 1,000원 단위**로 확정하고 조회/취소/주방 왕복에 재추첨하지 않는다. 주문 금액/기본 보상은 기존 10,000원이다.
- 학교 `SelectSchoolMethod(3)`은 실제 노크를 기록한 뒤 기존 `SchoolDeliveryArt`의 세 학생과 공용 1인칭 문 열기/수령/반응/문 닫기를 재사용한다. 1/2는 종전처럼 최종 놓기 전까지 계획만 바꾼다. 학생을 실제 부른 이력은 취소로 삭제하지 않는다.
- 학생 앞에서 `ChooseSchoolPayment(false/true)`로 바로 건네주기/현금 결제를 고른다. 주문과 다른 결제 방식은 안내 후 무변경이다. 현금은 봉투 선택 뒤 `AddSchoolChange(1000/5000/10000)`으로 조합하고 0으로 초기화한다. 취소·봉투 재선택은 소비/정산하지 않는다.
- `TryDeliverAccepted(..., changeGiven)`의 마지막 인자는 현금 직접 전달에서만 필수인 거스름돈(원)이다. 미입력/음수/천원 단위 아님/50,000원 초과/선결제에 현금 입력은 거부한다. 과소·과다 지급 모두 `PaymentPenaltyPercent=30`, `PaymentReasons`로 오류를 확정한다. 화면은 정답을 미리 표시하지 않으며 확정 결과에 정답/전달액을 표시한다.
- `Stage1Run.Settle`은 `CASH_CHANGE` 30%를 기존 `DELIVERY_REQUEST`와 함께 A에 넘긴다. A의 **위반 중 최대 감액률** 정책을 유지하며 금액 차이를 `ChangeLoss`로 다시 차감하지 않는다. 다른 오류가 없으면 7,000원이다. 문 앞에 잘못 놓은 현금 주문은 기존 직접 전달 방식 위반으로 판정한다.
- 학교 결제·학생 등장·일반 전달 반응 중 시간과 순찰은 계속된다. 발각 보호는 위 최신 ‘복도에서만 발각’ 정책을 따른다. ESC 일시정지는 기존 정책을 따른다. 시간 종료/이전 토큰/중복 클릭은 늦은 정산을 수락하지 않는다. 새 UI는 B 표시 코드 `SchoolPaymentView`에 있고 A는 Canvas/버튼/에셋을 만들지 않는다.
- 마지막 학생 전달로 목표를 달성한 경우 `SetStage2DeliveryPresentation(owner, runId, true)`를 봉투 소비 직후와 `PublishStage1Settlement` 사이에 호출한다. 성공 예약·게임 입력/영업 시계 잠금은 즉시 적용하되 수령 연출의 scaled 시간만 진행한다. 문 닫힘 완료/중단/OnDisable에서 같은 소유자·토큰으로 false를 호출한다. 엔딩 프론트는 `GameplayLoadingBridge.CanPlayStage2Ending`이 true가 된 뒤 시작하며, 결과/재화는 다시 쓰지 않는다. Changed는 활성화 시 구독/비활성화 시 해제하고 새 화면은 현재 보류 상태를 읽는다.
- 검증: 관련 고유 36개 항목의 최신 결과가 통과했다(학교 29개, 기존 Stage1 시계/정산 5개, 학교 엔딩 스킵 1개, 튜토리얼 흐름 1개). 현금 범위 41종, 정상/과소/과다 거스름돈, 무효 입력/중복 소비 방지, 취소 후 재진입, 결제 중 마감, 세 학생 등장·수령·감정, 마지막 반응 후 자동 엔딩을 포함한다. 격리 프로젝트에서 무음으로 실행했으며 로컬 결과는 `UserSettings/Stage2ExperienceReview/cash-summary.json`이다.

## 2026-11-12 Stage2 주문 읽기·포장·배달 경험 수정

- 후속 수정: 숨기 수락 후 문을 열고 들어가는 연출 중에도 순찰 이동·방향 추첨이 계속된다. `transitioning`은 입력/은신 보호에만 사용하며 순찰 정지 조건에서 제외한다. 경계 밖에서 수락된 숨기 보호, ESC 일시정지, 실제 배달 모달의 순찰 정지 정책은 유지한다.
- 사용자 확정: 학교 주문은 배달지와 원문 중심으로 표시한다. 주방·조립·포장·현관 주문창의 음식/재료/행동 정답 요약을 제거한다. 공통 기본 레시피 도움말과 실제 봉투 내용은 유지한다. 튜토리얼/Stage1 주문 표시는 유지한다.
- 학교 오프닝 뒤 `SchoolCookingBriefing`, 학교 첫 도착 때 기존 도착 안내를 각각 확인한다. 각 안내가 `GameplayLoadingBridge.Begin/End`로 자기 토큰만 관리한다. `Stage1Run.SchoolCookingBriefingSeen`/`SchoolBriefingSeen`은 회차별 기록으로, 주방 왕복 시 보존하고 재도전 때 초기화한다. 설명은 시간/재화를 직접 수정하지 않는다.
- 포장 화면의 `Stage1OrderBoard`는 조회용 `ViewedOrderIndex`를 공유한다. `PackingController.SelectBagNote(0 또는 101~105)`는 열린 포장창에서 다음 봉투의 수동 메모를 고른다. `Stage1Run.SetBagNote/ReadBagNote`는 실제 봉투 ID를 사용하고 씬 왕복에 보존, 새 회차에 삭제한다. 메모는 음식 정답이나 정산 대상에 영향을 주지 않는다.
- 학교의 배달 방법과 봉투 선택은 한 화면이다. `SelectSchoolMethod(1=노크 후 놓기, 2=조용히 놓기)`는 선택만 바꾸며 호출 이력을 기록하지 않는다. `OpenConfirmation/Confirm`에서 유효한 방법·봉투·현재 회차/시간을 검사한 뒤 `TryDeliverAccepted`가 기존 A 정산 수락과 봉투 소비를 한 번 처리한다. 노크음은 이때만 난다. 취소한 노크 선택은 감액하지 않는다. Tutorial/Stage1의 실제 노크/벨 호출 이력은 유지한다.
- 학교의 F 행동 선택에서는 시간/순찰/발각이 계속되고, 배달 선택부터는 선생님만 멈춘다. 은신 중에는 시간과 순찰이 계속된다. 바닥의 빨간 선/화살표는 기존 정확한 감지 길이를 표시하며 모델 범위를 바꾸지 않는다. 문짝/캐릭터 사본의 숨기 연출도 실제 좌표를 바꾸지 않는다.
- 확정 정산 UI는 받은 금액·감액·사유를 먼저 표시한다. 공통 실패 화면은 `GameplayLoadingBridge.StageResult`(진행 중 null)와 `StageTimeExpired`를 매 프레임 읽어 확정 수익·목표·부족액과 사유를 표시한다. 구독/해제 없이 새 화면에서도 읽을 수 있으며 재정산하지 않는다.
- 180초·목표 30,000원·주문당 10,000원·감자튀김 1개·기존 감액률은 유지한다. 보너스/팁/목표 하향은 추가하지 않는다.
- 검증: 격리 Unity 프로젝트에서 `Stage2SchoolTests` 15개, `Stage2OpeningTests.DirectEntrySkipAndReentryRestoreState`, `AudioUiReviewTests.Room105WithoutLettuceUsesItsDisplayedRecipeAndSettlesWithoutDiscount`, `TutorialRefreshTests.BriefingGatesClockAndDeliveryShowsAutomaticRequestsAndBagChanges`를 통과했다. 최종 UI 변경 관련 항목을 다시 실행했고 1280×720/960×540 캡처로 배치도 확인했다. 로컬 상세 기록은 `UserSettings/Stage2ExperienceReview/summary.json`이다.

## 2026-11-11 학교 배달 시계·복도·주문·순찰 수정

- 최신 사용자 요청이 아래 학교 초기 규칙보다 우선한다. 학교에서는 배달 방법/봉투 선택/전달 확인/전달 연출/결과 확인 중에도 영업 시간이 흐른다. `Stage1DeliveryController`는 학교일 때 자신의 시계 보류를 해제한다. Stage1/튜토리얼 정책은 유지한다.
- 실제 배달 모달 동안 선생님은 계속 정지한다. 시간 진행과 순찰 정지는 별개다. 첫 도착 안내·ESC 일시정지·씬 로딩·오프닝/엔딩의 기존 A 잠금은 유지한다. 시간 종료가 먼저면 A가 실패를 확정하고 뒤늦은 확인은 정산하지 않는다.
- 학교 주문의 감자튀김은 항상 1개다. 음료 총 1~2개/종류 혼합과 일반 문장 2건·서툰 한국어 1건, 버거/배달 요청 다양성은 보존한다. 원문·수량 표시는 확정된 주문을 읽으므로 프론트가 별도 수량을 바꾸지 않는다.
- 사용자 후속 답변으로 복도 폭 44·교실 간격 7.5·양끝 여유 공간 확장과 4~7초마다 좌/우를 추첨하는 방식을 승인했다. 순찰 경계는 확장 복도에 맞춘 -21~21이며 같은 방향 추첨 시 계속 걷고 벽에서는 안쪽으로 돌아선다. 원화의 문/게시판 크기는 유지한다.
- `SchoolPatrol`은 진행 시간만 추첨 시계에 반영하고 정지 중에는 난수/남은 간격을 보존한다. `Stage1Run.SchoolPatrol`을 왕복 때 재사용하고 재도전 때만 새 인스턴스를 만든다. 화면은 순찰·감지 결과로 기존 `ReportSchoolDetection(runId)`를 요청하며 A의 시간·재화를 직접 변경하지 않는다.

## 2026-11-11 stage_op_ed → stage2 병합

- 사용자 선택에 따라 **자동 엔딩**과 `stage_op_ed`의 새 선택 지도 원화를 사용한다. 아래 과거 기록보다 이 절이 우선한다. 2번 학교/3번 주택가와 학교의 주문·은신·발각 실패 규칙은 유지한다.
- `TrySelectStage(2)` → `StartStage2Opening()` → 학교 설정이 있는 `Stage2_Start` → `Kitchen` 순서다. 준비 씬 직접 Play도 같은 오프닝을 사용한다. `Stage1_Start`의 아파트 주문 설정으로 학교 Run을 대체하지 않는다.
- 학교는 180초, 목표 30,000원, 주문당 10,000원이다. 오프닝 동안 입력/시계/조리를 잠그고, `Stage2OpeningCompleting`에서 B가 학교 주문 3건을 한 번만 준비한다. B는 준비 시 구독하고 파괴 때 해제하며, 재연결 화면은 현재 Batch를 읽는다.
- 정산이 봉투 소비까지 확정된 뒤 `PublishStage1Settlement()`를 한 번 호출한다. Stage1은 3건 이상과 목표 수익, Stage2는 현재 목표 수익·정확도 충족 시 해당 엔딩을 예약한다. 수동 클리어 버튼은 숨긴다. 학교에서 감액 없이 3건을 완료하면 30,000원으로 엔딩이 시작한다.
- 프론트/B는 `IsEndingPending` 동안 입력/다음 묶음/학교 선택·은신 표시를 정리한다. `Changed`를 OnEnable에서 구독하고 OnDisable에서 해제하며, 새 화면은 현재 플래그를 즉시 읽는다. A가 시계를 잠그므로 프론트는 시간·재화를 추가 변경하지 않는다.
- 엔딩 완료/스킵은 시작 시 저장한 RunId로 `CompleteStage1Ending` 또는 `CompleteStage2Ending`을 요청한다. 이전 토큰/중복 완료는 false다. 성공 결과·클리어 저장·해금·`ChapterEnded`는 완료 후 한 번만 처리하고, 추가 보상은 지급하지 않는다. 발각 실패는 엔딩을 거치지 않고 기존 재도전 화면으로 간다.
- Windows에서 충돌하는 `Sprites/Stage2`와 `Sprites/stage2`는 `Sprites/Stage2/SchoolV1`과 `Sprites/Stage2/Cinematics`로 분리했다. 두 브랜치 원화와 GUID를 보존하고 에디터 재연결 경로도 수정했다.
- 최신 병합 검증 기록은 [StageOpEd-Merge.md](StageOpEd-Merge.md)를 따른다.

## 2026-11-10 Stage2 학교 연결

- 최신 플레이 피드백: F의 배달/숨기 선택창에서는 시계·순찰·감지를 멈추지 않는다. 실제 배달 모달 진입 후 순찰 정지, 봉투 선택/확인 시계 정지는 기존 배달 Controller의 소유 토큰을 유지한다. 숨기면 3인칭 복도 화면에서 시간/순찰이 계속 흐른다.
- 학교 도착 안내는 `GameplayLoadingBridge.Begin/End`로 소유한 잠금만 해제한다. `Stage1Run.SchoolBriefingSeen`은 회차별 표시 기록이며 재도전 시 초기화, 주방 왕복 시 보존한다. UI가 남은 시간을 직접 쓰지 않는다.
- 학교 주문은 일반 문장 2건/서툰 한국어 1건, 기본·추가·제외 버거, 음료 1개·동종 2개·혼합 2개를 섞는다. 벨/직접 전달은 생성하지 않는다. 노크 후 문 앞/노크 없이 문 앞 두 조건은 기존 호출 이력·음식 판정·단일 정산을 사용한다. 내부 101~105 ID는 유지하고 표시만 1학년 1~5반이다.

- [학교 확정 규칙·연결·에셋](Stage2-School.md). `StartStage2Session(target)`은 2번/180초를 준비한다. `Stage1Mode`는 기존 호출 호환을 유지한 본편 공유 연결 플래그이며, 실제 단계는 `Session.ChapterNumber`로 읽는다.
- 프론트/B의 실제 경계 진입은 `ReportSchoolDetection(runId)`로 요청한다. 현재 2번 회차만 수락하며 정지/로딩/종료/다른 회차는 false다. A가 전체 실패와 `FailureReason`을 확정하므로 프론트에서 재화·시간·주문을 중복 변경하지 않는다.
- 결과 화면은 OnEnable에서 `ChapterEnded`/`Changed`를 구독하고 OnDisable에서 해제한다. 새 화면은 `Session.LastResult`를 즉시 읽고, `FailureReason`이 있으면 표시한다. 수익 목표를 이미 채워도 발각은 실패다.
- 기존 공통 실패 화면은 `GameplayLoadingBridge.StageFailureReason`으로 현재 확정 사유를 읽는다. 발각이면 “선생님에게 들켰어요!”를 표시하고 일반 실패에는 추가 문구를 표시하지 않는다. 처음부터/이어하기와 재도전·스테이지 선택 버튼은 기존 stage2 동작을 보존한다.
- 재도전은 기존 `RetryStage1` 호환 경로로 현재 2번을 재준비한다. 보유금/구매를 보존하고 시도별 수익·주문·시간을 초기화한다. B는 새 토큰에서 주문·봉투·순찰을 새로 준비한다.
- 숨기와 행동 선택은 영업 시계 정지를 요청하지 않는다. 기존 배달 모달의 시간 정책은 유지한다.
- 2번 성공만 2번 클리어를 기록한다. 튜토리얼/Stage1 완료와 구분하며 기존 실제 플레이 저장값은 초기화하지 않는다.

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
- 기존 성공 판정을 기록한다. 튜토리얼은 반응 확인 후 완료 요청이 수락됐을 때, 본편은 `CompleteStage1Ending` 성공 또는 시간 종료의 `LastResult.Passed`일 때 기록한다. 기록을 먼저 갱신하고 결과/상태 이벤트를 발행하므로 새 선택 화면도 현재 값을 즉시 표시한다. 목표 미달·실패로 새 클리어를 기록하지 않는다. 시간·수익 목표는 기존 값을 사용한다. 본편 자동 클리어 조건은 아래 2026-11-11 엔딩 연결을 따른다.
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
- 세 건 이상 정산·목표 달성 시 `PublishStage1Settlement`가 `TryClearStage1`로 엔딩을 자동 예약하고, 연출 완료는 `CompleteStage1Ending`으로 요청한다. 실패한 같은 스테이지 재도전은 `RetryStage1`이다. 재도전은 이미 번 보유금을 유지하고 해당 시도의 수익/완료 건수만 초기화한다. 회차 토큰을 바꿔 이전 콜백을 거부한다.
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
- `shopItems`에는 강화 장비 네 종류와 자동 조리 기계 두 종류가 등록되어 있다.
- `price`는 첫 강화 또는 설치 비용(원)이다. `upgradePrices`는 2단계부터 순서대로 매기는 개별 강화 비용이며, 비워 둔 상품은 매번 `price`를 적용한다.
- 표시와 구매는 `item.GetNextPrice(Session.GetPurchaseLevel(item.id))`로 다음 가격을 조회한다. 최고 단계나 설정 오류에서는 null을 반환한다. 구매 상태는 새 게임·재도전·앱 재실행에도 유지된다.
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
- 대사는 튜토리얼의 `Assets/Sprites/Tutorial/Opening/SpeechBubble.png`과 같은 분할 영역/위치/크기 및 기존 `Cafe24Ssurround-v2.0` 글꼴로 표시한다. 기존 `DeliveryReadableStyle.DisplayText`의 말줄임표 처리도 유지한다. 새 아틀라스의 글씨 있는 말풍선은 사용하지 않으며 배너에는 원본 글씨만 표시한다. 도장에는 기존 `21-knock-tap`, 결심에는 기존 `06-burger-ready` 음원을 선택 연결했다. 참조를 제거해도 연출은 끝까지 재생한다.
- `Stage1HUD`는 실제 0번/1번에서 같은 중앙 5자리 픽셀 타이머, 왼쪽 위 작은 주문 요청사항 버튼, 공용 프레임/글꼴/빨간 X의 주문창을 사용한다. 1번에서 별도 재화·시간·스테이지 패널은 표시하지 않는다. 0번은 종전 경과 시간, 1번은 종전 **180초 제한의 남은 시간**을 같은 형식으로 표시하며 시간 규칙은 변경하지 않는다. 배달 버튼과 주문 도착 안내는 유지한다. 클리어 버튼은 2026-11-11 자동 엔딩 연결로 숨기고 클릭 연결을 제거했다.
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
- 실제 성공만 A가 기록한다. 튜토리얼은 기존 성공 반응 확인 후 `CompleteTutorialStage`가 수락될 때, 본편은 `CompleteStage1Ending`의 성공 결과 또는 제한 시간 종료의 Passed 결과일 때 기록한다. 실패/목표 미달/단순 선택/재시작은 기록하지 않는다. 기록은 PlayerPrefs의 `CookAndRun.ClearedStages` 비트 마스크로 저장하며 새 게임/선택 화면 왕복/앱 재실행에 유지한다. 2~5번은 여전히 내용 없는 준비 씬이며 임의로 클리어 처리하지 않는다. 선택 해금은 아래 2026-11-09의 순차 규칙을 따른다.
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
- 조립 중 주문서는 R 키나 X 버튼으로 접는다. ESC는 열려 있는 주문서와 관계없이 조립 화면을 닫으며 주문서의 표시 상태를 유지한다. 햄버거 상세가 열려 있으면 기존대로 상세에서 먼저 ESC를 처리한다.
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

## 튜토리얼 설명 순서·조리 학습·안내 배치
- 최신 흐름은 **스토리 종료 → Cook & Run! 좌우 안내(왼쪽 연습 소개, 오른쪽 규칙·타이머 도식) → Let's Cook and Run! → 주문 확인 → 이동/달리기 → 조리**다. 이전 절의 “달리기 뒤 규칙 설명” 배치는 대체한다. 튜토리얼 자체에는 시간·금액 제한을 추가하지 않는다.
- 소개의 단일 시작 버튼에서 `GameFlowController.ConfirmTutorialRules()`가 `TutorialGuide.RulesExplained`를 기록한 뒤 `ConfirmTutorialBriefing()`을 요청한다. 새 회차 Reset은 두 확인을 초기화한다. 정상 흐름의 달리기 완료는 곧바로 CookPatty로 진행한다. 종전 StageRules 값은 확인하지 않은 회차의 호환 경로로 유지한다.
- 첫 주문을 펼치면 화살표와 외곽선이 변경 재료 내역을 가리킨다. 설명창의 `스페이스바 · 다음으로` 안내에 따라 사이드·음료, 닫기 순으로 넘긴 뒤 R 키나 X 버튼으로 주문서를 접는다.
- 이동/달리기 눌림 키는 원본 아틀라스 UV에서 밝은 키 면만 주황색으로 바꾼다. 별도 강조 이미지나 크기 변경 없이 원본 외곽선·글자·알파·가로세로 비율을 유지한다.
- `TutorialCookingLesson`은 패티 첫 과열/재조리와 감자튀김 재조리에서 조리 중/완성/탐 이미지와 게이지를 설명한다. 표기 시간(초)은 실제 `GrillSystem`/`FryerSystem` 설정을 읽는다.
- 패티 보관 뒤 `FryFries`에서 실제 바구니 투입을 `friesStarted`로 관측하면 `TakeDrink`로 넘어간다. 주문한 음료가 보관함에 들어오기 전까지 첫 바구니는 완성 상태에서 대기한다. `drinks`에 주문 음료 수량이 들어오면 `ReturnToFryer`로 진행하고 조리 시간 소유자가 바구니를 태운다. 안내는 바구니에 접근해 탄 대사를 넘긴 뒤 `atFryer`와 `friesBurnt`를 `ObserveTutorialGuide`에 전달해 `RetryFries`로 진행한다. 탄 바구니 폐기, 새 감자 투입, 완성 회수는 기존 F 상호작용을 사용하며 `fries`에 실제 회수 수량이 들어오면 `AssembleBurger`로 진행한다.
- 오프닝 애니메이션을 건너뛰려면 스페이스바를 1.5초간 누른다. 조리 연습의 S 입력은 `ConfirmTutorialCookingLesson(bool fries)`로 요청한다. 패티 단계의 조리 카드와 튀김 재시도 조리 카드에서 한 번 수락하며, 첫 튀김·음료 단계·로딩·정지·중복은 false다. 자연 완성 또는 단계 이탈 시 설명을 닫는다.
- B의 기존 조리 시간 소유자는 Cooking 슬롯 Tick 전에 `ConsumeTutorialCookingSkip(bool fries)`를 호출한다. true일 때 해당 슬롯을 완성 시점까지 한 번만 진행하고 false면 정상 deltaTime을 사용한다. 읽기 플래그는 스킵 요청 기록일 뿐 지속적인 자동 완성 조건이 아니다. F 회수/음식 지급/탄 음식 폐기 및 본편 시간 설정은 유지한다.
- 셰프 대사는 화면 하단에 표시한다. 주방에서 `Stage1HUD.ReadingChefDialogue`가 참이면 이동·주문서·조립 입력을 보류한다. 조립대에서는 실제 주문 순서에 맞춰 추가 치즈를 올릴 때와 양파 차례를 건너뛸 때 한 번씩 대사를 표시한다. 다음으로 버튼이나 스페이스바를 눌러 대사를 닫으면 조작 설명이 표시된다. 다음 입력을 기다리는 설명창의 오른쪽 아래에는 작은 `스페이스바 · 다음으로` 문구가 깜빡인다.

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
- 튜토리얼 주방 오프닝 종료 시 KitchenOpening이 ConfirmTutorialRules()와 ConfirmTutorialBriefing()을 순서대로 호출한다. 첫 주문은 E/왼쪽 위 버튼으로 열고 재료와 사이드 대사는 Space, 닫기는 E/X로 진행한다.
- 첫 철판의 첫 패티는 조작 가능한 게임 시간 1초에 바로 탄다. 탄 상태의 대사에서 Space를 누르면 프론트가 GameFlowController.ConfirmTutorialBurn()을 호출한다. B는 TutorialBurnExplained를 읽어 F 폐기를 허용하고, 다음 F부터 일반 조리 시간을 사용한다. 이미지 설명창에서 새 패티가 조리 중일 때만 Space 스킵을 요청한다. 폐기·회수는 철판이 처리하며 프론트에서 음식을 추가하거나 시간을 변경하지 않는다.
- 검증은 `Documentation/TutorialFreeCookingValidation`의 고유 6개 통과 결과와 최신 캡처를 따른다. 조리 중 입력 허용/이동 물리/시간 증가, Space 단발 소비, 자연 완성과 재조리 대기, 실제 일시정지, 버튼 중복 제거를 확인했다. 이전 잠금 기반 조리 설명 검증 기록은 대체된다.


## 2026-11-09 튜토리얼 이후 지도 소개·순차 해금·영구 재화

- 사용자 확인에 따라 소개 문구뿐 아니라 실제 순차 해금과 재화 저장을 연결했다. 0번은 항상 선택 가능하며, 1~5번은 바로 앞 단계 클리어 시 열린다. 이미 클리어한 단계는 재도전할 수 있다. 기존 저장에 중간 단계 클리어가 있으면 해당 단계와 그 다음 단계의 접근을 보존한다. 새로운 목표금액이나 2~5번의 미구현 게임 내용은 확정하지 않는다.
- `IsStageUnlocked(int stageNumber)`는 0~5의 선택 가능 여부를 읽고 범위 오류면 false다. 프론트는 `StageClearsChanged`를 OnEnable에 구독, OnDisable에 해제하고 구독 직후 현재 값을 읽는다. 실제 선택은 `TrySelectStage`에 요청하며 잠금 상태/소개 대기/씬 전환 중이면 false다. 버튼 표시만으로 접근을 통제하지 않는다. Assembly-CSharp 프론트는 기존 동명 컨트롤러 충돌을 피하도록 `GameplayLoadingBridge`를 이용한다.
- `CompleteTutorialStage`가 성공을 수락하면 `StageIntroductionPending`을 설정한다. `Stage_Select`에서 프론트 `StageSelectionIntroduction`이 기존 지도를 오른쪽 끝까지 3.2초, 0.5초 정지, 왼쪽 복귀 2.6초로 보여 준다. 안내는 스테이지 1~5 선택, 재도전과 재화, 계속하기 뒤 오른쪽 위 상점 버튼 둘러보기 순서로 진행한다. 일반 선택 화면 재방문에는 소개를 예약하지 않는다. 튜토리얼을 다시 성공하면 소개도 다시 나온다.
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
- 스테이지 3 제목은 오프닝에서만 표시한다. 규칙 안내, 같은 회차의 주방 복귀, 오프닝을 생략하는 재도전에서는 공용 HUD가 제목을 다시 띄우지 않는다. `Stage3DeliveryTests.cs`에서 주방 타이머와 이 동작을 검사한다.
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

## 2026-11-11 — 1번 자동 클리어와 주방 엔딩

- B는 기존처럼 봉투 소비/배달 결과 확정 뒤 `PublishStage1Settlement()`를 호출한다. A가 **완료 주문 3건 이상 + 현재 챕터 수익 목표 이상**이면 즉시 `IsStage1EndingPending=true`로 예약한다. 첫 세 주문으로 달성하면 네 번째 주문은 생성하지 않는다. 세 건 후 금액 미달이면 기존 추가 주문/제한 시간 흐름을 유지한다. 현재 기본 목표 20,000원·건당 8,000원은 기존 조정값을 재사용하며 새 기획 확정값이 아니다.
- `TryClearStage1()`는 이제 버튼용 최종 정산이 아니라 엔딩 예약 요청이다. 예약 이후 `CanAcceptActions=false`, `IsClockSuspended=true`, `Time.timeScale=0`이다. 조리/포장 브리지도 잠긴다. `Session` 값은 읽기 전용으로 사용하고 프론트에서 재화/시간을 추가 변경하지 않는다.
- 프론트는 `Changed`를 OnEnable에서 구독하고 OnDisable에서 해제하며 구독 직후 `IsStage1EndingPending`을 읽는다. 현재 자동 설치되는 `Stage1Ending`은 브리지 상태를 매 프레임 조회하므로 이벤트 구독이 필요 없다.
- 실행 경로: `TryDeliverAccepted` → `Stage1Run.Settle` → `PublishStage1Settlement` → `TryClearStage1` → `Stage1Ending` → `ReturnToStage1EndingKitchen(runId)` → 기존 Kitchen → `CompleteStage1Ending(runId)` → 기존 결과창/진행 저장/2번 해금. 연출 종료까지 `Session.State`는 Playing이지만 입력과 시계는 잠긴다. 결과 화면은 엔딩 중 열지 않는다.
- A의 `ReturnToStage1EndingKitchen`은 현재 회차의 예약 중에만 복귀를 허용한다. 공통 `SceneTransition`은 이 경우 오토바이 표시 없이 로딩만 수행하고 엔딩 자체 페이드를 사용한다.
- 엔딩 완료/Space 스킵은 같은 `CompleteStage1Ending`으로 합류한다. 이전 회차/중복은 false이며 클리어 기록과 `ChapterEnded`는 한 번만 적용한다. 주문 보상은 이미 정산됐으므로 다시 지급하지 않는다. 일반 성공 결과창의 다음 화면 버튼 흐름은 유지한다.
- 표시/에셋 담당은 `Assets/Resources/Stage1EndingSettings.asset`에서 12개 캐릭터 Sprite, 휴대폰 두 상태, 알림음, 초 단위 시간, 카메라 여백, 균일 배율, 위치 오프셋, Space 스킵을 조정한다. 씬에 추가 연결할 항목은 없다. 제공 PNG 원본은 수정하지 않고 `.meta`만 분할한다.
- 상세 에셋 좌표·검증 범위: [Stage1-Ending.md](Stage1-Ending.md). 자동화 검증은 `Assets/Tests/BackendA/Editor/Stage1EndingTests.cs`를 사용하며 테스트 화면은 추가하지 않는다.

## 2스테이지 기상 오프닝 (2026-11-11)

선택 버튼은 기존 `TrySelectStage(2)`만 호출한다. 직접 `Stage2_Start` 진입은 `Stage1Entry`가 `GameFlowController.StartStage2Opening()`으로 A에 요청한다. A는 챕터 2를 새 회차로 준비하고 학교 Run/HUD 준비 씬을 통해 주방으로 연결한다. 학교 전용 주문·보상·은신 규칙은 이 문서 상단과 `Stage2-School.md`를 따른다.

프론트는 `IsStage2OpeningPending / Stage2OpeningToken`을 읽고 종료·스킵 시 `CompleteStage2Opening(token)`을 한 번 요청한다. 오래된 토큰/중복/로딩 중 완료는 false다. 입력·시계·재화는 직접 변경하지 않는다. `Session`은 표시/판정 읽기 용도다. 새 화면은 현재 예약 여부를 즉시 읽으며 정적 조회는 구독이 필요 없다.

B는 Run 준비 시 `Stage2OpeningCompleting`에 구독하고 OnDestroy에서 해제한다. 이벤트 수락 때 아직 빈 묶음인 경우에만 첫 학교 주문 묶음을 준비한다. 화면 재진입은 현재 Batch를 읽으며 주문 생성 이벤트를 다시 실행하지 않는다. 기상 효과음은 연출에서 한 번, 첫 묶음의 HUD 알림음은 생략한다.

기존 `Stage1Mode` 이름은 호환을 위해 유지하며 이제 1·2번의 공유 Run/HUD 경로를 뜻한다. 실제 번호는 `Session.ChapterNumber`로 읽는다. 1번 자동 엔딩 판정은 여전히 챕터 1에만 적용된다. 자세한 연출/Inspector 연결은 [Stage2-Opening.md](Stage2-Opening.md)를 참조한다.

## 2스테이지 엔딩 (2026-11-11)

B 정산 확정 후 기존 `PublishStage1Settlement()`를 호출하면 챕터 2의 기존 목표 금액·정확도를 확인해 `TryClearStage2()`가 엔딩을 예약한다. 1번의 세 주문 조건을 2번에 새로 적용하지 않는다. 시간 종료 성공도 결과 알림/해금을 보류하고 같은 경로를 거친다.

프론트는 `IsStage2EndingPending / Stage2EndingToken`을 즉시 읽어 한 번 재생한다. 암전 뒤 `ReturnToStage2EndingKitchen(token)`, 로딩과 연출 종료/스킵 뒤 `CompleteStage2Ending(token)`을 요청한다. 이전 회차/중복 완료/로딩 중 완료는 false다. 시간·보상·클리어·해금은 프론트에서 추가 변경하지 않는다.

`IsEndingPending`은 1·2번 공통 입력/조리/배달/HUD 잠금이다. 이벤트가 필요하면 A의 `Changed`를 OnEnable 구독/OnDisable 해제하고 구독 직후 현재 값을 읽는다. B 결과 정리는 기존 `ChapterEnded`에 구독/해제하며, 2번은 엔딩 완료 뒤 한 번 발생한다. Session은 표시용 읽기만 사용하고, 시간 종료 때 이미 LastResult가 있어도 엔딩 예약 중에는 결과창을 표시하지 않는다.

세부 연결과 Inspector 항목: [Stage2-Ending.md](Stage2-Ending.md).


## 2026-11-12 주문 한 건 클리어와 스테이지3 오프닝

이 절이 앞선 금액·정확도·세 건 클리어 설명을 대체한다. 본편 1~5는 실제 주문 **1개 정산 완료**로 클리어한다. 수익과 정확도는 통계로 남으며 통과 조건이 아니다. 중복 주문/이전 회차 정산은 계속 거부한다. 미완료 상태에서 제한시간이 끝나면 실패한다. 0번 튜토리얼은 기존 한 건 성공 배달 및 반응 확인 절차를 유지한다.

- B는 `TrySettleStage1Order` 수락 후 봉투/배달 결과를 확정하고 `PublishStage1Settlement()`를 한 번 호출한다. 첫 정산부터 입력과 영업 시계를 잠근다. 1·2번은 기존 엔딩, 3~5번은 공통 페이드 결과 연출을 사용한다. 추가 보상을 지급하지 않는다.
- `IsGenericEndingPending`은 공통 결과 암전 대기 여부다. 프론트는 `Changed`를 OnEnable에서 구독하고 OnDisable에서 해제하며 새 화면에서 즉시 현재 값을 읽는다. 암전 뒤 저장한 RunId로 `CompleteGenericEnding(runId)`를 요청한다. 이전 토큰/중복/로딩 중 요청은 false다.
- `SceneTransition.RevealResult`는 기존 공통 전환 화면을 재사용해 암전 상태에서 결과 확정 후 0.7초 페이드인한다. 공통 엔딩은 0.7초 페이드아웃도 수행한다. 씬 이동에도 페이드아웃을 적용한다. 시간·재화는 A가 처리한다.
- 3번 선택 또는 `Stage3_Start` 직접 실행은 `StartStage3Opening()`으로 공통 준비 씬을 거쳐 주방에 들어간다. 선택 화면에서는 해금을 검사한다. `StartStage3Opening(stageNumber)`의 4~5 인자는 공통 주방 준비만 수행하며 별도 이야기를 추가하지 않는다.
- 프론트는 `IsStage3OpeningPending`과 `GameplayLoadingBridge.Stage3OpeningToken`을 읽는다. `Stage3OpeningCompleting`은 B가 준비 때 구독하고 파괴 때 해제하며, 첫 주문 묶음만 생성한다. 새 화면은 현재 Batch를 읽고 이벤트를 다시 실행하지 않는다. 완료/스킵 때 `CompleteStage3Opening(runId)`를 한 번 요청한다. 이전 회차/로딩/중복 요청은 false다.
- 제공된 stage3 회의실 2×2 시트는 전체 화면을 채우도록 비율을 유지하며 재생한다. 대표 대사 두 개는 각 3초, 암전 전환은 0.7초다. 주방에서는 주인공 4×3 시트의 고민/머리 긁적임/결의 행을 순서대로 사용하고 세 대사를 각 2.5초 표시한다. 마지막에 카메라와 기존 플레이어를 복구한 뒤 첫 주문을 시작한다. Space 스킵도 같은 정리 경로를 사용한다.
- 연출 참조/시간/대사는 `Resources/Stage3OpeningSettings`에서 편집한다. 오프닝 마지막의 `Stage3Banner`는 Stage 2 타이틀 팻말과 공용 Cafe24Ssurround 글꼴을 사용하며, 제목은 `stageTitle` 값인 `드리우는 그림자`를 표시한다. 2번과 같은 3초 유지와 1초 페이드 후 기존 주방·배달 규칙 안내를 이어서 표시한다. 연결 메뉴는 `CookAndRun/Stage 3/Connect Opening Assets`다. 기존 씬·프리팹은 재저장하지 않는다.
- 검증 코드는 `Assets/Tests/BackendA/Editor/OneOrderClearTests.cs`, `Stage3OpeningTests.cs` 및 갱신한 `Stage1EndingTests.cs`, `Stage2EndingTests.cs`에 있다.

초기 자동화 검증: Unity 6000.0.65f1 별도 프로젝트에서 주문 판정/스테이지3 오프닝/1·2 엔딩 관련 26개 테스트가 모두 통과했다. 기존 씬·프리팹 변경 없이 수행했으며 결과는 `Documentation/Stage3OpeningValidation/OpeningAndEndingTests.xml`에 보관한다. 주방 주인공 연출의 실제 렌더 캡처도 같은 폴더에 보관한다.

최종 회귀 검증: `LaterStageClearTests`, `Stage3OpeningTests`, `StageSelectionTests` 8/8 통과. 3~5 직접 진입, 첫 주문 직후 잠금, 페이드아웃 도중 결과 미확정, 완전 암전에서 한 번 확정, 페이드인과 입력 차단 해제, 선택 화면 왕복을 확인했다. `RegressionTests.xml` 및 회의실 대사 두 장의 캡처를 같은 검증 폴더에 추가했다. 실행 파일 빌드와 수동 키보드 플레이는 수행하지 않았다.

스테이지3 오프닝 보정: 회의실 대사에는 화자 접두어를 표시하지 않는다. 주인공 피벗은 공통 셀 중심 대신 프레임별 불투명한 두 발의 중앙/바닥선으로 설정한다. 원본 하단 87px 영역에서 알파 180 초과 픽셀을 측정하며, `EveryFrameKeepsItsVisibleFeetCenteredAndGrounded`가 원본 PNG 기준으로 12프레임 접지를 검증한다. 원본 이미지와 프레임 크기·배율은 유지한다.

피벗/화자 표기 수정 검증: `Stage3OpeningTests` 5/5 통과. 원본 픽셀 기준 발 중심·접지선 검증, 전체 재생, 스킵/재진입을 확인했다. 결과는 `Documentation/Stage3OpeningValidation/PivotAndDialogueTests.xml`이며 회의실/주방 캡처를 갱신했다.

스테이지3 회의실 도입: 페이드인이 끝난 뒤 `meetingLeadInSeconds`(기본 2초) 동안 말풍선 없이 회의실 애니메이션을 재생한다. 이후 기존 두 대사를 각 3초 표시하며, 첫 대사 시작 때 애니메이션 프레임을 초기화하지 않는다. 대기 중에도 주문/영업 시계 잠금과 Space 스킵을 유지한다.

도입 대기 검증: `Stage3OpeningTests` 5/5 통과. 페이드인 직후 말풍선 숨김, 첫 대사까지 2초 대기, 대기 중 프레임 재생·시계/주문 잠금, 전체 재생과 스킵/재진입을 확인했다. 결과는 `Documentation/Stage3OpeningValidation/LeadInTests.xml`에 보관한다.

스테이지3 회의실→주방 전환 속도 조정: `meetingFadeOutSeconds`는 3초, `kitchenFadeInSeconds`는 1.5초다. 회의실이 완전히 어두워진 뒤 주방을 밝히며 주인공 첫 대사는 페이드인 완료 후 시작한다. 최초 회의실 페이드인과 대사 전 2초 대기는 기존 값을 유지한다.

스테이지3 전환 최종 타이밍: 회의실 페이드아웃 2초(`meetingFadeOutSeconds`) → 완전 검정 화면 1초(`kitchenBlackHoldSeconds`) → 주방 페이드인 1.5초(`kitchenFadeInSeconds`). 검정 유지 중 말풍선은 숨기며, 주인공 첫 대사는 페이드인 완료 후 표시한다.

스테이지3 주방 페이드인 최종 조정: `kitchenFadeInSeconds`를 2초로 변경했다. 최종 순서는 회의실 페이드아웃 2초 → 검정 유지 1초 → 주인공 화면 페이드인 2초다.

## 3스테이지 주방 엔딩 (2026-11-13)

- 3번은 실제 배달 주문 한 건 정산 후 `PublishStage1Settlement()` → `TryClearStage3()`로 주방 엔딩을 예약한다. 사용자 확인에 따라 다른 본편과 동일한 한 건 클리어 기준을 사용하며 나머지 주문 완료를 기다리지 않는다.
- 주문 정산이 0건인 채 제한 시간이 끝나면 실패한다. 한 건 이상 정산한 시간 종료도 결과/해금 전에 엔딩을 거친다. 주문 보상은 정산 때 한 번만 지급하며 엔딩에서 추가하지 않는다.
- 프론트는 `IsStage3EndingPending`/`IsEndingPending`을 읽는다. `Changed`는 OnEnable 구독, OnDisable 해제하고 구독 직후 현재 상태를 읽는다. `GameplayLoadingBridge` 조회는 구독 없이 매 프레임 사용할 수 있다.
- 연출 시작 시 `Stage3EndingToken`(RunId)을 저장하고 암전 뒤 `ReturnToStage3EndingKitchen(token)`, 정리 뒤 `CompleteStage3Ending(token)`을 호출한다. 오래된 토큰/중복/로딩 중 요청은 false다. 완료 요청은 Kitchen 로딩이 끝난 뒤에만 수락하며 기존 결과/클리어/4번 해금/ChapterEnded를 한 번 확정한다.
- 예약 동안 기존 `IsClockSuspended`, `IsEndingPending`, 입력 로딩 브리지가 영업/주문 시간과 이동·조리·배달 입력을 막는다. Session은 조회용이며 화면에서 시간·재화를 중복 변경하지 않는다.
- `Stage3Ending`은 런타임 자동 설치되므로 씬에 추가하지 않는다. 기존 Kitchen, Cinemachine, 2번 엔딩에서 추출한 공용 말풍선 `EndingDialogueView`, `SceneTransition.RevealResult`를 사용한다. 모든 연출 시간은 unscaled delta로 진행하며 Space 스킵도 주방 복귀/상태 복원 후 같은 완료 요청을 사용한다.
- 연출 설정/원본 분할/검증 상세: [Stage3-Ending.md](Stage3-Ending.md).

## 컷신 말풍선 공통 배치

- 1·2·3번 오프닝(공유 오프닝을 사용하는 후속 단계 포함), 1·2·3번 엔딩의 기존 말풍선에 `CutsceneSpeechLayout`을 연결한다. 새로운 이미지/씬/프리팹은 추가하지 않는다.
- 1280×720 기준 폭 540, 원본 말풍선 비율 유지, 공통 글자 크기 24(긴 문장 최소 18), 동일 내부 여백을 사용한다. 화면 폭이 좁으면 바깥 여백을 남기고 줄인다.
- 기존 actor의 발 기준 X와 머리 위 Y를 화면 좌표로 변환해 꼬리가 주인공을 향하도록 배치한다. unscaled 재생/카메라 이동 중에도 매 프레임 및 렌더 직전 갱신한다. 화면 밖으로 나가지 않게 제한한다.
- 3번 오프닝의 경쟁사 회의 중에는 숨겨진 주방 주인공을 추적하지 않고 화면 상단의 공통 크기를 사용한다. 주방 복귀 후 자동으로 주인공 추적을 사용한다.
- 주인공/카메라 참조는 기존 연출 코드가 제공하며 수동 Inspector 연결은 필요 없다. 대사/진행/정산 규칙은 바꾸지 않는다.
- 검증: 복제 프로젝트 Unity 배치 재생에서 최종 5/5 통과(1·2·3번 전체 엔딩, 2·3번 전체 오프닝). 1280×720 렌더링에서 긴 대사의 줄바꿈, 공통 크기, 꼬리 방향과 화면 안 배치를 확인했다. [최종 결과](CutsceneSpeechValidation/FinalTests.xml), [1번 엔딩](CutsceneSpeechValidation/Stage1Ending.png), [2번 오프닝](CutsceneSpeechValidation/Stage2Opening.png), [3번 엔딩](CutsceneSpeechValidation/Stage3Ending.png).
- 1번 오프닝 통합 테스트는 연출 종료/입력 복원 뒤 기존 주문창 폭 검사에서 실패했다(기대 276, 실제 820). HEAD의 Stage1OrderBoard.PanelWidth도 820으로 이번 변경 이전부터 기대값과 불일치한다. 관련 주문창/테스트는 변경하지 않았다. [초기 결과](CutsceneSpeechValidation/InitialTests.xml). 튜토리얼 수동 재생과 모든 화면 비율을 직접 확인한 것은 아니다.

## 튜토리얼 잔액·뉴스 오프닝 확장

- 새 게임 주방 오프닝에 휴대폰 잔액 확인 → 한숨 → 경쟁사 대표/조수 뉴스 → 동경 → 결심 → 첫 주문을 연결했다. 기존 규칙 안내/주문서 확인과 GameFlowController 로딩 토큰 계약을 유지한다.
- 원본 6개는 `Assets/Sprites/Tutorial/Opening`에 모으고 meta GUID를 보존했다. 기존 Resources 경로 대신 `Resources/TutorialOpeningSettings.asset`의 직렬화 참조로 읽는다. 다른 스테이지의 공용 말풍선 연결도 함께 수정했다.
- 2,000원 이미지로 실제 Session.Wallet을 수정하지 않는다. 경쟁사 상호와 추가 보상/해금은 새로 정하지 않았다. 대사/타이밍/프레임 및 확인 방법은 [Tutorial-Opening.md](Tutorial-Opening.md)를 따른다.


### 3번 엔딩 도둑 후속 장면

`Stage3Ending`은 주인공 마지막 대사 뒤 골목 독백/소등 주방 잠입/암전 소동까지 같은 pending 토큰으로 재생한다. `CompleteStage3Ending(token)` 호출은 이 전체 시퀀스와 정리가 끝난 뒤 한 번만 실행한다. 기존 한 건 배달 판정, 시간/입력 잠금, 결과·보상·4번 해금 API 계약은 바뀌지 않는다. 프론트는 도둑 구간에서 별도 완료/보상 요청을 하지 않는다. 기존 `Skip()`은 전체 남은 연출을 건너뛰고 AudioSource/주방 렌더러/카메라/UI를 복원한 뒤 같은 완료 경로를 사용한다. [에셋/Inspector 연결](Stage3-Ending.md)의 웃음/유리 소리 슬롯은 선택 사항이다.

### 2026-11-15: 미구매 자동 패티 입고 차단

- 자동 패티 기계의 구매 효과는 유지한다. `AutomaticPattyCooker`는 현재 관리자/구매가 없으면 이전 회차의 조리 작업을 즉시 초기화하며 자동 조리를 진행하지 않는다.
- 조리/입고 담당은 `GameplayLoadingBridge.HasAutomaticPattyMachine`으로 실제 A 관리자의 구매를 읽는다. 조회 자체는 관리자를 생성하지 않는다. `PattyTrayStock.TryAddCookedPatty()`도 이 값을 확인하며 관리자 없음/미구매는 false이고 수량과 Changed 이벤트는 변하지 않는다. 프론트는 자동 입고를 우회하거나 수량을 따로 더하지 않는다.
- 수동 조리 패티는 기존 `KitchenPattyInventory.MoveAllCookedPattiesTo` 경로로 이동하며 기계 구매를 요구하지 않는다. 구독은 기존 OnEnable/OnDisable, 화면 재진입 시 `Count` 조회를 유지한다.

### 2026-11-11: Store 상점과 주방 기계 구매

- 실제 씬 이름은 `Stage_Select` / `Store`다. 기존 `ShopButton`은 `StageSelectionScreen.OpenStore()` → A의 `OpenStore()`를 호출한다. 소개 대기/영업/일시정지/로딩/중복 전환 중 진입은 거절한다. 상점 뒤로는 기존 `ReturnToStageSelection()`을 사용한다.
- 등록 데이터는 `Resources/ProgressionSettings.asset`의 `shopItems`다. 패티와 감자튀김 각각 조리 단축은 1·2·3단계에 4,000원·6,000원·9,000원, 탐 방지는 2,000원·4,000원·6,000원이다. 자동 조리·이송은 기계당 18,000원에 한 번 설치한다. 상품 ID는 영구 저장 키다.
- 상점 프론트는 `GameplayLoadingBridge.ShopSession`에서 잔액·구매 단계, `ShopOffers`에서 상품 표시 정보를 읽는다. `ShopChanged`는 OnEnable에서 구독하고 OnDisable에서 해제한다. 구독 직후 현재 값을 즉시 표시한다. `TryBuy(id)` 성공 때만 완료를 표시하며 화면에서 차감하거나 PlayerPrefs를 따로 수정하지 않는다.
- 구매 검증/잔액 반영/저장은 기존 `GameFlowController.TryBuy` → `GameSession.TryPurchase` → `PlayerProgressStore` 경로다. 강화는 보유 3단계, 일회성 기계는 1단계를 넘지 않으며 기존 지갑·해금과 같은 프로필 JSON에 보존한다. 스테이지 선택과 조리 작업 초기화는 구매 사전을 지우지 않는다.
- 튀김 가속: `KitchenCookingConfig.FryerCookSeconds(level)`는 기본 패티 시간 8초 × 1.5 = 12초에서 적용 단계당 2초를 빼 **10/8/6초**로 조리한다. 최소 1초이며 탐 유예는 별도 탐 방지 단계로 계산한다. 빈 바구니를 연결할 때만 시간을 구성하고 진행 중인 음식이나 바구니 참조를 바꾸지 않는다. 씬 왕복으로 효과가 중첩되지 않는다.
- 자동 패티: 구매한 경우 Kitchen 설치 때 `AutomaticPattyCooker` 하나만 연결한다. 별도 1칸의 `AutomaticPattyState`가 수동 조리와 같은 `GrillSlotState` 시작/완성/회수 판정과 기본 **8초**를 사용한다. 기존 수동 패티 공급이 무제한인 것과 동일하게 원재료 재고를 새로 만들지 않는다. 수동 철판 칸이나 수동 인벤토리는 소비하지 않는다.
- 자동 완성은 `PattyTrayStock.TryAddCookedPatty()`로 실제 트레이에 1개 입고하고 기존 Changed 알림으로 패티 이미지를 갱신한다. 성공 때만 자동 조리 칸을 비운다. 트레이 정수 상한이면 완성 패티를 유지하며 재시도한다. 긴 프레임도 패티 하나만 회수하고 완료 순간을 건너뛰어 타지 않는다.
- 자동 조리는 Kitchen/Making_Burger에서만 진행한다. 기존 배경 조리 허용 판정·포장 소유 잠금·게임 delta를 사용하고 실제 로딩·일시정지·시스템 메뉴·스테이지 종료에서는 정지한다. 일반 조립 왕복에는 작업을 유지하고 RunReset/Stage_Select에서는 지급 없이 진행 중 작업을 비운다. 구매 효과 자체는 유지한다.
- 상점 화면은 `StoreScreen`, 편집 재생성은 `CookAndRun/Store/Build Store And Connections`다. UI와 에셋 제작은 프론트 코드에 있으며 A 모델은 Canvas/이미지를 만들지 않는다. 제작된 래스터는 `Assets/Sprites/Store`의 `StoreFrame.png`, `FryerBooster.png`, `AutomaticPattyMachine.png`; 정확한 생성 프롬프트는 `StoreAssets-generation.json`에 기록했다.


### 상점 강화 3단계와 적용 단계
- 강화 상품은 뒤집개(`kitchen.spatula.v1`), 감자튀김 가속기(`kitchen.fryer-speed.v1`), 패티 탐 방지(`catalog.patty-burn-guard`), 감자튀김 탐 방지(`catalog.fry-burn-guard`)다. `ProgressionSettings.IsUpgradeable(id)`/`MaxUpgradeLevel`로 네 상품과 최대 3단계를 공유한다.
- 다음 강화 가격은 보유 단계를 기준으로 결정한다. 예를 들어 2단계 뒤집개를 보유하고 1단계를 적용 중이면 다음 강화는 3단계 가격인 9,000원이다. 보유 단계 사이의 전환은 무료다. 강화·설치는 `TryBuy(id)`, 적용 단계 변경은 `TrySetAppliedLevel(id,level)`로 요청한다.
- `PurchaseLevels`는 보유 단계, `GetAppliedLevel(id)`는 선택한 적용 단계다. 네 상품의 적용 단계는 1~보유 단계와 최대 3 이내여야 한다. 추가 강화가 이전 선택을 자동 변경하지 않는다.
- 기본 패티 조리 8초에서 적용 단계마다 1초 차감해 1/2/3단계는 7/6/5초다. 감자튀김 기본 12초(기본 패티 시간×1.5)에서 단계마다 2초 차감해 10/8/6초다. 둘 다 최소 1초이며 기본값을 수정하거나 효과를 누적하지 않는다.
- 두 탐 방지는 기본 완성 후 유예 5초에 적용 단계마다 1초만 더해 6/7/8초다. 조리 완료 시간에는 영향을 주지 않는다. 조리 담당은 `KitchenCookingConfig`의 시간 조회 함수를 사용한다.
- 자동 조리·이송 구조와 일반 Kitchen/Making_Burger 왕복 보존은 유지한다. 자동 감자튀김의 전용 칸과 수동 바구니는 독립적이고, 새 조리 시작 때 적용 시간을 확정한다. 포장대 입고는 `PackingController.TryReceiveAutomaticFries`가 한 개만 처리한다. 일시정지/로딩/정산에서는 정지하고 Stage_Select/새 회차/메인 복귀 신호에서 작업을 초기화한다.

### 이전 강화 저장 보정
- 저장 키·JSON 버전은 기존 `CookAndRun.PlayerProgress.v1`을 유지한다. `PlayerProgressStore.Load`는 네 강화 상품의 보유 단계를 최대 3으로, 적용 단계를 1~보유 단계 이내로 보정한다. 다른 상품 ID의 구매·선택 단계, 보유금과 클리어 기록은 유지한다.
- `Snapshot.HasLevelCorrections`가 true이면 A 초기화 담당이 보정된 Snapshot만 즉시 저장한다. 읽기 함수 자체는 저장하지 않으며 이후 로드는 보정이 반복되지 않는다. 적용 단계가 없는 구형 저장은 기존처럼 보유 단계를 적용한다.
- 저장 보정과 단계 선택은 구매 효과나 비용을 추가 적용하지 않는다. 프론트는 관리자 Changed/ShopChanged를 OnEnable 구독·OnDisable 해제하고 새 화면에서 즉시 현재 값을 읽는다.

## 2026-11-14 Test 통합: 스테이지 1·2·3 / 오프닝·엔딩 / 상점

이 절이 위의 과거 한 건 클리어·수익 목표·자동 엔딩 연결 설명보다 우선한다.

- `Test`에 `stage3`, `origin/stage2`, `origin/stage_op_ed`, `origin/stage4`를 병합했다. `origin/Stage1`은 이미 병합 이력에 포함되어 있다. 상점 브랜치 이름이 stage4여도 4번 게임 콘텐츠가 구현된 것은 아니다. 4·5번은 `IsStageUnlocked`/`TrySelectStage`에서 거절하며 기존 준비 씬은 보존한다.
- 본편 1·2·3은 **정산 완료 주문 3건**으로 통과한다. 음식/배달/결제 오류의 기존 감액은 재화에 그대로 반영되며, 수익 목표나 정확도는 추가 통과 조건이 아니다. 주문 ID 중복은 건수·재화에 반영하지 않는다. 세 건 이전 시간 종료, 학교 발각, 주택가 가방 탈취는 실패다. 현재 각 180초 설정을 유지한다.
- B는 `TrySettleStage1Order` 수락 후 실제 봉투 소비와 배달 완료를 확정하고 `PublishStage1Settlement()`를 한 번 호출한다. A가 세 건에서 `Session.LastResult`/`IsStageClearPending`을 확정하고 `ChapterEnded`를 한 번 발행한다. 기존 배달 Controller가 현관·전달 모달을 닫아 배달 맵으로 돌아오고, 기존 HUD 결과 이미지와 버튼을 사용한다. 새 UI/Canvas/버튼/이미지/씬은 제작하지 않았다.
- **세 건 완료 → 배달 맵의 클리어 이미지 → 확인 → 해당 스테이지 엔딩 → 스테이지 선택** 순서다. 수동 스테이지 클리어 버튼은 숨긴다. 기존 확인 버튼은 `ConfirmStageClear(runId)`를 호출한다. 현재 배달 씬·현재 회차·성공 결과·로딩 종료에서만 true이며, 오래된 토큰·중복은 false다. 확인 전에는 `IsEndingPending`이 false이므로 엔딩이 먼저 재생되지 않는다.
- 프론트는 `Changed`/`ChapterEnded`를 OnEnable에서 구독하고 OnDisable에서 해제한다. 새 화면에서는 `Session.LastResult`, `IsStageClearPending`, `IsEndingPending`을 즉시 읽는다. Session은 읽기 용도이며 화면에서 주문 수·시간·재화를 다시 변경하지 않는다.
- 엔딩 담당은 기존 `ReturnToStageNEndingKitchen(runId)`/`CompleteStageNEnding(runId)`를 사용한다. 종료/스킵 때 클리어 저장과 다음 구현 단계 해금을 처리하고 선택 화면으로 돌아간다. 주문 보상·`ChapterEnded`는 다시 지급/발행하지 않는다. 연습 완료는 확인 후 선택 화면으로 복귀하며 일반 저장·해금에 반영하지 않는다.
- 2번은 학교 설정의 `Stage2_Start`, 3번은 주택가 설정의 `Stage3_Start`를 거쳐 공통 Kitchen으로 연결한다. 3번 오프닝 때문에 아파트 Run으로 대체하지 않는다. 학교 순찰·결제와 주택가 주민·도둑 기능을 함께 유지한다.
- 상점은 기존 Store 씬과 구매/적용 레벨 저장, 6종 장비의 조리 효과를 병합했다. 현재 브랜치에 설정된 무료 가격과 강화 최대 3단계는 그대로 유지하며 최종 기획 가격으로 확정하지 않는다. 스테이지 재선택에서도 구매 단계와 선택한 적용 단계를 보존한다.
- 대소문자 충돌 방지를 위해 오프닝/엔딩 원본 `Sprites/stage3`를 `Sprites/Stage3/Cinematics`로 옮겼다. PNG와 Sprite GUID를 보존하고 에디터 설정 코드 경로를 수정했다. 기존 `Sprites/Stage3/Delivery`는 유지한다.
- 자동화 검증: `Assets/Tests/BackendA/Editor/MergedStageJourneyTests.cs`에 세 단계별 3건/감액/중복/시간 종료, 실제 준비 씬·오프닝·전용 배달 씬·클리어 확인·엔딩 스킵·선택 복귀 검사를 추가했다. 기존 엔딩 검사는 새 진행 계약에 맞춰 선행 조건과 종료 화면을 갱신했다. Unity 6000.0.65f1 별도 프로젝트에서 관련 테스트 **53개가 최종 통과**했다(최초 50개 실행 후 실패 항목 및 기존 엔딩 회귀 검사를 재실행한 합집합). 주문 수/강제 실패, 실제 1·2·3 씬 흐름, 엔딩 스킵, 상점 구매·저장·조리 효과, 5개 해상도의 상점 배치를 포함한다. 전체 저장소 테스트와 장시간 수동 플레이를 수행한 것은 아니다. 원본 XML은 로컬 `UserSettings/StageMergeValidation/{final,focused,verified,ending2}.xml`에 보관하며 앞선 실패 기록도 덮어쓰지 않는다.
- 오프닝 브랜치에서 말풍선 PNG가 Resources 밖으로 이동한 점도 반영했다. `Stage3DeliveryArt.tugSpeechBubble`에 같은 원본을 연결해 주택가 조우가 삭제된 Resources 경로를 조회하지 않도록 했다. 새 이미지는 만들지 않았다.
- 엔딩의 `RevealResult` 완료 콜백에서 A가 `IsReturningFromEnding`을 켠다. 공통 전환은 검정 가림을 유지한 채 전환 소유권을 해제하고, A는 현재 RunId를 다시 확인해 선택 화면으로 복귀한다. 이 복귀에서는 로딩 캐릭터·문구·출발음을 생략하고 선택 화면 준비 뒤에만 페이드인한다. 성공 이미지는 확인 대기 중에만 표시한다.
- 전환 프론트는 `GameFlowController.IsReturningFromEnding` 또는 `GameplayLoadingBridge.IsReturningFromEnding`을 읽는다. A의 `Changed`를 OnEnable에서 구독하고 OnDisable에서 해제하며 새 화면에서는 현재 값을 즉시 읽는다. 시간·재화·해금은 화면에서 추가 변경하지 않는다.
- 기존 `Stage1HUD.ToggleOrders()`는 R 키로 요청사항을 접고 펼치는 표시 요청이다. 인자/단위는 없고 준비 전·일시정지·로딩·종료·비활성 Canvas·문자 입력 중에는 false를 반환한다. 현관에서 접은 요청사항은 자동 갱신으로 다시 열리지 않으며 현관을 나가면 진입 전 표시 상태로 돌아간다. 조회는 영업 시간을 멈추지 않는다.
- 배달 중 요청사항 표시 자체는 이동·F키 문 열기·가게 복귀·학교 행동 선택·도둑 조우를 막지 않는다. 실제 대화/결과/일시정지 등 다른 상태의 기존 입력 제한은 유지한다. 새로운 화면/프리팹 없이 기존 UI를 사용한다.

- 통합한 15개 씬/연출 설정의 GUID 참조 누락이 없고, Git 추적 파일의 대소문자 충돌과 충돌 마커가 없음을 확인했다. 열려 있는 사용자 Unity 프로젝트 및 기존 텍스처 meta 변경 2건은 검증용 프로필과 분리해 보존했다.

- 추가 검증(엔딩 복귀/요청사항): 별도 Unity 프로젝트에서 `MergedStageJourneyTests` 10개와 `OrderShortcutTests` 1개가 최종 통과했다. 1·2·3 엔딩 스킵 이후 매 프레임 주방 가림/로딩 연출 생략, E키 표시 전환, 현관 접힘 유지, 열린 요청사항과 이동/F 상호작용 병행, 일시정지 입력 거절, 주방 전환을 확인했다. 테스트 초기화 오류를 보정해 단축키 검사를 재실행했으며 XML은 로컬 `UserSettings/StageMergeValidation/{refinement,shortcut}.xml`에 보관한다.

## 튜토리얼 요청사항·조립 안내 보완

- 첫 주문 확인 안내에 R 키로 접기/펼치기가 가능하다는 문구를 추가했다. `Stage1HUD.ToggleOrders()`는 오프닝 주문 확인 준비가 끝난 경우 기존 주문 버튼의 확인 경로를 실행한다. 준비 전에는 false이며 별도 주문/시간/재화를 변경하지 않는다.
- 튜토리얼 조립에서 요청사항이 닫혀 있으면 먼저 펼치도록 안내하고, 기본 햄버거에는 모든 재료가 하나씩 들어가며 주문에 따라 빼거나 더한다는 설명을 표시한다. 펼친 뒤에는 실제 주문 기반 `TutorialBurgerPlan`의 다음 재료를 기존 노란 테두리와 안내 화살표로 강조한다. 다시 접으면 요청 확인 안내로 돌아가며 조립한 재료는 보존한다.
- 표시 담당은 `BurgerAssemblyController.TutorialNeedsOrderReview`를 매 프레임 읽는다. 구독할 이벤트는 없으며 새 화면도 현재 값을 읽는다. 본편의 자유 조립과 주문/재료 판정은 유지하며 새 UI·씬·에셋은 만들지 않았다.
- 검증: Unity 6000.0.65f1 복제 프로젝트에서 조립 안내/첫 주문 단축키 경로 검사와 기존 E키·배달 상호작용 회귀 검사 2개가 통과했다. 주문 버튼 준비 시 interactable을 갱신해 초기 비활성이 남지 않도록 수정했다. 결과는 로컬 `UserSettings/StageMergeValidation/tutorial-review-pass.xml`에 보관한다.

### Test 브랜치 최신 1·3스테이지 화면 선별 통합 (2026-11-14)

- 기준: Test 3be0793 위에 Stage1 bf50895와 stage3 222e79d의 변경분을 선별 반영했다. 스테이지2·상점·세 주문 클리어·기존 오프닝/엔딩 연결은 Test 구현을 유지한다.
- 1번: 기존 월세 도입 뒤 이름 배너만 3초 표시한다. Stage1_Start 직접 실행도 A에서 연출을 예약하며, B는 CompleteStage1Opening의 완료 이벤트 뒤 첫 주문을 준비한다. 배달 씬은 최신 지도/배달 BGM/1인칭 연결을 사용한다.
- 1번 다섯 집의 고정 주민·음색·성공/실패/오배달 반응, 동일한 봉투 원화와 손 접점의 연속 인계, 바닥 봉투 전면 표시를 반영했다. 배달 없는 집도 같은 키/메뉴로 호출·전달한다. 등장 시 말없이 대기하며 결과창에는 반응 대사를 남기지 않는다.
- 실제 집의 벨/노크 기록은 Stage1Batch.CallsAt(101~105)로 읽는다. 학교는 기존 Calls(index)와 결제/순찰 계약을 유지한다. 주소가 다른 집의 호출은 원래 주문의 호출 이력을 변경하지 않는다.
- 요청사항은 주방에서 직접 열고, 1번 현관에서는 음식·재료·배달 조건만 표시한다. 봉투 선택/확인/인계 중에도 해당 집의 요청사항을 유지한다. 3번의 배달 조건 블러는 유지하며 1번에는 적용하지 않는다.
- 3번: 회의실/주방 오프닝 → 마지막 제목 → 주방 조립 순서 안내 → 배달 조건 기억 안내 → 게임 플레이 순서다. 두 규칙 안내는 회차의 첫 주방에서 한 번씩 표시한다. 오프닝 완료 뒤 안내 로딩 토큰을 잡는다.
- 프론트는 GameplayLoadingBridge.Begin/End로 자신의 안내 잠금을 소유하고 해제한다. 시간/재화 변경과 첫 주문 준비는 기존 A/B 경로를 따른다. 정상 종료/취소에서는 다른 Canvas의 이전 표시 상태를 복구한다.
- 기존 Stage1Opening의 말풍선 연결·캐릭터 프레임·도장/대사·카메라 연출은 유지하고 제목 표시 구간만 수정했다. Stage2/Stage3 오프닝, 모든 엔딩 코드 및 해당 설정 에셋은 바꾸지 않았다.


## 2026-11-15 Test에 학교 전용 변경 통합

Stage2만 `stage2`의 학교 주문·포장 시계·C 즉시 은신·F부터 1인칭 배달 선택·학생/현금·7초/5초 경고·5~8초 순찰을 연결한다. 튜토리얼·Stage1·Stage3은 Test의 기존 화면/씬/규칙을 유지한다. 공유 주문창은 학교에서만 `SchoolOrderBoard`로 위임하고, 기존 원화 크기의 학교 행동 버튼과 결과 요약도 학교에서만 적용한다.

사용자 선택에 따라 Stage2 클리어는 Test처럼 수익과 무관하게 주문 3건 정산 후 클리어 확인을 거친다. 세 번째 정산은 A가 한 번 확정하고, `Stage2DeliveryPresentationHeld`가 풀릴 때까지 학교의 마지막 전달 연출만 재생한다. 보상·시간·주문은 재차 변경하지 않고 확인 버튼도 이 동안 거절한다. 이후 `ConfirmStageClear(runId)`로 기존 학교 엔딩에 연결한다. `Changed`는 OnEnable 구독/OnDisable 해제하며 새 화면은 현재 Session/클리어 예약/연출 소유 상태를 즉시 읽는다.

학교 포장은 `BeginSchoolPacking(owner)`가 발급한 회차 토큰으로 입력만 잠그며 시계/조리는 계속된다. `CanUseSchoolPacking`은 선택/메모/확정 전에 조회하고 `EndSchoolPacking(owner,token)`은 닫기/OnDisable에 해제한다. 이전 회차/종료/다른 소유자는 거부하며 실제 상태 변경은 GameFlowController를 통한다.

- 과거 3번 규칙 안내에 붙었던 이름 전용 `Stage3TitleCanvas`는 제거했다. 공용 프레임·다이아몬드·가로선 장식과 Canvas 복원 로직은 5번의 제목 표시에 사용한다.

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


## 2026-11-22: stage5 브랜치에 stage3 주방 통합

- `stage3`의 주방 커밋 `f5671c9`를 원격 stage5의 에셋 반영 커밋 `4678828` 위에 통합한다. 기존 스튜디오 인물/배달 직원 원화, 상점 구매/적용 단계, 1·2·3번 오프닝·엔딩과 학교 포장 잠금을 유지한다. 기존 다른 스테이지의 씬은 덮어쓰지 않는다.
- 선택 허용 범위에 구현된 5번을 추가하고 기존 해금 기록/이전 단계 조건을 유지한다. 미구현 4번은 거절한다. 5번은 `Stage5_Start` → 자체 주방을 사용하고 배달 복귀는 `Stage5_Kitchen`이다.
- 공통 Run/HUD의 학교·기존 stageNumber/오프닝 이벤트 연결은 유지하고, 5번에서만 이미 준비된 대결 회차를 재초기화하지 않는다. 수동 클리어 버튼은 현재 브랜치의 숨김 정책을 유지하며 사장 게이지의 승패 조건을 새로 만들지 않는다.
- 자동 패티/튀김 장비도 5번 주방을 인식한다. 영속 조리 담당은 씬 전용 배치 복제 대신 공통 조리 설정 원본을 유지해 조립 왕복 뒤에도 유효하다. 구매·적용 단계와 조리 시간 소유자는 그대로이며 소개/정지/로딩에는 멈춘다.
- 검증: 5번 진입/조리/배달/게이지/상호작용 차단, 구매 장비의 조립 왕복·정지·재도전, 공통 조립/인계, 상점 및 2·3번 원화/규칙의 고유 25개 항목이 최종 통과했다. 초기 검사 22개 통과 후 공통 조립의 준비 경로를 실제 1번 주방 진입으로 맞춰 2개 재검사 통과했고, 구매 장비 검사는 Play 모드 재로드 뒤에 로컬을 만들고 실제 관리자 틱에서 종료되도록 수정해 통과했다. 원본 결과는 `BranchIntegration25.xml`, `BranchAssemblyRecheck.xml`, `BranchMachinesFinal.xml`, 최종 고유 통과 목록은 `BranchPassedTests25.txt`에 보관한다.


## 2026-11-23: 5번 전용 이미지 폴더 정리

- 기존 `Assets/Resources/Stage5`의 PNG 11개를 `Assets/Sprites/Stage5` 아래로 모았다. 주방은 `Kitchen`, 주인공은 `Characters/Protagonist`, 상대 사장은 `Characters/RivalChef`, 게이지는 `UI/RivalGauge`에서 찾는다. 각 폴더의 `Resources/Stage5` 안에 이미지가 있다. 상세 파일명과 현재 사용/이전 원화 구분은 `Assets/Sprites/Stage5/README.txt`를 확인한다.
- 이미지와 `.meta`를 함께 이동해 GUID·스프라이트 참조를 보존했다. 각 폴더에 `Resources/Stage5` 구조를 유지하므로 런타임 `Resources.Load("Stage5/파일명")` 주소는 같다. 기존 캐릭터, 씬, 프리팹은 이동하지 않았다.
- 씬 생성 도구는 고정 디스크 경로 대신 기존 리소스 주소로 실제 에셋 경로를 찾는다. 전용 임포터와 `Assets/Tests/BackendA/Editor/Stage5DuelTests.cs`의 원화 조회도 새 배치에 맞췄다. 프론트/B의 상태 변경 함수·이벤트 연결 방식은 같다.

## 통합 후 스테이지 5 결승 (현재 연결 규칙)

스테이지 선택 지도의 5번 버튼은 처음 플레이할 때부터 결승에 입장할 수 있다. 결승 선택은 이전 단계의 클리어 기록을 요구하거나 추가하지 않는다. 에디터에서는 `Stage5_Start`를 직접 실행할 수 있다. 선택과 직접 실행 모두 팀원의 전용 `Stage5_Kitchen`으로 들어간다. 조립·배달에서 주방으로 복귀해도 같은 전용 씬을 사용한다. 주방·조립·배달 사이에서 같은 회차와 주문을 사용한다.

- **영업 시계와 사장 게이지**. `GameFlowController.Session.StudioRace`는 결승 회차에서 생성된다. 주방·조립·복도의 게이지는 `Session.RivalProgress01`(0~1)을 표시한다. 현재 사장의 조리 108초와 배달 72초를 합한 180초가 100%다. 결승에는 별도 제한시간과 시간 경고가 없다. 사장 게이지가 먼저 100%가 되면 같은 프레임의 마지막 배달도 접수하지 않는다. 실제 로딩·일시정지·시작 안내는 시계를 멈추고, 주문 조회·포장·미니게임·방해 회복·대면 결제 중에는 계속 진행한다.
- **배달 복도**. `Stage5_Delivery`의 파노라마에 그려진 세 문이 실제 배달 지점이다. 제1대기실부터 순서대로 오른쪽으로 걸어간다. 배달을 마치면 다음 문 방향을 안내한다.
- **포장**. 학교와 결승은 포장창을 열 때 `BeginSchoolPacking(owner)`를 호출한다. 반환된 회차 토큰으로 `CanUseSchoolPacking`을 확인하고 닫기·비활성화 때 `EndSchoolPacking(owner, token)`으로 해제한다. 월드 입력만 잠기며 결승 게이지와 조리 시간은 계속 흐른다.
- 결승 대기실의 봉투 버튼은 가방을 열 때 `DeliverySession.PackedBagIds`를 읽어 주방에서 포장한 순서대로 표시한다. 남은 봉투는 주방에 다녀와도 상대 순서를 유지하며, 화면은 선택한 봉투 ID로 내용 조회와 정산을 요청한다.
- **세 방의 방해**. B는 각 방 앞 구간에 진입할 때 `RecordStudioEncounter(runId, roomNumber)`를 한 번 요청한다. 대기실 번호는 방문 순서대로 1~3이다. 수락한 미니게임은 `ResolveStudioEncounter(runId, roomNumber, succeeded)`에 회피·방어 성공 여부를 보낸다. 다리 걸기와 뒤차기에 실패하면 `Recovering` 동안 3초간 회복하며, 가방을 빼앗기면 즉시 패배한다. UI는 `RecoverySecondsRemaining`(영업 초)을 읽는다. 정지·종료·이미 처리한 방·이전 회차 명령은 false이며 중복 차감은 없다.
- **배달 정산**. 세 주문 모두 대면 전달이다. B는 주문에 지정된 결제와 실제 봉투를 판정하여 `Stage1Run.Settle`을 통해 `TrySettleStudioOrder(roomNumber, outcome)`을 호출한다. 현재 방의 방해 처리가 끝나야 수락한다. 수락하면 B가 주문 완료·봉투 소비를 확정한 뒤 기존 `PublishStage1Settlement()`를 호출한다. 실제 배달이 틀리면 해당 한 건의 정산을 남기고 즉시 패배한다. 세 방을 모두 정확하게 배달하면 마지막 봉투 확정 직후 승리·5번 클리어 저장이 이뤄진다. 결과창은 `Session.LastResult.Passed`와 `FailureReason`을 읽는다.
- **화면 연결**. `Changed`, `OrderSettled`, `ChapterEnded`는 OnEnable에서 구독하고 OnDisable에서 해제한다. 새 화면은 즉시 `Session.StudioRace`, `Session.LastResult`를 읽어 그린다. 회복·정산·클리어 저장은 A가 처리하므로 화면이 사장 진행도, 시간, 보상을 직접 바꾸지 않는다. 일시정지 메뉴에서 다시 시작하거나 실패 후 재도전하면 새 RunId와 주문 묶음으로 첫 주방부터 진행한다. 에디터에서 직접 연 결승도 같은 경로로 재도전할 수 있다. 기존 B의 실패 버튼에 연결된 `Stage1Run.Retry()`도 결승에서는 `GameFlowController.RetryCurrentStage()`를 호출해 첫 대결 연출부터 시작한다.

결승 선택은 전용 주방으로 연결한다. 팀원이 저장한 Stage5_Start를 에디터에서 직접 실행해도 같은 회차·규칙을 사용한다. 대기실에서는 B가 문 열림, 봉투·결제, 손 인계, 손님 반응과 문 닫힘을 표시한다. 정산은 전달 확정 때 한 번만 진행하며 마지막 결과 화면은 손님 반응이 끝난 뒤 표시한다.
## 4스테이지 주방 오프닝과 3·4 팻말

- `Stage3Opening`의 기존 3~5번 진입 경로에서 챕터 4일 때 `Stage4OpeningSettings`를 읽는다. 기존 3번 회의실/주방 대사와 엔딩은 유지한다. 4번 엔딩이나 방해 재료 판정은 추가하지 않는다.
- 프론트는 기존 `IsStage3OpeningPending` / `Stage3OpeningToken`을 그대로 읽는다(이 API는 3~5번 공용). 완료/Space 스킵 후 복원과 음원 정리를 마친 뒤 `CompleteStage3Opening(token)`을 한 번 요청한다. B의 기존 `Stage3OpeningCompleting` 구독이 첫 주문을 생성하므로 연출이나 화면에서 주문/시계/재화를 직접 변경하지 않는다. 구독은 준비 시, 해제는 파괴 시이며 새 화면은 현재 Batch/Session 표시값을 읽는다.
- `CookAndRun/Stage 4/Connect Opening Assets`는 원본 세 시트(4×2)를 좌상단부터 24프레임으로 연결하고, 3·4번 팻말까지 연결한다. 새 프로젝트에서는 설정이 없을 때 자동 실행한다. 원본 PNG/씬/프리팹은 보존하며 각 프레임의 불투명 발 중심/접지선을 피벗으로, 보이는 높이를 균일 배율 기준으로 사용한다. Point/무압축/밉맵 없음으로 가져온다.
- 기존 밝은 Kitchen 배경의 조합대 앞에서 0.8초 페이드인 → 1초 무대사 관찰 → 발견/고민 → 확신/분노 → 연출용 주문 알림 → 결심 순서다. 프레임당 0.16초로 한 번 재생한 뒤 마지막 자세를 유지한다. 대사는 기존 3번과 같은 즉시 표시/자동 진행이며 최소 2.5초 또는 글자 수/9초 중 긴 시간을 읽기 시간으로 확보한다. 기존 오프닝에는 타이핑/개별 넘기기가 없으며 Space는 전체 스킵이다.
- 주문 알림은 기존 `22-order-arrived` 클립을 전용 AudioSource로 한 번 재생한다. 시트에 포함된 노란 효과를 사용하며 실제 주문창/주문 생성 호출을 하지 않는다. 별도 이상한 재료 및 놀람 전용 효과음은 확인되지 않아 추가하지 않았다.
- 3·4번 팻말은 제공 이미지의 문구만 표시한다. 2번 팻말 설정의 크기(760×190), 유지(3초), 페이드(1초)를 공유하며 요청에 맞춰 두 팻말 모두 중앙에 배치한다. 3번은 기존 코드에 팻말 표시가 없어 마지막 주방 연출 뒤에 연결했다. 1·2번의 상단 팻말 위치는 변경하지 않는다.
- 수동 Inspector 연결은 필요 없다. 원본 파일을 교체한 경우 위 메뉴로 다시 연결한다. `Assets/Tests/BackendA/Editor/Stage4OpeningTests.cs`에서 대사 순서/24프레임/접지/임포트/시간과 입력 잠금/스킵·재진입/주문 한 번 시작을 검증한다.

검증 결과: Unity 6000.0.65f1 복제 프로젝트에서 4번 오프닝 4개 및 3번 엔딩 회귀 9개, 총 13/13 통과했다. 앞선 실행에서 3번 오프닝 5/5도 통과했다. 초기 4번 선택 테스트 2건은 테스트 프로필의 해금 마스크가 7(3번까지 진입 가능)이어서 실패했고, 이를 15로 수정한 후 통과했다. [최종 결과](Stage4OpeningValidation/FinalTests.xml), [초기 결과](Stage4OpeningValidation/InitialTests.xml), [발견 장면](Stage4OpeningValidation/Dialogue1.png), [주문 장면](Stage4OpeningValidation/Dialogue5.png), [결심 장면](Stage4OpeningValidation/Dialogue7.png), [팻말](Stage4OpeningValidation/Banner.png). 1280×720 렌더 캡처에서 시트 전환의 키/접지, 대사 가독성, 팻말 비율과 중앙 배치를 확인했다. 실제 키보드 수동 플레이와 실행 파일 빌드는 수행하지 않았다.

4번 발견·고민 시트 교체: 삭제된 `꼬마 셰프의 발견과 고민-1.png` 대신 `stage4/쿠킹런 셰프 8프레임 포즈 시트.png`를 연결했다. 새 시트의 7·8번은 반대 손으로 팔꿈치를 받치는 고민 자세이며, 4×2 순서와 기존 재생 시간은 유지한다. 새 원본의 발 피벗/몸체 높이를 다시 측정하고 Point/무압축 임포트를 적용했다. 연결 도구는 설정이 이미 있어도 끊긴 프레임 참조를 감지하면 복구한다. 나머지 두 시트와 스토리/팻말/게임 시작 계약은 동일하다.

교체 후 검증: 4번 오프닝 테스트 4/4 통과. 새 파일 연결, 24프레임과 대사 순서, 원본 픽셀 기준 잘림/접지/높이, 스킵·재진입 및 첫 주문 한 번 생성을 확인했다. [결과](Stage4OpeningValidation/ReplacementTests.xml), [수정된 고민 7번](Stage4OpeningValidation/Discovery7.png), [고민 8번](Stage4OpeningValidation/Discovery8.png). 실제 렌더 캡처에서도 새 손 자세와 접지를 확인했다.

4번 팻말/카메라 조정: 4번 팻말만 기존 크기의 1.3배(기본 988×247 기준 영역)로 확대하고 화면 정중앙과 이미지 비율을 유지한다. 3초 유지/1초 페이드 후 팻말을 숨긴 다음, 2초 동안 부드러운 가감속으로 카메라 위치와 orthographicSize를 원래 게임플레이 구도로 복귀시킨다. 이후 기존 0.35초 캐릭터 교차 페이드로 플레이어를 복원한다. 이 구간까지 입력/타이머/주문 시작 잠금을 유지하며 Space 스킵은 동일한 정리·한 번 완료 경로를 따른다. 3번 및 다른 스테이지의 팻말/카메라 동작은 변경하지 않는다.

팻말/카메라 검증: 4번 오프닝 테스트 4/4 통과. 팻말 중앙/확대, 팻말 표시 중 카메라 고정, 팻말 종료 후 시야 확대와 입력·시계 잠금 유지, 정상 시작을 확인했다. [결과](Stage4OpeningValidation/CameraTests.xml), [확대 팻말](Stage4OpeningValidation/Banner.png), [카메라 복귀 중](Stage4OpeningValidation/CameraPullback.png).

4번 접지/첫 반응 수정: 연출 캐릭터를 배경 비율 좌표로 따로 배치하지 않고 `Capture()`가 구한 실제 플레이어의 발 위치에 둔다. 줌아웃/교차 페이드/게임 시작까지 동일한 접지점을 유지하며 본체를 순간이동시키지 않는다. 첫 발견 시트의 4·5번(0-based 3·4)은 재생에서 제외하고, 3번 놀람 자세와 기존 `TutorialOpeningSettings.orderExclamation`의 황금색 느낌표를 캐릭터 옆에 0.7초 표시한다. 첫 대사 전에 느낌표를 숨긴 뒤 기본 자세에서 “어? 햄버거 재료들이 왜 이러지...?”를 말하고, 6~8번 고민 → 기존 “이게 어떻게 된 일이지...” → “그 사람 짓이 분명해!”로 이어간다. 원본 24개 프레임은 보존하되 실제 재생은 22개이며 이후 대사와 팻말/줌아웃 순서는 유지한다. 느낌표는 연출 전용으로 주문을 생성하지 않고 스킵/파괴 시 함께 정리된다.

첫 반응/위치 수정 검증: 4번 자동 테스트 4/4 통과. 실제 플레이어와 연출의 접지점 일치, 종료 후 본체 위치 유지, 제외 프레임 미재생, 느낌표가 첫 대사 전에만 표시됨, 8개 대사 순서와 줌아웃 후 한 번 시작을 확인했다. [검증 결과](Stage4OpeningValidation/ReactionAndPositionTests.xml), [느낌표 반응](Stage4OpeningValidation/DiscoveryReaction.png), [새 첫 대사](Stage4OpeningValidation/Dialogue1.png).

4번 재료 클로즈업 추가: `stage4/세 트레이 속 숨은 김과 김치.png`를 `Stage4OpeningSettings.disturbedIngredients`에 연결했다. 첫 “어? 햄버거 재료들이 왜 이러지...?”를 읽은 뒤 말풍선을 숨기고, 기존 이미지/페이드 레이어로 원본 비율을 유지한 재료 컷을 1.5초 보여준다(진입/복귀 각 0.2초 암전 및 0.2초 페이드인). 이후 주방의 다음 대사를 진행한다. 실제 재료/레시피/주문 데이터는 바꾸지 않는다. 원본은 Point/무압축으로 임포트하고 수동 연결은 필요 없다. 확신·분노 시트의 첫 고민 프레임(전체 index 8)을 재생에서 추가 제외해 시트 전환 직후 잠깐 나오는 팔 교차 자세를 생략했다. 따라서 실제 재생 프레임 수는 21개이며 원본 24개는 보존한다. 재료 컷 도중에도 입력/시계 잠금과 Space 스킵 정리를 유지한다.

재료 컷 검증: 4번 오프닝 테스트 5/5 통과. 첫 대사와 다음 대사 사이에만 재료 컷 표시, 대사 숨김, 제외 프레임 미재생, 전체 진행 및 재료 컷 중 스킵 후 정상 복원/첫 주문 한 번 생성을 확인했다. [결과](Stage4OpeningValidation/IngredientsCutTests.xml), [재료 컷 캡처](Stage4OpeningValidation/DisturbedIngredients.png).

3·4번 팻말 형식 통일: 이후 요청에 따라 이전 중앙 배치/4번 1.3배 확대를 해제했다. 현재는 1·2번과 동일하게 상단 중앙 앵커/피벗(.5, 1), 위치(0, -56), 크기 760×190을 적용한다. `Stage2OpeningSettings`의 bannerPosition/bannerSize/bannerHoldSeconds/bannerFadeSeconds를 직접 공유해 기본 3초 유지/1초 페이드를 따른다. 제공된 각 스테이지 이미지와 원본 비율은 유지하고 텍스트는 추가하지 않는다. 4번은 팻말이 사라진 후 기존 2초 카메라 복귀를 유지한다.

팻말 통일 검증: 3·4번 오프닝 테스트 10/10 통과. 두 팻말의 앵커/피벗/위치/크기를 2번 설정과 비교하고 전체 재생·스킵·첫 주문 한 번 시작을 확인했다. [결과](Stage4OpeningValidation/UnifiedBannerTests.xml), [3번 팻말](Stage3OpeningValidation/Banner.png), [4번 팻말](Stage4OpeningValidation/Banner.png).

## 5스테이지 독립 오프닝/시작 연결

- `Stage5_Start`를 직접 Play하거나 `CookAndRun > Stage 5 > Preview Opening` 메뉴로 실행한다. 4번 클리어 없이 테스트 가능하며 저장 해금을 바꾸지 않는다. 선택 화면에서 5번을 고를 때는 기존 해금 조건을 따른다. 기존 씬/프리팹은 재저장하지 않는다.
- 5번 진입만 기존 공용 `Stage1_Start→Kitchen` 임시 경로 대신 `Stage5_Start`에서 재생한다. 3·4번은 기존 경로를 유지한다. 5번 오프닝 동안 기존 `IsStage3OpeningPending` 공용 잠금/RunId를 사용한다.
- 사회자 4대사 → 주방 공개/팬 → 냉장고 앞 5대사 → 좌/우 걷기 → 기존 패널의 STAGE 5 표시 → 시작 위치 인계 순서(약 45초). 기존 `EndingDialogueView`/`CutsceneSpeechLayout`/게임 글꼴과 자동 대사 표시를 재사용한다. 대사는 즉시 표시하고 3~4.5초 읽기 시간을 준다. Space는 전체 스킵, Escape는 선택 화면 복귀다. 부제는 만들지 않는다.
- 완료는 `GameFlowController.CompleteStage5Opening(runId)`로 한 번 요청한다. 현재 5번 준비 씬/회차/로딩 완료만 수락하고 오래된 토큰/중복은 false다. B는 `Stage5OpeningCompleted`를 준비 시 구독하고 OnDisable에서 해제한다. 새 화면은 `IsStage5OpeningReady`를 읽는다. 프론트는 Session을 표시값 조회에만 사용하고 주문/재화/점수를 직접 변경하지 않는다. 기존 `Stage3OpeningCompleting` 배달 주문 이벤트는 5번에서 발생시키지 않는다.
- 본게임은 미구현이므로 완료 후 대결 배경과 두 캐릭터를 유지하는 이동 미리보기만 제공한다. A/D 또는 좌우 화살표로 왼쪽 주방에서 주인공을 움직일 수 있다. 실제 요리/경쟁 AI/점수/주문은 추가하지 않았다. 미리보기 소유자가 `HoldStage5PreviewClock(this,true)`로 시계를 보류하고 OnDisable에서 해제한다. 향후 B가 본게임을 연결할 때 이 미리보기 보류/이동 처리를 대체한다.
- 프론트 파일: `Stage5Opening.cs`, `Stage5OpeningSettings.cs`, `Stage5OpeningSetup.cs`. `Resources/Stage5OpeningSettings`에서 연결값을 읽는다. 연결 메뉴는 `CookAndRun > Stage 5 > Connect Opening Assets`. 원본 실제 파일을 조회해 4×2 표정 시트와 6×3 정지/걷기 시트를 분할한다. 정수 경계를 공유해 1774×887의 나머지 픽셀을 버리지 않고, 불투명 발 픽셀을 피벗으로 맞춘다. 시트별 고정 PPU로 해상도 차이를 맞추며 프레임마다 크기를 바꾸지 않는다.
- 확인된 에셋: `게임쇼 진행자 8포즈 픽셀 스프라이트-4`, `픽셀 셰프의 8프레임 오프닝`, `라이벌 셰프 CEO의 8가지 포즈-5`, `18포즈 픽셀 셰프 스프라이트 시트-2`, `흑색 셰프 라이벌의 18프레임 픽셀 시트-6`, `빈 무대의 황금빛 스포트라이트`. 주인공은 흰 조리복/밝은 모자, 대표는 검은 조리복/더블버거 모자다. 주인공 걷기 13~18번은 왼쪽, 대표 걷기 7~12번은 오른쪽으로 그려져 있어 flipX를 중복 적용하지 않는다.
- 대결 배경은 실제 확인한 `stage5/ChatGPT 이미지 2026년 11월 23일 오후 05_11_27.png`(2048×341)를 연결했다. 배경 비율을 유지하고 중앙 냉장고 앞 x=46.6%/53.7%, 발 높이=18%에 두 사람을 배치한다. 대화 후 양옆 조립 작업대 x=37.1%/61.6%까지 걸어간 뒤 팻말과 시작 신호를 진행한다. 카메라는 배경 경계를 벗어나지 않는다. 위치/크기는 설정 에셋에서 조정 가능하다.
- `Stage5OpeningTests`는 이전 클리어 없이 사회자 재생, 원본 픽셀 접지/임포트, 전체 진행/시작 한 번, 스킵·재진입을 검증한다. 대결 배경이 없으면 전체 진행/스킵 테스트 2개는 이유를 표시하고 건너뛴다. 기존 `LaterStageClearTests`의 5번 임시 배달 클리어 가정은 제거하고 4번을 유지한다.

- 배경 연결 후 실행 확인: `Stage5OpeningTests` 5개 모두 통과했다. 이전 클리어 없는 직접 진입, 9개 대사 순서, 약 45초 전체 재생, 카메라 경계, 고정 캐릭터 스케일/발 높이, 양쪽 조립대 도착 좌표, 시작 한 번, 사회자/걷기 중 스킵과 재진입 정리를 검증한다. `Stage5OpeningValidation/Stage5Tests.xml`과 대사/시작 캡처를 보관한다. 실제 5번 요리·점수·경쟁 AI는 여전히 구현 범위 밖이며 시작 이후는 이동 미리보기다.

- 연출 수정: 마지막 대사는 “그럼, 실력으로 보여드리죠!”다. 주방은 상하 15% 레터박스와 배경 전체 높이를 사용하는 넓은 구도로 표시한다. 대화 후 방향 전환 → 두 인물이 걷는 동안 중앙 카메라 유지/페이드아웃 → 암전 중 조립대 구도로 전환 → 0.8초 페이드인 → STAGE 5 → 시작 순서다. 스킵은 Arrival(재등장) 중에도 같은 완료 경로를 사용한다.

- 말풍선 누락 수정: 주방 전환 때 생성하던 검정 지우기용 추가 카메라와 부분 viewport를 제거했다. 전체 화면 단일 카메라의 orthographicSize로 같은 넓은 구도를 유지하고 검정 배경색으로 상하 여백을 만든다. Overlay Canvas는 씬 루트에 두고 연출 파괴 시 함께 제거한다. `GameViewActuallyRendersDialogue`는 렌더 방식을 바꾸는 기존 캡처와 달리 실제 프레임 끝의 ScreenCapture로 사회자/대표 말풍선을 검사한다. 이 테스트는 `-batchmode` 없이 실행하며 batch에서는 이유를 표시하고 건너뛴다.

- 기존 4번 주방의 조리대/인물 관계를 참고해 5번 캐릭터 키를 배경 높이의 42%→27%, 발바닥 높이를 6.5%→18%로 보정했다. 두 캐릭터는 같은 접지선을 사용한다. 이동 시간은 3→2.4초(속도 약 25% 증가), 걷기 프레임은 이동 거리에 연동해 모션을 유지한다.

- 최신 검증: 크기/발 위치/걷기 시간 수정 후 전체 진행 테스트 통과(`PlacementTests.xml`). 실제 Game View 사회자·대표 말풍선 픽셀 검사도 통과(`GameViewTests.xml`, `GameView-사회자.png`, `GameView-대표.png`). GUI 테스트는 에디터가 백그라운드에 있어도 프레임이 진행되도록 테스트 내에서 runInBackground를 켠다.

## 전체 스테이지 에디터 컷신 미리보기

- Unity 상단 `CookAndRun > Stage 1~5 > Preview Opening / Preview Ending`으로 직접 재생한다. 튜토리얼도 `CookAndRun > Tutorial > Preview Opening / Preview Ending`이며, 종료 미리보기는 기존 완료 후 지도 소개다. Play 중에는 메뉴가 비활성화되므로 정지 후 다른 연출을 선택한다.
- `StageCutscenePreview`는 저장된 씬을 재구성하지 않고 `playModeStartScene`만 일시 지정한다. Play 종료 후 기존 지정값으로 복원한다. 1번 오프닝은 선택 화면의 클리어 조건 없이 A의 전용 에디터 진입 경로로 예약한다. 2~5번은 기존 직접 진입을 재사용한다.
- 엔딩 1~3은 기존 개별 연출, 4~5는 현재 구현된 공통 암전/결과 전환이다. 4~5의 새로운 스토리나 이미지/대사는 만들지 않는다. 미리보기는 플레이를 완료할 필요 없이 엔딩 예약 상태에서 시작한다.
- A의 `BeginEditorCutscenePreview(int)`는 UNITY_EDITOR에서만 제공된다. 0은 영구 저장 차단, -1은 1번 오프닝, -2는 튜토리얼, -3은 튜토리얼 완료 후 지도 소개, 1~5는 엔딩이다. 에디터 메뉴가 Play 진입 시 0으로 먼저 설정하고 준비 완료까지 요청을 재시도한다. 합성 0원 주문은 새 메모리 세션에만 추가하며 저장 재화/클리어/구매를 덮어쓰지 않는다. `SaveProgress`와 `RecordStageClear`는 이 미리보기 인스턴스에서 저장하지 않는다. 실제 빌드에는 이 API와 분기가 포함되지 않는다.
- 기존 2~5번 진입 씬의 `StageSelectionCanvas`(초록색 준비 안내와 돌아가기)는 비활성화했다. 씬 안의 기존 오브젝트/연결은 보존하고 연출과 게임 입력에는 영향을 주지 않는다.

- 검증: `StageCutscenePreviewTests` 3개 통과. 1~5번 엔딩 예약/스킵/성공 결과 및 저장 재화·클리어 보존, 미해금 1번 오프닝 진입, 튜토리얼 완료 지도 소개를 확인했다. 결과는 `CutscenePreviewValidation/Tests.xml`에 보관한다.


## 연출 스킵 및 말풍선 (2026-11-24)

- 튜토리얼과 1~5번 오프닝, 구현된 1~3번 엔딩은 재생 중 Space로 현재 연출을 건너뛴다. 시스템 메뉴가 열린 동안에는 입력을 무시한다. 튜토리얼의 조작 안내와 첫 주문 확인 단계는 유지한다.
- 프론트는 `KitchenOpening.Skip()` / `Stage1Opening.Skip()`을 재생 중 호출할 수 있다. 인자와 반환값은 없으며 재생 전·복원 후 요청은 무시한다. 기존 복원/완료 경로가 입력·카메라를 복구하므로 화면에서 시간·재화·주문 시작을 중복 변경하지 않는다. 다른 오프닝/엔딩은 기존 `Skip()` 연결을 유지한다.
- 배달 1인칭 연출도 Space로 현재 호출/전달 연출을 끝낸다. 마지막 자세와 문 상태를 적용한 뒤 기존 Controller 흐름으로 반환하며 결과 판정·정산을 추가로 호출하지 않는다.
- 스토리 공통 말풍선은 실제 텍스트 폭/줄 높이에 따라 크기를 정한다. 짧은 대사는 작게, 긴 대사는 줄바꿈에 필요한 높이를 확보한다. 기존 씬·PNG는 보존한다.
- 배달 달리기 클립은 `Assets/Sprites/Player/픽셀 배달원의 6프레임 질주.png`의 3×2 프레임을 위쪽 왼쪽부터 사용한다. 분할/피벗/PPU는 meta에서 설정하며 기존 대기·걷기 컨트롤러 연결을 유지한다.

## 5번 최종 엔딩 (2026-11-24)

- 5번 성공 예약은 `IsStage5EndingPending`/`GameplayLoadingBridge.Stage5EndingToken`으로 읽는다. 현재 A의 기존 성공 기준(실제 정산 한 건)을 재사용하며 아직 없는 요리 대결 AI/점수 규칙은 추가하지 않는다. 시간 종료 성공도 결과 표시 전에 같은 엔딩을 거치고 실패는 기존 흐름을 유지한다.
- 엔딩 프론트는 암전·스킵·정리 뒤 `CompleteStage5Ending(runId)`만 호출한다. true면 기존 결과/클리어 저장/ChapterEnded가 한 번 발생한다. 실패/이전 토큰/중복/로딩은 false다. 화면에서 보상·시계·다음 주문을 중복 변경하지 않는다.
- `Changed`는 활성화 때 구독하고 비활성화 때 해제하며 새 화면은 현재 상태를 즉시 읽는다. `CurrentRunToken`은 종료 UI가 현재 회차인지 확인하는 읽기 전용 값(없으면 -1)이다.
- `SceneTransition`의 공통 암전은 5번 예약을 직접 완료하지 않는다. `Stage5Ending`이 지정된 스토리 또는 스킵을 마친 뒤 기존 결과 HUD로 반환하며, HUD가 없는 독립 미리보기는 검정 화면의 `타이틀로` 버튼으로 끝낸다.
- 상세 에셋·조정 항목·미리보기·검증 범위: [Stage5-Ending.md](Stage5-Ending.md).

## stage_op_ed + stage4/stage5 통합 연결 (2026-11-25)

이 절은 앞선 독립 5번 오프닝 프리뷰 설명보다 우선한다.

- 일반 선택/`Stage5_Start` 직접 실행은 `StartStudioFinal()`이 실제 결승 세션을 준비하고 `Stage5Opening`을 재생한다. `CompleteStage5Opening(runId)`는 현재 토큰을 한 번만 수락하여 `Stage5OpeningCompleted`를 알리고 `Stage5_Kitchen`으로 이동한다.
- B는 `Stage5OpeningCompleted`를 활성화 때 구독하고 비활성화 때 해제한다. 새 화면은 `IsStage5OpeningReady`를 읽는다. 이벤트에서 세션/주문을 다시 생성하지 않는다. 전용 주방의 기존 Run이 실제 주문을 준비한다.
- 주방 카메라/규칙 안내 완료는 `CompleteStage5KitchenIntroduction(runId)`로 분리한다. 컷신 완료와 혼용하지 않는다. 상대 게이지는 컷신·로딩·주방 소개 중 멈추며 실제 조리와 배달 때 기존 규칙대로 진행한다.
- 실제 세 대기실 승리 결과를 얻었을 때만 `IsStage5EndingPending`을 예약한다. 실패는 기존 실패/재도전 경로로 전달한다. 승리 엔딩 완료 전에는 클리어 저장과 `ChapterEnded`를 보내지 않으며, `CompleteStage5Ending(runId)` 수락 시 기존 결과를 한 번만 게시한다. 재화/보상을 추가 지급하지 않는다.
- `CookAndRun/Stage */Preview Opening`, `Preview Ending` 메뉴는 유지한다. 에디터 프리뷰는 `IsEditorCutscenePreview`로 구분하며 영구 재화·클리어 저장을 막는다. 5번 오프닝 프리뷰는 독립 이동 확인 화면에 머문다. 5번 엔딩 프리뷰는 A 내부에서 0원짜리 세 방 성공을 준비하며 실제 경기의 승리 규칙을 변경하지 않는다.
- 5번의 기존 완성 주방은 `Stage5_Kitchen`에 보존한다. `Stage5_Start`는 기존 컷신 씬을 사용한다. 동일 GUID/동일 내용으로 중복된 구 위치 에셋은 정리하고 `stage5`의 정리된 에셋 위치와 원래 GUID를 유지한다.

## Stage 4 주방 트레이 방해 (2026-11-18)

- 선택 화면은 기존 Stage 3 클리어 후 Stage 4를 해금한다. 기존 `TrySelectStage(4)` 버튼 연결로 `Kitchen`에 직접 진입하며 구매·재화는 보존한다. Stage 5는 계속 비활성이다. Stage 4의 새 배달·주문·엔딩은 이번 범위에 추가하지 않았다.
- `KitchenCookingSetup`이 `KitchenTraySabotage.Connect`로 기존 플레이어·배경·조리 설정을 연결한다. 본편 4번 + Kitchen + 진행 가능한 시간에만 동작한다. 트레이 3개 미만에서는 대기하고, 3개 이상이면 패티 조리대 오른쪽 문 열기 → 등장 → 바닥에서 접근 → 트레이를 들어 엎기 → 왼쪽 화면 밖으로 도주를 한 회차에 한 번 재생한다. 튜토리얼·1~3번은 발동하지 않는다.
- 엎기 순간 `PattyTrayStock.SpillAll()`이 현재 트레이 패티만 제거하고 `Changed`로 기존 표시를 갱신한다. 인벤토리·조립 중 재료·이후 입고는 변경하지 않는다. 조립 씬에서는 표시·진행을 멈추며 주방 복귀 시 같은 작업을 이어 쓴다. `Stage_Select`/새 회차는 일회성 작업을 초기화한다. 일시정지·로딩·다른 입력 차단에서는 진행하지 않는다.
- `Resources/Stage4Sabotage/Settings.asset`에서 문 영역(2048×682 맵의 아래쪽 원점), 열기 0.45초·등장 0.9초·닫기 0.3초, 접근 속도 3·도주 속도 7(월드 단위/초), 손 뻗기/들기/엎기 1.6초·흩어짐 0.8초를 조절한다. 실제 바닥 이동 거리로 걷기/도주 프레임과 발소리를 갱신하고 플레이어와 같은 레이어 충돌 규칙으로 벽을 검사한다. 문은 원본 배경의 해당 부분을 별도 스프라이트로 여닫으며 배경 원본은 변경하지 않는다.

### Stage 4 조립 방해와 배달 추격 확장

- `TrySelectStage(4)`의 회차 준비와 `Stage4Run`을 사용한다. 새 회차의 `Stage1Batch.InitializeStage4`가 `Stage4Orders`에서 패티 없는 8겹 버거 세트, 기본 버거 세트, 기본 햄버거와 콜라 주문을 유형별로 한 건씩 뽑는다. 선택된 각 주문에 다섯 주민의 고유 ID 중 다른 하나를 배정하고 표시 순서를 섞는다. 콜라가 있는 주문은 포장 가능한 일반·제로 캔/페트 4종 중 하나를 1개로 확정하고 한 회차 안에서 종류가 겹치지 않게 뽑는다. 주문 문구와 포장·배달의 음식 ID는 확정된 종류를 사용한다. 한 번 뽑은 주문은 같은 배달 세션에서 주방·포장·배달까지 유지한다.
- 8겹 버거는 밑번과 윗번을 포함해 재료 8개다. 기본 유형은 공용 기본 레시피와 Stage 1의 치즈·토마토 추가 변형을 사용한다. 세 주문은 모두 직접 전달한다. 주문서는 NPC ID로 인상착의를 찾으며 Stage 4 미니맵에는 정답 마커가 없다. 플레이어가 고른 주문은 방문한 NPC에 따라 자동으로 바뀌지 않는다. 전달 확정에는 상호작용 중인 NPC의 고유 ID를 넘기며, 일치하지 않으면 기존 100% 오배달 감액을 적용한다. Stage 4 주문은 `ignoreBurgerLayerOrder`로 층 순서를 무시하고 `strictBurgerRecipe`로 주문하지 않은 방해 재료까지 종류·수량을 비교한다. Stage 4 주방·햄버거 조립의 공용 주문창은 Stage 2 한국인 주문과 같은 음식·구성 재료 카드로 이름과 수량을 표시한다. 카드 아래의 요청 문장은 생략하며, 배달 화면에서 인상착의·직접 전달·요청 문구를 확인할 수 있다.
- 각 조립 슬롯의 첫 유효 재료 입력에서 방해 1회 또는 2회와 발동 입력 순번을 정한다. 성공한 재료 추가만 순번을 진행한다. 일반 재료와 소스 모두 같은 한도를 사용하며, 방해가 발동하면 장난감 자동차 → 김치 → 두부 → 김 순서로 순환한다. 슬롯 이동과 되돌리기는 이미 기록한 순번이나 발동 횟수를 바꾸지 않는다. 유효 재료를 충분히 올리기 전에 완성하면 기존 방식대로 남은 방해를 한 층씩 보여 주고 저장을 보류하며, 되돌린 뒤 정상 조립할 수 있다. 완성품 저장 또는 새 회차 시작 때 조립 상태를 초기화한다. Stage 4는 기존 주방·포장·배달 정산을 사용한다.
- 주방 트레이 엎기는 기존 서랍 표시 대신 패티 조리대 오른쪽 문 출입을 사용한다. 기존 패티 수량만 차감하며 임계값·회차 제한·재발 대기는 Inspector의 `Stage4Sabotage/Settings`에서 변경한다. 조립 왕복은 같은 진행을 보존하고 주방에서 배달이나 다른 화면으로 떠나는 중에는 진행 중 연출을 종료한다.
- 첫 위장 배달은 공원 12번지의 하늘색 비니 주민에게 시작한다. 직원이 화면에 보이고 조작할 수 있을 때부터 접근 게이지를 10초간 표시한다. 직원은 기존 Stage4_Courier_Parcel_Handoff 자세를 사용한다. 배달을 받는 주민 한 명은 직원 쪽을 바라보는 대기 자세로 접근 게이지가 진행되는 동안 제자리에 선다. 연출용 봉투는 직원에서 해당 주민 앞으로 한 번 옮기고 기존 시점에 숨긴다. 접근 시간이 다 되거나 추격이 시작되면 주민의 호흡과 눈 깜빡임을 이어서 재생한다. 플레이어 주문과 봉투는 변경하지 않는다.
- 범위 안에 들어오면 TryBeginStage4CourierChase가 발 위치에서 도주를 시작한다. 프론트는 TickStage4CourierChase에 초 단위 프레임 시간, 플레이어 X, 보도 기준 높이에서 공원 충돌체를 확인하는 함수를 전달한다. Stage 3의 NeighborhoodTugState가 같은 속도·피로·점프·경계 규칙으로 이동을 갱신하고 화면은 Session.Stage4CourierChase를 읽는다. 공원 충돌체는 맵 끝과 같은 방식으로 회피한다. Stage 3의 가방 탈취·줄다리기·전봇대와 담벽 접점은 Stage 3에서 연결한다.
- 추격 중이거나 배달 세 건 성공 후 재포획을 기다릴 때는 F를 잡기에만 사용한다. 월드 주문 요청사항 창을 펼쳐도 기존 잡기 범위에서 F로 포획할 수 있고 창을 유지한다. 범위 밖에서는 배달 안내와 NPC 상호작용을 막는다. 잡기 범위의 F를 TryBindStage4Courier가 수락하면 포박 위치에서 Stage4_Rival_Courier_Rope_Struggle을 12초간 반복한다. 1인칭 봉투 선택과 전달 중에도 포박 시간을 진행한다. 해제 시 잡힌 위치에서 월드 거리가 가장 가까운 주민을 선택하고, 그 주민 앞에 도착한 프레임에 위장 배달과 10초 게이지를 다시 시작한다. 일시정지와 로딩 중에는 두 타이머를 멈춘다. 도주, 포박, 재방문 대상, 복귀, 위장 배달 상태는 씬 왕복에서 유지하고 재도전에서 초기화한다.
- 도주 중 플레이어와의 가로 거리가 기본 8 월드 단위 이상으로 1초 유지되면, 직원이 지상에 있을 때 TryEndStage4CourierChase에 기대 포박 상태 false를 전달한다. 성공하면 현재 위치에서 가장 가까운 주민에게 달려가 도착 때 기존 위장 배달과 10초 게이지를 시작한다. 거리가 좁아지면 이탈 시간을 다시 센다. 거리와 시간은 DeliveryPursuit Inspector에서 설정한다.
- Stage 4 1인칭 배달에서는 진행 중인 접근·포박 게이지를 오른쪽 상단에 고정한다. 주문서가 펼쳐져 있으면 남은 가로 공간에 맞춰 게이지 크기를 제한한다. 시점 전환은 기존 타이머 값이나 봉투 처리를 바꾸지 않는다.
- TryClearStage4는 주문 정산 직후와 포획 직후 호출한다. 주문 세 건을 모두 정확하게 완료하고 현재 포박 중이면 결과를 한 번 확정한다. 미포획이면 주문 기록과 이동을 유지하고 월드 HUD에 ‘경쟁사 직원을 잡으세요!’를 표시한다. 스테이지 전체 제한 시간이 끝날 때도 두 조건을 모두 충족해야 성공한다.

### 스테이지 선택 잠금 완화

- `IsStageUnlocked`는 클리어 기록과 관계없이 기존 플레이가 연결된 0~4번을 허용한다. `TrySelectStage`와 기존 선택 버튼은 같은 기준을 사용한다. 미연결 5번은 이전과 같이 비활성 상태다.
- 실제 클리어 기록과 표시, 기존 스테이지 진입 씬과 첫 선택 화면 소개는 유지한다.


### Stage 4 독립 패티 트레이와 왼쪽 퇴장

- `KitchenCookingSetup`은 `PattyTrayStation`을 먼저 설치한 뒤 `KitchenTraySabotage.Connect(..., station)`으로 연결한다. 4번 외 스테이지는 연결하지 않으므로 공용 배경·트레이·표시 경로를 그대로 사용한다.
- `Settings.restoredCountertop`의 지정 영역만 Stage 4 전용 조리대 배경 패치로 사용한다. 원래 배경의 트레이는 동일한 픽셀/형태의 독립 다각형 스프라이트로 분리한다. 공용 `verification_restored.png`와 Kitchen 씬은 덮어쓰지 않는다.
- `PattyTrayStation.BindTrayPresentation`은 저장소를 변경하지 않고 기존 패티 표시 루트만 트레이의 월드 위치/회전에 맞춘다. 루트는 기존 씬 소유를 유지해 씬 해제 시 함께 제거된다. Kitchen 재진입에서는 새 표시 루트를 같은 트레이 자세에 다시 연결한다.
- 손 접점은 `trayHandPixels`로 지정한다. 잡은 뒤에는 트레이 접점이 손 접점과 일치하고, 실제 패티도 같은 자세를 따른다. 설정 각도(기본 70도)를 넘어 처음 기울어지는 순간 전체 패티의 실제 월드 위치/회전을 복사한 뒤 기존 `SpillAll()`을 한 번 호출한다. 개수를 8개로 제한하지 않는다. 그 이후 새로 입고된 패티는 기존 규칙대로 보존한다.
- 직원은 문 쪽으로 복귀하지 않고 기존 충돌 검사로 왼쪽으로 달린다. 실제 카메라에서 스프라이트 전체가 벗어나면 숨긴다. 빈 트레이는 0.45초 동안 원래 조리대 위치로 되돌아오며 일시정지·조립 왕복은 진행을 멈춘다. 회차 초기화와 조리 화면 이탈은 진행 중 표시를 정리한다.


### Stage 4 투척과 넓은 화면 퇴장 보완

- 이전 빈 트레이의 위치 보간 복귀 대신, 손을 펼쳐 놓는 순간 고정한 초기 위치/속도/각속도로 비행한다. 기존 `PattyTrayStock.SpillAll()`은 해당 순간에 한 번만 호출하며 발동 조건은 유지한다. 비행 중 신규 입고는 고정 `trayHome` 표시 루트에 연결하고, 착지 후 실제 트레이 표시 루트로 다시 연결한다.
- `Settings.glassHoldSeconds`는 패티가 화면 유리에 닿아 붙은 뒤 미끄러지기까지의 시간(기본 0.61초)이다. Inspector에서 초 단위로 조절한다.
- `Settings.trayReturnSeconds`는 현재 독립 비행/착지 시간(기본 0.9초)이다. 실제 패티의 초기 위치/회전은 투척 순간의 원본 표시에서 복사하며 수량은 제한하지 않는다. 그 외 조리·인벤토리 데이터는 변경하지 않는다.
- NPC 퇴장의 `MoveAlongFloor(..., leavingScreen: true)`만 지도의 X 제한과 투명 `SideConfider1` Cast를 제외한다. 플레이어 Collider를 끄거나 실제 기구/장애물을 무시하지 않는다. 카메라 경계 목표점은 매 프레임 다시 계산하고, 전체 Bounds의 8개 모서리가 왼쪽 밖으로 나간 뒤 종료한다. 일반 접근/다른 스테이지는 기존 충돌 처리를 유지한다.
- 시작 시 완전히 가린 출입 포즈를 먼저 설정한 뒤 표시하고 문 안/앞 공간의 마스크로 점진적으로 드러낸다. 크기 확대나 가림 해제에 따른 첫 프레임 튐을 없앴다. 실제 녹화와 검증 범위는 [검증 문서](Verification/Stage4RivalThrow/Verification.md)를 참고한다.


### Stage 4 엎드린 등장과 일어나기 연결

- `Settings.crawlRiseAtlas`는 4개 기어가기/4개 일어나기 포즈를 담는다. `OpeningDoor` 중에도 엎드린 이미지가 보이며 기어가기 시간을 누적하고, `Crawling`이 끝나면 `Rising`에서 같은 위치/배율로 일어난 뒤 기존 접근·투척·도주를 사용한다. 공개 발생 조건과 수량 처리는 바꾸지 않았다.
- 기본 문 열기 0.15초, 문 닫기 0.12초, 기어가기 0.30초(속도 비율 0.90), 일어나기 0.30초다. 접근과 트레이를 잡고 해제하기까지는 각각 0.05초, 몸 전체가 왼쪽 경계를 벗어날 때까지의 도주 목표는 0.20초다. 경로가 열린 상태에서 접근부터 퇴장까지 총 0.30초다. 문을 닫는 동안 기상이 시작되며, 트레이 해제와 패티 비행은 같은 프레임에 시작한다. 일시정지/조립 씬 왕복은 나뉜 두 단계의 진행과 자세를 보존한다. 회차 초기화는 기어가기 시간과 두 몸 영역 표시를 함께 정리한다.
- 문 뒤/앞에 같은 포즈와 Transform을 가진 스프라이트의 각 영역만 마스크로 표시한다. 문 밖으로 나온 얼굴이 문짝에 다시 가려지는 현상을 없애고, 떠오름/회전/크기 보간 없이 프레임별 접촉 피벗을 고정한다. 새 에셋/프롬프트와 실제 실행 영상은 기존 Stage4Sabotage README 및 검증 문서를 참고한다.


## 2026-11-19 Stage 4 시작 씬 연결

- 기존 선택 버튼의 `StageSelectionScreen.SelectStage(4)` → `GameFlowController.TrySelectStage(4)` 연결과 `IsStageUnlocked(4)` 판정을 그대로 사용한다. 4번 회차를 준비한 후 등록된 `Stage4_Start`를 로드한다. 다른 번호의 연결·해금 조건은 변경하지 않는다.
- 공통 로더는 `Stage4_Start`를 지나 Kitchen까지 같은 로딩 화면을 유지한다. `Stage4_Start`의 준비 중 Canvas는 비활성화한다. 선택한 4번 `RunId`를 유지하고, 영업 시계는 Kitchen 로딩 종료 뒤 기존 `StartWhenReady`에서 시작한다.
- 공통 로더 없이 `Stage4_Start`에 도착하면 기존 자동 진입 담당 `Stage3Opening`이 로드가 끝난 뒤 `GameplayLoadingBridge.ContinueStage4StartToKitchen()`을 한 번 호출한다. 인자는 없고, true일 때만 Kitchen 로딩을 시작한다. 다른 씬·다른 회차·이미 시작한 회차·로딩/중복 요청은 false이며 상태를 유지한다. 에디터에서 직접 Play할 때 4번 회차가 없으면 새로 준비한다.
- Kitchen의 기존 Stage 4 설정, `Stage4Run`과 패티 트레이 방해 연결을 재사용한다. **미끄러짐은 사용자 지시에 따라 추가하지 않는다.** 기존 미커밋 연출 작업과 별도 씬 변경은 보존한다.

### Stage 4 공원 배달

- Kitchen의 출발 버튼은 현재 회차 주문과 포장 봉투를 유지한 채 Stage4_Delivery를 연다. Stage4Orders의 기존 주소 ID와 공원 입구의 다섯 상호작용 기준점을 연결한다.
- 공원에서는 10·12·12-2·14·16번지 표지 옆에 주민이 대기한다. 가까운 주민에게 F를 누르면 실제 주민의 대기 스프라이트와 공원 원화의 해당 위치를 공용 1인칭 프리팹에 표시한다. 직접 전달은 기존 봉투 선택과 NPC ID 기반 정산을 사용한다. 확인 또는 취소 뒤 월드 위치와 이동 입력을 복원한다.
- Stage 4 클리어 확인은 Stage4_Delivery에서 현재 회차의 성공 결과를 승인하고 스테이지 선택 화면으로 이동한다.

- Practice 씬의 Stage4PracticeEntry가 Start에서 GameFlowController.TryStartStage4DeliveryPractice()를 호출해 공원으로 전환한다. 씬을 에디터에서 열고 바로 Play하는 경우에도 같은 경로로 시작한다. 배달 Run은 기존 Stage 4 주문 세 건과 주문에 맞는 연습 봉투를 미리 준비한다. 12번지 접근 제한과 추격은 본편과 같다. 재도전은 공원으로 복귀하고, 연습을 마치거나 종료하면 Stage_Select에서 이전 재화·해금 상태를 복원한다.

### 공원 배달까지 반영한 최종 연결

- `origin/stage4`의 공원 배달·경쟁사 직원·주방 방해 기능을 기존 최종전과 함께 사용한다. 선택 화면은 구현된 0~5번을 클리어 기록과 관계없이 열 수 있다. 이전 절의 ‘4번 준비 중’, ‘5번 미구현’, 해금 제한 설명은 이 통합에서는 적용하지 않는다.
- 4번 선택은 `StartStage3Opening(4)` → `Stage4_Start` → `Kitchen`으로 이어진다. 직접 시작 씬을 실행해도 `ContinueStage4StartToKitchen()`이 같은 오프닝 경로를 사용한다. 회차 ID는 전환 중 유지되며 오프닝 동안 입력·조리·영업 시계는 잠긴다.
- A의 `RunReset`에서 기존 `Stage4Sabotage/Stage4Run`을 준비한다. B는 `Stage3OpeningCompleting`을 구독하여 오프닝 종료 때 공원 전용 주문을 한 번만 초기화한다. 재진입 시 새 회차를 사용하며 일반 주방 왕복은 주문·봉투·방해 상태를 유지한다. 새로운 화면은 `Stage1Run.Batch`와 `Session`의 현재 값을 읽고 완료 이벤트를 다시 실행하지 않는다.
- 공원 주문은 기존 규칙대로 세 종류의 정식, 총 패티 최소 세 개 조건, 주민 추첨과 인상착의 판정, 김·김치 및 서랍/트레이 방해를 유지한다. `TryDeliverAccepted`는 `chosenPayment`(최종전 결제 방식)와 `actualRecipientId`(공원 실제 주민 ID)를 각각 받는다. 공원 연결부는 `actualRecipientId:` 이름 인자로 전달하여 최종전 결제 판정과 혼용하지 않는다.
- 4번은 세 건 정확한 배달과 경쟁사 직원 포획이 모두 필요하다. `Stage4AwaitingCourierCapture`이면 세 건을 마쳤어도 진행한다. 10초 접근 제한·추격·포박·추격 이탈 후 재배달은 원본 공원 규칙을 사용한다. 프론트는 별도로 시간을 더하거나 재화를 정산하지 않는다.
- `TryClearStage4()`가 수락되면 엔딩 예약 없이 `IsStageClearPending`과 기존 결산창을 표시한다. 결산 확인은 `ConfirmStageClear(runId)`로 클리어를 기록하고 스테이지 선택으로 돌아간다. 이전 토큰·중복 요청은 거절하며 보상을 중복 지급하지 않는다. 연습 모드는 기록·재화를 영구 저장하지 않는다.
- 4번 `Preview Ending` 메뉴는 아직 없는 엔딩을 만들지 않고 결산을 바로 미리 보여 준다. 에디터 메모리에서 세 건의 0원 정산과 포획을 준비하며, 실제 플레이와 영구 저장에는 반영하지 않는다.
- 5번은 마지막 손님의 전달/반응이 닫힌 뒤 기존 승리 엔딩을 재생하고 결산을 보여 준다. 상대 선착·가방 탈취·오배달 실패는 엔딩을 건너뛰며 재도전 시 오프닝과 새 경기로 돌아간다.

### 병합 검증 범위 (Unity 6000.0.65f1)

- 격리된 `Test` 작업 폴더에서 `Assets/Tests/BackendA`의 EditMode 테스트를 실행했다. 1·2·3번 실제 배달 → 클리어 확인 → 엔딩, 4번 오프닝 → 공원 배달·포획 → 결산, 5번 실제 조리·포장·세 대기실 배달 → 마지막 반응 → 엔딩을 검증한다.
- 4번 직접 시작, 연습 모드 저장 분리, 잘못된 주민 전달, 접근 제한 시간 초과와 재도전, 주방 방해 상태 유지도 검사한다. 프리뷰는 1~5번을 연속 실행하고 저장값·재화·클리어 기록이 바뀌지 않는지 검사한다.
- 자동 검증은 batchmode로 실행한다. 수동 GUI 조작이나 최종 화면의 육안 검수를 수행했다는 의미는 아니다. Unity 직렬화 파일의 기존 공백은 보존하고 C#·문서 충돌 표식, 에셋 GUID 및 경로 대소문자 중복을 별도로 검사한다.

- 최종 결과: 공원 병합 이후 네 차례의 표적 실행에서 중복을 제외한 38개 검사의 마지막 결과가 모두 통과했다. 마지막 회귀 묶음은 29개 중 28개 통과 후, 실제 폴더 대소문자 정리를 적용하여 남은 에셋 경로 검사 1개도 재실행 통과했다.

### 모든 배달 씬의 ESC 메뉴와 주방 이동 속도 (2026-11-25)

- 기존 `GlobalPauseMenu`를 튜토리얼·1~5번 배달과 기존 배달 연습 맵에서도 사용한다. ESC 열기/닫기와 재개 버튼은 `GameFlowController.SetSystemMenuOpen`을 통하며 시간·재화·주문을 초기화하지 않는다. 조립/로딩 등 입력을 소유한 모달에서는 기존 닫기 처리를 유지한다.
- `PlayerMovement.Awake`는 주방과 배달 모두 `GameplayLoadingBridge.GameplayMovementSpeeds(sceneName)`에서 월드 단위/초 값을 읽는다. 현재 값은 튜토리얼 주방만 걷기 4/달리기 5.6이고, 튜토리얼 배달과 1~5번 주방·배달은 최종전 기준 5/7이다(아래 「달리기 재생 속도 (2026-12-06 되돌림)」 참고). 학교의 과거 걷기 전용 설정도 진입 때 해제되며 Shift 달리기를 허용한다. 메뉴 중에는 이동 입력과 수평 속도를 차단한다.
- 기존 메뉴 버튼의 콜백이 반복문의 마지막 인덱스를 참조하던 문제도 수정하여 재개·재도전 등의 지정 동작을 실행한다.
- `DeliveryPauseMovementTests`는 모든 배달/연습 씬 이름에서 실제 ESC 처리, 기존 메뉴 표시, 정지/재개와 이동 속도 초기화를 검사한다. 별도 UI나 프리팹을 만들지 않는다.
- 검증 결과: Unity 6000.0.65f1 EditMode `EveryDeliveryUsesKitchenSpeedsAndExistingEscapeMenu` 통과. 하나의 통합 검사에서 튜토리얼·1~5번·1/3번 연습의 8개 씬 경로를 확인했다.

### 배달 이동의 화면 배율 보정

- 월드 속도만 통일하면 주방(기본 orthographicSize 5.1)보다 확대된 일반 배달(3)에서 화면상 약 1.7배 빨라진다. `PlayerMovement.MovementSpeedScale`은 현재 배달 카메라 크기를 주방 기준 시야로 나눈 값으로 실제 물리 이동량을 보정한다. 주방은 그대로이며 튜토리얼·학교·최종전과 연습 맵에도 각각의 카메라 배율을 적용한다. 좁은 화면에서는 주방과 같은 16:9 기준 보정을 사용한다.
- 일반 배달의 16:9 기준 실제 걷기/달리기는 약 2.35/3.29 월드 단위/초다. 화면에 투영한 이동 거리/초는 주방의 4/5.6과 같다. 발소리의 달리기 판정·보폭도 같은 배율을 적용한다.
- 통합 검사는 각 배달 맵의 실제 Rigidbody2D 수평 속도를 카메라 화면 좌표로 투영하여 걷기·달리기를 주방 기준과 비교한다(16:9, 4:3, 21:9).

### 최종전 플레이 시작 위치

- 5번 오프닝 후 첫 주방 진입과 재도전은 플레이어 주방(왼쪽 조리 구역)의 중앙 X에서 시작한다. 높이·바닥 정렬은 기존 배치를 사용한다. 배달 후 복귀는 기존 위치 복원 경로를 유지한다.
- `StudioRetryJourneyTests`의 실제 시작·메뉴 재도전·실패 재도전 흐름에서 안내 종료 후 중앙 배치를 함께 검증한다.

### CookAndRun 메뉴 정리와 개별 플레이

- `CookAndRun > 플레이`에서 0 튜토리얼, 1 아파트, 2 학교, 3 주택가, 4 공원, 5 최종전을 선택하면 오프닝부터 본편 플레이로 진입한다. 기존 주택가 배달 연습은 하위 `배달 연습`에 있다. 실행 중에는 새 개별 플레이/프리뷰 메뉴가 비활성화된다.
- `연출 미리보기`는 단계별 오프닝/엔딩으로 통합했다. 4번은 `결산 (엔딩 없음)`, 튜토리얼 종료는 `완료 후 지도 소개`로 표시한다. 5번 오프닝도 같은 프리뷰 실행기를 사용한다.
- 씬·에셋 변경 명령은 `개발 도구` 아래 단계/상점/배달/조립/조리로 묶고 기존 버전별 배달 작업은 `이전 버전 작업`으로 모았다. 기존 명령의 동작은 유지하며 `메뉴 사용 안내`에서 용도를 확인할 수 있다.
- 실행기는 현재 씬을 바꾸어 저장하지 않고 `playModeStartScene`만 임시 지정한다. Play 종료 후 원래 설정을 복원한다. 수정 중인 씬은 Unity의 기존 저장 확인을 사용한다.
- `BeginEditorStagePlay(0~5)`는 저장 차단을 설정하고 `TrySelectStage`로 실제 진행을 시작한다. 연출 프리뷰 플래그를 사용하지 않으므로 5번도 주방·최종전·엔딩으로 정상 진행한다. 개별 플레이 동안 재화·구매·클리어는 메모리에서만 다루고 기존 프로필을 덮어쓰지 않는다. 일반 Play/빌드의 저장 동작은 기존과 같다.
- 5번 `Stage1Run`이 시작 씬에 미리 배치된 경우에는 `Stage5OpeningCompleted`를 시작 때 구독하고 파괴 때 해제한다. 이벤트는 빈 첫 주문 묶음만 준비하며, 전용 주방 진입 시 같은 주문을 다시 만들지 않는다.
- Unity 6000.0.65f1 EditMode 검증: 메뉴 중복/개수, 0~5 개별 시작과 저장 보호, 시작 씬 복원, 기존 프리뷰 3종, 최종전 실제 주방·배달·재도전의 총 7개 검사 최종 통과.

### 전체 오프닝 → 게임 시작 표시 재점검

- `Stage5SceneAuthoring.Build`는 실제 `Stage5_Kitchen`만 갱신한다. 오프닝 전용 `Stage5_Start`를 주방으로 덮어쓰지 않으며 편집용 플레이어도 주방 중앙에 배치한다. 기존 씬·원화는 삭제하지 않는다.
- 5번 오프닝은 진입 때 시작 씬의 기존 SpriteRenderer와 플레이어/카메라 제어기를 보관하고 잠시 끈다. 연출 소유 배경·캐릭터만 표시하며 종료/씬 해제 때 기존 표시·제어 상태를 복원한다. 이미 주방이 저장된 시작 씬에서도 연출이 겹치지 않는다.
- 시작 씬에 먼저 배치된 `Stage1Run`은 실제 5번 회차 준비를 기다린다. 초기화 순서 때문에 1번 회차가 먼저 생성되는 것을 방지한다. 독립 프리뷰 완료 후에도 `Stage5_Start`에서는 본편 HUD를 표시하지 않는다.
- `StagePresentationAuditTests`는 튜토리얼부터 5번까지 연속 진입해 오프닝/플레이 화면을 현재 Game View 해상도로 캡처하고, 중복 Run·남은 연출 Canvas·5번 기존 주방 표시 겹침을 검사한다. 5번 전체 오프닝·스킵·재진입·독립 프리뷰와 본편 재도전은 별도 기존 테스트로 확인한다.
- 최종 검증: 전체 단계 연속 진입 검사 1개와 5번 오프닝/재도전 검사 6개 통과. GUI 전용 Game View 검사는 batchmode에서 제외했다. 대신 0~5 오프닝/플레이의 렌더 캡처를 직접 확인했으며 결과는 `Documentation/Verification/StageOpeningAudit`에 보관했다.

### 5번 대화에서 실제 경기로 연결

- 본편은 대화 후 각자 걸어가는 암전에서 `CompleteStage5Opening(runId)`를 한 번 요청하고 실제 `Stage5_Kitchen`을 준비한다. 오프닝의 별도 `STAGE 5` 배너는 본편에서 표시하지 않는다. 독립 연출 미리보기의 도착/제목/이동 경로는 유지한다.
- `Stage5_Start → Stage5_Kitchen` 전환에만 걷기의 검정 가림을 이어받아 사용한다. 이 구간은 오토바이, 로딩 문구, 출발음, 최소 로딩 표시 시간을 생략한다. 다른 씬 전환은 기존 경로를 사용한다.
- 실제 주방은 `Stage5OpeningSettings.chefStartX/rivalStartX`의 전체 배경 가로 비율(0~1)을 시작 위치로 읽는다. 사장 조리 연출도 이 위치에서 초기화하므로 제목이 사라질 때 사장을 재배치하지 않는다. 설정 누락 시 기존 오프닝 도착 비율 .371/.616을 사용한다.
- `Stage5KitchenPresentation`은 제목 전부터 실제 플레이 카메라 구도를 잡고, 기존 HUD의 `STAGE 5 / 경쟁사와 승부` 배너를 한 번 표시한다. 종료 후 추가 카메라 이동 없이 `CompleteStage5KitchenIntroduction(runId)`와 짝지은 `EndLoading(token)`으로 조작을 해제한다. 프론트/B는 Session을 표시용으로만 읽고 시간·재화를 추가 변경하지 않는다.
- `StudioBriefing`은 바로 앞 씬이 `Stage5_Start`인 주방 진입을 확인해 해당 회차의 주방 안내를 완료 처리한다. 본편 제목 뒤 규칙 확인 창을 다시 열지 않으며 배달에서 주방으로 돌아와도 반복하지 않는다. 주방 직접 실행과 첫 배달 안내는 기존대로 유지한다.
- 기존 완료 이벤트 구독/해제와 중복 토큰 거절 규칙은 동일하다. 새 화면은 `IsStage5OpeningReady`, `IsStage5OpeningPending`, `CanAcceptActions`를 읽으며 제목 중에는 주문/영업 시계를 별도로 진행시키지 않는다.
- 회귀 검사는 `Assets/Tests/BackendA/Editor/Stage5OpeningHandoffTests.cs`에서 전체 대화/스킵의 단일 제목, 전환 표시, 제목 중 위치·카메라·시간 유지와 즉시 조작을 확인한다.

### 4번 본편 엔딩 → 결산 연결

- 기존 세 건 정확 배달 + 비서 포획 성공 판정 후 `IsStage4EndingPending`을 예약한다. 그동안 `IsStageClearPending=false`로 결산을 숨긴다. 실패와 배달 연습은 기존 흐름을 유지한다.
- 프론트는 `GameplayLoadingBridge.IsStage4EndingPending`과 시작 시 `Stage4EndingToken`을 읽는다. 이벤트 사용 시 `GameFlowController.Changed`를 OnEnable에 구독하고 OnDisable에 해제하며, 새 화면은 구독 직후 현재 값을 읽는다. `Session`은 표시/검증 용도로만 읽는다.
- 정상 종료/Space 스킵의 암전 중 `CompleteStage4Ending(token)`을 호출한다. true는 결산 공개 및 결과 알림/해금 1회 확정, false는 이전 회차/중복/미예약/로딩이다. 시간/재화를 화면에서 다시 변경하지 않는다.
- 결산 확인은 기존 `ConfirmStageClear(runId)` → 스테이지 선택 경로다. 엔딩을 다시 시작하지 않는다.
- `BeginEditorCutscenePreview(4)`는 Test의 세 건 성공/포획 결과를 구성한 뒤 같은 엔딩을 예약하고 결산까지 보여 준다. 프리뷰는 프로필을 저장하지 않는다.

### 공용 환경설정 (2026-11-26)
- `MainPlayMenuManager.GameSetting()`은 별도 Setting 씬 이동 대신 `GlobalPauseMenu.OpenMainMenuSettings()`를 호출한다. 기존 Setting 씬 파일은 보존한다.
- 게임 중 ESC → 환경설정과 메인플레이 환경설정은 같은 `EnvironmentSettingsView`를 표시한다. 메인에서 닫기/ESC는 메인으로, 게임 중 닫기/ESC는 정지 메뉴로 돌아간다. 게임 재개 때만 A의 시스템 메뉴 잠금을 해제한다.
- 환경설정은 진행 데이터와 독립적이다. `CookAndRun.Audio.GamePreferences`의 Master/Music/Effects 음량(0~1), 각 음소거를 읽는다. UI 변경은 해당 setter를 사용하며 재화/남은 시간은 변경하지 않는다.
- `Changed`는 OnEnable 구독 / OnDisable 해제하고 구독 직후 getter로 현재 상태를 읽는다. 닫기/앱 중단/종료 때 PlayerPrefs를 저장하며 새 게임 시작으로 설정을 초기화하지 않는다.
- 메인 메뉴와 모든 스테이지의 ESC 환경설정은 같은 사운드·조작법 탭을 표시한다.

## 5번 주방: 직원의 조리 도움과 F 신고

- 기존 `Stage5_Start`·`Stage5_Kitchen` 씬과 `Stage5Session` 프리팹은 재저장하지 않는다. `Stage5KitchenPresentation`이 실제 오른쪽 주방에 직원/심판 표시자를 설치한다. 기존 생중계 카메라가 같은 직원을 촬영하므로 모니터와 실제 주방의 출현·조리 동작이 일치한다.
- 미정 밸런스는 `ProgressionSettings`의 `stage5KitchenFoulsEnabled`, `stage5FoulFirstDelay`(임시 18초), `stage5FoulInterval`(신고 후 재출현 대기 22초), `stage5FoulHelpMultiplier`(1.8배)로 조정한다. 모두 새 회차부터 적용한다. 이 값은 확정 기획이 아니다. 직원 입장은 1.2초, 심판 접근은 이동 거리와 속도로 계산한 시간, 퇴장은 0.8초의 연출 시간이며 필요하면 모델 상수를 조정한다. 이전 `stage5FoulHelpDuration`/`ConfigureKitchenFouls`의 `duration` 인자는 연결 호환용으로만 남기고 무시한다.
- 직원은 **F 신고가 수락되거나 사장이 배달을 출발할 때까지 계속 조리를 돕는다.** 시간이 지나도 자동 퇴장하거나 다른 직원으로 교체하지 않는다. 도움 중에는 사장 진행 가속이 계속 적용되고 `SecondsRemaining`은 `PositiveInfinity`이므로 도움 종료 카운트다운을 표시하지 않는다. 사장이 배달 구간에 들어가면 도움과 가속이 종료된다. 플레이어의 조리·주문·재화·실제 경기 경과 시간에는 가속을 적용하지 않는다.
- `Session.ElapsedSeconds`는 실제 영업 시간이다. **사장 NPC/진행률은 `Session.RivalElapsedSeconds`와 `RivalProgress01`을 읽는다.** 프론트가 영업 시간으로 사장 진행률을 다시 계산하거나 시계를 더하지 않는다. 방해 실패의 기존 3초 회복은 계속 실제 영업 시간을 사용한다.
- `Stage5KitchenFoulPresentation`은 상대 주방에 있는 플레이어와 메인 카메라에 실제로 보이는 직원만 직접 목격으로 판정한다. 모니터로만 보거나 직원이 조리하지 않으면 F 안내가 없다. 직접 목격 담당은 매 Update `Flow.SetStage5KitchenWitness(owner, runId, incidentId, directWitness)`를 호출하고 OnDisable에서 false로 해제한다. 다른 회차·출현 번호나 이전 프레임의 목격 정보는 재사용할 수 없다.
- F 입력 담당은 같은 프레임 `Flow.TryReportStage5KitchenFoul(owner, runId, incidentId)`를 한 번 요청한다. 수락(true) 때만 `여기 부정행위해요!!` 말풍선과 기존 남성 웅얼거림 음성을 재생한다. 중복/이전 회차/모니터만 관찰/정지/로딩/도움 종료는 false다. 말풍선은 움직이는 주인공 머리를 추적하고 화면 경계와 사장 게이지를 피해 배치한다. 음성은 게임 메뉴 정지 시 함께 보류한다.
- 신고가 수락되면 직원은 그 자리에서 즉시 오른쪽으로 달려 주방/화면 밖까지 도망친다. `KitchenFoul.ReportElapsedSeconds`는 신고 뒤 지난 실제 영업 초이며, 심판 접근→카드 제재로 단계가 바뀌어도 초기화하지 않는다. 표시 담당은 `HelperPoseSeconds`의 신고 위치와 이 경과 시간으로 도주를 복원한다. 일시정지·로딩에서는 도주도 멈추고, 이미 빠져나간 직원은 제재 종료 때 다시 표시하지 않는다. 심판의 판정과 사장 5초 정지는 동시에 기존 순서대로 진행한다.
- 신고 수락 후 심판이 오른쪽 주방 밖에서 사장 오른쪽으로 달려와 옐로카드를 들고, 그때부터 **사장 동작과 게이지가 정확히 영업 시간 5초 동안 정지**한다. 플레이어는 계속 움직이고 조리할 수 있다. 심판 접근 중 사장이 조리 구간 끝에 도달해도 이미 수락한 카드는 생략하지 않는다. 프론트는 별도 5초 타이머로 진행도를 수정하지 않는다.
- 새 화면은 `Session.KitchenFoul`의 `Phase`, `IncidentId`, `PhaseElapsed`, `SecondsRemaining`, `HelperPoseSeconds`, `ReportAccepted`, `ReportElapsedSeconds`를 즉시 읽어 복원한다. `Flow.Changed`는 OnEnable에서 구독하고 OnDisable에서 해제한다. 재도전은 기존 `RetryCurrentStage` 경로로 새 회차·직원 출현·제재를 초기화하며 보상/해금 이벤트는 기존 연결을 유지한다.
- 에셋은 `Assets/Resources/Stage5/Fouls`에 있다. 직원은 최종 첨부 도둑의 길고 마른 체형·얼굴·픽셀 질감을 기준으로 검정 조리 유니폼만 입혔다. 뒤집개·음식·추가 소품은 사용하지 않는다. 기존 사장과 같은 설비 방문/대기 리듬과 이동 거리 기반 프레임을 사용한다. 제작 프롬프트·프레임 배치·교체 방법은 해당 폴더 README를 참조한다.
- 직원 표시 키는 주인공 기준 키 × `Stage5KitchenFoulPresentation.EmployeeVisualScale`(1.35)이다. 부모 오브젝트의 축척을 상쇄해 실제 월드에서도 이 크기를 유지한다. 기존 그림의 종횡 비율과 바닥의 발 위치는 그대로 유지하며, 사장 옆과 모니터에서도 잘 보이도록 전체 키만 키운다. 도주 속도는 주인공 달리기 기준의 1.35배(직전 0.9배에서 1.5배 증가)이고 오른쪽 이동 프레임을 이동 거리에 맞춰 재생한다.
- 신고 음성은 기존 남성 웅얼거림 `GameAudio.ReactionClip(NpcVoice.Male, false)`를 재사용한다. 심판은 오른쪽 주방 밖에서 사장 오른쪽으로 접근하고 오른쪽으로 퇴장한다. 심판은 조정 전 도둑 속도(주인공 달리기의 0.9배)보다 10% 빠른 일정 속도로 접근하며 카드 이후 5초 제재는 유지한다. 경고 중에는 사장이 달리기 대신 정지 자세로 오른쪽을 보고, 심판은 카드 포즈에서 왼쪽을 보며 서로 마주본다. 연출 수치는 확정 기획이 아니다.
- 검증: `Assets/Tests/BackendA/Editor/Stage5KitchenFoulTests.cs`의 순수 모델 및 실제 주방 자동화 테스트를 실행한다. 별도 테스트용 화면을 추가하지 않는다. 열려 있는 에디터에서는 `Temp/Stage5Foul.run` 마커로 동일 테스트를 실행할 수 있고, 결과/장면 캡처는 `Documentation/Stage5FoulValidation`에 저장한다.

- 심판 접근 담당은 신고 시 도착할 사장 위치와 오른쪽 진입점 사이의 거리/속도로 계산한 영업 초를 Flow.TryReportStage5KitchenFoul(owner, runId, incidentId, approachSeconds)에 전달한다. 생략 시 호환용 2초, 0 이하/NaN/무한대는 false다. 새 표시에서는 KitchenFoul.RefereeApproachSeconds와 PhaseElapsed로 복원하고 별도 시계를 더하지 않는다. 접근 중 목표를 매 프레임 바꾸거나 SmoothStep으로 급가속하지 않는다.

- 심판 달리기는 달리기용 보폭(기준 키의 1.3배 이동당 4컷 한 주기)을 사용한다. 짧은 걷기 보폭(0.42배)으로 빠르게 반복하던 동작을 완화하고, 달리기 4컷의 머리 높이와 가로 중심을 맞춰 프레임별 발끝 재정렬에서 생기던 상하·좌우 흔들림을 줄인다. 카드 포즈와 도둑 프레임, 이동 속도는 이 정렬 보정에서 변경하지 않는다.

- 5번 주방에서 주인공의 정지 Mesh와 걷기/달리기 Sprite는 표시 순서 18, 사장은 15, 직원/심판은 16을 사용한다. NPC와 겹쳐 지나갈 때 주인공이 앞에 보이며, F 안내(20/30)는 계속 캐릭터보다 앞에 보인다. 배달 복도의 경쟁사 비서는 주인공 표시보다 한 단계 뒤에 배치한다. 씬·프리팹·충돌·진행 상태는 이 표시 순서 조정으로 변경하지 않는다.

- F 신고 수락 후 기존 웅얼거림 음성을 재생하는 동안만 주인공의 좌우 이동과 걷기/달리기 자세를 멈춘다. 음성이 끝나면 자동 해제하고, 음성이 없거나 신고가 거절되면 제한하지 않는다. 메뉴/일시정지로 음성이 보류되면 제한도 유지하며 재개 후 남은 음성이 끝나면 해제한다. 표시 종료·회차 종료·OnDisable에서는 즉시 해제한다. PlayerMovement.SetMovementBlocked(owner, blocked)는 연출별 소유자로 제한을 관리하므로 다른 연출의 이동 제한을 해제하지 않는다. 경기 시간·NPC·심판 접근과 제재는 계속 A 시계를 따른다.

### Test 브랜치 반영 (2026-11-28)

- stage5의 주방 수정 커밋 `9a29427`을 선별 반영한다. Test의 공통 이동 속도·모든 배달 씬의 카메라 보정·로딩/ESC 이동 제한과 4번 추격 초기화, 기존 연결 문서를 유지한다. 기존 씬·프리팹·빌드 설정은 교체하지 않는다.
- 기존 결승 여정/구매 기계 테스트는 실제 경기 시간 대신 사장 진행 시간으로 종료 직전까지 전진한 뒤 Flow의 실제 틱으로 마감을 검증한다. 새 도움/제재 기능 검사는 별도 `Stage5KitchenFoulTests`에서 수행한다.
- 실행 중 PNG 파일 잠금과 기존 자료 덮어쓰기를 피하기 위해 신고 테스트의 새 캡처는 `Logs/Stage5FoulValidation`에 기록한다. 자동화 결과는 기존 `Documentation/Stage5FoulValidation/Results.xml`을 사용한다.
- 결승 여정 테스트 캡처도 `Logs/Stage5Validation`에 기록한다. 전체 오프닝이 재생되는 재도전 대기는 stage5 원본과 동일하게 최대 90초를 허용한다. 신고 키 입력 검사는 테스트용 InputSettings 복제본에서 게임 뷰 입력을 허용한 뒤 원래 설정을 복구한다. 실제 게임의 입력 설정은 변경하지 않는다.
- Test 통합 검증에서는 신고·심판·음성 이동 정지, 모든 배달 씬 이동/ESC, 결승 설정·직접 진입·주방 왕복·재도전과 구매 기계 유지 등 20개의 개별 검사를 재실행 포함 모두 확인했다. 최종 주방 결과는 `Stage5FoulValidation/Results.xml`, 정상 설정의 구매 기계/재도전 재검증 결과는 `Stage5FoulValidation/MachineResults.xml`에 기록한다. 중간 실행의 키 입력·PNG 잠금·조립창 가독성 실패는 재검증 후 통과했으며 관련 실행 로그는 `Logs/Stage5TestBranch*`에 남긴다.

## tutorial / Test 병합 연결 보완

- 공용 `Stage1OrderBoard`는 모든 스테이지의 주문 표시를 `SchoolOrderBoard`에 위임한다. 튜토리얼의 `SetTutorialKitchenSize` 연결도 이 경로로 전달하며 첫 주문의 재료·사이드 설명 대상(`TutorialChangesRow`, `TutorialFoodsHeading`)을 유지한다.
- 튜토리얼은 기존 중앙 안내와 포장 배치를 유지한다. 본편의 통합 주문서·포장 개선 및 이동 연출 차단은 함께 사용하되, 사장 대사 중 입력 제한과 첫 주문 확인 중 이동 제한도 유지한다.
- 표시 담당은 주문·재고·시간을 직접 변경하지 않는다. 기존 진행 요청은 `GameFlowController`를 통하며 `Session`은 표시/판정용 조회로 사용한다.
- 병합 검증: 별도 복사본의 Unity 6000.0.65f1 EditMode 집중 검사 77개 중 57개 통과, 20개 실패. 조리 안내 관련 실패 4개는 병합 전 tutorial에서도 재현했다. 나머지 실패 원인은 미확정이며 전체 통과를 의미하지 않는다. 결과는 `TutorialTestMergeValidation/`에 보관한다.

- 첫 패티 과열 안내 복구: 첫 패티가 타면 하단에 “앗... 불조절 좀 해야겠다. 패티가 타버렸네...”와 기존 패티 굽는 과정 설명(조리·완성·탐 이미지/게이지)을 함께 표시한다. 과정 설명 아래 문구는 “F 키를 눌러서 패티를 치우세요.”이며 별도 F 키 이미지 카드는 만들지 않는다. 대사를 Space/다음 버튼으로 넘길 때만 기존 `GameFlowController.ConfirmTutorialBurn`을 호출한다. 확인 전에는 폐기할 수 없으며, 확인 후 F로 치우고 새 패티를 올릴 때도 같은 과정 설명을 유지하며 조리 시간 안내로 전환한다. 시스템 메뉴 중에는 확인하지 않는다.
- 검증: `TutorialLessonRevisionTests.PattyCooksNaturallyWithoutSpaceAndLessonCloses` 통과. 첫 과열 시 대사·기존 조리 과정 이미지 동시 표시, 확인 전 폐기 차단, 시스템 메뉴 중 확인 차단, 대사 확인 후 폐기·새 패티 자연 조리·회수를 검사했다. 결과와 화면은 `TutorialBurnValidation/`에 보관한다.

- 튜토리얼 오프닝 `KitchenOpening.Skip()`은 현재 구도에서 0.25초 페이드 아웃 → 카메라/배우 복원 → 0.4초 페이드 인 후 첫 주문 확인으로 이어진다. 기존 입력 차단 이미지를 재사용하며 전환 완료까지 로딩 잠금을 유지한다. 중복 스킵은 무시하고 시스템 메뉴 중에는 전환을 멈춘다.
- 스킵 전환 검증: `SkippingPhonePreservesBriefingAndFirstOrder`, `DisablingDuringPhoneRestoresPlayerCameraAndLoading`, `PhoneBalanceSighNewsDreamAndFirstOrderKeepGameplayState` 3개 통과. 페이드 중 카메라 유지·입력 차단·메뉴 일시정지와 완료 후 첫 주문/재화 보존을 확인했다. 결과는 `TutorialSkipValidation/`에 보관한다.
## 1~5스테이지 컷신 대사창

오프닝과 엔딩의 대사는 튜토리얼과 같은 하단 대사창에 상반신 초상화, 화자 이름, 본문을 표시한다. 각 컷신이 문장을 표시할 때 화자와 표정을 지정하며, `Assets/Resources/StageDialoguePortraits.asset`에 연결된 PNG를 읽는다. 1·3·4번 오프닝 일부는 기존 튜토리얼 표정을 사용한다. 초상화 참조가 빠지면 이름과 대사는 계속 표시된다.

대사 자동 진행, Space 스킵, 본편 인계와 정산은 기존 컷신 흐름을 따른다. 3번 회의실과 주방, 5번 오프닝의 발화 중 반복 동작은 초상화 전환으로 바꿨다. 월세 고지서, 리뷰, 재료, 기사와 증거 컷처럼 장면을 설명하는 소품과 이동·전환 연출은 이어서 표시한다. 재화·영업 시간·판정은 기존 `GameFlowController`가 관리한다.

## 14주차 디테일 2차: 공통 주문창·배달 창·달리기 (2026-12-05)

이 절은 위 「tutorial / Test 병합 연결 보완」의 "튜토리얼은 기존 중앙 안내 배치 유지"와 `SetTutorialKitchenSize` 사용을 대체한다.

- **튜토리얼 주방·조립 주문창**: `Stage1HUD`는 `SetTutorialKitchenSize(Vector2.zero)`로 전용 크기를 해제하고 1~5스테이지와 같은 `SetCookingLayoutHeight` 경로(Stage형: 음식 왼쪽 · 조리 재료 오른쪽)를 쓴다. 튜토리얼 폭은 `SchoolOrderBoard.TutorialStudioWidth`이며 재료는 3열이다. 첫 주문 변경 내역은 제목 줄 오른쪽 `TutorialChanges`에 고정하고 `TutorialChangesRow`로 노출한다. `TutorialFoodsHeading`은 음식 제목을 가리킨다.
- **튜토리얼 조립 배치**: 주문창은 주문 버튼 바로 아래에서 시작해 `BurgerAssemblyHud.FinishButton` 왼쪽까지 펼친다. 재료 통 윗변(`BurgerAssemblyHud.IngredientTopIn`, HUD UI 단위) 위에는 다음 재료 화살표용 띠를 남긴다. 안내 카드는 조립 중 조리대 왼쪽 아래에 두고 남는 높이에 맞춰 줄인다. 재료 이름표는 카드 제목과 같아 화살표만 표시한다. 주방에서 주문창이 보이면 카드는 오른쪽 위, 그 밖에는 기존 상단 가운데다. 카드가 상단에 있을 때만 완성·뒤로 버튼을 카드 오른쪽에 모은다.
- **배달 이동 중 주문창**: 직접 펼친 탭 주문창(음식·재료 / 배달 조건)은 75% 글자·간격을 쓴다. 재료는 3열이며, 높이는 표시 내용에 맞춘다(최대 높이를 넘으면 기존 스크롤). 포장 화면의 주문창과 현관 자동 주문창은 기존 배치를 유지한다.
- **주문창과 배달 단축키**. 주방·조립·배달의 주문창은 R 키로 펼치거나 접고, 펼친 창의 X 버튼으로도 접는다. 포장 주문서도 같은 조작을 쓴다. 튜토리얼은 첫 주문 설명 도중에도 접을 수 있으며, 다시 열면 접기 전 설명부터 이어진다. 일반 탭 주문창에서는 Q가 이전 주문, E가 다음 주문을 표시한다. 배달 이동 중에는 1로 음식·재료, 2로 배달 조건을 표시한다. 현관 행동 메뉴가 열린 동안 숫자키는 기존 행동을 고른다. 주방 인벤토리 오른쪽의 배달 시작 버튼이 보이고 활성화되어 있으면 스페이스바도 같은 `Stage1Run.Travel` 경로를 호출한다. 조립·포장·셰프 대사·일시정지·씬 전환 중에는 주방의 배달 단축키를 처리하지 않는다.
- **배달 키보드 조작**. 방향키로 현재 창에 표시되는 봉투와 버튼 사이를 이동하고 F로 클릭과 같은 경로를 실행한다. 재료 목록이 길면 봉투 상세의 마우스 휠 안내가 나온다.
- **배달 창 회색 통일**: 가방·봉투 내용·전달 확인·결과 창은 튜토리얼과 1~5스테이지 모두 `DeliverySharedArtwork.MuteTutorialPanel` 회색 원화를 쓴다. 튜토리얼 결과도 스테이지와 같은 두꺼운 `resultPanel` 원화와 금색 확인 버튼을 쓴다. 인물이 보이는 현관에서 가방을 열면 가방을 주문창 아래 높이에 맞춘다. 봉투 내용 창은 같은 배율로 가방 오른쪽(공간이 없으면 왼쪽)에 붙이고, 위쪽 주문창과 겹치면 줄인다. 전달 확인 창 위치 규칙(화면 중앙 하단, 인물·주문창과 겹칠 때만 옆으로 이동)은 그대로다.
- **포장 선택 표시**: 선택한 음식 칸은 모든 스테이지에서 `PackingView.SelectedSlotColor`(진한 주황)로 채운다. 선택·포장 판정은 `PackingController`가 그대로 담당한다.
- **튜토리얼 포장 키보드**: 방향키가 가리키는 칸은 주황 테두리로 표시한다. 선택 키(기본 F)로 음식을 담으면 햄버거, 감자튀김, 음료 순서로 다음 구역의 미선택 칸에 초점을 옮긴다. 인벤토리 왼쪽 끝에서 왼쪽 방향키를 누르면 배달지 메모로 이동하고 F로 고른다. 메모 오른쪽 끝에서 오른쪽 방향키를 누르면 있던 칸으로 돌아간다. 안내는 기본 포장 키인 스페이스바를 표시한다.
- **달리기 재생 속도 (2026-12-06 되돌림)**: 12-05의 키 기준 보폭 계산(`RunCyclesPerSecond`, `RunStrideBodyHeights`)을 없애고 이전 규칙으로 되돌렸다. 주방과 모든 배달은 `입력 × runSpeed ÷ 5`(이동 5유닛에 6컷 한 바퀴)로 `RunCycle`을 진행한다.
- **튜토리얼 배달 = 2번 배달**: `GameplayMovementSpeeds("Tutorial_delivery")`는 본편 배달과 같은 걷기 5/달리기 7을 반환한다. 튜토리얼 주방(`Kitchen`, 챕터 0 이하)만 4/5.6을 유지한다. 튜토리얼 배달도 `DeliveryCharacterPresentation`의 달리기 들썩임을 쓴다. 카메라(Cinemachine 따라가기)는 바꾸지 않았다.
- **달리기 컷 순서(2026-12-09 수정)**: `PlayerMovement.RunFrameTime(진행도)`는 진행도를 그대로 Animator `RunCycle`에 넣는다. 결승 `Stage5CostumeMotion`의 `FloorToInt(distance / 5 * 6) % 6`과 같은 0→5 정순·이동 5유닛당 한 바퀴다. 이전 역순 재생은 제거했다. 클립·원화·컨트롤러와 스테이지별 의상은 유지한다.
- **들썩임 위상**: `DeliveryCharacterPresentation`은 `sin²(2π(RunCycle − 1/3))`로 발 보정을 더한다. 공중 컷(0·3번)에서 가장 높고 착지→중간 컷 사이에서 바닥에 닿는다. 크기(0.06 × 균일 배율)와 달리기 판정(`SpeedY > 0.8`)은 그대로다. `RunCycle`을 직접 쓰는 다른 코드는 `RunFrameTime`을 거친 값임을 전제로 한다.
- **튜토리얼 배달 행동 안내 문구**: "○○ 버튼을 클릭하거나 N번 키를 누르세요"의 버튼 이름은 `TutorialDeliveryView.actionLabels`에 저장된 버튼 라벨(원화에 새겨진 이름, 예: `문 앞에 놓기`)을 그대로 쓴다. 라벨이 비어 있을 때만 `DeliveryJudge.ActionName`을 쓴다. 버튼 원화를 바꾸면 해당 라벨 텍스트도 같은 이름으로 맞춘다.
- **학교 현금 결제 확정 버튼**: `거스름돈 주고 전달`은 공용 확정 버튼 크기(154×48) 안에 두 줄로 들어가도록 16pt로 표시한다.
- 위 화면 코드는 주문·재고·재화·시간을 직접 변경하지 않는다. 진행 요청은 기존처럼 `GameFlowController`를 통한다.

## 5번 배달 파트만 Test에 반영 (2026-12-06)

- `stage5`의 배달 복도와 세 대기실 응대·결제, 다리걸기/봉투 쟁탈/날아차기 및 회복 동작을 연결한다. `Test`의 주방·조립·포장, 오프닝·엔딩과 공용 Animator/클립은 유지한다. 별도 배달 연습 씬은 이번 반영 범위에 포함하지 않는다.
- `Stage1OrderBoard`는 씬을 넘어 유지되는 HUD에서 현재 활성 씬을 확인해 5번 배달에만 `StudioOrderBoard`를 표시한다. 주방·조립·포장은 기존 `SchoolOrderBoard`를 계속 사용하고, 주방 복귀 시 기존 표시를 복원한다. 새 배달 화면은 현재 `Stage1Run.Batch`를 읽어 주문서를 초기화하며 시간·재화를 변경하지 않는다.
- 프론트/B는 두 번째 비서의 봉투 잡기 연출 뒤 `GameFlowController.TickStudioParcelTug(runId, seconds, held)`를 프레임당 한 번 호출한다. 인자는 현재 회차 ID, 프레임 초, F 유지 여부다. 정지 중에도 호출해 유지 입력을 차단한다. 다른 회차/조우·중복 프레임·잘못된 초는 false로 무시한다. `Session.StudioRace.ParcelTug`의 Gauge/Active/Won은 표시용으로 읽으며 직접 변경하지 않는다. 종료 자세 뒤 `ResolveStudioEncounter`로 결과를 한 번 확정한다.
- 첫 번째·세 번째 방해 실패는 A가 관리하는 영업 시간으로 1.8초(엎드림 1초 + 일어나기 0.8초) 회복 후 현재 문까지 기어간다. 프론트/B는 매 프레임 `Session.StudioRace.IsCrawling`과 `RecoverySecondsRemaining`을 조회한다. 새 화면도 즉시 현재 값을 읽으면 되며 별도 이벤트 구독/해제는 없다. 정상 배달 수락 시 기어가기 상태가 해제된다. 5번 배달에서만 이동 속도를 걷기의 30%로 적용하며 다른 씬의 이동·달리기 재생은 유지한다.
- 시간·재화·배달 정산은 기존 GameFlowController 요청 경로가 소유한다. 화면에서 회복 시간이나 봉투 쟁탈에 따른 손실을 중복 반영하지 않는다.

## 5번 배달 메모·공용 표시 형식과 전용 연습 (2026-12-06)

- 앞 절의 전용 연습 씬 제외 설명을 갱신한다. `Assets/Scenes/Stage5_Delivery_Practice.unity`를 열고 Play하면 5번 독립 연습 회차를 만들고 세 주문의 실제 음식 봉투를 자동 지급한다. 오프닝·주방 조리 없이 기존 세 비서 방해, 대기실 NPC·문·손 인계 동작과 판정으로 진행한다. ESC 재시작과 실패 재도전은 같은 연습 씬으로 돌아오며, 연습 종료는 스테이지 선택으로 복귀한다.
- A의 `StartStudioDeliveryPractice()`는 전용 씬 Run 초기화 때 한 번 호출한다. 인자·단위 없음. 독립 회차 준비 성공은 true, 다른 씬·기존 회차·전환 중 요청은 false다. 연습 중 저장·해금·클리어 보상을 반영하지 않고 종료 시 원래 Session을 복원한다. 이벤트 추가 구독은 없으며 새 화면은 `IsDeliveryPractice`와 현재 Session을 표시용으로 읽는다.
- 주방 포장의 기존 `SetBagNote`/`ReadBagNote` 연결을 유지한다. 5번 응대 화면도 실제 봉투 ID로 저장 메모를 읽어 공용 `BagTag`와 봉투 내용 제목에 함께 표시한다. 메모가 없으면 봉투 번호를 표시한다. 메모는 식별용 표시이며 정답·전달 대상·음식 판정을 바꾸지 않는다.
- 가방/봉투 내용 패널, 닫기·전달 확인·방식 선택 버튼은 다른 배달 씬의 `DeliveryAssetPack` 원화를 사용한다. 내용 창은 저장된 공용 `DeliveryItemList`를 복제해 음식·수량과 햄버거 재료 영역/스크롤 규칙을 공유한다. 5번 전용 머티리얼은 원본 텍스처·다른 스테이지를 바꾸지 않고 검정·금색 표시만 적용한다. 슬롯 선택 후 전달 확인 → 기존 선결제/현금 방식 선택 → 최종 전달 확정 순서로 진행한다.
- 기존 방해 타이밍·대기실별 인계·반응·시간·재화·실패 기준은 유지한다. 기존 주방 씬·조리 동작·공용 애니메이션 원본도 유지한다.

## 2026-12-07 컷신 스킵과 주문 탭 단축키

- 스테이지 1 오프닝은 공통 로딩 페이드 전에 고지서와 카메라 첫 구도를 준비한다. 페이드가 끝나면 도장이 진행되고, 고지서가 사라지는 동안 캐릭터가 같은 구도에서 서서히 나타난다.
- 튜토리얼 오프닝과 스테이지 1~5 오프닝·엔딩은 동일한 `CutsceneSkipRing`을 기존 연출 Canvas에 연결한다. 하단 오른쪽에 `스페이스바-skip` 안내와 원형 게이지가 표시된다. 스페이스바를 1.5초 연속으로 누르면 기존 `Skip()` 경로에 요청한다. 일찍 떼거나 시스템 메뉴를 열면 게이지가 초기화된다. 스테이지 1~5의 주방 진입 제목은 오프닝 스킵 후에도 기존 시간 동안 표시한다.
- 주방·버거 조립·포장·배달에서 탭 주문 목록을 열면 왼쪽 Q와 오른쪽 E로 이전·다음 주문을 순환 조회한다. 현관의 자동 주문서와 배달 선택 메뉴는 상호작용 키를 사용한다. 냉장고의 1~4번 음료 단축키는 주문창이 열린 동안에도 사용할 수 있다.
- 이 단축키는 `ViewedOrderIndex`를 바꾼다. 배달 대상 선택과 컷신 완료·시계·재화는 기존 흐름에서 처리한다.

## 튜토리얼 규칙 정리와 컷신 중단

- 튜토리얼은 첫 주문 확인, 이동, 달리기 뒤 바로 조리 안내로 이어진다. 이 회차에는 시간 제한이 없다.
- 튜토리얼 오프닝 종료는 기존 `ConfirmTutorialBriefing()`을 캐릭터와 카메라를 준비하고 씬 전환이 끝난 뒤 한 번 호출한다. 회차는 주문 확인부터 계속하며 안내 화면에서 시계나 재화를 조작하지 않는다.
- 스킵을 확정하면 컷신의 자세 갱신을 중단한다. 튜토리얼은 걷기 Animator를 멈추고 암전 상태에서 기본 자세로 되돌린다. 각 스테이지 엔딩은 기존 결과 전환이 끝날 때까지 암전을 유지한다.

## 튜토리얼 조립·포장 조작키

- 튜토리얼에서 스페이스바로 조립을 완성할 수 있다. 포장 창의 음식 칸은 방향키나 WASD로 이동하고, F로 선택·해제하며, 스페이스바로 포장한다. 입력과 클릭은 각각 기존 완성·선택·포장 요청을 사용한다.
- 튜토리얼의 ESC 환경설정은 사운드 탭에서 열리며, 조작법 탭에서 위 조작키를 변경하거나 기본값으로 복원할 수 있다. 설정은 사용자 환경설정으로 저장하며 영업 시간·재화·세션 진행을 변경하지 않는다.
- 조립 안내는 오른쪽 상단 버튼 아래에 표시한다. 완성 가능한 때에는 완성 버튼 아래에 현재 단축키를 안내한다. 포장 창을 닫으면 배달 전 조작법을 확인하라는 안내가 표시된다.

## 새 게임 이름과 공용 안내

- 시작 화면은 이름 입력 확정 시 `GameplayLoadingBridge.StartFreshTutorial(name)`을 한 번 호출한다. A는 앞뒤 공백을 제거한 1~16자 이름을 저장한다. 빈 이름, 제어 문자, 전환 중 요청에는 false를 반환하며 진행 상태와 저장을 유지한다.
- 오프닝·엔딩·플레이 중 공용 대사창은 열릴 때 `GameplayLoadingBridge.PlayerName`을 읽어 주인공 화자 이름에 표시한다. 이어하기는 프로필의 이름을 사용하며 이름 기록이 없는 기존 저장에는 ‘버거 셰프’를 표시한다.
- 튜토리얼 완료 후 스테이지 소개는 오른쪽 아래 버튼, 스페이스바, Enter로 넘긴다. 마지막 페이지의 계속하기는 기존 `ConfirmStageIntroduction()`을 호출한다.
- 조립은 방향키/A·D로 재료 이동, F로 추가, 백스페이스바로 되돌리기, 스페이스바 또는 사용자 지정 키로 완성한다.

- 튜토리얼 포장에서는 배달지 메모에서 주택을 골라 봉투에 붙인다. 배달 이동 중에는 활성 주문 섹션에 점을 표시하며, 햄버거 재료를 여러 열로 펼치고 한 화면을 넘는 봉투는 이전·다음 버튼으로 이어서 볼 수 있다.
- 스테이지 1~5 오프닝을 스킵해도 기존 제목 표시를 마친 뒤 조작과 시계 잠금을 해제한다.

- 튜토리얼은 포장 시작 시 주택 메모를 안내한다. 조립 완성과 포장 버튼을 가리키는 화살표 옆에는 현재 설정된 단축키가 표시된다.
- 스테이지 1~5의 중간 배달 결과는 스페이스바로 확인하고 다음 배달로 넘어간다. 이 키는 기존 확인 버튼과 같은 콜백을 호출하며 정산을 다시 실행하지 않는다.

- 스테이지 시작 팻말은 0~5번 모두 동일한 상단 중앙 크기의 기존 빈 금색 테두리를 쓴다. 번호와 제목은 게임 공용 글꼴의 굵은 글씨로 표시하며 0번도 오프닝 스킵 후 팻말을 표시한다. 1920×1080 기준 팻말은 570×142.5이며 2.4초 유지한 뒤 0.6초 동안 흐려진다.

- 문 앞 배달 표시는 기존 `DeliveryFirstPersonPresentation.Deliver` 연결을 그대로 사용한다. 봉투/접지 레이어를 문·벽보다 앞에, 지지하는 손을 봉투보다 앞에 정렬한다. 학교도 기존 접지 그림자를 사용한다. 3번 주택가는 내려놓기 시작 시 봉투 밑면 아래 여백을 확보하도록 장면 전체 구도를 보정하며, 보도와 봉투의 상대 위치는 유지한다. 다음 현관 진입 때 기존 구도로 복원한다. 프론트/B가 봉투 위치나 주문·재화·시간을 추가 변경할 필요는 없다. 씬·프리팹·원화 연결은 변경하지 않는다.
- 튜토리얼·아파트·학교·주택가의 문 앞 봉투는 손님 수령 원화에서 추출한 `NpcEnvelope` 대신 사용자가 지정한 기존 공용 `Process/delivery_envelope.png`를 사용한다. `Resources/DeliveryUiArtwork`의 `Food("bag")`로 읽으며, 옆면과 바닥 접힘을 포함한 전체 Sprite를 균일 배율로 표시한다. 직접 전달은 기존 손님별 수령 원화 연결을 유지한다.
- 학교 문 앞 내려놓기는 문턱 기준보다 합성 좌표 40px 아래의 앞쪽 타일을 접지점으로 사용한다. 기울어진 봉투 밑면 전체와 접지 그림자가 걸레받이 아래에 오도록 맞추며, 내려다보기와 시선 복귀 중에도 같은 바닥 좌표를 유지한다. 원화·씬·프리팹·판정 연결은 변경하지 않는다.
