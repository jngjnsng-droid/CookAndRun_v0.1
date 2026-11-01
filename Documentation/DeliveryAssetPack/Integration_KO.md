# 제공 배달 에셋 연결 — 2026-10-30

작업 브랜치: Deliver2. 제공 PNG 30개를 수정 없이 임포트하여 튜토리얼 씬과 공통 배달 UI 프리팹에 연결했다. 이번 변경에는 STAGE1 씬 구현이 포함되지 않는다.

## 최신 행동 규칙

| 고객 상태 | 가능한 메뉴 |
| --- | --- |
| 집 안 | 1 노크 / 2 벨 / 3 문 앞에 두기 |
| 등장 중 | 호출·전달 불가 |
| 등장 후 | 1 직접 전달만 가능 |
| 완료 | 결과 확인 / 가게로 돌아가기 |

등장 후 문 앞 두기는 UI뿐 아니라 Controller의 선택·확정 조건에서도 거부한다. 숫자 2/3, 숨겨진 버튼 콜백, 직접 ChooseDelivery(Door) 호출도 봉투를 소비하거나 주문을 완료하지 않는다. 집 안에서 호출 없이 문 앞 배달하는 경로는 유지한다. 문 앞 요청을 받고 고객을 불러낸 경우, 직접 전달이 요청과 다르면 기존 판정 결과를 따르며 성공으로 바꾸지 않는다.

영수증 요청사항은 시작부터 공개한다. 제공 README의 ‘대화 후 공개’ 설명은 이전 기획이며 현재 적용하지 않는다. 말 걸기 선택지는 복구하지 않는다.

## 파일과 연결

- `Assets/Sprites/Common/Delivery/Interaction/`: 행동·F 안내
- `Assets/Sprites/Common/Delivery/Receipt/`: 영수증 목록·상세·버튼
- `Assets/Sprites/Common/Delivery/Process/`: 가방·봉투·선택·확인·결과
- `Assets/Sprites/Tutorial/Delivery/Entrance/`: 문틀·실내·문 4프레임·걷기 4프레임
- `DeliveryAssetPack.asset`: 공통 그림 참조. 버튼의 normal/highlighted/pressed를 SpriteSwap으로 연결한다.
- `Assets/Scenes/Tutorial_delivery.unity`: 저장된 UI와 현관 연출 연결
- `Assets/Prefabs/Common/Delivery/DeliveryPresentation.prefab`: 공통 UI 표시 구조. 현재 Controller 연결은 튜토리얼용이므로 STAGE1 다중 고객 구현 때 연결 계층을 분리해야 한다.

30 PNG에서 68 Sprite를 임포트했다. 투명 여백과 실제 프레임 경계는 Sprite Rect로 제외하며 PNG 픽셀을 수정하지 않는다. 상세 Rect·Pivot·PPU·원본 SHA256은 `manifest.json`에 기록한다. Point 필터·무압축·mipmap 없음. 원본 README도 함께 보존한다.

이미지에 인쇄된 글자·아이콘과 기존 자식 Text/아이콘을 중복 표시하지 않는다. 봉투의 선택 프레임과 작은 체크를 사용하며 음식 내용은 실제 데이터로 채운다. 봉투 포인터 호버와 키보드 UI 포커스 모두 음식/수량/버거별 재료를 표시한다.

## 담당자가 교체할 참조

- `TutorialDeliveryView.assetPack`: 그림 세트. confirmationDestination/Bag/Actions는 배달 대상·봉투·행동 표시용 Text 참조다.
- `DeliveryBagSlot.selectedCheck`: 선택 표시 전용. 판정/소비 기능을 갖지 않는다.
- `DeliveryItemList.foodRows/foodContent`: 음식 목록. 재료 목록과 분리해 스크롤한다.
- `TutorialDeliveryData.customerDisplayName/destinationDisplayName`: 화면용 표시명. 내부 customerId/destinationId는 그대로 유지한다.
- `TutorialDeliveryController.entrance`: 선택적인 현관 연출. door/doorFrames/walkFrames/insidePoint를 저장된 오브젝트에 연결한다. 비어 있으면 기존 등장 경로를 사용한다.

문이 열린 뒤 기존 고객 하나가 실내에서 기존 도착점으로 이동하고 기존 대기 Animator로 복귀한다. 새 고객을 중복 생성하지 않는다. Time.deltaTime을 사용해 일시정지 시 연출도 멈추며 비활성화/복귀 시 진행과 호출 기록을 보존한다. 주인공 이동·물리 크기, Kitchen, BackendA, Core 판정은 변경하지 않았다.

현재 씬과 프리팹은 연결되어 있으므로 에디터 메뉴를 재실행할 필요가 없다. `DeliveryAssetPackSetup.Build`는 이미 연결한 팩이 있으면 중복 UI 생성을 거부한다. 이전 레이아웃 설정 도구를 새 씬 위에서 다시 실행하지 않는다.

## 검증

Unity 6000.0.65f1의 별도 프로젝트에서 `CookAndRun.Delivery.Tests` **28/28 통과**. 고객 등장 후 문 앞 배달 차단·무소비, 숫자키/포인터·중복 호출, 일시정지·중단 복구, 가방·영수증·정상/오배달 결과·Kitchen 복귀를 검증했다. `ValidationResults.xml`은 이번 실행 결과다.

씬 렌더에서 영수증·가방·전달 확인·결과·문 열림·등장 후 직접 전달 메뉴를 확인했다. 합성 키/포인터와 실제 Unity PlayMode 기반 검사이며, 사람의 장시간 수동 플레이와 독립 빌드는 아직 실행하지 않았다.

## STAGE1에 재사용할 때

세 고객은 주문/봉투 세션 하나를 공유하고 고객별 호출·완료 상태를 분리해야 한다. 단일 고객 Controller를 세 개 복사해 세션을 분산하지 않는다. 아파트 문은 단독주택 문과 외형이 다르므로 새 팩의 문을 그대로 붙이지 않는다. 기존 세 NPC의 대기 그림과 튜토리얼 여자 걷기를 혼동하지 않는다. 단계별 구현 요청은 `Documentation/STAGE1-Implementation-Prompt.md`를 참고한다.
