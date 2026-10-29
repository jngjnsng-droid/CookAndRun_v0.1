# 그릴·연기·게이지·8칸 보관함

## 바로 실행

1. Unity로 돌아가 스크립트 임포트/컴파일이 끝날 때까지 기다린다.
2. 실행 중이라면 상단 Play 버튼으로 정지한다.
3. Project → Assets → Scenes → **Kitchen** 더블클릭 → 상단 **Play** 클릭.
4. 화면 중앙 아래에 **CookInven 8칸 보관함**이 표시된다. 왼쪽 철판 앞에 가면 선택한 구간 위에 **F 패티 조리**가 뜬다.
5. F를 누르면 패티, 연기와 게이지가 나타난다. 4초에 중간 익힘, 8초에 완성된다. 완성 슬롯 앞의 **F 패티 챙기기**에서 F를 누르면 보관함 왼쪽 빈 칸부터 패티가 들어간다.
6. 8개를 보관하면 가득 찬다. 추가 회수는 실패하고 패티는 철판에 남는다. 완성 후 5초가 지나면 타며, F로 버릴 수 있다. 탄 패티는 인벤토리에 들어가지 않는다.

**이전 안내처럼 Hierarchy와 Sprite를 수동 연결할 필요가 없다.** 기존 씬 파일을 편집하지 않고 Kitchen 로드 시 런타임 `KitchenCooking` 루트 아래에 생성한다. Play를 정지하면 이 오브젝트가 사라지는 것은 정상이며 다음 Play 때 다시 생성된다. 기존의 수동 연결된 GrillSystem이 있으면 추가 그릴을 만들지 않고 보관함/효과를 연결한다. 미완성으로 수동 생성한 GrillSystem이 있으면 그 컴포넌트의 필수 참조를 완성해야 한다.

설정 에셋이 없다는 오류가 나면 **Unity 상단 Tools → CookAndRun → Prepare Cooking Assets**를 누른다. 에셋이 이미 있으면 기존 설정을 덮어쓰지 않는다.

## 사용 이미지

원본 파일과 기존 meta를 바꾸지 않았다.

| 원본 | 사용 |
|---|---|
| Assets/Sprites/Food/CookInven.png | 하단 8칸 배경. 런타임 Sprite에서 투명 바깥 여백만 제외 |
| Patty/patty.png → patty_0~3 | 생패티 / 중간 익힘 / 완성 / 탄 패티 |
| patty_4~5 | 굽는 중 번갈아 표시하는 연기 2프레임. 약한 상하 이동과 투명도 변화 |
| patty_6 | 게이지 테두리 |
| patty_7 | 노란 조리 진행도 |
| patty_8 | 빨간 완성 후 타기까지 경과 진행도 |
| Patty/patty_UI.png → 이름 끝 _0 | F 패티 조리 |
| 같은 파일 → 이름 끝 _2 | F 패티 챙기기 |

빈 슬롯은 패티·연기·게이지를 숨긴다. 굽는 동안 F로 회수할 수 없고 안내를 숨긴다. 완성하면 연기는 사라지고 빨간 게이지가 5초에 걸쳐 찬다. 탄 슬롯은 게이지가 가득 차고 F 폐기만 가능하며 별도의 안내 이미지는 없다. 안내 Renderer 하나를 선택된 슬롯이 공유한다.

## 설정을 조절하는 클릭 순서

Project → **Assets → Resources → KitchenCookingConfig** 클릭 → Inspector:

| Inspector 필드 | 의미 / 기본값 |
|---|---|
| Inventory Frame | CookInven 이미지. 이미 연결됨 |
| Raw/Half/Cooked/Burnt Patty | 패티 상태 4종. 이미 연결됨 |
| Smoke A/B | 연기 2장. 이미 연결됨 |
| Gauge Frame/Yellow/Red | 테두리/노랑/빨강. 이미 연결됨 |
| Cook Prompt / Collect Prompt | 조리/챙기기 안내. 이미 연결됨 |
| Grill Horizontal Range | 배경 이미지의 철판 X 범위, 0~1 정규화 좌표. 기본 0.024~0.189 |
| Patty Height | 배경 이미지 아래에서부터 패티 높이. 기본 0.455 |
| Interaction Distance | 캐릭터와 바닥 기준점의 2D 거리. 기본 0.9 월드 단위 |
| Cook Seconds | 조리 시간. 기본 8초 |
| Burn After Seconds | 완성 후 타기까지. 기본 5초 |
| Patty Width | 패티 표시 너비. 기본 0.68 월드 단위 |
| Prompt Width | 조리 안내 표시 너비. 기본 2.3 월드 단위 |
| Prompt Offset | 패티 위치 기준 안내 오프셋. 기본 (0,1.05,0) |
| Inventory Size | 기준 해상도 1920×1080에서 보관함 너비/높이. 기본 720×110 |
| Inventory Bottom Margin | 화면 하단 여백. 기본 22 |
| Inventory Texture Rect | CookInven 여백 제외 범위(원본 픽셀). 기본 x32/y225/너비2038/높이300 |

설정 변경 후 **Play를 다시 시작**하면 새 생성물에 반영된다. 기존 수동 배치 그릴의 시간과 기준점은 해당 GrillSystem Inspector 값을 사용한다.

## 실제 생성되는 Hierarchy와 확인

Play 중 Hierarchy → **KitchenCooking** 펼치기:

```
KitchenCooking (KitchenPattyInventory: 실제 세션 보관 8칸)
├─ InventoryHUD (Canvas, CanvasScaler, KitchenInventoryView)
│  └─ CookInven (Image)
│     └─ CookedPatty1~8 (Image)
└─ GrillSystem (GrillSystem)
   ├─ Slot1~4
   │  ├─ InteractionPoint (캐릭터 바닥 기준점)
   │  ├─ Patty (SpriteRenderer)
   │  └─ CookingVisual (GrillSlotVisual)
   │     ├─ Smoke (SpriteRenderer)
   │     ├─ GaugeFrame (SpriteRenderer)
   │     └─ GaugeFill (SpriteRenderer)
   └─ GrillPrompt (SpriteRenderer)
```

Hierarchy에서 GrillSystem 선택 → Scene 뷰 → Gizmos 켜기: 청록색 원은 상호작용 범위, 노란 선/점은 패티 표시 위치다. 각 기준점은 그릴 가로 4등분 중앙 X, 로드 직후 Player 중심 Y에 배치한다. 패티는 배경 이미지의 철판 위 좌표에 별도로 놓는다. 기준점 사이에 범위가 겹쳐도 가장 가까운 하나만 선택하고, 동거리면 왼쪽 칸을 선택한다.

KitchenCooking 선택 → Inspector의 **Cooked Patty Count**로 실제 세션 보관 개수를 확인한다. GrillSystem의 예전 **Temporary Cooked Patty Count**는 자동 연결된 구성에서 증가하지 않는다.

현재 보관함은 **패티·감자튀김·네 가지 콜라가 공유하는 8칸 인벤토리**다. 종류별 수량 조회와 소비 함수는 [Kitchen-Inventory-Integration.md](Kitchen-Inventory-Integration.md)를 따른다. Kitchen 재로드/Play 재시작 때 비워진다.

## 테스트 순서

1. Kitchen Play → 페이드가 끝나면 중앙 아래 8개 빈 칸 확인.
2. 왼쪽 철판 네 구간에 각각 접근해 F. 한 번의 F로 한 칸에 한 패티만 생성되는지 확인.
3. 다른 곳으로 이동해도 네 패티가 독립적으로 익는지 확인.
4. 굽는 중 연기 애니메이션과 노란 게이지, 4초/8초 상태 변경 확인.
5. 완성 슬롯 앞 F → 패티가 철판에서 없어지고 보관함에 한 개 표시되는지 확인.
6. 8개 회수 후 아홉 번째는 회수되지 않고 철판에 남는지 확인.
7. 완성 후 5초 대기 → 탄 패티, F 폐기 후 보관 개수 그대로인지 확인.
8. 게임방법 창/로딩 중 F 차단, 일시정지 중 조리 시간 정지 확인.
9. 메인메뉴 게임 시작/게임방법/씬 전환과 기존 걷기·달리기 확인.
10. 화면 크기를 바꾸며 보관함이 중앙 아래에 남는지 확인.

## 코드와 연결 규약

- KitchenCookingSetup: Kitchen 로드 시 한 번만 캐시 검색하고 자동 배치. 기존 씬·프리팹을 저장/덮어쓰기하지 않는다.
- KitchenCookingConfig: 이미지와 배치 설정. Editor의 KitchenCookingAssets 메뉴는 설정 에셋이 없을 때만 원본 Sprite 참조를 준비한다.
- GrillSystem / GrillSlotState: 기존 네 슬롯 선택/조리 로직을 확장. UI가 시간·재화·챕터 상태를 변경하지 않는다.
- GrillSlotVisual: 슬롯별 연기·게이지 표시만 담당한다.
- KitchenPattyInventory / PattyInventoryState: 구운 패티 보관. 회수 성공 시만 빈 슬롯으로 바뀌며 가득 차면 변경 없이 false.
- KitchenInventoryView: 보관함 Changed 이벤트 구독 후 현재 Count 즉시 표시. OnDisable 해제, OnEnable 재구독/현재 값 재표시. 화면에서 개수를 별도로 증가시키지 않는다.
- 다른 F 상호작용이 추가되면 GrillInteractionInput.TryConsumePress를 공유해야 프레임 중복 소비를 막는다.
- 기본 메뉴/페이드 GameFlowController와 BackendA/Runtime의 같은 이름 컨트롤러가 공존하는 기존 구조와 CS0436 경고는 유지된다. 이번 변경은 해당 구조를 통합하지 않는다.

## 검증의 한계

설치된 Unity DLL을 이용한 외부 C# 빌드와 핵심 조리/보관 자동 테스트로 검증한다. 실제 Play 화면, 미술 배치, 연기·게이지의 시각적 자연스러움, 키 입력과 화면 비율별 표시는 위 플레이 테스트가 필요하다. Unity Test Runner에서 실행하려면 Window → General → Test Runner → EditMode → GrillSlotStateTests / PattyInventoryStateTests를 선택한다.

### 이번 확장에서 실제 실행한 검증

- 새 런타임·Editor 코드 전체를 설치된 Unity DLL로 외부 컴파일: **오류 0개**. Inspector 입력 필드 관련 CS0649 경고 2개.
- NUnit 조리/보관 테스트를 외부 .NET 실행기로 실행: **11개 통과, 0개 실패**. 아홉 번째 보관 거부, 회수 후 한 번만 저장, 가득 찬 상태에서 철판 유지, 탄 패티 폐기 시 보관 개수 유지도 확인했다.
- 설정 에셋의 12개 Sprite 참조를 원본 meta의 GUID와 internalID로 연결했다. 원본 이미지/meta와 Kitchen 씬 파일은 이번 확장에서 수정하지 않았다.
- 이번 확장의 실제 Unity Play, 새 UI 표시/키 입력/미술 배치는 아직 확인하지 않았다. 외부 컴파일 성공이 전체 프로젝트의 Editor 재임포트·플레이 성공을 보장하지는 않는다.

## 클릭 폐기와 복구 검증 (2026-10-28)

인벤토리 패티를 왼쪽 클릭하면 한 개를 즉시 버리고 남은 패티는 왼쪽으로 모인다. 빈 칸 클릭은 무시한다. 일시정지·로딩·게임방법 창이 열린 동안은 폐기하지 않는다.

브랜치 변경으로 사라진 작업을 대화 기록과 검증용 사본에서 복구했다. 패티·슬롯 배경·안내 이미지를 복원했고, 안내 Sprite의 GUID/fileID를 설정 에셋에 다시 연결했다. 기존 Kitchen 씬과 추적 중인 Patty 원본은 보존했다.

- 조리·보관 NUnit 테스트 14개 통과.
- 별도 Unity 프로젝트에서 전체 그릴 코드 컴파일 및 12개 Sprite 참조 확인.
- 자동 설치 시 4개 그릴 슬롯·인벤토리 생성, 그릴 시작 시 필수 참조 검증, 중복 생성 방지 확인.
- 실제 UI raycast, 클릭 폐기, 빈 칸 무시, 폐기 후 재보관, 일시정지·로딩 차단 확인.
- 인벤토리 배치가 가져온 텍스처 크기 2048/1024에서도 일치함을 확인.
- 콜라 이미지는 Downloads 원본에서 복구했다. 콜라 획득과 제조·포장 공용 인벤토리는 당시 구현 전이므로 이 복구본에는 포함되지 않는다.

## 냉장고 음료 확장

냉장고 근처의 1~4 안내, 콜라/제로콜라 캔·페트 획득, 공용 칸 제한과 클릭 폐기를 추가했다. 최신 데이터 구조·제조/포장 연결과 검증은 [Kitchen-Inventory-Integration.md](Kitchen-Inventory-Integration.md)를 참조한다. 위 복구 기록의 “콜라 구현 전” 설명은 복구 당시 상태이며 이번 확장에서 구현했다.

## 감자튀김 확장

새 Kitchen 배경, 튀김기 두 칸, 기본 12초 조리와 공용 F 우선순위를 추가했다. 최신 사용법/상태/배치/검증은 [Fryer-Setup.md](Fryer-Setup.md)를 참조한다.
