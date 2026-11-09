# 봉투 및 배달 주인공 표시 일치

- 기준 봉투: `AnimationPackV3/NPC/npc_receive_turn_walk_16.png`의 `04_hold_bag`, 셀 내부 `(140,98,66,66)`.
- `NpcEnvelope.asset`은 이 원화에서 종이·접힘·라벨을 복사한 소품이다. 원화에 포함된 NPC 손가락만 제외하고 가려진 가장자리는 같은 봉투의 종이 픽셀로 보완했다. 기존 원화와 픽셀 필터는 보존한다.
- 튜토리얼 전달 팩 및 본편/연습의 공통 전달 아이콘은 이 Sprite를 공유한다. NPC 수령 이후에는 기존 수령/반응/문 닫기 원화에 그려진 동일 디자인을 사용한다. 별도 소품과 원화를 동시에 표시하지 않는다.
- 인계 시 NPC 수령 포즈의 피벗/앵커를 먼저 확정하고, 기존 `npcGrip`에 현재 월드 위치·회전·배율을 보존해 부모를 전환한다. 같은 프레임에 별도 봉투를 숨기고 NPC 원화로 이어진다. 접촉, 공동 지지, 소유권 전환, 플레이어 손 회수 타이밍은 기존대로다.
- 손 인계의 `GameFeedback.Contact` 호출은 제거했다. 이 효과는 원본을 숨긴 뒤에도 0.18초 동안 봉투 복제본을 비균일하게 늘이고 눌러 NPC 봉투 위에 겹쳐 표시했다. 바닥 내려놓기의 기존 접촉 효과는 유지한다. 인계 오차는 가상 `npcGrip` 사각형 대신 수령 포즈 원화의 실제 봉투 영역을 RectTransform으로 투영해 검사하며, 수령 후 활성 봉투 복제 이미지가 없는지도 검증한다.

주방의 불투명 높이 246px / PPU 128 / 카메라 직교 크기 5.1이 화면 높이의 약 18.842%를 차지하는 것을 기준으로 한다. 1280×720에서 약 135.66px이다. 배달 카메라 3.15/3.0, 원화별 투명 여백과 PPU, 부모 배율을 반영해 `DeliveryCharacterPresentation`에 18개 프레임의 균일 월드 배율과 발 보정값을 저장했다. 각 프레임의 불투명 발바닥을 기존 충돌체 바닥에 맞춘다.

물리 루트 Transform, 충돌체, 이동 속도, 현관 거리, 카메라, 배경 및 UI 전체 배율은 수정하지 않는다. 1인칭 손은 기존 짧은 팔/빨간 반팔/흰 줄무늬 전용 포즈와 균일 배율을 유지한다.

재적용: `CookAndRun.Delivery.Editor.DeliveryVisualConsistencySetup.Build`. 검증: `DeliveryVisualConsistencyTests`, `DeliveryRigidPoseTests`, `DeliveryAnimationPackTests.ExactManifestRectsStableCellsAndOriginalTexturesAreSaved`. 검증 결과와 소수의 전달 확인 이미지는 `Library/VisualConsistency`에 저장하며 녹화하지 않는다.
