# 3스테이지 엔딩 연결

3스테이지에서 실제 배달 주문 한 건을 정산하면 자동 실행된다. 남은 주문은 엔딩 조건이 아니다. 주방 복귀 → 한숨 → 기억 → 의심 → 팔짱 → 불안 → 도둑 골목 독백 → 소등된 주방 잠입 → 암전/소동 → 기존 성공 결과 순서다. 결과의 기존 다음 버튼이 스테이지 선택 흐름을 담당한다.

## 자동 연결과 Inspector

`Assets/Resources/Stage3EndingSettings.asset`에 12개 Sprite 참조와 여섯 대사 페이지를 연결했다. 씬/프리팹 수동 연결은 필요 없다. 설치 복구가 필요하면 `CookAndRun > Stage 3 > Connect Ending Assets`를 실행한다. 이 메뉴는 기존 대사/타이밍 조정을 보존하고 Sprite 참조를 다시 연결한다.

- `characterFrames`: 좌상단부터 가로 순서 12개. PNG는 수정하지 않는다.
- `beats`: `firstFrame`/`lastFrame`은 1~12, `readSeconds`는 대사 최소 유지 시간(초), `afterSeconds`는 대사 숨김 뒤 자세 유지 시간(초). 마지막 기본값은 0초이며 대사 읽기 시간이 끝나면 도둑 장면으로 페이드한다.
- `frameSeconds`: 0번 배열 항목이 1번 프레임이며 단위는 초다. 구간을 재생한 뒤 마지막 포즈를 대사 동안 유지한다.
- `charactersPerSecond`: 자동 진행의 최소 읽기 시간 계산용. 기존 엔딩 UI처럼 전체 문장을 즉시 표시하고 `max(readSeconds, 글자 수 / charactersPerSecond)`만큼 유지한다.
- `competitorName`: 현재 `OO햄버거`. 코드/대사 리소스에서 확정 이름을 찾지 못해 임시 문구로 유지했다.
- `fadeSeconds`, `zoomSeconds`, `zoomRatio`: 초 단위 페이드/카메라 시간과 확대 비율. 도둑 장면 전환은 별도 `thiefTransitionSeconds`로 조절한다.
- `actorOffset`, `characterScale`, `referenceHeightPixels`: 발 기준 위치/균일 크기. X/Y는 항상 같은 스케일이며 프레임마다 확대하지 않는다.
- `faceLeft`: 기존 `KitchenOpening`이 잡는 왼쪽 입구 방향에 맞춘 수평 반전. 원본 주방 배경에는 별도 문 그림이 없어 기존 입장 동선을 기준으로 삼았다.
- `allowSpaceSkip`: Space를 1.5초 길게 눌러 전체 스킵. 버튼을 추가하지 않으며 기존 외부 스킵 연결은 `Stage3Ending.Skip()`을 호출할 수 있다.

원본은 `Assets/Sprites/stage3/걱정하는 픽셀 캐릭터의 무대 엔딩.png`(디스크 이름은 분해형 한글), 1448×1086 RGBA다. 362×362 셀, 4열×3행, PPU 100, Point/None/Mipmap Off다. 발의 실제 알파 픽셀 바닥과 마지막 12px 범위의 중심으로 피벗을 맞췄다. 머리·몸통·다리 비율과 원본 투명도를 보존했다. 주인공 구간에는 뉴스/가방을 추가하지 않았다. 이후 도둑 구간은 아래 추가 연출을 따른다. 기존 Kitchen의 BGMPlayer가 없으면 무음으로도 완료된다.

## 변경 파일

- `Assets/Codes/Opening/Stage3Ending.cs`, `Stage3EndingSettings.cs`: 재생/스킵/복원과 Inspector 설정.
- `Assets/Codes/Opening/EndingDialogueView.cs`, `Stage2Ending.cs`: 기존 말풍선을 공용 함수로 추출하여 2·3번 엔딩에서 재사용.
- `Assets/Codes/Editor/Stage3EndingSetup.cs`, `Assets/Resources/Stage3EndingSettings.asset`, 원본 PNG의 `.meta`: 분할과 참조 연결.
- `Assets/Codes/BackendA/Runtime/GameFlowController.cs`, `GameplayLoadingBridge.cs`, `Assets/Codes/BackendA/Core/ChapterResult.cs`: 3번 전용 예약/주방 복귀/단일 완료와 한 주문 판정.
- `Assets/Codes/BackendB/Runtime/Stage1HUD.cs`: 결과 목표 문구는 기존 주문 1개 완료를 유지.
- `Assets/Tests/BackendA/Editor/Stage3EndingTests.cs`, `LaterStageClearTests.cs`: 실제 정산을 거치는 엔딩 테스트와 4·5번 기존 경로 회귀 검사.
- `Documentation/BackendA-Integration.md`: 연결 계약.

추격/가방 탈취 구현과 추격 직후 대사는 현재 검색한 코드·리소스에서 발견되지 않았다. 따라서 그 장면과의 실제 스토리 연결은 확인하지 못했으며 관련 로직은 변경하지 않았다. 기존 3번 오프닝의 경쟁사 회의 장면도 이번 엔딩과 별개로 보존했다.

## 최초 구현 검증 결과 (세 주문 조건, 아래 수정으로 대체)

Unity 6000.0.65f1의 별도 복제 프로젝트에서 그래픽 장치를 켠 배치 테스트를 실행했다. 원래 열려 있던 에디터의 씬/편집 상태는 변경하지 않았다.

- 1차 7/7 통과: 원본 분할/발 픽셀 정렬, 전체 엔딩, 복귀 중 스킵, 대사 중 스킵, 미완료 시간 만료, 4·5번 기존 결과 흐름, 2번 엔딩 에셋 회귀.
- 카메라 수직 구도 수정 후 2/2 통과: 전체 3번 엔딩 재검증, 공용 말풍선 변경에 대한 2번 엔딩 복귀/스킵 회귀.
- 전체 재생 테스트에서 실제 세 주문을 배달 정산하고 Time.timeScale=0, 입력 잠금, 남은 시간/재화 불변, 실제 플레이어 숨김, 균일 스케일, 각 주요 포즈, 중복 완료 거부, 단일 ChapterEnded, 3번 클리어/4번 해금, 플레이어/Cinemachine/결과 UI 복원을 확인했다.
- 1280×720 실제 렌더링 캡처에서 한숨/생각/턱 괴기/팔짱/걱정 자세와 대사 가독성을 확인했다. 카메라 확대 중 주방 아래 빈 영역이 과도하게 보이던 구도를 수정했다.
- 결과 XML: [1차](Stage3EndingValidation/Tests.xml), [최종](Stage3EndingValidation/FinalTests.xml). 캡처: [한숨](Stage3EndingValidation/Pose2.png), [기억](Stage3EndingValidation/Pose3.png), [의심](Stage3EndingValidation/Pose7.png), [팔짱](Stage3EndingValidation/Pose10.png), [마지막](Stage3EndingValidation/Pose12.png), [결과](Stage3EndingValidation/Result.png).
- 직접 확인하지 못한 것: 실제 키보드 Space의 수동 조작(테스트는 동일 Skip 함수를 호출), 스피커로 들은 음악 페이드, 다른 화면 비율, 실제 탈취/추격 플레이와의 연결. 원본 입력·추격/뉴스 장면은 새로 만들지 않았다.

필수 수동 연결은 없다. 추후 경쟁사 이름이 확정되면 Inspector의 competitorName만 변경하면 된다.

## 배달 한 건 조건 수정 검증

사용자 확인에 따라 3스테이지도 실제 배달 한 건 정산 시 엔딩이 시작되도록 변경했다. 결과 판정과 두 정산 진입 경로 모두 한 건 기준이며, 기존 결과 목표 문구도 `주문 1개 완료`를 유지한다.

Unity 복제 프로젝트에서 수정한 Stage3EndingTests 5/5 통과: 한 건 배달 후 남은 주문이 있는 상태에서 전체 엔딩/클리어/4번 해금, 복귀 중 스킵, 대사 중 스킵, 0건 시간 만료 실패, 스프라이트 분할/발 정렬. [최신 검증 결과](Stage3EndingValidation/SingleDeliveryTests.xml). 위 최초 검증의 세 주문 조건은 더 이상 적용하지 않는다.

## 도둑 후속 장면 추가 (2026-11-13)

주인공 마지막 대사 자체는 유지했다. 마지막 읽기 시간이 끝나면 0.8초 암전 → 골목 0.8초 페이드인 → 독백 세 줄 → 웃음 1.8초 → 0.8초 암전/주방 페이드인 → 잠입 → 왼쪽/정면/오른쪽 각 0.5초 → 웃음 1.5초 → 0.5초 완전 암전 → 정적 0.35초 → 소동 2.6초 → 정적 1초 순서로 이어진다. 그 후에만 기존 결과 완료 처리를 실행한다.

`Stage3Ending.Thief.cs`가 기존 Stage3Ending의 하나의 코루틴 안에서 실행된다. 기존 자동 진행 말풍선을 재사용하며, 전체 문장을 즉시 표시한 뒤 글자 수 기반 최소 읽기 시간을 보장한다. 타이핑 효과는 기존에도 없었다. 이동·시간·주문 잠금은 기존 pending 상태가 유지하며 새 보상/해금 처리는 없다. Space/Skip은 추가 장면도 건너뛰고 소리, 임시 렌더러, 카메라, 기존 주방 표시 상태를 정리한다. 다른 스테이지 연출 코드/씬/프리팹은 이 추가 작업에서 수정하지 않았다.

### 자동 연결된 에셋

모두 `Assets/Sprites/stage3`의 제공 PNG이며 원본 픽셀은 수정하지 않았다.

|에셋|크기/분할|
|---|---|
|고요한 밤의 햄버거집 뒷골목-2|1672×941, 배경|
|불 꺼진 야간 주방-1|2172×724, 배경|
|도둑의 비밀 계획 스프라이트 시트-6|1086×1448, 4×3|
|손 비비며 웃는 도둑 4프레임 루프-5|2172×724, 4×1|
|도둑의 6프레임 잠입 보행 루프-4|2172×724, 6×1|
|주방을 살피는 도둑 3포즈 스프라이트-3|2172×724, 3×1|

위에서 아래, 왼쪽에서 오른쪽 순서로 연결했다. 계획 시트는 정사각형 셀이 아니므로 X 경계 0/272/543/814/1086, Y 경계 0/483/965/1448(아래부터)로 분할한다. 모든 프레임 PPU100, Point, 압축 없음, Mipmap Off다. 피벗은 실제 발 바닥과 몸 중심에 맞췄다. 걷기는 프레임별 움직이는 발끝 대신 모자/몸 중심을 기준으로 X를 고정해 이동 흔들림을 줄였다. 시트별 고정 높이 기준(계획452, 웃음672, 걷기672, 살피기671px)으로 균일 스케일을 사용한다. 걷기는 웃음과 같은 기준을 써서 웅크린 자세가 키 확대로 상쇄되지 않는다.

주방 배경은 기존 Kitchen 배경의 월드 폭/중심을 재사용하고, 화면을 덮도록 카메라를 배경 안으로 제한한다. 발 높이는 기존 플레이어 발 높이이며 새 문/소품은 없다. 소등 배경에 추가 어둠 오버레이 없이 도둑에만 약한 푸른 틴트를 적용한다.

### Inspector 조절/남은 음원 슬롯

`Assets/Resources/Stage3EndingSettings.asset`에서 다음을 조절한다. 모든 이미지 참조와 분할은 연결 완료되어 수동 연결이 필요 없다.

- `thiefBeats`: 세 대사 및 프레임 범위(1–4/5–8/9–12), 최소 읽기/대사 후 시간.
- `thiefPoseSeconds`, `laughFrameSeconds`, `lookSeconds`: 프레임/방향 유지 시간(초).
- `thiefTransitionSeconds`, `blackoutSeconds`, `alleyLaughSeconds`, `kitchenLaughSeconds`: 전환/웃음 시간(초).
- `thiefHeightRatio`, `alleyActorScreenHeight`, `alleyFootViewportY`, `kitchenDestinationViewportX`, `thiefNightTint`: 크기·위치·색.
- `walkHeightsPerSecond`, `walkStrideHeights`: 초당 캐릭터 높이 단위 이동 거리와 6프레임 한 주기의 이동 거리. 실제 이동 거리에 연동하여 발걸음 속도를 맞춘다.
- `blackSilenceSeconds`, `commotionSeconds`, `lastSilenceSeconds`: 암전 정적/소동/마무리 정적 시간(초).
- `noises`: 소동 시작 기준 시간(초), AudioClip, 음량. 기존 `24-tray-place.wav`와 `25-food-deposit.wav`를 덜컹/우당탕에 연결했다.
- **선택 연결 필요**: `laughSound`(작은 웃음), `noises[1].clip`(쨍그랑). 적절한 웃음/유리 음원이 프로젝트에 없어 비워 두었다. 누락돼도 정상 완료되며 현재는 덜컹/물체 소동만 들린다.

추가 변경 파일은 `Stage3Ending.cs`, 새 `Stage3Ending.Thief.cs`, `Stage3EndingSettings.cs`, `Stage3EndingSetup.cs`, 설정 asset, 여섯 이미지 meta, `Stage3EndingTests.cs`, 본 문서 및 BackendA 연결 문서다.

### 추가 장면 검증 결과

Unity 6000.0.65f1 별도 복제 프로젝트에서 5/5 통과: 전체 엔딩/단일 완료, 도둑 시트 픽셀 설정/발 정렬, 골목 중 스킵, 잠입 중 스킵, 암전 효과음 중 스킵. 실제 배달 한 건 정산에서 시작하며 Time.timeScale=0 상태에서도 진행하고, 추가 장면 중 결과 이벤트가 발생하지 않으며 마지막 정적 이후 결과/4번 해금이 한 번 처리됨을 확인했다. 스킵 후 임시 캐릭터 제거와 카메라/플레이어 복원도 확인했다. 원래 열려 있던 에디터의 편집 씬은 건드리지 않았다.

[테스트 XML](Stage3ThiefEndingValidation/Tests.xml), [골목 대사](Stage3ThiefEndingValidation/ThiefAlley7.png), [잠입](Stage3ThiefEndingValidation/ThiefSneak.png), [주변 확인](Stage3ThiefEndingValidation/ThiefLook_00.png), [완전 암전](Stage3ThiefEndingValidation/ThiefBlackout.png), [최종 결과](Stage3ThiefEndingValidation/Result.png). 1280×720 렌더링에서 배경 비율, 말풍선 꼬리, 발 위치와 자세 연결을 확인했다.

직접 확인하지 못한 항목: 실제 키보드 Space 수동 입력(테스트는 같은 Skip 함수를 호출), 스피커로 들은 효과음/음악 음량, 16:9 이외 화면 비율. 웃음/유리 음원은 위 선택 슬롯 연결 전에는 재생되지 않는다.
