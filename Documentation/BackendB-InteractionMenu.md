# 배달 캐릭터 옆 메뉴 — 에셋과 입력 연결

> 2026-10-30 최신: 제공한 30개 에셋 팩을 연결했다. 등장 후에는 직접 전달만 허용한다. 아래 이전 에셋 분할 설명은 보존 기록이며 현재 화면/연결은 [에셋 팩 문서](DeliveryAssetPack/Integration_KO.md)를 따른다.

## 현재 연결과 담당 분리

- `TutorialDeliveryController.Update`: F/Esc/숫자 입력을 읽는다. 숫자는 첫 눌림만 처리하고, F로 여는 프레임은 즉시 반환한다.
- `TutorialDeliveryController.ActivateInteractionSlot(int slot)`: 1부터 시작하는 메뉴 번호를 현재 고객 상태의 행동으로 해석한다. 마우스도 같은 함수를 사용한다. 범위/입력 차단/활성 메뉴/영수증/중복 프레임을 검사한다. 이미지·Sprite·파일명·버튼 문구는 검사하지 않는다.
- `ExecuteCall`, `ChooseDelivery`: 기존 행동 실행/호출 기록/전달 선택 함수를 재사용한다. Session, 주문, 음식, 재료, 금액, 시간, 판정 규칙은 변경하지 않는다.
- `TutorialDeliveryView`: 저장된 버튼을 보여주고 월드 위치를 Canvas 위치로 변환한다. SpriteSwap의 기본/강조/눌림은 표시 상태이며 실제 호출 기록이 아니다.
- `DeliveryInteractionSetup.Build`: 현재 에셋용 **편집 시점** 임포트·연결 도구다. 런타임 의존성이 없으며 새 디자인 교체 때 반드시 실행할 필요가 없다.

| 키/메뉴 번호 | 고객 집 안 | 고객 등장 후 |
| --- | --- | --- |
| F | 범위 안에서 메뉴 열기 | 범위 안에서 메뉴 열기 |
| 1 | 노크하기 | 직접 전달 |
| 2 | 벨 누르기 | 사용 안 함 |
| 3 | 문 앞에 두기 | 사용 안 함 |
| Esc | 영수증 우선 닫기, 이후 메뉴/가방 닫기 | 동일 |

숫자열과 숫자패드 모두 지원한다. 메뉴가 닫혔거나 영수증·가방·확인 화면이 표시 중이면 메뉴 숫자 입력은 무효다. 메뉴를 여는 F는 가방 확인/전달 확정에 연결하지 않는다. 같은 프레임의 다른 숫자·마우스 요청도 중복 수락하지 않는다. 일시정지/로딩 등 A의 입력 차단 상태를 존중한다.

## 에셋과 분할

원본 폴더 `C:\Users\김재우\Desktop\소설기 프로젝트\에셋\상호작용_1단계`의 PNG 5개를 `Assets/Sprites/Common/Delivery/Interaction`에 이름·바이트 그대로 복사했다. 원본이나 기존 공통 에셋/GUID를 덮어쓰지 않았다. 참고 이미지 `delivery_interaction_reference.png`는 직접 열어 비교했으며 게임 에셋으로 복사하거나 화면 배경으로 사용하지 않았다.

- `interaction_action_buttons.png`: 실제 2172×724. 3행×3열을 탐색하되 알파 경계로 각 그림의 Rect를 따로 정했다. 좌표는 `.meta`와 `InteractionSetup.log`에 기록한다. 예: KnockNormal=(48,485,662,177), BellNormal=(48,268,662,182), DoorNormal=(48,53,662,182). Unity 좌측 하단 원점 기준이다. 기본/강조/눌림 9 Sprite를 보관한다.
- `interaction_keycaps_check.png`: 실제 1536×1024. Key1/Key2/Key3/KeyF/KeyEsc/CheckBadge 6개를 각각 분할한다. Esc는 넓은 부품이므로 균등 분할하지 않는다. 키캡의 인쇄된 문자를 텍스트로 중복 출력하지 않는다.
- 독립 아이콘 3개: 각각 1254×1254에서 실제 알파 경계를 잘라 여백을 제외했다. 파일 픽셀은 바꾸지 않았다.
- `interaction_blank_buttons.png`: 이번에 만든 최소 보조 시트다. 기존 노란 빈 버튼은 이번 크림/갈색/붉은 모서리 시안과 달라 새 시트의 테두리와 빈 배경 열을 재사용하고, 아이콘·글자가 없는 3상태 배경만 저장했다. 원본 PNG는 그대로 보존한다.

실제 메뉴는 **빈 배경 + 독립 아이콘 + Neo둥근모 한글 Text + 숫자 키캡** 조합이다. 전체 버튼 시트의 그림/글자를 그 위에 중복 출력하지 않는다. 배경은 비율을 유지하는 Simple Image로 표시하며, 아이콘이 포함된 버튼을 9-slice로 늘리지 않는다. 독립 아이콘 영역은 참고 시안의 60 Canvas 단위 기준에서 약 15% 줄인 51×51이고, 글자와 키캡은 각각 24와 44×48로 따로 유지한다.

버튼의 배경·글자·아이콘은 동일 Button의 클릭 영역에 있다. 키캡은 번호 안내다. 장식 Image/Text는 raycastTarget=false다. 기본/강조/눌림은 Button의 SpriteSwap에 연결했다. 예전 큰 O 선택 이미지는 메뉴에서 비활성화했으며 실행 기록 표시로 재사용하지 않는다.

## 이후 새 버튼 디자인으로 교체하는 방법

1. 새 Sprite를 별도 에셋으로 임포트한다. 현재 PNG/.meta/GUID를 덮어쓰지 않는다.
2. 저장된 각 Button의 Image.sprite 및 Sprite State의 Highlighted/Pressed/Selected Sprite를 교체한다. 아이콘/키캡은 자식 `ActionIcon`/`NumberKeycap`/`EscKeycap` Image.sprite를 교체한다.
3. 새 버튼 이미지에 문구·아이콘이 포함되어 있다면 해당 버튼의 자식 한글 Text와 ActionIcon 표시를 끄고, 이미지 비율을 유지한다. 나온 고객에게는 직접 전달만 표시하고 문 앞 배달은 숨긴다.
4. 버튼·View·Controller 참조와 `Bind`의 슬롯 연결은 유지한다. 순서가 바뀐다면 키캡 번호와 슬롯 연결을 함께 맞춘다. PNG 이름을 바꾸어도 Controller의 입력/행동 코드는 수정할 필요가 없다.
5. 씬과 공통 프리팹을 저장하고 동일 자동화 테스트를 실행한다. 현재 에셋 경로/레이아웃을 다시 적용하는 `DeliveryInteractionSetup.Build`를 새 디자인 위에서 무심코 재실행하지 않는다.

## HUD와 카메라

영수증은 왼쪽 위의 아이콘/짧은 글자/별도 주문 수 배지다. 클릭하면 기존 목록을 열며 기본 상태에서는 닫혀 있다. 오른쪽 위 미니맵은 246×136의 작은 프레임으로 바꿨고 기존 실제 좌표·목적지·완료 표시를 유지했다. 재료 패널은 미니맵 높이에 맞춰 그 아래에 배치한다.

메뉴는 오른쪽을 우선하며 가능하면 현관/고객의 오른쪽 너머에 둔다. 화면 밖이면 왼쪽으로 옮기고 Canvas 안에 제한한다. 카메라 이동/화면 비율 변경마다 위치를 다시 계산한다. 튜토리얼 Cinemachine Position Composer의 ScreenPosition.x만 -0.12로 조절해 주인공이 화면 중앙보다 조금 왼쪽에 오도록 했다. Player 물리 크기·이동·Collider·맵 원본은 변경하지 않았다.

참고 시안의 집 지붕/문·창문/램프/정원/울타리 비율은 현재 맵과 다르다. 화면상 주인공 위치와 메뉴/HUD는 조정했으나 건물 자체를 일치시키려면 별도 배경 에셋이 필요하다. 원본 맵이나 참고 이미지 전체를 게임 배경으로 대체하지 않았다.

## 검증 자료

최신 실행 결과와 미실행 한계는 [Delivery-Work-Status.md](Delivery-Work-Status.md)를 따른다. `DeliveryValidation/InteractionMenuTests.xml`은 기존 배달 회귀와 숫자키/상태/길게 누름/동시 입력/일시정지/모달 입력 차단 검사를 포함한다. `InteractionMenuNormal/Hover/Pressed.png`와 `DoorMenu1280/1920/720Edge*.png`는 실제 저장 UI의 렌더 자료다. 사람의 물리 입력 플레이와 합성 입력/렌더 검사는 구분한다.
