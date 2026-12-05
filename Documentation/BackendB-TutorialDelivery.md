# 튜토리얼 현관 배달 연결

실제 튜토리얼 배달은 도착지 대사 → 주문 요청사항 열기 → 배달지 확인 → 주문창 닫기 → 이동 안내 순서로 표시한다. `GuidedKitchenTutorial`은 이동 안내부터 `TutorialDeliveryController.GuidedTravelReady`를 true로 갱신해 현관 F 입력을 연다. 첫 F 입력 뒤 `GuidedDoorDialoguePending`을 읽어 주문 조건 대사를 띄우고, 다음 입력을 `ConfirmGuidedDoorDialogue`로 전달해 기존 배달 메뉴를 연다. 판정과 재시도는 기존 경로를 사용한다. 독립 연습 씬에서는 기존 F 입력으로 바로 배달 메뉴를 연다.

현관에 정상 배달한 봉투의 완료 안내가 표시될 때 `IsShowingDoorstepCompletion`을 읽어 셰프의 인사를 띄운다. 인사는 완료 연출과 함께 자동으로 닫힌다. 실제 결과가 저장되면 `Stage1HUD`가 주문창을 접고, 연출 종료 후 기존 `TutorialDeliveryView`가 좌측 하단에 음식·배달 조건 판정과 계속하기 버튼을 표시한다. 셰프 대사와 상단 안내는 주방과 같은 프레임·색·글꼴을 사용한다. 배달 결과의 바탕은 `Assets/Sprites/stage1/UI/Results/delivery_result_panel_v1.png`의 빈 칸 원화를 사용한다. 봉투와 확인 창은 기존 원화를 유지하며 튜토리얼 배달에서 금색을 줄인다.

최신 저장 구도는 `DeliveryCloseupSetup.Build`의 V3다. [현재 상태 및 직접 입력 검토 제한](Delivery-Work-Status.md), [최신 검증 자료](DeliveryValidation/Closeup/README.md)를 우선한다. 아래 V2는 이전 기록이다.

## 2026-11-04 전신 수령·퇴장·닫힘 표시

튜토리얼 전용 보완본은 `FirstPerson/Completed`에 저장한다. 기존 상반신을 확대/가림으로 대체하지 않고 전신·측면·뒷모습 프레임을 연결했다. 수령 때 같은 봉투 하나를 NPC 손 기준점으로 이관하며, 팔 회수 후 반응 → 방향 전환 → 실내 보행 → 문 닫힘 완료 → 이동 화면 복귀 순서다. 말풍선은 머리 기준점을 추적한다. [현재 연결 안내](FirstPerson-Delivery.md)와 [V2 검증 폴더](DeliveryValidation/FirstPersonV2)를 따른다. 아래 날짜별 기록의 과거 프레임·반응 창 설명과 구분한다.

## 2026-11-03 튜토리얼 1인칭 현관

현재 `Tutorial_delivery`의 기본 흐름은 [FirstPerson-Delivery.md](FirstPerson-Delivery.md)를 따른다. 아래 이전 기록의 월드 옆 F 메뉴·큰 결과 창·반응 확인 버튼은 미연결 표시의 호환 경로 설명이다. 저장된 튜토리얼은 F에서 이동을 잠그고 2D 현관으로 진입하며, 결과 반응 뒤 자동으로 이동 화면에 복귀한다. 주방 이동은 자동 실행하지 않는다.

## 2026-11-01 음료 / 최종 확인 표시 보완

- 실제 음료 ID는 일반 캔 `cola`, 일반 페트 `cola-bottle`, 제로 캔 `zero-cola`, 제로 페트 `zero-cola-bottle`이다. 튜토리얼 전용 `TutorialZeroCola.asset`은 주문과 준비 봉투에 기존 `zero-cola`를 사용한다. 의도적인 누락/중복/재료 오류 연습 사례는 유지한다. 냉장고 3번 제로 캔 → 실제 포장 → 같은 ID 판정으로 연결한다.
- `Tutorial_delivery.data`와 `Stage1_Start`의 `Stage1Run.tutorialSource`는 같은 전용 원본이다. 본편의 `recipeSource`는 기존 일반 캔 `TutorialPractice.asset`을 유지해 다른 스테이지 음료를 바꾸지 않는다. 재생성 도구도 이 분리를 따른다.
- `TutorialDeliveryView.ShowConfirmation`은 선택한 Bag.contents.foods의 실제 ID별 개수를 합산해 음식 이름과 수량을 표시한다. 일반/제로·캔/페트는 다른 ID이므로 합쳐지지 않는다. 주문의 요구 음식이나 봉투 ID로 표시를 대신하지 않는다. 내부 ID는 판정/중복 방지에 유지한다.
- 기존 픽셀 폰트·확인 배경·버튼·봉투 아이콘을 유지한다. 내용 칸에는 기존 결과용 ScrollRect/RectMask2D를 임시 재사용해 긴 이름/목록도 읽을 수 있게 하고, 재선택·닫기·다음 화면에서 원래 부모/위치/크기/스크롤 연결을 복원한다. 별도 화면/프리팹은 추가하지 않는다.
- 검증: Unity 6000.0.65f1에서 관련 13개 테스트를 확인했다. 실제 제로 캔 조리·포장·튜토리얼 배달, 기존 확인/취소/결과 흐름은 통과했고, 캡처 도구의 EditMode 정리를 보완한 뒤 관련 8개 재실행도 통과했다. 마지막 글자 크기 보완 후 데이터·표시 7/7 재확인. 1280×900, 1920×1080, 720×1280 캡처와 기본 세 품목의 높이·긴 목록 스크롤을 검증했다. 결과는 `.utmp/ConfirmationValidation/Results.xml`, `FinalResults.xml`, `VerifiedResults.xml`에 있고 캡처는 그 아래 Project/Documentation/DeliveryValidation의 SelectedContents 파일이다. 독립 빌드/수동 장시간 플레이는 미실행이며 기존 CS0436 경고는 남아 있다.

> 2026-11-01 MainPlay 실제 스테이지 0: 주방의 실제 조리·포장 봉투로 `Tutorial_delivery`에 출발한다. 기존 Run의 단일 DeliverySession을 연결하고 `usePracticeBags`를 런타임 복사본에서만 끈다. A의 실제 0번 시계를 왕복에서 보존한다. 제한 시간 설정은 없어 경과 시간을 표시하며 본편 정산에는 반영하지 않는다. 실제 성공 판정 → NPC 반응 종료 → 결과 확인 → 복귀 버튼에서만 1번 주방으로 한 번 전환한다. 실패는 같은 0번 주방에서 재조리한다. 아래 독립 연습 씬의 연습 봉투·재시작 동작도 유지한다. 최신 API 계약은 [BackendA-Integration.md](BackendA-Integration.md), 전체 경로는 [GameFlow-Integration.md](GameFlow-Integration.md)를 따른다.

> 2026-10-30: 새 에셋 연결과 문/고객 등장 연출은 [에셋 팩 문서](DeliveryAssetPack/Integration_KO.md)를 참고한다. 요청사항 상시 공개·말 걸기 제거를 유지한다.

## 저장된 플레이 흐름

`Assets/Scenes/Tutorial_delivery.unity`를 Editor에서 열어 Play한다. 고객 오브젝트는 보존하며 시작 시 SpriteRenderer와 기존 Collider 표시/활성만 숨긴다. 고객 데이터와 대기 Animator는 유지한다.

1. 현관 범위에서 F → 주인공 옆 작은 메뉴: 1 노크하기 / 2 벨 누르기 / 3 문 앞에 두기. Esc는 닫기.
2. 벨·노크 클릭 → 해당 주문에 즉시 실행 기록 → 나오는 중 → 연결된 문 열림·걷기 연출 후 기존 고객이 등장한다(연출 미연결 시 기존 페이드 사용). 이 동안 호출과 전달을 거부한다.
3. 나온 고객 근처에서 다시 F → 1 직접 전달만 표시한다. 2/3번과 숨겨진 문 앞 배달 콜백은 거부한다. 말 걸기 메뉴/상태는 제거했다. 등장 자체로 주문을 완료하지 않는다.
4. 상단 영수증 → 주문 상세에서 요청사항을 시작부터 읽는다. 호출·등장·거리와 무관하며 F로 자동 확대하지 않는다.
5. 문 앞/직접 전달 선택 → 가방에서 봉투 선택 → 짧은 최종 확인 → 확정. 직접 전달은 나온 고객 범위에서만 허용한다.
6. 봉투 이동 → 월드 고객 반응(집 안 고객은 결과 초상 반응) → 말풍선 → 선택적 상세 결과 → 결과 확인 → Kitchen 복귀.

벨·노크는 선택 토글이 아니다. 실행을 수락한 순간 기록하며 ESC/닫기/봉투 변경/확인 취소로 지우지 않는다. `PerformedActions(orderId)`는 주문별 기록만 반환한다. 최종 판정은 기록과 전달 방식의 합집합을 기존 DeliverySession에 전달한다. 거절된 호출은 기록하지 않는다.

숫자키와 마우스는 `GameFlow`의 입력 허용 상태를 검사하는 `TutorialDeliveryController.ActivateInteractionSlot(1~3)`을 함께 사용한다. 실행 함수는 이미지·Sprite 이름을 읽지 않는다. F로 연 프레임은 다른 행동을 실행하지 않으며, 한 프레임에는 한 메뉴 행동만 수락한다. 숨은 메뉴/영수증/가방/확인 화면에서는 메뉴 숫자키를 처리하지 않는다. 에셋 구성과 이미지 교체 절차는 [BackendB-InteractionMenu.md](BackendB-InteractionMenu.md)를 따른다.

F 메뉴에서는 이동을 유지하여 범위를 벗어나면 닫힌다. 가방/확인에서는 기존 PlayerMovement의 enabled를 기억해 잠시 정지하고 닫으면 복원한다. 일시정지와 Time.timeScale은 변경하지 않는다. ESC는 열린 영수증부터 닫고, 그 다음 상호작용/가방을 닫는다.

영수증을 열면 기존 행동 메뉴 또는 가방/확인 창과 재료 패널을 숨긴다. 닫으면 기존 선택과 창을 복원한다. 영수증 표시 중에는 숨은 호출/전달/봉투 선택/확정 콜백을 Controller에서도 거부한다. 영수증 패널 배경은 포인터 입력을 받아 뒤쪽 클릭을 가린다. 이동 중 영수증은 이동을 정지시키지 않으며, 가방에서 열었을 때는 기존 가방의 이동 잠금을 유지한다.

## Inspector 참조와 단위

TutorialDelivery 루트의 TutorialDeliveryController:

| 참조/설정 | 연결과 의미 |
| --- | --- |
| player / playerMovement / playerBody / playerAnimator | 기존 Player. 공용 프리팹·이동 코드는 수정하지 않음 |
| customer / npcRenderer / npcAnimator | 기존 tutorial_NPC. 생성/삭제/크기 변경 없음 |
| doorstep | DoorstepInteraction. 배경 그림과 별개로 편집 시점에 배치한 현관 상호작용·문앞 전달 기준점 |
| customerArrival | CustomerArrival. 기존 NPC의 문앞 등장 위치 |
| interactionAnchor | DeliveryInteractionAnchor. 직접 전달 봉투의 도착점 |
| doorRadius / interactionRadius | 각각 현관/고객 반경. Unity 월드 단위 |
| emergenceDelay / fadeSeconds | 호출 후 대기/페이드. 초, scaled 시간으로 일시정지에 따라 멈춤 |
| reactionSeconds | 반응 최소 시간. 초, unscaled 시간 |
| view | 편집 시점에 저장한 DeliveryCanvas UI |
| data | TutorialPractice.asset. 연습 주문/봉투/재료 표시 목록/고객 응답 문구 |
| happyFrames / angryFrames | 기존 기쁨/분노 각 4장. 발 기준 피벗과 PPU 유지 |
| shopScene | 기존 Kitchen. 프로젝트 빌드 설정은 변경하지 않음 |

고객 상태는 `Inside → Emerging → Available → Completed`이며, 호출 없이 문앞 배달하면 `Inside → Completed`다. 숨은 고객의 반응을 보여주려고 월드 NPC를 꺼내지 않는다. 호출 중 루트를 잠시 비활성화하면 재활성화 때 등장 진행을 다시 시작하되 호출 기록과 상태는 보존한다.

메뉴/가방 단계에서 Controller 또는 루트를 비활성화하면 메뉴/봉투 선택 표시를 닫고 이동 상태를 복원한다. 전달 이동/고객 반응 중 비활성화하면 이미 저장한 판정 결과를 유지하고, 재활성화 시 표현만 재시작한다. 봉투 차감과 DeliveryCompleted는 반복하지 않는다. 반응에 진입한 경우에만 NPC Sprite/Animator를 원래 상태로 복원하므로 전달 이동 중 중단해도 대기 Animator를 끄지 않는다. 반응이 중단된 동안에는 결과 확인 요청을 거부한다.

## 영수증·가방·공통 표시

상단 영수증 버튼 → 주문 목록 → 상세 → 목록/닫기. 현재 튜토리얼의 주문은 하나이며 완료 상태도 목록에 표시한다. 미니맵은 실제 Player와 현관 기준점을 사용하고 유효 배달 완료 시 성공/실패 모두 완료 표시로 바뀐다.

음식·수량·제공된 총액·주문번호는 원본 데이터를 표시한다. 제공되지 않은 단가/세금/행별 금액을 계산하거나 만들어 넣지 않는다. 이미지에 인쇄된 제목은 중복 표시하지 않는다.

요청사항은 주문 접수 시점부터 항상 공개한다. 상세 영수증을 열면 원문이 표시되며, 고객 호출 전·이동 중·거리 이탈 후에도 동일하다. 영수증 닫기/일시정지는 요청을 다시 가리지 않는다. 기존 블러 리소스는 참조 호환용으로 보존하지만 생성/렌더하지 않고 가림 안내도 숨긴다. 말 걸기 함수와 메뉴 오브젝트는 제거했다. 주문·봉투·행동 기록·판정 규칙은 변경하지 않는다.

가방은 위 3칸/아래 2칸이며 실제 보유 봉투만 표시한다. 이 배치는 본편 용량 규칙이 아니다. 초과 봉투는 페이지로 표시한다. 선택 테두리와 작은 선택 봉투 아이콘을 사용한다.

열린 가방은 세션 변경 버전을 확인해 외부 봉투 추가/제거를 목록에도 반영한다. 선택/확정 사이에 버전이 바뀌면 기존 판정 보호에 따라 다시 선택해야 한다. 빈 재료 표시명은 같은 ID의 유효한 표시명, 없으면 ID를 사용한다. 상세 결과를 열면 초상을 숨겨 판정 이유와 겹치지 않게 한다.

봉투 Hover → 오른쪽 고정 패널. 음식과 재료는 아이콘/이름/합산한 실제 수량/체크 또는 X로 정렬한다. 체크는 실제 포함, X는 미포함이다. 정답 봉투/재료를 표시하지 않는다. ingredientCatalog에 없는 실제 재료도 합쳐서 표시한다. 아이콘이 없으면 이름/수량은 남긴다. 여러 햄버거는 작은 이전/다음 탭으로 개별 확인한다. 패널 안에서 탭·휠·스크롤을 조작할 수 있고 봉투와 패널 모두를 떠나면 짧은 유예 후 닫힌다. 가방 닫기/봉투 제거 시 표시를 정리한다.

가방은 왼쪽 아래의 좁은 창이며 F 행동 메뉴는 주인공 옆으로 화면 위치를 변환해 배치한다. 가까운 고객/문과 반대편을 우선하고 가장자리에서 방향을 바꾸어 화면 안으로 제한한다. 오른쪽 위 미니맵 아래에 재료 패널을 둔다. 가독성을 위해 좁은 화면에서는 패널 최소 폭 190 Canvas 단위를 사용하므로 20%를 넘을 수 있다.

## 데이터·조리·A 계약

Core/DeliveryModel.cs의 음식·수량·개별 버거 재료·필수/금지 행동 판정, 세션 복사/버전 검사/중복 완료 차단은 재사용한다. 확정 직전 거리·고객 상태·현관 상태·입력 가능·보유 봉투·버전·완료 여부를 재검사한다. 거절하면 소비하지 않고, 유효한 전달은 오배달도 한 봉투만 소비하고 주문을 완료한다. 연출은 소비/완료를 추가 호출하지 않는다.

조리 연결 시 usePracticeBags를 끄고 포장 완료 후 `TryReceiveCookedBag(bag)`을 호출한다. true면 복사 추가, false면 중복 ID/잘못된 구성이다. 폐기는 `TryRemoveBag(id)`. 선택 후 세션 버전이 바뀌면 다시 봉투를 선택한다. 읽기용 `LastResult`, `RemainingBags`, `CustomerState`, `PerformedActions`로 현재 상태를 확인한다.

프론트/관리자는 OnEnable에서 DeliveryCompleted를 구독하고 OnDisable에서 해제한다. 늦게 구독한 화면은 LastResult를 먼저 읽는다. 유효한 전달 확정 후 한 번 발생하며 연출 종료·넘기기·연속 클릭으로 다시 발생하지 않는다. 이 이벤트는 수익 정산이 아니다. 돈·시간·감액률·OrderOutcome은 변경하지 않는다. 본편 복귀는 A GameFlowController.LoadGameplayScene, 독립 튜토리얼은 SceneManager로 기존 Kitchen을 연다.

고객 문구는 successResponse/failureResponse와 responses 목록에서 편집한다. responses.reasonContains가 실제 판정 이유에 있을 때만 그 응답을 사용한다. 양파 추가/벨 금지 샘플 외 오류에는 일반 실패 응답을 쓰고 상세 결과에는 실제 전체 Reasons를 유지한다.

## 파일과 재사용

- Runtime/TutorialDeliveryController.cs: 고객 상태, 현관 입력, 주문별 실행 기록, 최종 확정, 등장/결과 진행.
- Runtime/TutorialDeliveryView.cs: 저장된 메뉴·영수증·가방·전달·초상·말풍선·상세 결과 표시.
- Runtime/DeliveryContentsHover.cs, DeliveryBagSlot.cs: 봉투/패널 사이 Hover 유지.
- Runtime/DeliveryItemList.cs: 실제 수량 합산, 미포함 재료, 버거 탭, 스크롤/페이지.
- Runtime/DeliveryTextStyle.cs: 공통 글꼴·제목/버튼/본문/수량 색과 크기.
- Editor/DeliveryExperienceSetup.cs: 편집 시점 현관 기준점/씬 UI 저장. 현재 씬에 수동 연결은 필요 없음.
- Assets/Prefabs/Common/Delivery/DeliveryPresentation.prefab: 주문/고객/월드 참조와 분리된 공통 표시 UI. 다른 스테이지는 자신의 Controller 연결 계약을 구성해야 하며 자동 배포하지 않음.

공통 이미지/Artwork/블러 Material/TextStyle은 `Assets/Sprites/Common/Delivery`로 GUID를 유지해 이동했다. NPC 반응과 맵은 Tutorial 영역에 남긴다. 자세한 글꼴·에셋 기록은 [BackendB-DeliveryArtwork.md](BackendB-DeliveryArtwork.md).
# 2026-11-04 근접 구도 보정

2026-11-08 재시도 연결: 음식이 정확한 전달 요청 실패는 기존 결과 창에 판정 이유와 `배달 다시 하기`를 표시한다. `Stage1Run`이 전달 직전 실제 봉투/주문을 복사해 보관하며 명시적 버튼에서만 한 번 복원한다. 음식 오류는 기존 주방 재준비다. 일반 씬 재진입/메뉴 닫기는 실패를 지우지 않는다. 단계 안내는 기존 `GuidedKitchenTutorial` 카드/화살표/테두리를 재사용하며 실제 0번에만 표시한다. 상세 계약과 테스트는 [BackendA-Integration.md](BackendA-Integration.md)의 2026-11-08 항목을 따른다.

튜토리얼은 `DeliveryCloseupSetup.Build`로 저장한 전용 씬/프리팹을 사용한다. 원래 맵의 집/닫힌 문을 유지하고 예전 월드 `TutorialEntrance` 덧그림 그룹만 비활성화했다. F 상호작용 기준점과 Collider는 이동하지 않았다. 고객의 논리 상태 `Available`은 1인칭 안에서의 직접 전달 가능 상태이며, 이 상태에서도 월드 NPC Renderer/Collider는 숨긴다. 공통/STAGE1 경로는 이 표시 규칙을 사용하지 않는다.

짧고 둥근 맨손·반팔 보완본은 별도 V3 파일이며, 두 팔은 같은 봉투의 좌/우 접점을 따라 움직인다. 기존 TryDeliverAccepted 수락 이후에만 표시가 진행된다. 수령/회수/퇴장 시 소비·정산을 추가 호출하지 않으며, 문 닫힘 완료 후 기존 이동 화면으로 돌아간다. 세로 레터박스에서도 배경·NPC와 팔을 같은 1280×720 뷰포트로 자른다. 이전 V1/V2 설치 함수를 무심코 다시 실행하면 최신 구도를 덮어쓸 수 있다.

