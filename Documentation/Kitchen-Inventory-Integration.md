# 주방 음식 보관함과 냉장고 연결

패티·감자튀김·네 가지 콜라가 같은 8칸을 사용한다. 음식 하나당 한 칸이며 획득 순서대로 표시한다. 인벤토리의 음식을 왼쪽 클릭하면 그 칸의 음식만 버리고 남은 항목은 순서를 유지해 왼쪽으로 모인다. 빈 칸 클릭은 무시한다.

## 냉장고 사용

Kitchen에서 오른쪽 냉장고 문 앞에 가까이 가면 제공된 네 줄 버튼 UI가 나타난다. 위쪽 숫자키와 숫자패드 모두 지원하며, 한 번 누를 때 한 개씩 가져온다. 키를 계속 누르고 있어도 자동으로 여러 개를 추가하지 않는다.

| 키 | 보관 종류 | FoodItem |
|---|---|---|
| 1 | 콜라 캔 | ColaCan |
| 2 | 콜라 페트 | ColaBottle |
| 3 | 제로콜라 캔 | ZeroColaCan |
| 4 | 제로콜라 페트 | ZeroColaBottle |

음료 이미지는 `Assets/Sprites/Food/Coke`의 `coke_can`, `coke_bottle`, `coke_can_zero`, `coke_bottle_zero`를 사용한다. `Z` 표기가 제로콜라다. 이전 PNG와 meta는 같은 폴더의 `Archive/previous_*`에 보관한다. `KitchenCookingConfig`의 `beverageTextureRects`는 실제 이미지의 투명 여백을 제외한 영역을 1254×1254 기준 좌표로 환산한 값이다. 캔 원본은 1254×1254, 병 원본은 1086×1448이며 표시 시 각 텍스처 해상도로 환산한다.

캔/페트에 S/L을 고정하지 않는다. 포장 크기 규칙은 이후 포장 화면에서 별도로 연결한다. 감자튀김 획득은 [Fryer-Setup.md](Fryer-Setup.md)에 따라 추가했다. 제조·포장 화면 자체와 씬 간 보관 유지는 별도 구현 범위다.

거리 밖에서는 안내와 획득이 차단된다. 일시정지·로딩·게임방법 창에서도 획득/클릭 폐기가 차단된다. 8칸이 모두 차면 추가 지급하지 않으며 냉장고 안내가 잠시 붉게 표시된다. 음식 하나를 버리면 다시 가져올 수 있다. 음료로 가득 찼을 때 그릴 패티를 회수하면 패티는 철판에 남는다.

## 데이터 소유와 화면 연결

`KitchenInventoryState`가 화면에 의존하지 않는 실제 보관 규칙이다. `KitchenPattyInventory`는 기존 그릴/씬 연결을 보존하기 위해 이름을 유지한 공용 MonoBehaviour 창구다. 별도의 패티 개수나 음료 개수를 UI에서 증감하지 않는다. 기존 `PattyInventoryState`는 공용 상태를 사용하는 패티 전용 호환 어댑터다.

주방 설치가 만든 `KitchenCooking` 루트의 `KitchenPattyInventory` 하나를 제조·포장 화면에도 전달한다. 새 인벤토리를 만들면 개수가 공유되지 않는다. 현재는 Kitchen 재로드 때 비워지므로 향후 제조·포장을 별도 씬으로 구성할 경우 세션 수명 정책을 추가해야 한다.

| 함수/속성 | 용도 |
|---|---|
| Count / Capacity | 전체 사용 칸 수 / 최대 칸 수 |
| CookedPattyCount | 구운 패티만의 개수 |
| CountOf(FoodItem) | 종류별 현재 수량 조회 |
| GetItem(slotIndex) | 0부터 시작하는 슬롯의 음식 조회. 빈 칸/범위 밖은 None |
| TryAddCookedPatty() | 그릴에서 구운 패티 한 개 회수 |
| TryAddItem(FoodItem) | 특정 음식 한 개 추가. 만원/미지원 종류면 false |
| TryDiscardItem(slotIndex) | 클릭한 칸만 폐기. 빈 칸이면 false |
| TryDiscardPatty(slotIndex) | 기존 호출 호환. 해당 칸이 패티일 때만 폐기 |
| TryConsume(FoodItem, amount = 1) | 제조·포장에서 특정 음식 사용. 부족하면 일부도 차감하지 않고 false |

```csharp
// 같은 KitchenPattyInventory 참조를 전달받아 사용한다.
int patties = inventory.CountOf(FoodItem.CookedPatty);
if (inventory.TryConsume(FoodItem.CookedPatty, 1))
{
    // 성공했을 때만 제조 화면에 패티 투입을 확정한다.
}

int zeroBottles = inventory.CountOf(FoodItem.ZeroColaBottle);
if (inventory.TryConsume(FoodItem.ZeroColaBottle, 1))
{
    // 성공했을 때만 포장 화면에 해당 제로 페트 투입을 확정한다.
}
```

화면 OnEnable에서 `Changed`를 구독한 직후 슬롯/종류별 개수를 한 번 읽고, OnDisable에서 해제한다. 이벤트 인자는 전체 사용 칸 수이므로 패티 개수로 해석하지 않는다. 성공한 추가/폐기/소비마다 한 번 발생하며 실패하면 발생하지 않는다. 이벤트 구독자의 오류가 있어도 이미 확정된 보관 변경을 되돌리거나 중복 지급하지 않는다.

제조·포장 화면이 열릴 때 `RefrigeratorStation.SetInputBlocked(true)`, 닫힐 때 false를 호출해 뒤쪽 주방의 숫자 입력을 막을 수 있다. 별도 화면에서 클릭을 재료 투입으로 사용할 때는 기존 클릭 폐기 HUD 오브젝트(`InventoryHUD`)를 숨기고 해당 화면의 전용 표시를 사용한다.

## 이미지와 배치 설정

Project → Assets → Resources → KitchenCookingConfig에서 냉장고 문 앞 범위, 거리, 메뉴 크기/오프셋, 음료 텍스처와 잘라낼 원본 픽셀 범위를 조절한다. 기존 이미지/meta/씬을 다시 슬라이스하거나 덮어쓰지 않는다. 원본의 투명 여백을 제외한 Sprite를 실행 중에 만들고 종료 때 해제한다. 가져오기 과정의 텍스처 축소율도 좌표에 반영한다.

`Tools > CookAndRun > Prepare Cooking Assets`는 기존 설정을 유지하면서 비어 있는 음료/안내 참조만 보완한다. Kitchen 진입 시 인벤토리와 냉장고를 자동 연결하며 같은 씬에서 중복 생성하지 않는다.

## 검증

- 기존 조리/보관 테스트와 새 공용 보관 테스트: 29개 통과.
- 별도 Unity Play 모드에서 실제 Kitchen 배경, 냉장고 범위 안/밖의 안내, 1~4 선택 결과, 네 가지 아이콘, 실제 GraphicRaycaster 적중과 클릭 폐기 확인.
- 혼합 보관 8칸 제한, 잘못된 선택, 빈 칸 클릭, 폐기 후 재보관, 종류별 제조·포장 소비, 일시정지/로딩/게임방법 창/수동 차단 확인.
- 제공된 이미지로 메뉴와 슬롯 중앙 정렬을 렌더링해 확인. 검증은 별도 프로젝트에서 수행했으며 사용자의 실행 중인 씬은 수정하지 않았다.

감자튀김은 `FoodItem.FrenchFries`로 구분하며 `CountOf`/`TryConsume`으로 포장 수량을 읽고 사용한다. 제조·포장 화면에서는 그릴/튀김기의 `SetInputBlocked`도 함께 설정해 F 입력을 차단한다.

## 완성 패티 트레이

완성 패티는 채소 왼쪽 트레이 앞에서 F로 모두 내려놓을 수 있다. 이동한 패티는 공용 인벤토리에서 빠지고 별도의 저장 수량으로 유지한다. 조립 담당은 [Patty-Tray-Integration.md](Patty-Tray-Integration.md)의 PattyTrayStock을 사용한다.
