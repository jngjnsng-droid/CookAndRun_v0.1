<!-- CUTSCENE_V1_BEGIN -->
## 2026-11-06 · 최신: Delivery_Cutscene_Assets_v1 적용

이 항목이 최신이며 아래 v4.2는 이전 문/벨 연결이다. 브랜치 Deliver, 기존 미커밋 변경 보존. 커밋·푸시·병합·스테이징하지 않았다. 시작 사본은 `Library/CutsceneV1/Before`.

manifest의 문 0→1→2→보조3→기본3과 역순 닫힘, 새 벨 손/기본·눌림 종을 실제 튜토리얼에 연결했다. 접촉 때 눌림과 벨 소리가 같은 프레임에 한 번 실행된다. 옛 배경 종은 벽 질감으로 정리했다. 벨 음원이 없어 `BrassBell.wav`를 추가했다. 문은 고정된 왼쪽 경첩/바깥 개방이며 상하 여유를 위해 현관 구도에 5% 여유를 줬다. 기존 v4 손 출력 크기는 유지한다.

NPC는 기존 v4의 안쪽 잡기/닫기 시트로, 손·몸 변형/복제 없이 문 뒤에서 가린다. angry 유지와 완전 닫힘 뒤 횡스크롤 복귀를 연결했다. 노크·직접 전달·내려놓기 v4 포즈와 Controller/Core의 판정·호출·소비·정산·시간 규칙은 유지했다.

저장: `Tutorial_delivery.unity`, `TutorialFirstPersonPresentation.prefab`, 새 `CutsceneV1/CutscenePack.asset`과 `TutorialCutsceneMotion.asset`. 수동 Inspector 연결은 없다. 재설정은 `DeliveryCutsceneSetup.Build` / `Connect Cutscene Assets v1` 메뉴다.

검증은 **2/2 통과**(`Documentation/CutsceneV1/Result-Retry.xml`). 저장 참조와 실제 씬의 벨→문 열림→직접 전달→오배달 angry 닫힘→횡스크롤을 확인했다. 접촉/눌림/AudioSource 재생, 문 5포즈/경첩/상하 경계, 봉투·완료 1회, 이동 입력 복구를 검사했다. 최초 실패는 검사 코드가 기존 노크 버튼을 벨로 잘못 선택한 오류이며 수정 후 결과와 구분했다. 영상 녹화/연속 캡처/오디오 녹음은 생략했다. 내부 정지 화면 3개만 Library에 있다.

남은 제한: 5포즈 원화의 전환감은 남는다. 이번 Play는 angry 경로이며 calm은 기존 분기를 재사용하고 추가 재생하지 않았다. 전체 회귀/네이티브 수동 조작은 미실행이다. 자세한 기록은 [컷신 v1 적용 기록](CutsceneV1/README.md).

다음 확인은 저장 씬 Play → 현관 F → 2 벨 → 1 직접 전달 → 봉투 선택/확정이다. 기본 주문은 문 앞 요청이므로 직접 전달은 angry 반응이 정상이다.
<!-- CUTSCENE_V1_END -->

