# 튜토리얼 배달 연결

**현재 이미지 UI/요청사항 블러/실제 NPC 반응 연결은 [BackendB-DeliveryArtwork.md](BackendB-DeliveryArtwork.md)를 참조한다.** 아래 '누락 에셋' 기록은 원본 폴더를 받기 전 초기 구현 상태이며 이번 이미지 연결로 대체되었다.

## 실행 및 저장된 씬

`Assets/Scenes/Tutorial_delivery.unity`를 열어 Play한다. 기존 이동/Shift 달리기로 NPC 반경 2 Unity 월드 단위 안에 접근한다.
F 안내 → F로 주문 → 가방 → 봉투 선택 → 행동 선택 → 최종 확인 → 전달 → 결과 확인 → 가게 복귀 순서다.
창을 열면 기존 PlayerMovement만 이전 enabled 상태를 기억하여 멈추고, 닫으면 복원한다. Time.timeScale과 일시정지는 변경하지 않는다.
벨/노크는 독립적인 알림이며 문앞/직접은 하나만 고른다. 행동 선택은 실제 전달이 아니다.
최종 확인은 거리, NPC/Player 활성, 입력 허용, 주문 완료, 보유 봉투와 선택 당시 버전을 다시 검사한다.
전달 거부는 봉투를 보존한다. 유효한 오배달은 하나를 소비하고 주문 완료와 실패 이유를 저장한다.

씬의 `TutorialDelivery` 루트에 Controller와 DeliveryCanvas/View, 저장된 UI, EventSystem/InputSystemUIInputModule을 배치했다.
Controller에는 기존 Player의 Transform/PlayerMovement/Rigidbody2D/Animator, tutorial_NPC의 Transform/SpriteRenderer/Animator가 연결되어 있다.
data는 `Assets/Codes/BackendB/TutorialPractice.asset`, view는 DeliveryCanvas의 View, shopScene은 기존 빌드 등록된 Kitchen이다.
interactionRadius는 Inspector에서 수정하며 루트를 선택하면 Scene의 노란 Gizmo로 확인한다.
UI는 런타임에 생성하지 않는다. 봉투 표시 슬롯 5개와 실제 보관 용량은 다르며 초과 시 페이지로 표시한다.
툴팁은 창 내부 고정 영역에 표시하고 포인터 이탈/닫기/페이지 이동 시 숨긴다.
Editor 메뉴 CookAndRun > Delivery > Save Tutorial Setup은 루트가 없는 씬에서만 생성하며 기존 Inspector 편집을 덮어쓰지 않는다.

## 추가 파일 및 데이터 수정

| 위치 | 역할 |
| --- | --- |
| Assets/Codes/BackendB/Core/DeliveryModel.cs | ID/수량/개별 버거 재료, 보관, 순서 무관 판정, 중복 방지 |
| BackendB/Runtime/TutorialDeliveryData.cs | 편집 가능한 연습 데이터 자산 형식 |
| BackendB/TutorialPractice.asset | 연습용 주문 및 정상/오류 봉투 5개 |
| BackendB/Runtime/TutorialDeliveryController.cs | 접근, 입력, 확정, 이벤트, 반응, 복귀 |
| BackendB/Runtime/TutorialDeliveryView.cs, DeliveryBagSlot.cs | 기존 UI 갱신, 툴팁, 페이지, 선택 표시 |
| BackendB/Editor/TutorialDeliverySetup.cs | 편집 시점 씬 및 연습 자산 생성 |
| Assets/Tests/BackendB/Editor | 판정/씬 참조/실제 Play 진입 자동 검증 |

Project 창 TutorialPractice 자산의 order에서 customerId/destinationId/orderId, expected.foods, expected.burgers[*].ingredients를 수정한다.
required/forbidden은 판정용 비트, requestText는 표시 문구다. 문장을 파싱하지 않는다. displayPrice는 표시 금액으로 지급하지 않는다.
practiceBags의 고유 id와 contents에서 봉투를 편집한다. `burger` 음식 총수량은 burgers 항목 수와 같아야 한다.
수량은 양수 정수이며 동일 ID의 여러 항목은 합산한다. 버거/재료 순서는 정답 여부에 영향을 주지 않는다.
여러 버거가 틀린 경우 동일 레시피부터 소거하고 남은 것을 정렬하여 짝지어 차이를 표시한다. 불일치 버거 번호는 원래 조립 순서가 아니다.
샘플은 본편 확정 수치가 아니다. Play 중 자산 변경은 세션 변경 API가 아니므로 다시 Play하여 적용한다.

## 조리 및 Backend A 연결

현재 조리 시스템은 코드에서 발견되지 않았다. 실제 조리 연결 시 usePracticeBags를 끄고 포장 확정 후 `controller.TryReceiveCookedBag(bag)`을 호출한다.
Bag.id는 세션 내 고유값, contents.foods와 contents.burgers[*].ingredients에는 실제 음식/개별 버거 재료 수량을 넣는다.
true면 복사하여 추가한다. false는 중복 ID/잘못된 수량·구조이므로 조리 쪽에서 성공으로 처리하지 않는다.
원본 데이터 변경은 보관된 봉투에 영향을 주지 않는다. 폐기는 `TryRemoveBag(id)`로 요청한다.
선택 중 봉투가 추가/삭제되면 최종 확인은 버전 차이로 거절된다. 가방을 다시 열어 선택한다.
프론트/관리자는 OnEnable에서 `DeliveryCompleted`를 구독하고 OnDisable에서 해제한다.
늦게 연 화면은 이벤트를 기다리지 말고 `LastResult`와 `RemainingBags`를 읽는다.
결과는 OrderId/CustomerId/DestinationId/BagId/Actions/Success/Reasons를 제공한다. 성공/실패 모두 유효 전달을 소비한 후 한 번 알린다.
이 이벤트는 수익 정산이 아니며 돈/시간/감액률/현금 결제를 계산하지 않는다.
CH0에서 CH1을 시작하거나 OrderOutcome을 제출하지 않는다. 본편 연결 시 A의 run/chapter/order 등록, 시간 종료 중단, 결제와 감액률 계약이 필요하다.
A 상태 변경은 GameFlowController API를 통한다. 본편 실행 중 복귀는 LoadGameplayScene에 위임하며, 독립 튜토리얼은 기존 SceneManager 방식으로 Kitchen에 복귀한다. 새 게임 시작은 호출하지 않는다.
현재 공용 Assets/Codes/GameFlowController.cs와 BackendA/Runtime에 동명 타입이 공존하여 기존 CS0436 경고가 있다. 이번 기능은 BackendA 어셈블리를 명시 참조하며 공용 파일은 보존했다. 본편 연결 전 담당자 정리가 필요하다.

## 누락 에셋 및 남은 연결

Assets 전체에서 delivery_receipt.png, delivery_bag.png, delivery_food_icons.png, delivery_action_icons.png, delivery_ui.png, tutorial_npc_reactions.png는 발견되지 않았다.
존재하는 대기 시트 `Assets/Sprites/Tutorial/tutorial_npc_idle_v2.png`의 Sprite와 Animator는 보존했다.
현재 화면은 민트 가방/크림·노랑 패널과 Unity 텍스트를 사용하는 대체 UI다. 요청 그림을 사용한 도트 UI와 실제 기쁨/분노 프레임 재생은 아직 완료되지 않았다.
파일 도착 시 실제 픽셀 경계를 확인하여 분할하고 저장된 Image에 Sprite를 연결한다. 기존 PNG/GUID는 변경하지 않는다.
Controller의 happyFrames/angryFrames에 동일 PPU/발 기준 피벗의 프레임을 순서대로 지정한다. 미연결 시 기존 외형/대기를 유지하고 결과 확인까지 2초 대기한다.
연결 시 대기 Animator를 잠시 끄고 unscaled 시간으로 반응을 재생한 뒤 Sprite와 이전 활성 상태를 복원한다.
프로젝트 내부 한글 폰트도 없어 Windows 맑은 고딕 등 OS 폰트를 순서대로 시도한다. 배포 OS에 한글 폰트가 없으면 라이선스를 확인한 프로젝트 한글 폰트가 필요하다.
Kitchen은 빌드 등록되어 있다. Tutorial_delivery는 미등록이므로 Editor에서 직접 연다. 플레이어 빌드에 필요하면 File > Build Profiles > Scene List에서 추가하고 실제 진입 흐름을 연결한다. 이번 작업은 프로젝트 설정을 변경하지 않는다.

## Unity 수동 확인 순서

1. Tutorial_delivery Play. D/오른쪽 및 Shift로 NPC 접근/이탈하고 F 안내의 표시/숨김을 확인한다.
2. F 연속/길게 입력해 창 중복이 없는지, 닫으면 이동 복원/봉투 5개 보존이 되는지 확인한다.
3. 가방에서 각 봉투에 마우스를 올려 음식/수량/버거 재료를 비교하고 이탈/닫기 시 툴팁 숨김을 확인한다.
4. 정상 샘플: 봉투-03 → 문 앞에 두기만 → 최종 확인 → 전달. 성공/남은 4개 → 2초 후 결과 확인 → 가게 복귀.
5. Play를 다시 시작해 봉투-01을 같은 행동으로 전달하면 양파 추가로 실패한다. 봉투-02는 콜라 부족, 봉투-04는 콜라 추가, 봉투-05는 치즈 부족이다.
6. 봉투-03과 벨+직접 전달은 벨 금지/문앞 필수 위반 두 이유가 나온다. 문앞/직접 동시 선택은 불가능하다.
7. 최종 확인에서 취소하면 보존된다. 확정 전 Scene 뷰로 Player를 멀리 옮기거나 NPC 비활성화 시 거부하고 보존한다.
8. 확정 연속 클릭은 소비 1개/이벤트 1회다. 완료 고객에게 다시 F로 주문을 열 수 없다.
9. shopScene을 없는 이름으로 바꾸고 복귀하면 오류를 표시한다. Kitchen으로 복원 후 재시도한다.

자동화 및 시각 검증 결과는 아래 검증 기록에 기재한다.

## 검증 기록 (2026-10-28)

Unity 6000.0.65f1에서 최종 컴파일 및 자동화 17/17 통과. 비중첩 접근 위치에서 화면을 다시 렌더링한 통합 테스트도 1/1 통과.
순수 판정 13개, 저장된 씬 참조/취소/거리 검증 3개, 실제 Play 진입 통합 검증 1개로 구성한다.
통합 검증은 정상과 재료 오류 전달, 1회 소비/이벤트, 2초 결과 대기, 복귀 오류 후 Kitchen 재시도를 실행한다.
Test Runner의 EditMode에서 CookAndRun.Delivery.Tests를 실행한다. Play 통합 테스트는 EnterPlayMode/ExitPlayMode로 실제 Play 상태를 사용한다.
증거 파일은 Temp/DeliveryTests.xml 및 Temp/DeliveryTests.log이다. 테스트용 화면/씬을 추가하지 않는다.
기존 씬의 직렬화 오브젝트 41개는 원문을 보존하고 배달 루트/컴포넌트만 추가했음을 별도 비교했다.
기존 GameFlowController 중복 타입, Cinemachine 관련 경고는 남아 있으며 이번 범위에서 수정하지 않았다.
실제 사람의 키보드 F 장기 입력/마우스 포인터 검증과 누락된 반응 프레임의 크기·발 위치 시각 검증은 실행하지 않았다.

가방과 결과 화면은 RenderTexture로 별도 렌더링하여 한글과 화면 배치를 확인했다.
툴팁은 주문을 가리지 않도록 오른쪽에 표시하고, 결과창은 NPC 영역을 남기도록 왼쪽으로 배치한다.
검증 이미지: [가방](DeliveryValidation/DeliveryBag.png), [결과](DeliveryValidation/DeliveryResult.png).

## 현재 장소 미니맵

DeliveryCanvas/DeliveryMinimap에 편집 시점 UI와 DeliveryMinimap 컴포넌트를 저장했다. 오른쪽 위 16px 여백, 332×196 기준 크기를 기존 CanvasScaler로 함께 조절한다.
기존 TutorialMap SpriteRenderer, Player Transform, tutorial_NPC Transform, TutorialDeliveryController를 Inspector에 명시적으로 연결했다.
파란 사각형은 주인공, 붉은 마름모/느낌표는 배달 대상이다. 정상·오배달 모두 유효 전달 완료 시 초록 마름모/완료 기호 및 '배달 완료' 범례로 바뀐다. 플레이어 표시는 계속 갱신한다.
OnEnable에서 DeliveryCompleted를 구독하고 LastResult를 즉시 읽으며 OnDisable에서 해제한다. 늦게 열린 미니맵도 완료 상태를 복구한다. 미니맵은 주문·재화·시간을 변경하지 않는다.
모든 미니맵 Graphic의 raycastTarget은 false이며 클릭 이동/자동 이동 기능이 없다. 카메라와 PlayerMovement는 수정하지 않았다.

원본 tutorial_map.png는 2172×724, 알파가 있는 범위는 (0,0)~(2170,723)이다. 마지막 열 외 별도 투명 테두리는 없다.
현재 Importer 결과의 실제 Sprite.rect는 2048×683, pivot은 (1024,341.5), PPU는 약 94.29098이다. 원본 PNG 크기를 그대로 월드 좌표로 가정하지 않는다.
실제 Sprite.rect/피벗/PPU와 맵 Transform의 역변환을 사용하며 RawImage도 같은 Sprite 영역을 표시한다. mapSource의 Transform 스케일·회전과 flipX/flipY를 반영한다.
normalizedRegion 기본값 (0,0,1,1)은 전체 Sprite 사각형이다. 다른 맵의 투명 여백을 제외하려면 표시 범위를 0~1로 명시한다. 범위는 뒤집기 적용 후 보이는 이미지 기준이다.
playerOffset/destinationOffset은 대상 Transform의 로컬 단위 오프셋이다. 기본은 실제 Transform 원점이므로 애니메이션 프레임 크기에 따라 표시가 튀지 않는다.
가장자리에서는 아이콘의 크기·회전 반경과 edgePadding을 포함하여 좌표를 제한한다. 정확한 원점 위치를 투영한 뒤 잘릴 경우에만 안쪽으로 제한한다.
맵/대상 변경은 mapSource/player/destination/delivery를 다시 연결한다. mapDisplaySize(기본 300×100) 안에 Sprite 비율을 유지하여 맞추므로 다른 종횡비의 맵도 제목/범례를 침범하지 않는다. 패킹되지 않은 원본 맵 Sprite를 사용한다.
deliveryWindow가 연결되어 있으면 주문/가방/결과창은 미니맵 아래 공간에 맞춰 축소·배치한다. 다른 지도에 재사용할 때 배달창이 없으면 비워둔다.
Editor 메뉴 CookAndRun > Delivery > Save Tutorial Minimap은 미니맵이 없을 때만 추가하고 기존 설정을 덮어쓰지 않는다.

자동 검증은 DeliveryMinimapTests에 분리했다. 왼쪽/중앙/오른쪽 좌표, Rigidbody 이동에 따른 갱신, NPC 실제 위치, 양 끝/범위 밖 잘림 방지, Crop/Transform/Flip, 완료 후 재구독을 검사한다.
1280×900, 1920×1080, 720×1280 RenderTexture에서 배달창과 미니맵이 겹치지 않는지도 검사하고 Documentation/DeliveryValidation에 렌더링 결과를 저장한다.
사람이 실제 키보드로 이동하는 수동 플레이와 독립 플레이어 빌드 검증은 별도이며 자동 테스트 통과로 대체 보고하지 않는다.

미니맵 추가 파일: Runtime/DeliveryMinimap.cs(투영·위치/완료 표시·창 배치), Editor/DeliveryMinimapSetup.cs(편집 시점 씬 저장), Assets/Tests/BackendB/Editor/DeliveryMinimapTests.cs(좌표/Play 검증). 각 .meta를 포함한다.
최종 Unity 6000.0.65f1 컴파일 및 전체 배달 자동화 **20/20 통과**. 미니맵 3개(순수/씬 2개, 실제 Play 통합 1개)와 기존 배달 17개를 함께 실행했다.
왼쪽·중앙·오른쪽 위치와 Rigidbody 물리 시뮬레이션에 따른 실시간 갱신, NPC 좌표, 완료 색상/범례와 재구독, 가장자리, Crop/Transform/Flip을 실행 검증했다.
1280×900/1920×1080/720×1280에서 창 겹침 검사를 통과했고 렌더링 이미지를 직접 확인했다.
Play 전환 시 테스트 클로저 소실과 RenderTexture 복원 뒤 잘못된 좌표계로 검사하던 검증 코드 문제는 수정 후 재실행했다.
결과 XML/로그: Temp/MinimapTests.xml, Temp/MinimapTests.log. 원본 이미지 검사: Temp/MinimapSetup.log.
화면 자료: [왼쪽](DeliveryValidation/MinimapPosition0.png), [중앙](DeliveryValidation/MinimapPosition1.png), [오른쪽](DeliveryValidation/MinimapPosition2.png), [가방/미니맵](DeliveryValidation/MinimapBag1920.png), [세로 해상도](DeliveryValidation/MinimapBag720.png), [완료 표시](DeliveryValidation/MinimapCompleted.png).
