# 원본 포즈 복구와 바깥 문 개폐 · v4.2

기준 영상: `C:/Users/김재우/Desktop/녹음 2026-11-06 101010.mp4`(830×466, 30fps, 10.03초). Unity VideoPlayer로 디코드한 참고 프레임은 `Reference1010Frames`다. 참고 영상과 새 실제 Play 증거를 구분한다.

## 변경 내용

- 직접 전달에서 소매를 끌어당기는 메시 변형을 끈다. `player_handoff_fp_8.png`의 양팔 포함 셀을 **1회, 고정 균일 배율 1.25**로 표시한다. 관절·팔 길이·손 크기를 따로 변형하지 않고 봉투 접점으로 셀 전체를 이동한다.
- 수령 전 봉투를 따라 이동 → 잠깐 공동 지탱 → NPC 3→4에서 별도 봉투 숨김 → 손가락 놓기 → 실제 이전 끝 위치에서 회수. 5→6의 소매 단면 노출은 팔을 늘이지 않고 포즈/회수 시점으로 수정했다.
- 직접 전달을 먼저 검토한 뒤 노크도 원본 셀 전체 표시로 바꿨다. 내려놓기는 원본 비율을 유지하며 시선·봉투·팔을 하나의 시간축으로 움직인다. 접지 후 손 놓기와 고정 바닥 지점은 유지한다.
- 문은 바깥쪽으로 68도 열린다. 고정 경첩에서 자유단이 플레이어 쪽으로 가까워지는 투영이다. 문 움직임은 문틀 앞, NPC/실내는 기존 출입구 마스크 안이다.
- NPC의 팔/몸 메시 변형을 끈다. 원본 NPC를 문 자체가 가리며 복제 손은 표시하지 않는다. 성공 calm/오배달 angry와 완전 닫힘 후 횡스크롤 복귀를 유지한다.
- 원본 PNG/기존 .meta와 주문·호출·봉투 소비·정산·시간 Controller/Core를 보존한다. 새 그림을 생성하지 않았다. 튜토리얼 프로필만 교체하며 STAGE1에 강제 적용하지 않는다.

저장 씬: `Assets/Scenes/Tutorial_delivery.unity`.
프리팹: `Assets/Prefabs/Tutorial/Delivery/TutorialFirstPersonPresentation.prefab`.
프로필: `Assets/Sprites/Tutorial/Delivery/AnimationV42/TutorialMotionV42.asset`.
재저장: `DeliveryV42Setup.Build` / `CookAndRun > Delivery > Apply Original Pose v4.2`.
이전 설치 메뉴를 재실행하지 않는다. 필수 수동 Inspector 연결은 없다.

주요 코드: `DeliveryFirstPersonAnimationV42.cs`, `DeliveryV42Setup.cs`, 기존 v4/v4.1 표시 분기, `DeliveryDoorProjection.cs`, `DeliveryFirstPersonMotionPack.cs`. 검사: `DeliveryRigidPoseTests`, `DeliveryV41Tests`와 기존 Motion/Completion/Play 검사.

## 실제 재생 자료

[직접 전달 우선 검증 영상](DirectValidated/Media/Calm.mp4)은 문 방향을 바꾸기 전에 원본 팔을 먼저 확인한 기록이다. `DirectFirst` 첫 시도의 소매 단면 노출을 수정했고 `DirectValidated.xml`은 1/1 통과했다.

**최신 관련 검사 21/21 통과**: `Focused-Retry.xml` 14개와 `Integration.xml` 7개. 원본 팔 비율·소매 단면·NPC 메시 비활성화·바깥 문·중복 소비·취소/재진입·일시정지/중단·요청 위반·문 앞 배달·폰트/화면비·실제 주방→튜토리얼 재시도→STAGE1을 검사했다. 전체 156개를 새로 실행한 것은 아니며 이전 v4.1의 155개 결과와 구분한다. 첫 실패 2개의 로그도 보존했다.

[최종 영상 모음](Preview.html): [정상 직접 전달](Final/Media/Calm.mp4) 282프레임/9.4초, [오배달](Final/Media/Angry.mp4) 282프레임/9.4초, [문 앞 내려놓기](Final/Media/Doorstep.mp4) 185프레임/6.167초. 모두 **832×456, 30fps, 고화질 H.264/AAC**, 합계 749프레임이다. 실제 저장 씬의 Play 카메라/Canvas 렌더링과 게임 오디오를 사용했다. 합성 참고 PNG나 새 그림을 구현 증거로 쓰지 않는다. 자동 Input System 검사이며 네이티브 수동 촬영과 구분한다.

직접 전달 MP4는 Unity VideoPlayer에서 **1배속 재생·디코드** 후 134개 연속 샘플과 주요 전환 프레임을 다시 확인했다(`EncodedHigh.log`, `EncodedHighFrames`). 원본 캡처는 `Final/Captures`, 타임라인/게임 오디오는 `Final`의 CSV/`.f32`다. CSV의 `handX/handY`는 이전 변형기의 진단값으로 새 원본 포즈 검사에 사용하지 않는다. 형태 검사는 메시 비활성화·실제 원본 대비 균일 배율·화면상 소매 위치와 실제 PNG/MP4를 함께 확인했다.

이번 컴퓨터 조작 스킬은 Node runtime을 찾지 못해 네이티브 수동 검토를 실행하지 못했다. 자동 Play를 수동 검토 통과로 표현하지 않는다. 이번 배치 실행들은 정상 종료했으며 새 GUI Play 세션을 남기지 않았다. 장시간 사람 플레이/독립 실행 파일 빌드는 미실행이다.

저장 기본 주문은 문 앞 요청이다. 정상 직접 전달 자동 검사만 런타임 복제 주문 요청을 Hand로 바꿔 **기존 판정기**의 정상 분기를 검증한다. 저장 데이터는 바꾸지 않는다. 오배달/문 앞 검사는 저장 주문을 사용한다.

## 원화 특성과 확인 순서

8장 원본 포즈의 윤곽·원근에 따른 손 크기 변화는 남는다. 이를 팔 늘이기나 잔상으로 숨기지 않는다. `Player/player_knock_fp_8.png`의 **2→3/4→5**를 더 촘촘히 연결하려면 같은 그림체와 접점의 중간 포즈가 필요하다. 별도 `Process/delivery_envelope.png`와 v3 `NPC/npc_receive_turn_walk_16.png` **3→4**의 내장 봉투는 윗면/실루엣이 완전히 같은 원화는 아니다. 완전 일치에는 NPC 4번과 같은 손 없는 별도 정면 봉투가 필요하다.

`Tutorial_delivery` Play → 원래 집 문 앞 F → 1 노크 → 1 직접 전달 → 봉투 선택·확정 → 수령·손 놓기·회수·반응·문 닫힘·횡스크롤. 호출 없이 3은 NPC 없이 내려놓는다. 선택 단계 취소/재진입은 기존 규칙이다.

## 보존 마감

시작 사본은 `Library/AnimationV42/Before`. 이전 검증 자료 811개 중 이번 검사로 바뀐 65개는 생성본을 `GeneratedPriorOutputs`에 보존한 뒤 복원했다. 복원 해시 불일치 0개, TimeManager 시작값 일치(`RestorationAudit.json`). 기존 .meta 변경/중복 GUID 0개, v4 원본 에셋 7개 SHA 일치, Controller/이전 v4.1 프로필 보존(`PreservationAudit.json`). `git diff --check` 통과. 커밋·푸시·병합·스테이징하지 않았다.
