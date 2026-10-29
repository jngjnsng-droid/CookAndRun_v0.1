# 주방 기준 배달 캐릭터 그래픽 정렬

## 적용 화면

- [주방 기준 — 실제 Play](KitchenPlayReference.png)
- [배달 변경 후 — 실제 Play](DeliveryPlayAligned.png)
- [배달 원본 상태 — 편집 시점 비교](DeliveryBefore.png)
- [배달 변경 후 — 편집 시점 비교](DeliveryAfter.png)
- [NPC 분노 반응](../DeliveryValidation/ArtAngryReaction.png), [성공 반응](../DeliveryValidation/ArtSuccessReaction.png)

주방 Play 화면과 배달 Play 화면은 모두 1280×900이다. 편집 상태의 Kitchen은 기존 안내 UI가 화면을 가리므로 그 캡처는 검증용 임시 폴더로 옮겼으며 비교 자료에는 실제 Play 화면을 사용한다. 화면을 이미지로 덮어쓴 것이 아니라 실제 씬·SpriteRenderer·UI를 RenderTexture로 캡처했다.

## 실제 비교 결과 — 원본과 설정을 구분

| 항목 | 주방 기준 | 배달 기존 | 이번 처리 |
| --- | --- | --- | --- |
| 주인공 기본 원본 | Player_Sprite_0.png, 1774×887 | TutorialPlayer_Delivery.png, 1774×887 | 같은 기본 실루엣 계열. 배달복·가방·모자·신발 유지, 원본 PNG/클립 유지 |
| 기본 프레임 불투명 영역 | 174×246 | 176×247 | 원본의 종횡비는 약 0.707 대 0.713으로 유사함 |
| 주인공 물리 Transform | (1,1,1) | (0.5585,0.6187,1) | 두 물리 Transform 모두 보존. 배달은 자식 시각 표시에서 균일 배율 0.6187 적용 |
| 화면상의 비율 | 원본 비율 | X/Y=0.9027로 가로가 약 9.7% 눌림 | 시각용 자식의 X 보정 약 1.1078. 원본 이미지의 가로·세로를 다시 압축하지 않음 |
| 주인공 기본 PPU | 128 | 129.04489 | 각각 그대로 유지 |
| 주인공 달리기 PPU | 208 | 221.60544 | 각 원본의 프레임 크기가 달라 기존 개별 보정 유지. 128로 일괄 변경하지 않음 |
| 카메라 Orthographic Size | 5.1 | 3.15 | 둘 다 보존. 기본 캐릭터가 900px 높이 화면에서 각각 약 169.6px/169.2px로 보여 높이만 줄일 문제가 아님 |
| 필터/압축 | Point / Uncompressed | 이미 Point / Uncompressed | 기존 필터만 바꾸어 완료했다고 하지 않음. 공유 Import 설정은 그대로 보존 |
| NPC 원본 | 주인공의 짧은 팔다리·픽셀 밀도가 기준 | 촘촘한 머리카락·옷 명암, 상대적으로 긴 몸통/다리 | 원본 그림 자체가 달라 새 시트 제작·연결 |
| NPC 높이 | 주인공 기준으로 비교 | 불투명 높이 1.143 월드 단위 | 동일 1.143을 유지하면서 새 그림에서 머리 대비 몸통·팔다리를 짧게 그림 |
| NPC PPU | 해당 없음 | 대기 33.50831 / 반응 34.55818 | 새 시트만 24.05949. 실제 불투명 높이 275px와 기존 표시 높이로 계산 |

Before.json / After.json에는 실제 사용 중인 모든 프레임의 경로·GUID·Sprite Rect·Pivot·PPU·필터·압축·불투명 영역/색 수·월드 높이/발 위치가 있다. 주방 사용 프레임은 17개, 배달 주인공은 18개, NPC는 16개를 조사했다. 색 수는 AA/명암까지 포함한 수치이며 픽셀 스타일의 유일한 기준으로 사용하지 않았다. NPC 기본 프레임의 불투명 색 수는 34,100에서 21,173으로 줄었지만 고해상도 원본 특유의 가장자리 색은 남아 있다. 주방 원본도 불투명 색이 18,229개인 고해상도 이미지이므로 임의의 16색 양자화나 일괄 저해상도 변환을 적용하지 않았다.

머리·모자/머리카락의 크기, 턱 아래 몸통 길이, 짧은 팔·다리와 신발, 짙은 갈색 외곽선 및 명암 단계를 원본과 실제 화면 양쪽에서 비교했다. 배달 주인공은 원본 재제작 대신 기존 표시 왜곡을 제거하는 것으로 주방의 신체 비율에 맞췄고, NPC는 새 원화에서 신체 비율과 질감을 바꿨다. NPC의 갈색 단발·노란 머리핀·둥근 안경·민트색 겉옷·노란 치마·갈색 신발은 유지한다.

배경 원본·Import·Transform 정보는 Backgrounds.json에 있다. 주방 배경·배달 맵·문 그림·소품을 수정하지 않았다. 캐릭터 전체 높이와 기존 발 접지점을 유지했으므로 문/집/소품에 대한 높이 관계도 보존한다. 주인공은 가로 왜곡 제거로 폭만 원본 비율에 돌아오며 Collider나 이동 공간은 바꾸지 않는다.

## 변경 파일과 구조

- `Assets/Codes/BackendB/Runtime/DeliveryCharacterPresentation.cs`: 기존 Renderer는 이동/Animator/반응의 상태 제공자로 유지한다. 저장된 CharacterVisual 자식 Renderer가 Sprite/flipX/색/표시 상태/정렬 순서를 복사하고 시각 배율만 균일하게 보정한다. 원본 Renderer는 forceRenderingOff로 중복 그림만 숨긴다. 런타임에 새 캐릭터나 UI를 생성하지 않는다.
- `Assets/Codes/BackendB/Editor/DeliveryGraphicsSetup.cs`: 신규 NPC 시트 임포트·실제 알파 행 분할·발바닥 중앙 Pivot·NPC 클립과 반응 배열 연결·시각 자식 저장. 이미 적용된 씬에서 무심코 재실행하지 않도록 보호한다.
- `Assets/Codes/BackendB/Editor/DeliveryGraphicsAudit.cs`: 읽기 중심의 원본/설정 조사와 화면 캡처. Scene/Canvas의 임시 캡처 변경은 복원하고 저장하지 않는다.
- `Assets/Sprites/Tutorial/StyleAligned/tutorial_npc_kitchen_style.png` 및 .meta: 새 NPC 원화, 1254×1254, 16 Sprite. 기존 NPC PNG와 .meta/GUID는 보존한다.
- `Assets/Animations/TutorialNPC_IdleBlink.anim`: 기존 타이밍/루프/바인딩을 유지하고 Sprite 참조만 새 대기/눈 깜빡임 프레임으로 연결했다.
- `Assets/Scenes/Tutorial_delivery.unity`: Player/NPC에 표시 컴포넌트·CharacterVisual 자식을 편집 시점에 저장하고 NPC 반응 배열을 새 시트에 연결했다. 물리 루트/이동/Collider/카메라/상호작용 반경은 유지했다.
- `Assets/Prefabs/Common/Delivery/DeliveryPresentation.prefab`: NPC 결과 초상을 새 그림으로 교체하고 투명 여백 때문에 작아지지 않도록 초상 표시 영역을 138×138로 조정했다(기존 높이 135). 창 디자인·위치·문구·행동 아이콘·키 입력은 유지했다.
- `Assets/Tests/BackendB/Editor/DeliveryArtworkTests.cs`: 주방에 표시 보정이 없는지, 실제 균일 시각 배율, 원래 물리 루트, 모든 애니메이션/반응 프레임의 접지·반전·정렬 및 실제 Play 비교 캡처를 검사한다.

SpriteAnimator는 원래 오브젝트에 그대로 있으므로 공용 PlayerMovement의 GetComponent 연결을 바꾸지 않는다. NPC 등장/페이드·대기·눈 깜빡임·성공/실패 반응도 원래 Controller가 제어한다. 화면 표시 컴포넌트는 상태를 복사할 뿐 배달/시간/재화/결과를 변경하지 않는다.

## 제작한 원화와 추가 제작 필요 여부

이번에 설정으로 해결할 수 없어 제작한 파일은 NPC 대체 시트다. 내장 image_gen 도구로 생성/보정했고, 최종 프롬프트와 참조 역할은 Npc-Generation.md에 기록했다.

- 대기/눈 깜빡임/호흡 8프레임: NpcIdle0~7.
- 기쁨 4프레임: NpcHappy0~3.
- 화남/붉은 이마/증기 4프레임: NpcAngry0~3.
- 실제 그림 간 간격이 균등하지 않아 먼저 알파로 행 경계를 찾았다(탐색 영역 높이 338/307/299/310, 열 너비 313/314). 최종 Sprite는 각 발 중심과 실제 그림 범위를 확인한 280×280 공통 Rect로 투명 여백만 제외했다. 모든 그림/증기를 포함하며 단순 4등분으로 신발을 자르지 않는다. 공통 Rect는 결과 초상의 반응별 표시 배율도 일정하게 유지한다.
- 발바닥의 실제 최하단과 양 신발의 중앙으로 Pivot을 지정했다. 원래 NPC의 중심/접지 관계는 시각용 월드 Y 오프셋 약 -0.599로 보존한다.

현재 실제 사용 중인 배달 주인공 18프레임과 NPC 16프레임의 적용·검증에 필요한 추가 원화는 남아 있지 않다. 미사용 NPC 이동/달리기나 새 고객 애니메이션까지 제작했다고 주장하지 않는다. 향후 엄밀한 수작업 고정 픽셀 그리드·공통 팔레트를 요구한다면 주인공 대기6/걷기6/달리기6과 NPC 16프레임을 같은 논리 해상도로 다시 그리는 별도 작업이 필요하다. 이번에는 고해상도 주방 원본을 기준으로 표시 밀도와 체형을 맞췄으며, 단순 필터 변경으로 모든 원화가 동일해졌다고 간주하지 않는다.

## 실제 검증

- Unity 6000.0.65f1 컴파일 및 전체 EditMode/EnterPlayMode 테스트 **58/58 통과**: 조리 32, 배달 26.
- 최신 XML: GraphicsStyleTests.xml, 2026-10-29 **21:19:07~21:19:15 KST**, 실패/건너뜀 0. 로그는 `.utmp/GraphicsStyle-20261029/Tests.log`에 있다.
- 새 테스트: 기존 Player 물리 루트 배율 보존, 실제 표시의 균일 X/Y, 주방의 기존 배율/카메라 보존, 주방에 배달 표시 컴포넌트 없음, 대기·걷기·달리기·NPC 반응의 Sprite 복사/좌우 반전/정렬/발 높이 편차 0.035 월드 단위 미만.
- 기존 검증: F/1/2/3/ESC·마우스, 영수증 블러, 봉투 소비/중복 차단, NPC 등장·반응·일시 비활성화 복구, 미니맵, Kitchen 복귀, 조리 상태/보관함 판정 통과.
- Integrity.txt: 주방·주방 스프라이트/애니메이션·공용 이동·조리·Backend A·Core·배달 Controller/View·프로젝트 설정·패키지 변경 없음. Player Rigidbody/Collider/Animator/이동과 물리 Transform, NPC 루트/Controller는 기존 값과 동일하다.
- 기존 .meta 변경/GUID 중복 없음. 새 에셋/스크립트 .meta와 씬/프리팹/클립 참조 정상. NPC Animator Controller는 현재 Tutorial_delivery 씬에서만 사용된다.
- 주방 기준 Play, 배달 변경 후 Play, 이전/이후 편집 비교, 성공·화남 반응 화면을 직접 열어 확인했다. UI의 기존 51×51 행동 아이콘/키캡/폰트/레이아웃은 유지했다.

미실행: 사람이 직접 하는 장시간 키보드·마우스 플레이, 독립 플레이어 빌드·배포 환경 검증. 대체한 검증은 실제 PlayMode, 합성 입력, API, 원본 픽셀/피벗 및 실제 씬 렌더다. 커밋·푸시·병합은 하지 않았다.

