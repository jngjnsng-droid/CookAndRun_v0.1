# 튜토리얼 배달 이미지 UI · 요청사항 블러

## 에셋 및 씬 연결

원본: `C:/Users/김재우/Desktop/소설기 프로젝트/에셋/튜토리얼`.
없는 아래 6개 파일만 `Assets/Sprites/Tutorial/Delivery`로 복사했다. 원본 PNG와 복사본은 SHA-256으로 비교하며 그림을 다시 그리지 않는다.

| 파일 | 사용 위치 |
| --- | --- |
| delivery_receipt.png | DeliveryWindow/Receipt 배경. 음식/수량/총액/주문번호/요청사항을 인쇄된 빈 영역에 UI Text로 표시 |
| delivery_bag.png | BagArea. 위 3칸·아래 2칸에 보유 봉투 아이콘 |
| delivery_food_icons.png | 봉투, 음식, 재료 목록, 결과 성공/실패 아이콘 |
| delivery_action_icons.png | 벨/노크/문앞/직접 선택 버튼 및 최종 확인의 선택 행동 |
| delivery_ui.png | F 안내판, X 닫기, 선택 테두리, 툴팁/확인/결과 패널, 기본/강조/눌림 버튼 |
| tutorial_npc_reactions.png | 기존 TutorialDeliveryController의 happyFrames/angryFrames 각 4장 |

`tutorial_npc_idle_v2.png`는 원본과 기존 `Assets/Sprites/Tutorial/tutorial_npc_idle_v2.png`의 SHA-256이 같아 기존 파일/GUID/대기 Animator를 재사용했다. map/npc/idle PNG는 추가 복사하지 않았다.
소스의 실제 크기는 receipt 1086×1448, bag/action 1536×1024, food 1448×1086, UI 1402×1122, reactions 1774×887이다.
시각적으로 확인한 부품 사이 공백에 후보 창을 두고 알파 경계를 측정해 각 Sprite를 잘랐다. 균등 격자로 나누지 않았다.
UI 마지막 영역의 X와 선택 테두리는 별도 Sprite다. 일반 패널/버튼/선택 테두리에는 9-slice를 적용하고 영수증·가방·음식·행동은 비율을 유지한다.
새 파일의 Importer는 Point/FullRect/Uncompressed/Max4096이며 기존 대기 시트 등 팀원의 Importer는 변경하지 않았다.

반응의 발 기준은 기존 대기 Sprite의 알파 발끝과 피벗/PPU로 계산한다. 프레임마다 발 중심에 맞춘 피벗을 사용하고 기쁨 첫 프레임의 실제 키를 기존 대기와 맞춘 PPU(약 34.55818)를 8장에 공통 적용했다.
분노의 입김까지 각 프레임에 포함한다. 반응 동안 기존 Animator를 잠시 비활성화하고 끝나면 원래 Sprite/Animator 활성 상태를 복원한다. NPC 위치·스케일·Collider를 바꾸지 않는다.

## 요청사항 표시와 블러

별도 단축키 없이 화면 왼쪽 위 `영수증 보기` 버튼을 추가했다. 기존 F/ESC는 유지한다.
이동 중 영수증은 이동을 막지 않으며, 음식/수량/총액/주문번호와 주문 재료를 읽을 수 있다.
현재 주문 데이터에는 음식별 단가/금액·과세 기준·세금이 없어 해당 칸은 `—`로 표시한다. 합계/결제금액은 주문의 displayPrice를 그대로 표시하며 UI에서 금액을 계산하지 않는다.

요청사항의 제목은 이미지에 인쇄된 상태로 유지한다. 본문만 DeliveryRequestBlur가 별도의 저장된 RequestBlurCanvas/RequestBlurCamera로 RenderTexture에 렌더하고 9탭 분리형 가우시안 블러를 가로/세로 3회 적용한다.
이동 중에는 선명한 본문의 ScrollRect를 숨기고 블러 RawImage를 표시한다. 문장을 그대로 읽을 수 있는 반투명 덮개 방식이 아니다.
오프스크린 카메라는 비활성 상태로 씬에 저장하고 필요할 때 수동 Render한다. UI/관리자/카메라 오브젝트를 런타임에 만들지 않으며 RenderTexture 자원만 할당/해제한다.
이 카메라는 UI 레이어만 보고 월드 바깥에 있다. 기존 메인 카메라나 공용 UI에는 블러를 적용하지 않는다.

유효한 F 대화는 현재 Controller의 고객 참조/대화 고객 참조가 같고, 범위 안이며 입력 허용·미완료일 때만 본문을 선명하게 보여준다.
대화 종료 시 다시 블러 처리한다. 대화 중 범위를 벗어나거나 고객 참조가 바뀌면 전달 전 선택을 취소하고 이동 가능한 영수증 보기 상태로 전환한다.
한 번 읽은 요청사항을 영구 해제하지 않는다. Hover/클릭으로 블러를 풀지 않는다. UI 안내/툴팁/음식 상세에는 요청사항 원문을 중복 표시하지 않는다.
판정 데이터/원본 requestText는 수정하지 않고 표시 상태만 바꾼다. 결과 화면의 실제 요청 위반 이유는 기존대로 표시한다.

## 주요 파일과 Inspector

| 파일 | 역할 |
| --- | --- |
| Runtime/DeliveryArtAssets.cs, DeliveryArtwork.asset | Sprite 참조 목록과 음식 ID→아이콘 연결 |
| Runtime/TutorialDeliveryView.cs | 기존 UI 흐름과 이미지 표시 연결. 기존 Controller 함수 사용 |
| Runtime/TutorialDeliveryController.cs | 이동 중 영수증 단계, 고객별 유효 대화/범위 이탈 처리 추가. 기존 판정·소비·복귀 유지 |
| Runtime/DeliveryReceiptView.cs | 영수증의 인쇄 영역별 실제 값, 선명/블러 상태와 긴 요청사항 스크롤 |
| Runtime/DeliveryRequestBlur.cs, RequestGaussianBlur.shader, RequestBlur.mat | 요청사항 본문에만 적용하는 렌더 및 블러 |
| Runtime/DeliveryItemList.cs | 저장된 행을 재사용해 음식/개별 버거 재료 아이콘·이름·수량 표시. 스크롤/페이지 지원 |
| Runtime/DeliveryBagSlot.cs | 기존 클릭/선택에 이미지 연결, 슬롯 Hover 중 휠을 툴팁 스크롤로 전달 |
| Editor/DeliveryArtSetup.cs | 편집 시점 분할/씬 연결/레이아웃 보정 메뉴 |
| Assets/Tests/BackendB/Editor/DeliveryArtworkTests.cs | 에셋/F 대화 진입 함수/블러/반응 통합 검증 |

새 C# 코드는 BackendB 아래에 있다. 테스트는 기존 BackendB 테스트 폴더로 분리했다.
주문·봉투 샘플은 기존 TutorialPractice.asset을 사용하며 안정적인 ID로 판정하는 Core 로직은 변경하지 않는다.
툴팁의 체크는 실제 포함을 뜻하며 정답 표시가 아니다. 재료 아이콘이 없는 ID는 이름/수량으로 표시한다.
각 버거는 별도 제목으로 구분한다. 목록이 길면 스크롤하고 저장된 16개 행을 넘으면 다음 페이지로 전환한다. 이는 봉투 용량 제한이 아니다.
툴팁 Graphic은 raycastTarget=false로 슬롯 Hover를 가로채지 않는다. Hover 상태에서 마우스 휠로 내용을 스크롤한다.
미니맵은 기존 설정과 좌표 갱신을 유지하며 새 화면도 미니맵 아래에 맞춘다.

프로젝트 내부에 한글 폰트 파일이 없어 기존과 동일하게 설치된 맑은 고딕 등 OS 한글 폰트를 사용한다. 독립 배포 OS에 폰트가 없으면 라이선스를 확인한 프로젝트 한글 폰트를 별도로 준비해야 한다.

## 사용자 확인 순서

1. Tutorial_delivery를 열어 Play. 왼쪽 위 영수증 보기로 음식·수량·총액은 보이고 요청사항 본문만 흐려지는지 확인한다. 이동은 계속 가능하다.
2. NPC 근처에서 F 안내판과 `를 눌러 말 걸기` 문구를 확인한다. F로 대화하면 요청사항 본문이 선명해진다. ESC/닫기 후 다시 이동 중 영수증을 열면 흐려진다.
3. 범위 이탈 검증은 대화 중 Scene 뷰에서 Player를 멀리 옮긴다. 이동 중 영수증 상태로 전환하고 요청사항은 다시 흐려져야 한다.
4. 가방에서 봉투 Hover로 실제 음식/재료를 비교한다. 휠로 더 아래 재료를 확인한다. 선택 테두리 확인 후 행동 선택으로 진행한다.
5. 정상 샘플은 봉투-03 + 문앞 전달. 최종 확인의 봉투/구성품/행동 아이콘을 보고 확정하면 성공 아이콘과 NPC 기쁨을 재생한다.
6. 다시 Play해 봉투-01 + 문앞 전달은 양파 추가로 실패한다. 붉은 이마·입김의 분노 동작과 실제 오류 이유를 확인한다. 유효 오배달도 봉투 1개만 소비한다.
7. 벨 + 직접 전달은 벨 금지/문앞 필수 위반을 확인할 수 있다. 취소 시 소비하지 않는다. 확정 연타도 소비 1개, 완료 고객 재전달 불가다.
8. 결과 확인 후 가게로 돌아가기를 누른다. 기존 Kitchen 복귀를 사용하며 새 회차/돈/시간 정산을 호출하지 않는다.

## 최종 검증 (2026-10-28)

Unity 6000.0.65f1 컴파일 성공. 기존 배달/미니맵과 새 에셋/블러/반응 테스트 **22/22 통과**.
실제 Play 상태로 이동 중 영수증 버튼, 음식/총액 표시, 요청사항 블러 및 선명 상태, 대화 종료·범위 이탈 후 재블러, 원본 요청 데이터 보존을 실행했다.
대화 진입은 F가 호출하는 동일 Controller 함수를 사용했다. 이 배치 환경에서는 물리 키/합성 키 이벤트의 눌림 상태를 재현하지 못했으므로 실제 F/ESC 키보드 및 마우스 Hover·휠·클릭의 수동 조작은 미검증이다.
정상·오배달 판정과 1회 봉투 소비/재전달 차단, NPC 반응 Sprite 재생, 실제 발끝 오차 0.035 월드 단위 미만, NPC Transform 유지, 대기 Animator 복귀를 확인했다.
기존 테스트로 취소·거리 거부·누락/추가/재료/행동 오류·중복 소비 방지·Kitchen 복귀와 미니맵 실시간 좌표/완료 상태를 재검증했다.
1280×900, 1920×1080, 720×1280에서 미니맵/배달창 겹침을 검사했다. 별도 RenderTexture로 렌더링한 주요 화면을 직접 검수했다. 독립 플레이어 빌드는 실행하지 않았다.
원본 맵/Player/NPC/카메라 직렬화 블록과 씬 루트는 이전 상태로 보존했으며 새/수정 UI 참조와 .meta를 확인했다.

현재 튜토리얼 UI의 수동 연결은 남아 있지 않다. 배포하려면 한글 폰트 포함 여부와 기존 미등록 Tutorial_delivery의 빌드 씬 등록/진입 흐름을 팀에서 확인해야 한다. 프로젝트 설정은 변경하지 않았다.
기존 GameFlowController 중복 타입/Cinemachine 패키지 경고는 이번 범위에서 수정하지 않았다. 커밋/푸시/병합도 하지 않았다.

검증 자료:

- [22개 테스트 결과](DeliveryValidation/DeliveryArtworkTests.xml)
- [PNG 원본 일치 해시](DeliveryValidation/ArtworkHashes.json)
- [이동 중 블러](DeliveryValidation/ArtTravelBlur.png), [대화 시 선명 표시](DeliveryValidation/ArtConversation.png), [범위 이탈 후 블러](DeliveryValidation/ArtRangeExitBlur.png)
- [F 안내판](DeliveryValidation/ArtFPrompt.png), [가방](DeliveryValidation/ArtBag.png), [실제 재료 툴팁](DeliveryValidation/ArtBagTooltip.png)
- [행동 선택](DeliveryValidation/ArtActions.png), [최종 확인](DeliveryValidation/ArtConfirmation.png)
- [기쁨 반응](DeliveryValidation/ArtSuccessReaction.png), [분노·입김 반응](DeliveryValidation/ArtAngryReaction.png)

Sprite 분할 좌표와 피벗은 각 PNG의 .meta 및 Unity Sprite Editor에서 확인할 수 있다.
