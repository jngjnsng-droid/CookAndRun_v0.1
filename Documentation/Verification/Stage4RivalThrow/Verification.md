# Stage 4 엎드려 등장·기어가기·일어나기·트레이 방해 검증

- 환경: Unity 6000.0.65f1, 원본과 분리한 프로젝트와 저장 프로필에서 자동 Play 실행.
- [전체 흐름 MP4](Stage4_RivalThrow.mp4): 약 5.25초/24fps의 실제 Kitchen 카메라 연속 캡처. [전체 연속 화면](Stage4_RivalThrow_Sequence.png), [엎드리기·기어가기·일어나기 확대 화면](Prone_Crawl_Rise_Sequence.png)도 저장했다.
- 새 투명 PNG `Assets/Resources/Stage4Sabotage/RivalProneCrawlRiseV1.png`에 엎드려 기어가는 4포즈와 팔로 상체 받치기/무릎 세우기/반쯤 일어서기/완전히 서기 4포즈를 제작했다. 프레임을 회전시켜 엎드린 자세로 대체하지 않았다. 동일한 신체 배율과 바닥 기준점을 사용한다.
- 문 열기(0.25초) 동안부터 엎드린 이미지가 보이고 기어간다. 문 안쪽 몸은 문 뒤에서, 바깥 몸은 문 앞에서 같은 이미지의 각 영역을 마스크로 표시한다. 몸이 완전히 밖으로 나온 뒤 제자리에서 1초 동안 4단계로 일어나며 문을 닫는다.
- 새 등장 검사에서 첫 문 열림의 엎드린 포즈/앞뒤 표시 순서, 기어가는 동안 실제 위치 증가, 4개 일어나는 포즈의 동일 바닥 위치/배율/회전 없음, 이후 걷기 연결을 확인했다. 등장 단계에서는 트레이 재고가 유지된다.
- 기존 트레이 손 접점/9개 패티의 동반 회전과 실제 위치에서의 낙하/1회 재고 차감, 왼쪽 몸 전체 퇴장, 4:3·16:9·21:9·32:9와 도주 중 비율 변경, 실제 장애물 앞 정지, 일시정지·Making_Burger 왕복·회차 초기화 및 조립·포장·배달 회귀도 확인했다.
- 전체 11항목이 통과했다. 실행 캡처에서 발견한 문짝 가림을 보완한 뒤 관련 4항목(새 등장/전체 녹화/주방 왕복과 1회 손실/중도 이탈 정리)을 다시 실행해 모두 통과했다.
- 수동 키보드·마우스 조작 플레이, 실행 파일 빌드와 Mac 실행은 검증하지 않았다. 사용자 저장 데이터는 초기화하지 않았다.

| 검사 | 결과 |
|---|---|
| `AssemblyConsumptionAndRestorePreserveCount` | 통과 |
| `DepositAllMovesOnlyPattiesAndPreservesOtherFoodOrder` | 통과 |
| `InvalidRestoreAndOverflowCannotLoseInventory` | 통과 |
| `DraftsPackAndDeliverWithOneOddLayerWhileRivalCanBeCaught` | 통과 |
| `LeavingStageDuringApproachClearsDoorActorAndPendingStockLoss` | 통과 |
| `ProneAppearsWithDoorThenCrawlsAndRisesAtOneGroundAnchor` | 통과 |
| `RecordCompleteDrawerThrowAndLeftExitSequence` | 통과 |
| `SettingsUseTransparentNewAssetsAndOriginalEscapeAnimation` | 통과 |
| `Stage1TrayCannotBeSpilledEvenWithStage4Available` | 통과 |
| `Stage4SelectionSpillsOnceAndPreservesWorkAcrossScenesAndPause` | 통과 |
| `UltrawideEscapeLeavesEntireCameraWithoutDisablingPlayerBoundary` | 통과 |
