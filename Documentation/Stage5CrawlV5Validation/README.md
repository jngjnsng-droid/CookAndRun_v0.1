# 튜토리얼 땀 원본과 빠른 회복 V5

2026-12-02. Unity 6000.0.65f1 프로젝트 복사본에서 기존 씬/에디터를 보존하며 최종 자동화 테스트 **22/22 통과**. 결과는 `Results.xml`에 저장했다.

- `StudioCast.tutorialRunSweatSource`가 튜토리얼 `Player0.run`의 원본 `Player_Sprite_run0.png` Texture2D를 직접 참조하는지 확인한다. 땀은 원본 6프레임의 파란 그림을 같은 12fps 순서로 표시하며 생성 물방울의 분사/회전/페이드는 사용하지 않는다.
- 원본 PNG/Importer/Animator는 수정하지 않는다. 캐릭터 V5에서 얼굴의 민트색 땀을 제거해 기존 튜토리얼 땀만 표시한다.
- 첫 착지 이후 회복을 3초에서 1.1초로 단축했다. 약 0.2초 뒤부터 상체를 밀어 올리고 네 발 이동을 준비한다. 세 번째 방은 기존 3초다.
- 실제 이동 중 땀 표시와 원본 Texture2D 동일성, 짧아진 회복에도 중간 일어나기 포즈가 있는지, 로딩/정지 중 회복 보존, 직원의 오른쪽 도주와 50% 이동 속도, 세 방 배달/승패를 검사한다.

검증 대상: `Stage5DeliveryRaceTests`, `StudioRaceSessionTests`, `Stage5HallPlayTests`, `Stage5DeliveryPauseMovementTests`.

`SweatingCrawl.png`는 튜토리얼 원본 땀을 사용하는 실제 복도 표시다. `Splat.png`, `PushUp.png`, `Crawling.png`는 단축한 회복의 순서이며 나머지 캡처는 접촉/낙법/도주/음표다. 기존 복도 카메라로 기록하고 테스트용 화면은 만들지 않는다.

V5 에셋 경로와 내장 image_gen의 민트색 땀 제거 프롬프트는 [제작 기록 V5](../Stage5-TripAndCrawl-Art.md)에 있다. 회복 1.1초는 구현 조절 값이다.
