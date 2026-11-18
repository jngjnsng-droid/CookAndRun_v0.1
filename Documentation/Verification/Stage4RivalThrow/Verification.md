# Stage 4 경쟁사 직원 등장·투척·왼쪽 퇴장 검증

- 환경: Unity 6000.0.65f1, 원본 프로젝트와 분리한 프로젝트/저장 프로필, 자동 Play 실행.
- [실제 씬 카메라 녹화 MP4](Stage4_RivalThrow.mp4), [연속 화면](Stage4_RivalThrow_Sequence.png). 약 5.3초, 24fps. 수동 조작 녹화가 아니라 테스트 중 실제 Kitchen 카메라를 연속 캡처한 영상이다.
- 스테이지/씬/발동 조건/수량: 기존 Stage 4 / Kitchen / 트레이 패티 3개 이상 / 회차당 1회. 작업용 영상은 패티 3개, 동기화 검사는 9개로 검증했다.
- 확인: 문 안쪽 가림 → 같은 발 높이·크기로 등장 → 접근/기구 충돌 → 준비/잡기/들기 → 손을 펼치며 투척 → 손과 분리된 트레이의 포물선/회전 → 왼쪽 완전 퇴장. 재고는 실제 손을 놓아 던지는 시점에 한 번만 차감했다.
- 4:3, 16:9, 21:9, 32:9 및 도주 중 16:9→21:9 변경. 실제 장애물 앞 정지와 제거 후 재개, 플레이어 경계 Collider 유지, 일시정지/조립 왕복/회차 초기화/중복 생성 방지 및 기존 조립·포장·배달 회귀를 검사했다.
- 기존 버전에서 21:9 퇴장 실패를 먼저 재현했다. 지도 끝 목표점/위치 제한과 투명한 플레이어 경계 때문에 몸이 화면 안에 남았다. 직원 퇴장만 카메라 경계에 맞춰 목표점을 갱신하고 해당 투명 경계 1개를 Cast에서 제외한다. 다른 실제 Collider는 계속 검사한다.
- 전체 10항목 중 9항목은 첫 검증에서 통과했다. 퇴장 검사에서 고정 시간 대신 실제 장애물 접촉을 기다리도록 검사 조건을 보완하고 다시 실행하여 남은 항목도 통과했다. 아래는 최종 판정이다.
- 수동 키보드·마우스 플레이, 실행 파일 빌드와 Mac 실행은 검증하지 않았다. 사용자 저장 데이터와 열려 있는 원본 Unity 인스턴스는 초기화하거나 종료하지 않았다.

| 검사 | 최종 결과 |
|---|---|
| `AssemblyConsumptionAndRestorePreserveCount` | 통과 |
| `DepositAllMovesOnlyPattiesAndPreservesOtherFoodOrder` | 통과 |
| `InvalidRestoreAndOverflowCannotLoseInventory` | 통과 |
| `DraftsPackAndDeliverWithOneOddLayerWhileRivalCanBeCaught` | 통과 |
| `LeavingStageDuringApproachClearsDoorActorAndPendingStockLoss` | 통과 |
| `RecordCompleteDrawerThrowAndLeftExitSequence` | 통과 |
| `SettingsUseTransparentNewAssetsAndOriginalEscapeAnimation` | 통과 |
| `Stage1TrayCannotBeSpilledEvenWithStage4Available` | 통과 |
| `Stage4SelectionSpillsOnceAndPreservesWorkAcrossScenesAndPause` | 통과 |
| `UltrawideEscapeLeavesEntireCameraWithoutDisablingPlayerBoundary` | 통과 |
