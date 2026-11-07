# Delivery_Cutscene_Assets_v1 적용

브랜치 Deliver. 기존 미커밋 v4/v4.1/v4.2 작업과 원본 PNG/.meta를 보존했다. 커밋·푸시·병합·스테이징하지 않았다. 시작 사본은 `Library/CutsceneV1/Before`.

- `asset_manifest.json`의 정수 Rect로 4개 PNG를 임포트했다. 문은 기본 0→1→2→보조 3→기본 3, 닫힘은 역순이다. 왼쪽 경첩 위·아래를 같은 점에 등록하고 원본 비율을 유지한다. 새 문 원화가 위아래로 커지는 전환을 포함하므로 현관 구도에 5% 여유를 두었다. 배경은 여전히 전체 화면을 채우며 손은 원래 출력 크기를 유지한다.
- 배경에 그려진 옛 종은 기존 벽 질감으로 정리하고 새 기본/눌림 종을 같은 자리에 연결했다. 새 손 2번 접촉 시 눌림 그림과 소리를 같은 프레임에 한 번 실행한다. 손을 뗄 때 기본 그림으로 복원한 뒤 문을 연다. 패키지와 프로젝트에 벨 음원이 없어 짧은 `BrassBell.wav`를 추가했다.
- NPC는 기존 v4 닫기 시트를 사용한다. 문 안쪽 잡기 4번 뒤 문을 닫고 손·몸을 문 뒤에서 가린다. 오배달의 angry 분기를 유지하고 완전히 닫힌 뒤에만 횡스크롤로 복귀한다. 복제 손이나 NPC 팔/몸 변형은 사용하지 않는다. NPC 전체 위치를 경첩 쪽으로 조금 맞췄다.
- 노크·직접 전달·문 앞 내려놓기의 스프라이트 배열과 기존 판정·호출·소비·정산·시간 경로는 유지했다. 다른 맵에 새 튜토리얼 팩을 적용하지 않는다.

저장: `Assets/Scenes/Tutorial_delivery.unity`, `Assets/Prefabs/Tutorial/Delivery/TutorialFirstPersonPresentation.prefab`, `Assets/Sprites/Tutorial/Delivery/CutsceneV1/CutscenePack.asset`, `TutorialCutsceneMotion.asset`.
재연결 메뉴: `CookAndRun > Delivery > Connect Cutscene Assets v1` (`DeliveryCutsceneSetup.Build`). 이전 설치 메뉴를 재실행하지 않는다.

검증: `Result-Retry.xml` **2/2 통과**. 저장 참조 검사 1개와 실제 저장 씬의 **벨 → 문 열림 → 직접 전달 → 화난 닫기 → 횡스크롤 복귀** Play 검사 1개다. 벨 접촉/눌림/실제 AudioSource 재생, 5개 문 순서/고정 경첩/상하 경계, 봉투 1회 소비/완료 이벤트 1회, angry 유지/문 완전 닫힘 후 이동 복구를 확인했다. 첫 검사는 기존 버튼 배열에서 노크를 벨로 잘못 선택한 검사 코드 오류로 실패했으며 수정 후 결과와 구분해 보존했다.

요청대로 영상/연속 프레임/오디오 녹음은 생성하지 않았다. 내부 배치 확인용 정지 화면 3개만 `Library/CutsceneV1`에 두고 새 종·접촉·문/NPC 가림을 시각 확인했다. 네이티브 수동 조작 검증이나 전체 회귀 검사를 수행했다고 표현하지 않는다. 성공 calm 분기는 기존 코드를 재사용했으며 이번 한 번의 Play에서는 오배달 angry 경로를 확인했다.

남은 제한: 제공 원화 5단계의 문 전환감은 남는다. 새 팩에 NPC나 음원은 없으므로 기존 NPC와 추가 벨 음원을 사용한다. 필수 수동 Inspector 연결은 없다.
