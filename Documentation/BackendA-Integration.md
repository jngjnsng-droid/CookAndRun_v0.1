# 백엔드 A 작동 코드 연결 안내

> 2026-11-05 사운드 연결: [Audio-Integration.md](Audio-Integration.md). 사용자 요청 효과음 13종(패티/감자튀김 조리 시작 포함)과 남녀 NPC 성공/실패 대사를 추가했다. 취소음은 사용자 선택 C4, 재료음은 I4를 적용했다. 음성/말풍선은 기존 확정 결과를 읽으며 A 시간·재화·진행 API와 씬/화면 에셋은 변경하지 않는다. NPC 반응 확인은 대사 길이까지 기다리되 기존 영업 시간 진행 규칙을 유지한다.
> 검증: Unity 6000.0.65f1 분리 복사본에서 관련 고유 테스트 23개를 검증했고, 신규 테스트의 로딩/도메인 재로드 대기 보완 후 최종 모두 통과했다. 상세 실행 결과와 음성 시안의 생성 방식은 위 사운드 문서를 따른다.

> 튜토리얼 음료 연결 보완: 실제 0번은 `TutorialZeroCola.asset`의 기존 `zero-cola`(제로 콜라 캔)를 사용한다. `Stage1_Start.tutorialSource`와 `Tutorial_delivery.data`가 같은 전용 데이터를 참조한다. 본편 `recipeSource`의 `TutorialPractice.asset` 일반 캔 원본은 변경하지 않는다. A 시간·수익·스테이지 전환 API는 그대로 사용한다.

> 최신 MainPlay 경로는 아래 **2026-11-01 MainPlay 스테이지 0 / 단일 영업 타이머**를 따른다. 이전 날짜의 300초·튜토리얼 건너뛰기·배달 반응 정지 기록은 현재 동작이 아니다.

## 2026-10-30 STAGE1 전용 추가 연결

STAGE1은 `Stage1_Start` 진입 → 기존 Kitchen → `Stage1_Delivery` 왕복을 사용한다. 기존 단건 모드의 기본 챕터 설정과 상점은 보존하고, `StartStage1Session`에서만 300초 규칙을 복사한다.

- STAGE1 UI는 `SetBusinessClockSuspended(owner, true/false)`로 영업 시계만 중첩 정지한다. OnDisable에서 반드시 해제하며 돈/시간을 화면에서 직접 변경하지 않는다.
- 실제 주문 판정은 `Stage1Run.Settle`이 `TrySettleStage1Order`에 전달한다. 봉투/완료까지 확정한 뒤 `PublishStage1Settlement`를 호출해 정산 이벤트를 발행한다. 금액을 두 번 더하지 않는다.
- 수동 클리어는 `TryClearStage1`, 실패한 같은 스테이지 재도전은 `RetryStage1`이다. 재도전은 진입 당시 보유금을 복구하고 회차 토큰을 바꿔 이전 콜백을 거부한다.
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
| 게임 시작/CH 1 재시작 | StartNewGame() | Kitchen 로딩 완료 후 자동 시작. 회차·구매·재화 초기화. |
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
- 같은 상품은 현재 단일 가격으로 maxLevel까지 구매한다. 구매 상태는 같은 회차에 유지되고 새 게임에서 초기화된다.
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
- 잘못된 배달은 확인 후 `RetryTutorialDelivery`로 같은 0번 주방에 복귀한다. 실패 주문만 다시 열고 호출 기록을 새로 준비하되 소비한 봉투는 돌려주지 않는다. 같은 A 세션/경과 시간과 미소비 음식은 유지한다. 본편 실패의 기존 스테이지 1 재도전 규칙은 유지한다. 영구 튜토리얼 스킵 저장은 없다.
- `Stage0JourneyTests`는 그릴 Update로 실제 굽기, 튀김기·냉장고·버거 조립/완성 버튼·포장 API, 튜토리얼 실패/재조리/성공, NPC 확인 전 진행 차단, 단일 전환, 데이터 분리, 같은 단계 왕복·MainPlay 재호출을 검증한다. 이벤트 구독자는 기존처럼 OnEnable 구독/OnDisable 해제 후 현재 A Session/Run 상태를 즉시 읽고 추가 보상/시간 변경을 하지 않는다.


## 2026-11-02 배달 UI 연결 변경 (Deliver2 검토용)

- 최신 main의 요리·포장·튜토리얼 연결을 기반으로 배달 표시/입력만 개선한다.
- `IDeliveryViewContext.InteractionTarget`은 고객 등장 전에는 문, 등장 후에는 NPC다. `CanStartInteraction`과 F 안내가 같은 거리 조건을 사용한다.
- `SettlementSummary`는 STAGE1에서 `GameSession.SettledOrders`의 실제 주문 정산을 읽는다. UI가 보상이나 감액을 다시 계산하지 않는다. 튜토리얼에는 재화 정산 없음으로 표시한다.
- STAGE1 실패는 기존대로 감액 후 주문 완료다. 재조리 안내는 표시하지 않는다. 튜토리얼은 정확히 배달할 때까지 재도전한다. 본 게임 연결 튜토리얼은 주방에서 재조리·포장하라는 안내를 표시한다.
- 결과는 성공/실패 사유, 기본 보상, 실제 감액률과 차감액, 최종 정산액을 즉시 표시한다. NPC 반응은 NPC(문 앞 전달 시 현관) 위 말풍선으로 나온다.
- 봉투 클릭 선택 시 내용물 창을 고정한다. 다른 봉투의 단순 hover는 선택을 바꾸지 않는다. `DeliveryFoodHover`가 음식 행의 hover/클릭을 `DeliveryItemList.InspectFood`로 연결한다. 햄버거는 실제 재료, 음료·사이드는 실제 종류/수량을 표시한다.
- `TutorialDeliveryView`가 고정 HUD 아래에 영수증·미니맵·선택 주문을 배치하고 결과 창과 대사 위치를 조정한다. 결과 창의 임시 크기 변경은 닫을 때 복원한다.
- 영수증과 배달 결과/반응 중 영업 시간은 계속 흐른다. 봉투 선택/전달 확인의 기존 시간 규칙은 유지한다.
- 원격 반영 대상은 Deliver2뿐이다. main 통합은 플레이 검토 후 별도로 진행한다.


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
- STAGE1은 완료된 주문의 문에서 안내/행동 선택을 열지 않는다. 아직 완료하지 않은 고객은 호출 전 노크/벨/문 앞 두기 모두 표시하고, 호출 후에는 NPC를 통해 직접 전달한다. 금지 행동은 기존 감액 규칙으로 판정하며 정답만 표시하지 않는다.
- 월드 음식봉투는 기존 원본의 투명 여백을 고려해 바닥에 맞춘다. 가방 UI와 원본 스프라이트의 크기는 변경하지 않는다.
- 배달 결과·스테이지 결과의 숫자는 기존 정산 데이터에서 읽는다. 타이머/감액/튜토리얼 성공 후 STAGE1 진행 규칙은 변경하지 않는다.

- 검증: Unity 6000.0.65f1 전체 136개를 실행해 133개 통과했고, 변경 전 UI/완료 현관 동작을 기대하던 3개 검증을 새 규칙에 맞춘 뒤 관련 12개를 재실행해 모두 통과했다. 이후 목록 마스크/글꼴 캡처/표시 이름 변경은 해당 UI 테스트를 추가 재실행했다. 실제 Play Mode에서 슬롯 전환·되돌리기·완성·포장 연결, 튀김/그릴 진행, 튜토리얼 성공/재도전, STAGE1 전달과 정산을 확인했다. 1920×1080 및 960×540 렌더 캡처를 점검했다. 별도 실행 파일 빌드와 장시간 수동 플레이는 수행하지 않았다.
- 최종 봉투 표시 이름/클리핑 회귀 검증: DeliveryArtworkTests와 튜토리얼 상호작용 Play Mode 테스트 5개 모두 통과. 가방 슬롯과 상세 창에서 동일한 표시 이름을 사용하며 내부 ID는 노출하지 않는다.

## 2026-11-04 카페24 써라운드 적용

- 사용자 제공 Cafe24Ssurround-v2.0.ttf를 공용 본문 글꼴로 사용한다. 배달 가방/확인/결과/주문·상태·대사, 조립 버튼, 포장/재료 상세/오프닝의 일반 글꼴을 통일했다. 이미지 안에 그려진 제목은 그대로 유지한다.
- 공용 Resources 글꼴은 화면 종료 시 Destroy하지 않는다. 라이선스와 출처는 Assets/Resources/Fonts/License-Ssurround.pdf 및 Cafe24-SOURCE.txt에 보관한다. 기존 나눔고딕 파일은 이전 참조 보존을 위해 유지하지만 본문 스타일은 카페24를 사용한다.
- 조립 슬롯은 선택 표시와 햄버거 번호만 표시한다. 층수 데이터나 실제 재료 기록은 변경하지 않고 화면의 층수 문구만 제거했다.

- 검증: 분리된 Unity 프로젝트에서 전달 레이아웃·햄버거 조립 테스트 3/3 통과. 1920×1080 및 960×540 캡처로 새 글꼴과 슬롯 층수 제거 확인. 전달 확인 목록은 글꼴 높이 반올림에 대비해 스크롤 내용 높이에 여유를 추가함.


## 2026-11-04 주문서/주방 안내 UI 정리
- KitchenOpening: 첫 주문 안내를 우측 주문서 버튼 위로 이동. 버튼은 ‘주문서 확인’ 한 문구와 공용 픽셀 테두리 사용. 대사의 가운데 말줄임표를 일반 마침표 3개로 교체.
- Stage1HUD: 상태 패널/주문/계속하기 버튼은 기존 크림색·금색 스타일 사용. 기존 시간/목표/정산 데이터와 동작은 유지.
- Stage1OrderBoard: HUD Start가 기존 주문 패널에 연결. 실제 DeliveryOrder.expected에서 음식·수량·개별 햄버거 재료를 읽어 아이콘 카드로 표시. 탭은 조회 전용이며 배달 대상은 변경하지 않음. 변경 revision에서만 다시 그리며 긴 내용은 ScrollRect 안에 제한.
- 기존 ordersText는 호환용 데이터만 유지하고 화면에서는 숨김. 전체 주문을 열어도 영업 시간은 계속 흐름. 폰트는 사용자 제공 카페24 써라운드 유지.
- FramePanel은 패널의 기존 Image를 투명하게 남겨 클릭 차단 보존. 원화 버튼으로 복귀할 때 targetGraphic도 원래 Image로 복원.

- 최종 검증: 분리된 Unity 6000.0.65f1 프로젝트에서 Stage0JourneyTests 및 DeliveryInteractionLayoutTests 5/5 통과. 튜토리얼 조리·포장·실패 재도전·성공 후 STAGE1 연결, 주문서 조회 중 시간 진행 및 주문 데이터 불변을 검증했다. 1920×1080과 960×540 Play Mode 렌더 캡처로 주문서 제목/음식/재료 수량과 결과창의 잘림·겹침을 확인했다. 테스트 결과: work/casual-orders-verified.xml(작업공간). 별도 실행 파일 빌드 및 장시간 수동 플레이는 수행하지 않았다.

## 2026-11-03 메인 브랜치 병합 후 시작 흐름 (최신)

- MainPlay와 MainMenuScene의 게임 시작은 `GameplayLoadingBridge.StartOrResumeMainPlay()`로 A에 요청한다. 새 게임은 메인 브랜치의 `StartTutorialGame()` → 기존 `Stage1_Start` 관리 준비 → `Kitchen` 스테이지 0으로 진입한다. 첫 플레이 화면은 주방이며 튜토리얼 배달 씬을 먼저 열지 않는다. 진행 회차가 있으면 같은 주방 회차를 재개한다.
- 0번은 실제 조리·버거 조립·포장 후 `Tutorial_delivery`로 출발한다. 시간 제한은 미설정이고 A의 `ElapsedSeconds`를 표시한다. 실패 시 같은 0번 주방에서 다시 조리하며 미소비 음식/회차/시계를 유지한다. 기존 배달 판정과 제로 콜라 튜토리얼 데이터를 사용한다.
- 성공 판정 → NPC 반응 → 결과 확인 → 계속 버튼 순서가 끝나야 `Stage1Run.CompleteTutorial()` → A `CompleteTutorialStage(token,target)` → `ReturnToStageSelection()`이 선택 화면을 연다. 자동으로 본편 주방을 열거나 본편 시간을 시작하지 않는다. 중복/이전 회차/확인 전 요청은 거절한다.
- 선택 화면 버튼은 `StageSelectionScreen.SelectStage(int)` → A `TrySelectStage(int)`로 요청한다. 1~5 번호를 사용하며 재선택 가능하다. 1번은 기존 Stage1_Start → Kitchen 본편, 2~5는 돌아가기만 가능한 준비 씬이다. 5번은 구름/물음표 표시이며 여러 맵 통합 콘텐츠와 난이도는 향후 구현 예정이다. 상점은 기능 미연결 상태를 유지한다.
- 선택/준비 씬에서 HasRun은 false이고 A 시간은 흐르지 않는다. 선택 화면 복귀 시 현재 재화를 보존하고 기존 Stage1Run/HUD를 정리한다. 1번 선택 때 새 주문/봉투/180초를 준비한다. 튜토리얼 HUD의 메뉴는 회차 종료 후 메인 메뉴로, 본편 HUD의 메뉴는 스테이지 선택으로 복귀한다.
- 상태 변경은 A GameFlowController를 통하고 Session은 표시용 읽기에 사용한다. Changed/RunReset 구독은 OnEnable, 해제는 OnDisable이며 새 화면에서는 즉시 HasRun/Session을 읽는다. UI에서 추가 시간 차감/보상 지급/초기화를 하지 않는다.
- 기존 공통 로딩 연출과 Kitchen 내부 버거 조립 화면을 유지했다. 통 클릭·키보드 선택/추가도 보존했다. 선택 화면 및 2~5번 씬은 기존 작성분을 유지하며 새 UI를 추가하지 않았다.
- 자동 검증은 Assets/Tests/BackendA의 Stage0JourneyTests(실제 조리·실패 재조리·성공·선택·본편·재개), StageSelectionTests(두 메뉴 주방 시작 및 반복 선택), BusinessClockTests를 사용한다. 기존 조리/배달/로딩 회귀 검사도 병합 후 재실행한다.

검증 결과: Unity 6000.0.65f1의 별도 프로젝트에서 관련 12개 검사 확인. 시작/본편 왕복/공통 로딩/조립/타이머/반복 선택 등 11개가 먼저 통과했고, Cooking의 순환 재료 선택을 반영한 Stage0JourneyTests 재실행 2/2 통과(중복 모델 테스트 포함)로 실제 조리·실패 재조리·성공·선택·본편·새 게임까지 확인했다. 원본 편집기 전체 검사에서 발생했던 InputSystem 임시 설정 오류는 임시 입력 상태를 제거해 복구했다. 전체 회귀 묶음 통과로 집계하지는 않는다. 상세 실행 결과는 Temp/KitchenMainMergeValidation에 있다.

### 메인 메뉴 포인터 입력 검증

- 버튼 클릭 불가 현상은 편집기 자동 검사 뒤 실제 입력 장치 목록이 비어 발생했다. 임시 InputSystem 상태 제거 후에는 네이티브 장치가 다시 등록되도록 편집기 재시작까지 필요하다. 이번에는 재시작 후 Keyboard/Mouse/Pen 활성 상태를 확인했다. 기존 씬·버튼·화면 연결은 변경하지 않았다.
- `Assets/Tests/BackendA/Editor/MainMenuPointerTests.cs`는 별도 Unity 프로세스에서 두 메뉴의 실제 InputSystem 마우스 → UI 모듈 → 버튼 이벤트 경로로 도움말 열기/닫기, 설정, 주방 튜토리얼 시작을 검증한다. 종료 버튼은 포인터가 도달하는지만 확인한다. 입력 설정 객체를 복제/파괴하지 않고 변경한 옵션을 finally에서 되돌리며 테스트 마우스만 제거해 기존 입력 장치를 보존한다. 1/1 통과했다.


## 전체 화면 지도 / 전역 ESC / 단계별 튜토리얼 안내

이번 요청으로 화면 제작 범위를 명시적으로 확장했다. 프론트는 저장된 Resources/GlobalPauseMenu.prefab, GuidedKitchenTutorial.prefab과 Stage_Select 씬을 사용하며, A는 UI를 생성하지 않고 상태와 시간만 제어한다. 원본 Tutorial/Stage_Select 이미지와 주방·배달 씬은 보존한다.

- 선택 지도는 화면 높이를 채우고 오른쪽을 잘라 표시한다. 좌우 화살표는 화면 폭의 75%씩 이동하며 양 끝에서 멈춘다. 제목은 화면 중앙 상단, 기능 미연결 상점은 화면 왼쪽 아래에 고정된다. 메인 메뉴 버튼과 추가 설명 문구는 제거했다. 지도 맨 왼쪽 햄버거 가게가 0번 튜토리얼이다. 0~5번 버튼은 StageSelectionScreen → A TrySelectStage(int)로 요청한다. 0번은 StartTutorialGame(preserveWallet:true)로 현재 재화(원)를 유지하며 튜토리얼을 다시 시작한다. 1번은 본편, 2~5번은 기존 준비 씬을 유지한다.
- 전역 프론트가 ESC를 먼저 소비하고 A SetSystemMenuOpen(bool)에 열기/닫기를 요청한다. A는 IsSystemMenuOpen과 Session.IsPaused를 반영하며 Time.timeScale/회차 시계는 A만 변경한다. 실제 씬 전환 중 열기는 거절한다. 포장 창처럼 소유한 모달 로딩 중에는 메뉴를 열 수 있고 닫을 때 기존 모달/입력 잠금은 유지한다. 새 화면은 IsSystemMenuOpen/Session을 즉시 읽고, Changed는 OnEnable 구독/OnDisable 해제한다.
- 선택지는 게임 재개 / 스테이지 선택 / 환경설정 / 메인메뉴 / 게임 종료다. 환경설정은 메뉴 안에서 전체 음량(0~1)과 전체 화면을 조절하며, 설정 화면의 ESC는 다섯 선택지로 돌아간다. 음량은 PlayerPrefs에 저장한다. 에디터에서는 전체 화면 옵션으로 에디터 창을 변경하지 않는다.
- 배경은 현재 카메라와 Overlay UI를 임시 RenderTexture로 함께 캡처해 가우시안 블러 처리한다. 임시 카메라/Canvas 연결은 finally에서 복구한다. 메뉴 캡처 대기 중에도 ESC로 취소할 수 있다. 기존 조립/포장/주문/게임방법 창은 같은 ESC로 닫히지 않으며, 주방 오프닝의 실시간 대사/카메라 연출도 메뉴 동안 정지한다.
- A TutorialGuideState가 안내 단계를 보존한다. 프론트는 실제 이동 거리(월드 단위)·음식 수량(개)과 결과를 ObserveTutorialGuide로 보고하고 현재 GuideStep만 읽는다. 주문 확인 → 이동 → 달리기 → 패티 굽기/회수 → 트레이 보관 → 감자튀김 → 제로 콜라 캔 → 버거 조립/완성 → 포장대로 옮기기(F) → 포장 창(C)에서 봉투 만들기 → 배달 순서다. 안내 완료만으로 음식/재화/본편 완료를 지급하지 않는다.
- 화면이 다시 열려도 이미 수행한 조리 증명을 유지하므로 패티를 바로 트레이로 옮겨도 안내가 막히지 않는다. 포장 창의 소유 로딩 토큰이 하나일 때만 포장 안내 관측을 허용한다. 튜토리얼 배달 실패의 A PrepareTutorialRetry는 안내를 패티 조리 단계로 돌리고, 일반 주방 왕복은 안내를 초기화하지 않는다. 완전한 0번 재시작 때만 주문 확인 안내부터 새로 시작한다.
- 설명 UI는 사용자가 제공한 두 Tutorial 이미지에서 재사용한다. 원본 임포트/자동 슬라이스는 바꾸지 않고 필요한 카드 영역만 런타임 Sprite로 참조하며 해제한다. 조립 안내는 통 클릭=즉시 추가와 A/D 선택+F 추가를 구분한다.
- 자동 검증은 Assets/Tests/BackendA/Editor/RequestedPresentationTests.cs와 기존 StageSelectionTests, MainMenuPointerTests, Stage0JourneyTests, BusinessClockTests를 별도 Unity 프로세스에서 실행한다. 추가 테스트 화면을 만들지 않는다.

검증: 관련 10개 테스트가 통과했다(중복 재실행 제외). 안내 모델·전체 화면 지도/고정 UI/좌우 끝 이동·다섯 ESC 선택지/환경설정 전환·정지 시계·0번 재선택·실제 조리/실패 재조리/성공/본편 전환을 포함한다. 블러 배경, 지도 양 끝, 제공 이미지 안내 카드의 렌더링도 확인했다. 검사와 캡처는 별도 Unity 프로세스에서 실행해 현재 편집기의 실제 입력 장치를 변경하지 않았다.

최종 ESC 검사는 테스트 키보드 이벤트 → 전역 메뉴 Update 경로로 실행했고, 이미 소비한 ESC를 중복 처리하지 않는 것과 조립 화면 취소/패티 보존 회귀 검사도 통과했다.


## 튜토리얼 안내 표현 및 첫 주문 조립 보정

- 안내 그림의 원본 PNG와 투명도를 유지한다. 별도로 추가했던 누런 패널은 제거하고 검정 alpha 0.40 배경과 흰 글씨를 사용한다. 기구 위 동작 안내도 검정 alpha 0.48 배경/흰 글씨이며 같은 문장을 카드에 중복 출력하지 않는다. 그림의 투명 영역을 불투명하게 채우거나 원본 이미지/임포트 설정을 변경하지 않는다.
- A 안내의 첫 단계는 ReadOrder다. 실제 주문서 버튼을 누르고 내용을 읽은 뒤 닫아야 이동 안내로 진행한다. 이동/달리기 이후 그릴·트레이·튀김기·냉장고·조립대·포장대의 실제 TutorialTargetPosition(월드 좌표)과 근접 판정을 읽어 제공된 노란 화살표를 배치한다. 멀면 이동, 도착하면 실제 입력, 조리 중이면 대기, 완료하면 회수 안내로 바뀐다. 냉장고는 F가 아니라 실제 주문 음료에 대응하는 1~4번 키를 안내한다.
- 화살표는 현재 카메라로 기구 좌표를 투영하고, 안내 카드는 대상 반대쪽 상단에 배치한다. 현재 안내와 겹치는 기존 F/C 표시는 렌더링만 일시 숨기고 원래 상태로 복구한다. 실제 상호작용/조리 시간은 바꾸지 않는다. 화면 상단의 완성 버튼은 화살표를 아래에 놓아 위를 향하게 하므로 화면 밖으로 잘리지 않는다.
- TutorialBurgerPlan은 Stage1Run.Batch의 현재 실제 주문 expected.burgers 재료 ID/수량을 복사해 조립 순서를 만든다. 튜토리얼의 다음 재료 번호(0~9, 완료/일반 조립은 -1)는 BurgerAssemblyController.NextTutorialIngredientIndex에서 읽는다. 원본 주문을 변경하지 않으며, 양파 제외나 패티 수량 변경도 실제 주문 데이터에 따라 반영한다.
- 실제 0번 조립에서는 다음에 올릴 재료 통만 노란 테두리/화살표로 강조하고 올바르게 올리면 다음 재료를 선택한다. 다른 재료 요청은 TryPlaceSelectedIngredient()가 false로 거절하며 레이어/패티 예약/재고를 추가 소비하지 않는다. TutorialInstruction에서 흰 글씨 정정 안내를 읽는다. 주문 재료를 모두 올리기 전에는 완성할 수 없고, 완료 시 실제 완성 버튼을 강조한다. 본편 자유 조립에는 이 제한을 적용하지 않는다.
- 주방 위 조립 화면은 실행 시 이동하므로 강조 선을 조립 오브젝트의 로컬 좌표로 보관한다. 하이라이트가 원래 주방 좌표에 남지 않고 실제 재료 통을 따라간다. 튜토리얼에서는 겹치는 기존 재료 올리기 배너를 숨기고 새 단계 안내를 사용하며, 본편 배너는 유지한다.
- 추가 자동화 검증은 Assets/Tests/BackendA/Editor/TutorialGuidanceTests.cs에서 실제 주문 기반 재료/수량, 투명 그림+검정 배경+흰 글씨, 실제 기구 좌표/근접 키 안내, 양파 오선택 거부, 다음 재료 강조, 완성 버튼 위치, 한 번만 저장/패티 소비를 확인한다. 별도 Unity 프로세스에서 검사하고 기구별/조립 단계별 렌더링을 확인한다.

검증: 이번 보정의 안내·조립·0번 여정·기존 조립 회귀 검사 총 8개가 통과했다. 그릴/튀김기 이동 및 상호작용, 재료 통 강조와 완성 버튼 화살표는 실제 렌더링으로 확인했다.


## 2026-11-05 Test 브랜치 Cooking / main 병합

- 현재 연결은 Cooking의 주방 튜토리얼 → 실제 조리·포장 → 배달 → 성공 확인 → Stage_Select다. 위의 예전 문서에 있는 성공 즉시 본편 주방 이동 설명보다 이 경로를 우선한다.
- main의 카페24 써라운드 공용 글꼴, 주문서, 버거 3슬롯 보존·되돌리기를 유지한다. Cooking의 실제 주문 기반 재료 순서 제한은 튜토리얼에서만 적용한다. 슬롯 복원·되돌리기 후 다음 재료 안내도 현재 조립 상태를 읽는다.
- Cooking에서 가져온 기존 튜토리얼/ESC 메뉴/스테이지 선택·준비 화면의 텍스트는 같은 카페24 글꼴을 참조한다. 새 화면은 만들지 않았다.
- 기존 Test 전용 KitchenDeliveryTransfer는 현재 Stage1Run과 PackingState.TransferAccepted 흐름으로 대체되어 제거했다. 이전 API를 사용하는 KitchenDeliverySceneTests 대신 Editor/Stage0JourneyTests가 실제 조리·포장·배달·재시도·선택 흐름을 검증한다. 기존 포장 모델 검사도 현재 API로 맞췄다.
- 상태 변경은 GameFlowController를 통하고 Session은 표시용으로 읽는다. Changed/RunReset은 OnEnable에서 구독하고 OnDisable에서 해제하며 화면 진입 즉시 현재 상태를 읽는다. 프론트는 시간·재화를 중복 변경하지 않는다.

검증 결과: 분리된 Unity 6000.0.65f1 프로젝트 전체 152개 중 151개 통과. 남은 배달 입력 검사는 두 ESC를 같은 프레임에 합성하여 새 중복 소비 방지와 충돌한 것으로, 입력 사이에 한 프레임을 두어 수정했다. 수정한 검사와 TutorialGuidanceTests(카페24 글꼴 참조 포함) 4/4 재검사 통과. 전체 묶음을 수정 후 다시 실행한 것은 아니며, 전체 결과와 재검사 결과를 Documentation/MergeValidation-20261105에 보관한다. 실제 조리·포장·실패 재도전·성공 후 선택·본편, 버거 슬롯/되돌리기, 안내·일시정지 관련 검사는 전체 묶음에서 통과했다. 튜토리얼 재료 강조/완성 버튼 및 3슬롯 렌더 캡처를 확인했다. 독립 실행 파일 빌드와 장시간 수동 플레이는 수행하지 않았다.

검증 환경 참고: 새 프로젝트의 Pixel Perfect 패키지 변환기에 기존 네임스페이스 참조 오류가 있어 현재 작업 환경의 동일 패키지 캐시 수정본을 검증용 복사본에 사용했다. 저장소의 Packages 설정은 변경하지 않았다.


## 2026-11-05 게임 시작 로딩 연속성

- 프론트 SceneTransition은 Stage1_Start를 공유 Run/HUD 준비용으로 로드한 뒤 같은 불투명 로딩 화면 아래에서 Kitchen까지 연속으로 이동한다. 중간 시작 씬은 표시하지 않으며 기존 Stage1Entry의 별도 주방 전환은 발생하지 않는다. A 시작 API/Session/재화·시간 처리 방식은 유지한다.
- 게임 시작에서는 메뉴가 약 1.5초 동안 어두워지고, 검정 화면에서 기존 오토바이 애니메이션을 재생한다. 주방 준비 후 오토바이를 먼저 지우고 약 1.5초 동안 주방을 밝힌다. 씬 로딩이 오래 걸리면 검정 화면에서 기다린다.
- LoadingSilhouette 표시 셰이더는 원본 loading.png를 수정하지 않고 낮은 알파 잔상을 제거한다. 프레임 수/속도/크기와 원본 임포트는 유지한다. 새 화면은 만들지 않았다.
- Assets/Tests/BackendA/Editor/SceneTransitionTests에서 시작 버튼 요청 경로의 중간 씬 불투명 배경, 애니메이션 진행, 주방 최종 도착, 단일 전환 및 튜토리얼 세션 보존을 검증한다.
- MainPlayMenuManager/MainMenuManager는 새 시작 때 별도의 StartNewGame()을 먼저 호출하지 않는다. 오프닝/음식 준비 후 StartOrResumeMainPlay()를 한 번 요청하여 튜토리얼 시작과 일반 시작이 겹치지 않게 한다.
- Stage1Entry는 영속 Run에 붙어 있으므로 오프닝 잠금이 풀려도 이미 Kitchen에 도착했으면 재이동하지 않는다.

검증: 분리된 Unity 6000.0.65f1 프로젝트에서 최종 전환·주문서 검사 3/3 통과, 오프닝 잠금 해제 이후 재로딩 방지를 강화한 시작 검사 1/1 통과. 앞선 관련 검사에서 실제 조리·배달·재도전과 스테이지 선택도 통과했다. 1920×1080 로딩 캡처로 검정 배경, 오토바이 실루엣과 잔상 제거를 확인했다. 결과와 캡처는 Documentation/LoadingValidation-20261105에 보관한다. 전체 테스트 묶음 및 독립 실행 파일 빌드는 이번 수정 후 재실행하지 않았다.

## 첫 주방 화면 밝기와 오프닝 표시

- SceneTransition의 주방 밝아짐 신호가 시작되면 KitchenOpening이 첫 대사와 캐릭터 애니메이션을 바로 진행한다. 오토바이가 사라질 때까지는 검정 배경을 유지한다.
- 첫 주문서를 확인하기 전에는 Stage1HUD의 배달 시작·주문서 버튼을 숨긴다. KitchenOpening이 주문서 확인 시 HUD를 다시 표시하고 기존 주문 창을 연다. 화면 종료 시 표시 잠금을 해제해 다음 씬에 영향을 남기지 않는다.
- 프론트의 표시 제어만 변경한다. 회차·시간·재화·주문 상태 변경 요청은 계속 GameFlowController를 사용한다.
- 첫 대사 중 표시되던 임시 하단 문구를 숨겨 캐릭터와 말풍선만 보이게 한다.

검증: 분리된 Unity 6000.0.65f1 프로젝트에서 시작 로딩·첫 주문서·튜토리얼 안내 5/5 통과. 임시 하단 문구 제거 후 시작 연출 1/1 재검사 통과. 밝아지는 중간 프레임 캡처에서 배달 시작·주문서 버튼 없이 캐릭터와 첫 대사가 바로 표시되는 것을 확인했다. 결과와 캡처는 Documentation/LoadingValidation-20261105에 보관한다.

## 게임 시작 밝기 전환 시간 (이전 설정)

- 당시에는 게임 시작 버튼으로 진입하는 Stage1_Start 경로에서 메뉴를 1.5초 동안 검게 덮고, 로딩이 끝난 뒤 주방을 1.5초 동안 밝혔다. 두 밝기 변화의 합은 약 3초였다. 실제 씬 로딩이 길면 가운데 검정 화면과 오토바이 애니메이션을 더 유지했다.
- 시작 메뉴가 어두워지는 동안 오토바이는 숨기고, 완전히 검정이 된 뒤에 표시한다. 다른 씬 전환의 기존 연출 시간은 유지한다.

검증: Unity 6000.0.65f1 분리 프로젝트에서 기존 공통 전환·첫 주문서 검사 2개 통과, 시작 어두워짐/밝아짐 각각 약 1.5초와 오토바이·오프닝·버튼 숨김을 확인하는 검사 1개 재실행 통과. 결과는 Documentation/LoadingValidation-20261105/StartFadeTimingTest.xml에 보관한다.


## 2026-11-05 시작 페이드 속도 보정

- 게임 시작 메뉴의 어두워짐과 주방의 밝아짐은 각각 약 3초다. 두 구간의 시작과 끝을 완만하게 바꿔 밝아짐 초반에 주방이 갑자기 드러나지 않게 했다. 중간에는 기존 검정 오토바이 애니메이션을 최소 1초 유지하며, 실제 씬 로딩이 길면 검정 화면에서 더 기다린다.
- 다른 씬 전환의 시간, 주방 오프닝과 첫 주문서 확인 순서, A의 시간·재화 변경 경로는 유지한다.

검증: 분리된 Unity 6000.0.65f1 프로젝트에서 공통 전환·게임 시작 페이드·첫 주문서 연결 3/3 통과. 시작 검사는 어두워짐과 밝아짐을 각각 약 3초로 측정하고, 밝아짐 초반의 검정 유지·오토바이 재생·오프닝/버튼 표시를 확인한다. 결과는 Documentation/LoadingValidation-20261105/SlowFadeTimingTests.xml에 보관한다.

## 2026-11-05 첫 오프닝 1초 정지

- 게임 시작의 주방 밝아짐이 완전히 끝난 뒤, 기존 ChefSigh 첫 프레임의 서 있는 자세를 약 1초간 유지한다. 그동안 말풍선은 비워 두고 애니메이션 프레임을 넘기지 않는다. 이후 기존 첫 대사와 한숨 프레임을 순서대로 재생한다.
- ESC 전역 메뉴가 열려 있으면 이 1초 대기 시간도 진행하지 않는다. 배달 시작·주문서 버튼은 기존처럼 첫 주문서 확인 전까지 숨긴다. 상태·시간·재화 처리 방식은 변경하지 않는다.

검증: 분리된 Unity 6000.0.65f1 프로젝트에서 시작 로딩·서 있는 1초·첫 대사 시작·첫 주문서 연결 2/2 통과. 완전히 밝아진 뒤 약 0.7초 시점의 화면 캡처에서 같은 캐릭터 자세, 빈 말풍선, 숨겨진 배달·주문서 버튼을 확인했다. 결과와 캡처는 Documentation/LoadingValidation-20261105에 보관한다.

## 2026-11-05 첫 주문 버튼과 이동 안내 연결

- 주방 오프닝의 별도 오른쪽 주문서 버튼은 만들지 않는다. 첫 주문 알림과 카메라 복귀가 끝나면 `Stage1HUD.OpeningOrderReady`로 왼쪽 위 `orders` 버튼만 표시한다. `KitchenOpening.OrderReceiptButton`도 이 버튼을 돌려준다. 버튼을 누르면 오프닝의 `CheckOrder`가 주문 확인을 완료하고 작은 주문 카드를 연다.
- 오프닝 중에는 `OpeningOrderPending`이 배달·타이머 등 나머지 HUD를 숨긴다. 오프닝 종료나 화면 이탈 때 두 표시 플래그와 버튼 리스너를 정리한다. 프론트는 주문 확인용 클릭만 연결하며 시간·재화·주문 판정은 변경하지 않는다.
- `GuidedKitchenTutorial`은 왼쪽 위 버튼을 가리킨다. 이동·달리기 단계는 실제 해당 키가 처음 눌린 뒤 화면에 보이는 시간으로 1초를 기다린 다음 기존 이동 거리 판정을 A에 요청한다. 시스템 메뉴가 열린 동안 대기 시간은 누적하지 않는다.
- 이동 안내 아틀라스의 주황색 눌림 키 이미지를 현재 입력에 맞춰 흰색 키 위에 표시한다. 안내 배경과 목표 안내는 공용 크림색 설명 프레임을 사용한다.

## 2026-11-05 주문 카드와 포장 후 배달 안내

- 튜토리얼의 작은 주문 카드는 제공된 빨간 X 버튼으로 닫는다. 첫 주문 안내에는 왼쪽 위 `orders` 버튼으로 다시 펼칠 수 있다고 명시한다. 주문 조회는 시간·재화·판정을 변경하지 않는다.
- 이동·달리기 그림 안에 제목과 조작법이 이미 있으므로 해당 단계의 별도 제목·본문을 숨기고 설명 칸 높이를 그림에 맞춘다.
- 포장 완료 후에도 포장 창이 열려 있으면 배달 버튼 대신 포장 창 닫기 동작을 안내한다. 창을 닫은 뒤에 `Stage1HUD.travel` 배달 시작 버튼을 가리킨다. `PackingController.IsOpen`은 읽기만 하고 UI가 직접 닫기 이벤트를 실행한다.

## 2026-11-05 시작 길이 조정

- 현재 게임 시작 어두워짐은 약 2초, 주방 밝아짐은 기존 약 3초다. 주방이 완전히 밝아진 뒤 캐릭터의 정지 시간은 0.5초다. 위의 3초 어두워짐·1초 정지는 이전 설정 기록이다.
- 요청에 따라 이번 수치 조정 후 자동 테스트는 실행하지 않았다.

## 2026-11-05 주방 첫 등장 걸음 연출

- 게임 시작의 주방 밝아짐이 시작될 때 기존 Player의 걷기 애니메이션으로 왼쪽 튀김기 위치에서 원래 시작 위치까지 약 3초 동안 이동한다. 카메라는 두 지점이 보이는 구도에서 원래 오프닝 근접 구도로 이동한다.
- 도착 즉시 기존 한숨·첫 대사 연출을 시작한다. 종전의 밝아진 뒤 0.5초 정지 시간은 제거한다. 오프닝 동안 기존 입력·물리 이동은 잠시 멈추고 종료 또는 중단 시 원래 시작 위치와 상태로 복구한다. 음식·재화·시간·주문 데이터는 변경하지 않는다.

검증: Unity 6000.0.65f1 분리 프로젝트에서 게임 시작 전환 검사 1/1 통과. 페이드 중 튀김기 쪽의 기존 걷기 프레임, 원래 자리 도착 후 첫 대사 시작, 버튼 숨김을 확인했다. 중간 화면 캡처와 결과는 Documentation/LoadingValidation-20261105에 보관한다. 요청에 따라 다른 테스트 묶음은 실행하지 않았다.

## 2026-11-05 등장 걷기 프레임 재생 보정

- 로딩 중 A가 게임 시간을 멈추므로 기존 Player Animator가 위치 이동만 하는 동안 정지해 있었다. 등장 걸음 동안 Animator.updateMode를 UnscaledTime으로 바꾸고, 도착 또는 중단 시 원래 모드와 활성 상태를 복원한다. 음식·시간·재화·입력 경로는 변경하지 않는다.

검증: Unity 6000.0.65f1 분리 프로젝트에서 게임 시작 전환 검사 1/1 통과. 실제 걸어오는 동안 서로 다른 걷기 스프라이트가 2개 이상 표시되는 것을 자동 확인했다. 결과는 Documentation/LoadingValidation-20261105/WalkingFramesTest.xml에 보관한다.
