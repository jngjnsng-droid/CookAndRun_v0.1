# 백엔드 A 작동 코드 연결 안내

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
| 메인 메뉴 | ReturnToMenu() | 현재 회차 초기화 후 MainMenuScene 로드. |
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

## Kitchen 오프닝 연결 (2026-10-30)

프론트 연출 `KitchenOpening`을 추가했다. 연결과 미정 사항은 [Tutorial-Opening.md](Tutorial-Opening.md)를 따른다. 연출의 '동전 몇 개' 표시는 실제 Session 재화가 아니며, 첫 주문서 클릭은 `OrderChecked` 알림만 발생시킨다. 실제 주문 생성/튜토리얼 완료/본편 시작으로 자동 해석하지 않는다.

현재 Cooking 기반 브랜치에는 `Assets/Codes/GameFlowController.cs`와 `BackendA/Runtime/GameFlowController.cs`에 같은 전체 이름의 관리자가 별도로 존재한다. 오프닝과 기존 조리 코드는 Assembly-CSharp의 화면 로딩 관리자 `BeginLoading/EndLoading/IsLoading`을 사용한다. 이 토큰을 BackendA 런타임 관리자의 토큰과 혼용하지 않는다. 관리자 통합은 이번 변경에 포함하지 않았다.

## 포장 화면 연결 (2026-10-30)

포장 기능의 프론트/B 연결은 [Packing-Integration.md](Packing-Integration.md)를 따른다. 포장은 완성 음식을 이동·묶어 기록만 보존하며 주문/재화/시간을 변경하거나 배달 성공을 판정하지 않는다. 포장 창은 기존 Assembly-CSharp 화면 로딩 관리자의 토큰으로 입력을 막고 닫을 때 해제한다. BackendA 런타임의 같은 이름 관리자와 혼용하지 않는다.


## Test 브랜치의 조리·튜토리얼 배달 연결

GameFlowController는 `Assets/Codes/BackendA/Runtime/GameFlowController.cs`의 단일 구현을 사용한다. 기존 조리 호출용 `IsLoading`은 `IsSwitchingScene || Session.LoadingDepth > 0`을 읽는다. `Assets/Codes/GameFlowController.cs`의 중복 구현을 제거하고 파일 GUID는 보존했다. 메뉴의 StartNewGame은 관리자가 Kitchen 로딩까지 처리하므로 메뉴에서 별도 LoadScene을 다시 호출하지 않는다.

포장 창은 기존 BeginLoading/EndLoading 회차 토큰으로 입력/시간을 잠근다. 창 내부의 선택/포장만 자신의 단일 잠금 중 허용하며 외부 로딩/일시정지에서는 거절한다. 관리자의 Esc 일시정지는 로딩 잠금이 없는 때만 처리하여 포장 창 닫기와 중복되지 않는다.

포장 완료 후 창을 닫고 포장대 근처 G 또는 `PackingController.TryStartTutorialDelivery()`로 출발한다. 이 요청은 A의 `LoadGameplayScene("Tutorial_delivery")`를 사용한다. A의 회차/시간/재화는 씬 이동에 유지하고 로딩 시간만 제외한다. 프론트는 Session 값을 조회만 하며 직접 봉투/시간/재화를 중복 변경하지 않는다. 실제 봉투 연결·전달 소비는 [Packing-Integration.md](Packing-Integration.md)를 따른다.

기존 튜토리얼 배달 판정은 연습 주문을 사용하며 본편 주문 정산/재화 지급으로 연결하지 않는다. 본편 결제 규칙이나 미정 수치를 이 작업에서 확정하지 않는다.
