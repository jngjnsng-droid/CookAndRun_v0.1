# 네 발 이동과 낙법 V2 검증

2026-12-02, Unity 6000.0.65f1. 기존 에디터와 씬을 보존한 프로젝트 복사본에서 최종 자동화 테스트 **17/17 통과**. 결과는 `Results.xml`에 저장했다.

검증 대상은 `Stage5DeliveryRaceTests`, `Stage5HallPlayTests`, `Stage5DeliveryPauseMovementTests`다. 낙법이 회복 진입 시 되감기지 않는지, 철푸덕 엎드림 이후 상체를 올리는 중간 자세가 있는지, 최종 네 발 자세의 몸 높이가 포복보다 높아지는지, 65% 속도와 실제 세 방 배달이 유지되는지 확인한다.

캡처는 기존 복도 카메라의 월드 연출이다.

- `Falling.png`: 손을 짚으며 넘어지는 중간 동작. 이웃 프레임의 신발 조각을 제외했다.
- `Splat.png`: 철푸덕 엎드린 착지.
- `PushUp.png`: 손바닥으로 상체를 밀어 올리는 중간 동작.
- `Crawling.png`: 손과 무릎으로 몸을 지탱하는 네 발 이동 자세.
- `Whistling.png`: 기존 검정 음표 연출 유지.

새 에셋은 `Assets/Sprites/Stage5/Characters/Protagonist/Resources/Stage5/CourierGroundV2.png`다. 내장 image_gen 생성 프롬프트와 프레임/피벗 설명은 [제작 기록](../Stage5-TripAndCrawl-Art.md)에 있다. 테스트용 화면이나 씬을 추가하지 않는다.
