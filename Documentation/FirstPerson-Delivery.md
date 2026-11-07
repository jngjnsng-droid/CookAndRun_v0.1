# 튜토리얼 1인칭 배달

최신 구도는 `DeliveryCloseupSetup.Build`로 저장한 V3다. [최신 검증](DeliveryValidation/Closeup/README.md)과 [직접 입력 검토의 남은 항목](Delivery-Work-Status.md)을 우선한다. 아래 V1/V2 설치 기록과 구분한다.

`Assets/Scenes/Tutorial_delivery.unity`를 열어 Play한다. 단독 실행은 기존 연습 봉투를 사용한다. 실제 주방에서 조리·포장한 봉투와 스테이지 진행을 검증하려면 기존 MainPlay 튜토리얼 진입 경로를 사용한다.

1. 현관 근처에서 F. 이동 컴포넌트와 Rigidbody2D 제약 상태를 보관하고 1인칭 화면 동안 잠근다.
2. 닫힌 문에서는 1 노크 / 2 벨 / 3 문 앞에 두기. 마우스도 같은 `ActivateInteractionSlot`을 호출한다. F가 눌린 동안과 F 진입 프레임의 숫자 행동은 거부한다.
3. 노크·벨은 기존 주문별 호출 기록을 즉시 남긴다. 손 포즈·문 열림 뒤 1 직접 전달만 표시한다. Esc로 닫거나 재진입해도 기록은 보존한다.
4. 기존 가방에서 봉투 선택 → 전달 확인 → 최종 확정. 재선택/취소/영수증은 기존 흐름을 사용한다. 가방·확인·영수증·연출에서 뒤쪽 행동 실행은 단계 검사로 거부한다.
5. 기존 세션의 최신 버전·주문 ID·거리·고객·입력 상태를 확인하고 수락한 전달만 한 번 확정한다. 이후 연출은 결과를 읽기만 한다. 봉투 없는 전신 NPC를 사용하며, 수령 때 같은 봉투 하나를 월드 위치/배율을 보존해 `EnvelopeGrip`으로 옮긴다. 문 앞 배달은 NPC 없이 닫힌 문과 남은 봉투를 표시한다.
6. 직접 전달은 빈손·팔 회수 → 머리 오른쪽 위의 반응/실제 판정 이유 → 측면/뒷모습 전환 → 실내 보행/가림 → 문 완전 닫힘 뒤 이동 화면으로 자동 복귀한다. 복귀 후 완료된 월드 NPC는 표시/Collider를 끈다. 별도 반응 확인 버튼은 없다. 기존 주방 복귀 요청은 하단 버튼으로 유지하며 튜토리얼 금액을 새로 만들지 않는다.

## 저장 구조와 재사용

- `DeliveryFirstPersonPresentation`은 표시만 담당한다. Controller의 `firstPerson`, View의 `firstPerson`에 같은 저장된 컴포넌트를 연결한다. 프리팹은 `Assets/Prefabs/Tutorial/Delivery/TutorialFirstPersonPresentation.prefab`이다.
- V2 저장 함수는 `DeliveryFirstPersonCompletionSetup.Build`다. 이미 연결된 씬에서 옛 `DeliveryFirstPersonSetup.Build`를 실행하면 상반신 연결을 되돌릴 수 있으므로 실행하지 않는다. 공통 `DeliveryPresentation.prefab`과 STAGE1 씬에는 V2를 설치하지 않는다.
- `FirstPerson/Completed`의 손 3×2, NPC 전신 4×3 보완 시트를 재사용한다. Point/무압축/알파 및 발바닥 Pivot을 새 시트에 저장했다. 손의 부자연스러운 4번 타일은 런타임에 사용하지 않고 정상 전달 포즈의 하강으로 문 앞 배달을 표현한다. 기존 원본 PNG/.meta/GUID는 보존한다.
- 문은 원본 슬라이스의 종횡비를 유지하면서 같은 표시 높이와 경첩 기준점을 사용한다. 기존 문틀의 별도 계단 및 출입구의 중복 문틀을 제외한 Sprite 참조를 별도 `.asset`으로 저장했다. 외벽 원본은 변경하지 않는다.
- 1280×720 기준 레이어를 균일 배율로 맞춘다. 전신 발은 실내 바닥에 접지하고 `RectMask2D`는 실제 문 안쪽/퇴장 가림에 사용한다. 팔은 현관 뷰포트 아래에 고정하고 레터박스에서는 검은 여백에 잘린 소매가 뜨지 않게 제한한다. 머리 기준 말풍선의 몸체/추적 꼬리는 별도 Sprite를 사용한다.
- `DeliveryCharacterPresentation`의 기존 횡스크롤 발 위치/물리/Animator 복사 구조는 변경하지 않는다. 기존 `TutorialDeliveryData`, `DeliveryAssetPack`의 주문·버튼·가방·영수증·봉투를 재사용한다.

## 중단과 시간

연출은 scaled 초로 진행하여 기존 일시정지 때 멈춘다. 화면이 열렸다는 이유로 시간 배율/사업 시계를 변경하지 않는다. 비활성화/씬 이동 때 이동과 물리 제약을 복원하고 화면을 닫는다. 호출 중 재활성화는 기록을 추가하지 않고 표시만 재개한다. 전달 후 재활성화는 저장된 `LastResult`로 표시만 재생하며 다시 소비/판정/완료 이벤트를 실행하지 않는다. A가 입력을 거부하는 로딩/시간 만료에는 표시와 잠금을 정리한다.

`Phase`, `DoorIsClosed`, `EnvelopeOwnedByNpc`, `VisibleNpcFrame`는 표시/검증용 읽기 상태다. 이벤트를 추가하지 않았으며 이를 읽어 봉투나 재화를 변경하면 안 된다. 정상 복귀는 `Deliver`가 실제 닫힘을 마친 뒤 실행한다. `CloseDoor` 복구도 표시만 수행하며, 씬 종료 중 이미 파괴된 고객 Transform은 다시 읽지 않는다.

완료 이벤트 구독자는 기존대로 OnEnable 구독/OnDisable 해제하고, 늦은 화면은 `LastResult`를 읽는다. 화면에서 봉투·재화·시간을 중복 변경하지 않는다. `returnButton`은 Controller.Start가 연결하며 미연결 Inspector 작업은 필요 없다.

프로젝트와 제공 패키지에서 재사용할 wav/mp3/ogg를 찾지 못했다. 현재 무음이며 표시 컴포넌트의 `AudioSource`, `knockSound`, `bellSound`, `deliverySound`로 추후 연결할 수 있다. 음원은 필수 참조가 아니다.

V2 검증 결과와 단계별/해상도별 캡처는 `Documentation/DeliveryValidation/FirstPersonV2`를 참고한다. 앞선 `FirstPerson` 폴더는 V1 검증 기록이다. 배치 Play Mode의 실제 씬 렌더링·입력 검증과 수동 Game View 조작은 구분해서 기록한다.
# 최신 근접 구도 · 2026-11-04

현재 저장된 구도는 `DeliveryCloseupSetup.Build`다. 아래 과거 V1/V2 좌표 대신 최신 씬/프리팹을 기준으로 한다. 실제 복장과 기존 캐릭터의 짧고 귀여운 비율을 기준으로 새 팔을 별도 제작했다. 원본과 V2는 보존했다.

- NPC 머리 폭은 1280 기준 약 350px이며, 얼굴 아래에 190×215 기준 봉투 하나를 놓는다. 전신 보완 프레임은 유지하되 근접 카메라 구도에서 하체 일부가 뷰포트 밖에 놓인다.
- 좌/우 팔 Sprite는 각각 별도 Image로 저장되어 봉투 양쪽 접점을 따라 움직인다. 같은 봉투를 월드 좌표/크기/각도 보존으로 NPC 손 기준점에 이관한 뒤 빈손을 거둔다. 이미지의 가로/세로를 따로 늘리지 않는다.
- 횡스크롤은 원래 맵 문을 사용한다. 예전 월드 문 오버레이만 끄며, 문 개폐/고객 표시/퇴장은 근접 화면 안에서만 진행한다.
- 배경과 팔 모두 1280×720 현관 뷰포트로 클리핑해 다른 화면 비율에서 팔 뿌리가 공중에 뜨지 않게 한다. 말풍선 본체의 고정 꼬리를 제거하고 별도 꼬리를 머리 기준점에 맞춘다.

검증 자료: [Closeup 기록](DeliveryValidation/Closeup/README.md), [보완 에셋·프롬프트](DeliveryValidation/Closeup/AssetGeneration.md).

