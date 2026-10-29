# 배달 공통 UI와 에셋

최신 조작·Inspector·고객 상태·조리 연결은 [BackendB-TutorialDelivery.md](BackendB-TutorialDelivery.md)를 따른다.

## 공통 에셋

`Assets/Sprites/Common/Delivery/`:

- delivery_receipt.png: 실제 영수증. 인쇄된 제목/항목명 위에 값을 중복 출력하지 않는다.
- delivery_bag.png: 민트 보온가방. 위 3칸·아래 2칸에 보유 봉투만 표시한다.
- delivery_food_icons.png: 봉투/음식/재료/체크/X Sprite.
- delivery_action_icons.png: 벨/노크/문앞/직접 전달 Sprite.
- delivery_ui.png: 노랑·크림 도트 패널/버튼/선택 테두리.
- DeliveryArtwork.asset: Sprite 참조와 ID 매핑.
- RequestBlur.mat: 요청사항 본문 전용 블러 Material.
- DeliveryTextStyle.asset: 재사용하는 글꼴/색/크기 스타일.

이전 `Assets/Sprites/Tutorial/Delivery/`의 파일과 .meta를 함께 이동했다. PNG 바이트와 GUID가 이전 Git 버전과 동일한지 검사한다. 원본 폴더는 읽기 전용으로 보존한다. tutorial_npc_reactions.png는 기존 Tutorial/Delivery에, tutorial_npc_idle_v2.png 및 맵은 기존 Tutorial 경로에 유지한다. 씬 참조는 GUID이므로 동일 Sprite 연결을 유지한다.

`Assets/Prefabs/Common/Delivery/DeliveryPresentation.prefab`은 편집 시점 UI 표현 묶음이다. 공통 UI는 주문/고객 이름이나 맵 이름으로 월드 오브젝트를 탐색하지 않는다. 현재 튜토리얼 Controller는 자기 data/Player/고객/현관 기준점을 명시적으로 연결한다. 다른 스테이지나 공용 Player는 변경하지 않는다. UI/관리자/NPC를 런타임에 생성하지 않는다.

## 한글 글꼴

공식 Neo둥근모 v1.600 원본 `neodgm.ttf`를 `Assets/Fonts/Common/`에 추가했다. 제목/주요 버튼은 크림색과 짙은 갈색 Outline, 본문/재료/숫자는 진한 갈색과 작은 크기 가독성을 사용한다. 작은 글꼴 획이 사라지는 HintedRaster 대신 Smooth 렌더링을 사용한다. 동적 텍스트를 이미지로 만들지 않는다.

- 공식 배포: https://neodgm.dalgona.dev/downloads/neodgm.html
- 원본 다운로드: https://github.com/neodgm/neodgm/releases/download/v1.600/neodgm.ttf
- 라이선스 원문: https://github.com/neodgm/neodgm/blob/main/LICENSE.txt
- 보관: Assets/Fonts/Common/NeoDunggeunmo-LICENSE.txt
- SIL Open Font License 1.1. 게임 임베딩·배포 허용. 원본 이름/저작권/라이선스 유지. 게임 배포물에도 저작권/라이선스 사본을 포함한다.

UI 이미지에 들어 있는 글자를 폰트처럼 재사용하지 않는다. OS 설치 글꼴에 의존하던 Awake 덮어쓰기는 제거하여 프로젝트 글꼴을 유지한다.

## 표시와 판정 분리

영수증 목록/뒤로/닫기는 주문을 변경하지 않는다. 요청사항은 본문만 렌더해서 블러하고 제목·음식·수량은 그대로 둔다. 정확한 원문은 유효 대화 중 이 고객에 대해서만 보인다. 제공되지 않은 단가/세금은 빈 값이다.

블러용 카메라와 원문 Canvas는 공통 프리팹 안에 저장한다. 중첩 Canvas가 메인 Overlay 설정을 상속해 빈 텍스처가 되는 것을 막기 위해 `DeliveryRequestBlur.RenderBlur`는 오프스크린 렌더 동안에만 저장된 카메라 계층을 독립시킨 뒤 `finally`에서 원래 부모/Transform으로 복원한다. UI나 카메라를 런타임에 생성하지 않는다. 자동화 검증은 블러 출력의 실제 픽셀도 확인하고 `RequestBlurTexture.png`를 남긴다.

재료 패널은 실제 봉투 구성만 보여준다. 동일 재료의 여러 행은 수량을 합산한다. 설정 목록과 실제 목록의 합집합으로 미포함/아이콘 없는 재료도 표시한다. X는 미포함 상태이고 오답 표시가 아니다. 여러 버거는 탭으로 각각 표시하며, 내부 목록이 길면 스크롤하고 저장된 행을 넘으면 페이지를 사용한다.

호출 없이 문앞 배달한 고객은 월드 Sprite/Collider를 숨긴 상태를 유지한다. 기존 반응 Sprite를 UI 초상으로 표시한다. 나온 고객은 기존 SpriteRenderer/Animator로 기쁨/분노를 재생한 후 대기로 돌아간다. NPC Transform·크기·Collider 모양을 반응 때문에 바꾸지 않는다.

## 검증 자료

최신 검증 결과와 미실행 항목은 작업 완료 시 아래 기록과 XML에 갱신한다. 이전 Art/Delivery/Minimap PNG는 자동화 테스트가 최신 화면으로 다시 렌더한다. 실제 키보드/마우스 조작 검증과 API·렌더 검증은 구분한다.

2026-10-29 최종 실행은 `DeliveryValidation/ResumedDeliveryTests.xml`의 24/24 통과다. 1280×900 / 1920×1080 / 720×1280 렌더, 메뉴 경계/미니맵 비겹침, 실제 블러 픽셀, 합성 F/ESC와 UI 레이캐스트 클릭을 포함한다. 사람이 직접 한 플레이와 독립 빌드는 미실행이다. 자세한 변경·한계·조작 순서는 [Delivery-Work-Status.md](Delivery-Work-Status.md)를 따른다.
