# 제3대기실 반격/피격과 제2대기실 왼쪽 도주 검증

- Unity 6000.0.65f1 격리 프로젝트 EditMode.
- 최초 묶음: Stage5HallPlayTests, Stage5DeliveryRaceTests, StudioRaceSessionTests 중 24/25 통과. 반격·카메라 즉시 복귀·왼쪽 회전 퇴장·아이돌 왼쪽 도주·본편/연습/재시도·세션 판정은 통과했다.
- 남은 피격 테스트는 모델의 회복 종료 직후, 이동 컴포넌트가 다음 플레이 프레임에 풀리기 전에 조회해 실패했다. 테스트가 이동 준비 완료를 기다리도록 수정했다. 런타임 추가 변경은 없다.
- 최종 Results.xml: MissingThirdKickFallsThenCrawlsToTheThirdDoor 1/1 통과. 실제 접촉 뒤 낙법, 1초 엎드림, 같은 네 발 기기, 제3대기실 전달과 연습 전 세션 복원까지 확인했다.
- SuiteBeforeFrameWaitFix.xml에는 최초 25개 검증의 상세 기록을 보존한다.
- PNG는 실제 월드 카메라의 장면 캡처이며 UI 오버레이는 포함하지 않는다. 반격 대사/Space 게이지는 실제 UI 상태를 별도 단언한다.
- 새 에셋과 내장 image_gen 전체 프롬프트: ../Stage5-KickCounter-Art.md.
