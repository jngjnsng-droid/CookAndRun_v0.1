# 4스테이지 엔딩 연결

기존 정산 성공 예약 이후 `Stage4Ending`이 공원 추궁 → 안내 요구 → 대표실 → 방송 승부 수락을 재생한다. 비서 포획 이벤트에서는 엔딩을 시작하지 않는다. 타임아웃으로 기존 모델이 성공 판정한 경우도 같은 엔딩을 거친다.

- 공원: `Test` 브랜치 `Assets/Sprites/Stage4/Delivery/park_delivery.png` 원본을 기존 GUID와 함께 가져왔다. 중앙 분수로 이어지는 넓은 앞쪽 산책로에서 주인공은 왼쪽, 비서는 오른쪽에 선다. 원본 공원 씬은 수정하지 않는다.
- 캐릭터: `Assets/Sprites/stage4/ending`의 배달 영웅 8컷, 최초 묶인 비서 8컷, 앉은 CEO 통합 6컷을 사용한다. 주인공 휴대폰 4~5번은 사용하지 않는다. 대표의 책상/의자는 추가 생성하지 않는다.
- 대표실: 최신 통유리창/도시/붉은 러그 배경. 비서 8번 원화는 이미 오른쪽을 향하므로 반전하지 않는다. 대표는 모든 프레임에서 앉아 있다.
- 대사 UI/글꼴/화자 말풍선 배치는 `EndingDialogueView`와 `CutsceneSpeechLayout`을 재사용한다. 기존 자동 진행과 Space 스킵을 유지한다. 짧은 대사는 2.5초, 긴 대사는 최대 4초다.
- 프레임은 좌상단부터 순서대로 분할하며 시트별 고정 PPU, 발/가구 하단 피벗, Point 필터와 원본 알파를 사용한다. 프레임별 스케일 변경은 없다.
- 공원 음향은 대표실 전환 때 페이드아웃하며 마지막에 화면을 암전한다. 정리 시 기존 카메라, Canvas 활성 상태, 음량과 일시정지한 효과음을 복원한다.

`CookAndRun/Stage 4/Connect Ending Assets`로 에셋을 연결한다. `Resources/Stage4EndingSettings`에서 장소/크기를 조정한다. `CookAndRun/Stage 4/Preview Ending`으로 저장/보상에 영향을 주지 않는 실제 연출 미리보기를 실행한다.

완료/스킵은 시작 시 저장한 토큰으로 `GameplayLoadingBridge.CompleteStage4Ending` → `GameFlowController`에 요청한다. 오래된 토큰이나 중복 요청은 거부한다. 에셋이 누락되면 오류를 기록하고 기존 결과로 복구한다. 5번 사회자 장면은 재생하지 않는다.

자동화 검증은 `Assets/Tests/BackendA/Editor/Stage4EndingTests.cs`에 있다. 정상 재생, 앉은 대표 프레임, 입력/시간/재화 유지, 스킵과 중복 완료 방지를 검사한다.

검증 결과: Unity 6000.0.65f1의 격리된 프로젝트에서 실제 Play Mode 전체 재생 및 공원/대표실 렌더 캡처를 수행했다. `Stage4EndingTests` 3개 통과: 원본 시트/고정 PPU, 실제 주문 정산 → 엔딩 예약 → Space 스킵 → 한 번만 완료, 전체 대사 재생 중 입력/시계/재화 유지 및 앉은 대표 프레임 확인. 결과와 이미지는 `Documentation/Stage4EndingValidation`에 보관한다.

기존 `LaterStageClearTests` 1개도 통과했다. 전용 엔딩이 암전한 다음 공통 결과 페이드가 밝히는 순서, 결과/해금 중복 방지, 스테이지 선택 복귀를 확인했다. 총 4개 테스트 통과.

변경 파일:
- `Assets/Codes/Opening/Stage4Ending.cs`, `Stage4EndingSettings.cs`: 전용 연출 및 배치 설정.
- `Assets/Codes/Editor/Stage4EndingSetup.cs`, `Assets/Resources/Stage4EndingSettings.asset`: 원본 시트 분할/연결.
- `Assets/Codes/BackendA/Runtime/GameFlowController.cs`, `GameplayLoadingBridge.cs`, `Assets/Codes/Presentation/SceneTransition.cs`: 성공 예약과 결과 전환 연결.
- `Assets/Tests/BackendA/Editor/Stage4EndingTests.cs`, `LaterStageClearTests.cs`: 엔딩 및 기존 결과 흐름 검증.
- `Assets/Sprites/stage4/Delivery/park_delivery.png` 및 메타: Test 브랜치 공원 원본. `ending/*.png.meta`: 기존 PNG의 분할/피벗 설정.
- `Documentation/BackendA-Integration.md`, 이 문서 및 `Stage4EndingValidation`: 연결 안내와 검증 기록.
