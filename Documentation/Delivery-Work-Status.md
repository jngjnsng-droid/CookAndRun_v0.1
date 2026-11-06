<!-- DELIVERY_CLEANUP_BEGIN -->
## 2026-11-06 · 최신 작업: 튜토리얼 배달 미사용 참조 정리

브랜치 Deliver, 기존 미커밋 변경 보존. GUID·문자열 로딩·에디터 도구·테스트 및 전체 씬/프리팹 18개를 조사했다. 확정 미사용인 `FirstPerson/Completed/SpeechBodyWithoutFixedTail.asset`과 대응 `.meta`만 삭제했다. 코드·음원에는 안전 삭제를 확정할 항목이 없어 유지했다. 이전 버전 에셋도 저장/예비 경로/연결 도구의 참조가 있어 폴더째 지우지 않았다.

정리 전후 씬·프리팹 의존성 동일, 컴파일 성공, 누락 스크립트 0개, 배달 관련 누락 ObjectReference 0개다. 범위 밖 기존 Renderer2D/씬 템플릿 설정의 누락 후보 7개는 남겼다. 삭제 2개 이외 시작 Assets/Packages/ProjectSettings 파일 해시는 모두 동일하다. 기존 씬·프리팹/게임 규칙·미커밋 구현은 변경하지 않았다. 감사 도구와 [정리 상세 기록](DeliveryCleanup/README.md)을 추가했다.

실제 저장 씬의 기존 자동 Play 검사 **2/2 통과**: 벨 → 문 열림 → 직접 전달 → 오배달 angry/문 닫힘 → 횡스크롤 복귀, 중복 소비·완료 방지와 이동 복구. 영상 녹화 없음. 수동 F 입력, 정상 반응·노크·문 앞 배달 추가 재생/전체 회귀는 이번 미실행이다. 커밋·푸시·병합·스테이징 없음.

다음 확인: Tutorial_delivery Play → 현관 F → 2 벨 → 1 직접 전달 → 봉투 확정. 추가 정리는 예전 Setup/예비 경로 폐기 범위 결정부터 시작해야 한다. 시작 상태/삭제 사본은 `Library/DeliveryCleanup`에 있다.
<!-- DELIVERY_CLEANUP_END -->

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


<!-- V42_BEGIN -->
## 2026-11-06 · 10:10 녹화 기준 원본 포즈 복구 · 저장/검증 완료

**이 항목이 최신이다. 아래 v4/v4.1 기록은 이전 상태다.**

브랜치 `Deliver`, HEAD `3b993c2`. 기존 v4/v4.1 미커밋 변경을 보존했다. 커밋·푸시·병합·스테이징하지 않는다. 시작 사본은 `Library/AnimationV42/Before`, 상태는 `BeforeStatus.txt`에 있다.

직접 전달의 원인은 `DeliveryRegisteredArms.Warp`의 소매 끌어당기기였다. 최신 튜토리얼 프로필은 `preservePosePixels`를 켜고 팔 메시 변형을 사용하지 않는다. 원본 양팔 셀을 고정 균일 배율 1.25로 한 번 표시하며 접점으로 셀 전체를 이동한다. 소매 노출은 포즈/회수 시점으로 수정했다. 우선 검증 `DirectValidated.xml` 1/1 및 정상 속도 MP4를 저장했다.

직접 전달 확인 후 노크/내려놓기도 원본 셀 비율과 연속 시간축으로 연결했다. 문은 바깥쪽 68도 투영이다. NPC 팔/몸 변형을 끄고 원본 NPC를 문 뒤에서 가린다. 주문/호출/소비/정산/시간 코드는 바꾸지 않았다.

현재 저장: `Tutorial_delivery.unity`, `TutorialFirstPersonPresentation.prefab`, 새 `AnimationV42/TutorialMotionV42.asset`. 설치는 `DeliveryV42Setup.Build`. 원본 PNG와 이전 프로필은 보존한다. [변경/영상 기록](AnimationV42/README.md).

관련 첫 13개 중 11개 통과/2개 실패 후, 첫 포즈가 같은 프레임에 건너뛰던 시간축과 내려놓기에 전달 배율을 기대하던 검사를 수정했다. **최신 관련 21/21 통과**(`Focused-Retry.xml` 14개 + `Integration.xml` 7개). 원본 비율/소매/소비 단일성/취소/재진입/중단/정상·오배달/바깥 문·NPC 가림/문 앞 접지/폰트·화면비/주방→튜토리얼 재시도→STAGE1을 확인했다. 이전 v4.1의 155/155를 최신 결과로 대신하지 않는다. 이번에 전체 156개를 다시 실행한 것은 아니다.

최종 실제 Play MP4 3편은 [영상 모음](AnimationV42/Preview.html)에 있다. 832×456/30fps, 게임 오디오 포함, 합계 749프레임. 정상 직접 전달 고화질 MP4는 1배속 재생·디코드 후 134개 연속 샘플/주요 전환도 확인했다. 원시 자료는 `AnimationV42/Final`, 재생 검토는 `EncodedHighFrames`다. 자동 입력을 사용하는 실제 씬 Play이며 네이티브 수동 촬영으로 표현하지 않는다. 정상 직접 전달 검사만 런타임 복제 주문 요청을 Hand로 설정하며 저장 기본 주문은 문 앞 요청이다.

이전 문서/영상 HTML의 새 한국어 구간이 PowerShell→Python 파이프에서 `?`로 저장된 문제를 발견해 UTF-8 패치로 복구했다. 원본 문서 사본을 보존했다. 기존 에셋 7개 SHA 일치, 기존 .meta 변경/중복 GUID 0개, Controller/이전 프로필 보존, `git diff --check` 통과. 이전 검증 자료 811개 중 바뀐 65개를 복원했으며 해시 불일치 0개/TimeManager 시작값 일치다.

남은 제한: 컴퓨터 조작 스킬이 Node runtime을 찾지 못해 네이티브 수동 검토는 미실행이다. 배치 에디터는 정상 종료했고 새 GUI Play를 남기지 않았다. 원본 8포즈의 윤곽/원근 크기 변화와 별도·NPC 내장 봉투 원화 차이는 남으며 팔 늘이기로 숨기지 않는다. 노크 2→3/4→5의 더 촘촘한 변화에는 원래 그림체의 중간 포즈가 필요하다. 장시간 사람 플레이/독립 빌드는 미실행이다.

재개 첫 작업은 저장 씬의 수동 플레이로 영상과 비교하는 것이다. 씬은 `Tutorial_delivery`, F → 1 노크 → 1 직접 전달 → 봉투 확정. 호출 없이 3은 문 앞 배달이다. 기본 주문에서 직접 전달은 요청 위반이므로 angry가 정상이다. 코드·씬·프리팹·프로필은 저장 완료이며 필수 수동 Inspector 연결은 없다.
<!-- V42_END -->


# 배달 시스템 작업 상태

## 2026-11-05 최신 · 실제 v4 보완 팩 연결 완료

이 항목이 현재 저장된 구현이다. 아래 v3/Closeup 및 Deliver2 기록은 이전 상태이며, v4에서 NPC의 뒷걸음 퇴장은 **직접 손잡이를 잡아 닫기**로 교체했다.

시작 브랜치 `Deliver`, HEAD `3b993c2`, 작업 트리 깨끗함을 확인했다. 앞선 작업은 사용자가 이미 커밋한 실제 코드/씬/프리팹과 대조했다. 이번 작업은 미커밋 수정/새 파일 상태로 보존하며 커밋·푸시·병합·스테이징하지 않았다. 기존 사용자 작업과 원본 에셋은 되돌리거나 삭제하지 않았다.

### 완료한 기능과 저장 파일

- `Delivery_Animation_Assets_v4_review`의 README/manifest, 실제 PNG 7개와 References 3개를 확인했다. PNG 7개를 `Assets/Sprites/Tutorial/Delivery/AnimationPackV4/`에 원본 SHA256 그대로 임포트하고 정확한 전체 셀 Rect/Point/압축 없음/투명도/피벗을 저장했다. 원본과 기존 GUID/.meta는 보존했다. References/Review를 배경이나 완료 증거로 쓰지 않았다.
- 기존 v3 현관을 넓혀 문틀 전체·주변 벽·문턱·포장돌 바닥이 보이게 했다. 원래 월드 집/문/F 반경과 안내를 유지했다. 배경/문/수령 NPC는 기존 v3 원본을 재사용한다. NPC는 발을 바닥에 둔 전신 구도이며 얼굴이 읽히는 크기를 유지한다.
- v4 짧은 빨간 반팔의 1인칭 노크/직접 전달/내려놓기를 연결했다. 양팔 셀은 한 번만 표시하고 소매의 실제 불투명 단면도 현관 화면 아래로 이어지는지 검사했다. 노크 3/5 접점, NPC 수령 3→4의 단일 봉투 전환, 빈손 회수를 연결했다.
- 문 앞 배달은 별도 내려놓기다. 같은 시선 리그로 14도 내려다보기, 손등/봉투 윗면 포즈, 높이·깊이 이동을 함께 처리한다. 팔 3 접지 → 접촉 유지/힘 풀기 → 5 손 놓기 → 6/7 회수 → 시선 복귀다. 봉투는 고정 지면 부모와 접촉 그림자를 사용하며 문짝 폭 오른쪽의 안전한 접지점에 남는다. 이동 화면에도 월드 봉투를 표시한다. NPC를 등장시키지 않는다.
- 봉투 선택 중 idle 호흡/깜빡임을 재생하고 발/전신 배율을 고정한다. 수령/반응/닫기에는 idle이 끼어들지 않는다. 캡처/레이아웃 갱신이 같은 프레임에 반복돼도 idle 시간은 한 번만 진행한다.
- 직접 수령 뒤 실제 성공은 calm, 실패/감액은 angry 닫기 시트를 사용한다. 한쪽 팔에 안기 → 문 보기 → 손 뻗기 → 4 잡기 후에만 문을 움직인다. 원본 시트의 잡는 손 부분은 같은 텍스처의 별도 Sprite로 손잡이에 붙이고 몸/팔은 문 뒤에 가린다. 충분히 가려진 뒤 NPC/손을 정리하며, 문 0번 닫힘 완료 후에만 같은 씬의 횡스크롤로 복귀한다. 화난 반응부터 가려질 때까지 화난 분기를 유지하고 월드 NPC는 남기지 않는다.
- 공통 `DeliveryFirstPersonPresentation` + 장면별 `DeliveryFirstPersonMotionPack`으로 구성했다. 문/손잡이/발/접점/시선/바닥/월드 오프셋은 별도 프로필로 조정할 수 있다. STAGE1/다른 집에 튜토리얼 프로필을 강제 적용하지 않았다. Controller 변경은 저장 결과의 월드 봉투 표시 복원 한 줄이며 판정·호출 기록·revision·소비·정산·A 완료 통지와 시간/주방 복귀 계약은 유지했다.

주요 새 코드: `DeliveryFirstPersonAnimationV4.cs`, `DeliveryFirstPersonMotionPack.cs`, `DeliveryPorchFloor.cs`, `DeliveryContactShadow.cs`, `DeliveryPixelUI.shader`, `DeliveryMotionV4Setup.cs`, `DeliveryMotionV4Tests.cs`. 기존 표시의 분기와 완료 검사를 수정했고 `Documentation/BackendA-Integration.md`에 표시 연결 계약을 덧붙였다.

실제 저장 씬은 `Assets/Scenes/Tutorial_delivery.unity`, 프리팹은 `Assets/Prefabs/Tutorial/Delivery/TutorialFirstPersonPresentation.prefab`과 `TutorialGroundDelivery.prefab`이다. 프로필은 `Assets/Sprites/Tutorial/Delivery/AnimationPackV4/TutorialMotion.asset`. 수동 Inspector 연결은 남기지 않았다. 다시 연결할 때는 `DeliveryMotionV4Setup.Build` / `CookAndRun > Delivery > Connect Supplemental v4`를 사용한다. 예전 v3/Closeup 설치 메뉴를 재실행하지 않는다.

### 실제 검증과 자료

- 전체 자동 검사 **152/152 통과**. 마지막 안전 접지점/이동 화면 캡처 보완 후 관련 **12/12 재실행 통과**. 마지막 변경 후 전체를 다시 실행한 것은 아니며 두 XML을 각각 보존한다. 현재 테스트별 최신 결과 152개에 미해결 실패는 없다.
- 실제 저장 씬을 Play하여 노크/개폐/직접 전달/문 앞 배달/idle/calm·angry 닫기/소비 단일성/중단·재개/복귀를 검증했다. 1280×720, 1280×900, 720×1280의 팔/말풍선/접지도 확인했다. 봉투 이관/투영 및 손잡이 추적 오차, 접지→손 놓기 순서, 문 닫힘 전 화면 유지와 복귀 후 NPC 부재를 검사했다. 실제 조리→튜토리얼 재시도→STAGE1 및 기존 주방/가방/영수증/시간/정산 회귀도 통과했다.
- [재생 모음](AnimationPackV4/Preview.html)에 실제 Play 렌더링 **APNG 5개, 합계 440프레임**을 제공한다: 정상 전달 110, 오배달 110, 문 앞 85, idle 85(각 20fps), 노크 50(25fps). 직접/문 앞 영상에는 마지막 횡스크롤 복귀 프레임도 포함한다. PNG/AI 참고 시안을 재생 영상으로 둔갑시키지 않았다. 상세 증거와 검사 XML/타임라인은 [v4 검증 기록](AnimationPackV4/README.md)을 따른다.
- 초기 설치/CanvasRenderer/씬 로딩 대기/캡처 중 idle 중복 진행 오류를 수정했고 실패 로그도 보존했다. 최종 설치는 원래 프로젝트에서 직접 수행했다. 열린 에디터 때문에 시도한 `Library/AnimationPackV4/UnityProject` 초기 사본은 완료 검증으로 쓰지 않는다.
- 시작 상태와 이전 코드/캡처 사본, 이번 원시 재생 프레임은 `Library/AnimationPackV4`에 보관했다. 이전 검증 자료 703개 중 검사로 바뀐 102개와 TimeManager를 시작 사본으로 복원했고 해시 불일치는 0개다. 새 출력 3개도 별도 보존했다. `AnimationPackV4/RestorationAudit.json`에 기록했다. 기존 .meta 변경과 GUID 중복은 0개이며 `git diff --check`를 통과했다. 배치 에디터는 종료됐고 필수 수동 연결/미저장 편집 상태는 남기지 않았다.

### 남은 제한과 다음 확인

컴퓨터 조작 도구가 native pipe/Node runtime에 연결되지 않아 **물리 F/클릭의 네이티브 Game View 수동 검증은 하지 못했다.** Input System F/Esc/숫자키 및 저장 UI Pointer 검사는 통과했지만 이를 수동 조작 통과로 표현하지 않는다. 장시간 사람 플레이와 독립 실행 파일 빌드도 미실행이다. 새 팩에 벨 전용 손/음원이 없어 기존 포인팅 손을 재사용하며 무음이다.

기존 별도 봉투 `Process/delivery_envelope.png`와 v3 `NPC/npc_receive_turn_walk_16.png` 4~7번의 내장 봉투는 원화 실루엣/표면 원근이 완전히 같지 않다. 수령 3→4의 접점·크기·단일 표시를 맞췄으나 원화를 재생성하지 않았다. 완전히 동일한 그림 전환이 필요하면 별도 봉투를 NPC 4번 기준으로 정합 보완해야 한다. 필수 연결이나 미해결 코드/검사 오류는 남지 않았다.

다음 확인: `Tutorial_delivery` Play → 원래 집 문 앞 F → 1 노크 또는 2 벨 → 1 직접 전달 → 봉투 선택/확정 → 수령·회수·반응·잡기·닫힘·이동 복귀. 호출 없이 3이면 시선/접지/손 놓기/복귀와 남은 봉투를 확인한다. 저장 기본 연습 주문은 문 앞 요청이므로 직접 전달의 요청 위반 반응이 정상이다. 재개 시에는 이 문서와 v4 검증 기록/현재 미커밋 변경을 먼저 읽고, 이미 저장된 연결을 재구축하기보다 실제 물리 입력/미세한 외형을 검토한다.

## 2026-11-04 최신 · Deliver2 재통합과 카페24 글꼴

최신 `origin/Deliver2 = 8d6632b`를 fetch하고, 이전 `89a7de6` 이후 변경 19개를 기존 Deliver 미커밋 작업에 결합했다. 이전 수정/미추적 파일을 보존했고 커밋·푸시·스테이징은 하지 않았다. HEAD는 `c83c00a`다. 사용자 지시대로 커밋·푸시를 제외한 통상 수정/저장/검증은 별도 확인 없이 진행한다.

- 실제 새 폰트는 `Assets/Resources/Fonts/Cafe24Ssurround-v2.0.ttf`다. 출처/라이선스와 기존 폰트를 모두 보존했다. NPC 반응/말풍선 및 관련 배달/주문/HUD/주방/포장 텍스트가 공용 폰트를 사용하며 화면 종료 때 공유 폰트를 파괴하지 않는다.
- `DeliveryGameFontSetup.Build`를 Unity에서 실행해 **7개 씬/프리팹/스타일 에셋의 Text 참조 348개를 실제 저장**했다. 튜토리얼 1인칭 씬/프리팹은 글꼴 항목만 변경했고, 다른 배달 저장본은 글꼴과 기존 클래스 기본값 직렬화만 바뀌었다. 수동 Inspector 연결은 남기지 않았다.
- 새 주문서 카드/조회 탭, 첫 주문 안내, 버튼 프레임, 슬롯 층수 표시 제거와 확인 목록 글꼴 높이 여유를 반영했다. 현관/NPC 상호작용·기존 그림·팔/봉투/퇴장/닫힘과 판정/소비/정산은 유지했다. NPC 대사의 `…`는 표시에서만 `...`로 바꾸며 원본 대사/요청 데이터는 보존한다.
- 컴파일/글꼴/씬 저장 및 Play 검증을 완료했다. 전체 **146개 중 144개 통과** 후, 옛 폰트 폴더 기대값과 새 Play 검사의 도메인 재로드 참조를 수정한 관련 **4개가 재실행 통과**했다. **테스트별 최신 146/146 통과, 미해결 실패 0개**다. 한 번의 전체 실행이 모두 통과했다는 뜻은 아니며 전체/재실행 XML은 각각 보존한다. 저장된 참조/한글 글리프/1인칭 반응/3개 비율/전체 문자 표시/종료 후 닫힘·이동 복귀와 공용 폰트 생존을 확인했다. 실제 새 글꼴의 화면 7개와 자세한 결과는 [추가 통합 기록](Deliver2FontIntegration/README.md)에 있다.

현재 추가 작업의 사본/이전 캡처는 `Library/Deliver2FontIntegration`에 보존했다. 기존 검증 자료 375개를 백업했고, 검사로 변경된 47개와 새 원본 164개를 따로 보존한 뒤 이전 캡처/TimeManager를 복원했다(이전 자료 해시 불일치 0개). 폰트/직렬화 비교, 원본 그림/데이터/배달 Core 및 글자 스타일 외 연출 코드 보존, 원격 TTF 동일성, GUID 중복 0개, `git diff --check`를 확인했다. 배치 Unity 에디터는 종료됐고 필수 수동 연결/미저장 씬은 없다. 현재 변경은 모두 미커밋이다.

추가 통합의 미해결 검사 실패는 없다. 아래 첫 통합의 142개 결과를 이번 변경의 통과로 대체하지 않는다. 네이티브 키 입력 수동 검토/장시간 사람 플레이/독립 빌드는 이번에는 수행하지 않았다. 다음 추가 작업 시 현재 미커밋 변경과 이 기록을 먼저 확인한다. 재확인은 저장된 `Tutorial_delivery`의 F → 호출 → 직접 전달 → 새 글꼴 반응 → 퇴장/닫힘/이동 복귀와, 기존 MainPlay → 주방/조립/포장 → 튜토리얼/본편의 새 주문서 UI를 사용한다. 폰트 재설치/저장 함수는 `DeliveryGameFontSetup.Build`이며 기존 배달 화면 설치 함수를 다시 실행할 필요는 없다.

## 2026-11-04 최신 · Deliver2 변경 선택 통합

`Deliver`의 시작 기준은 `c83c00a`이며 작업 트리는 깨끗했다. 원격을 fetch해 최신 `origin/Deliver2 = 89a7de6`을 확인하고 작업 트리에 선택 통합했다. 커밋·푸시·병합 커밋과 스테이징은 하지 않았다. 사용자 지시에 따라 통상적인 수정/저장/검증은 별도 확인 없이 진행하며, 커밋·푸시는 하지 않는다.

- 반영: 버거 조립 슬롯/초안과 패티 예약, 조립 오버레이/주방 복귀, 튀김 상태의 씬 왕복 유지, 포장 음식 상세, 공통 로딩/씬 전환, 한글 가독성·봉투 이름/상세 고정·실제 정산 표시. 새 리소스/프리팹/씬/폰트 라이선스와 관련 테스트도 결합했다.
- 보존: 현재 튜토리얼 현관 F 진입/입력 잠금/호출 기록/봉투 선택/판정/소비/수령·팔 회수·NPC 퇴장·문 닫힘·이동 복귀. 튜토리얼 씬/전용 프리팹/에셋/1인칭 연출 코드는 기준 Deliver와 동일하다. STAGE1의 거리/현관 탐색/완료 현관/전달 타이밍도 Deliver 규칙을 유지한다.
- `InteractionTarget`과 `SettlementSummary`는 새 UI용 읽기 전용 정보다. 두 Controller의 기존 F 기준점인 현관을 사용한다. STAGE1 결과 상세의 예전 중복 표시 리스너만 정리했으며 판정·소비·정산 호출은 바꾸지 않았다.
- 제외: Deliver2의 NPC 중심 F 반경, 완료 현관 메뉴 차단, 월드 봉투 크기/위치/전달 대상 및 대기 시간 변경과 개인 `.vscode` 설정. 최신 공통 UI가 튜토리얼의 1인칭 메뉴/HUD 구도를 덮지 않도록 현재 분기를 유지했다.
- 컴파일 오류 없음, 중복 에셋 GUID 0개, `git diff --check` 통과. [보존 자동 비교](Deliver2Integration/PreservationAudit.json)는 배달 Core/1인칭 파일 보존과 두 Controller 로직 보존을 확인했다. 전체 142개 실행에서 141개 통과 후, 노크 뒤 메뉴 유지 동작을 전제로 재진입 검사를 정리한 1개가 재실행 통과했다. **테스트별 최신 142/142 통과, 미해결 실패 0개**이며 한 번의 전체 실행이 모두 통과했다는 뜻은 아니다. 원본 전체/재실행 XML은 각각 보존한다.

상세 범위·기준 커밋·실제 화면·검증 자료: [선택 통합 기록](Deliver2Integration/README.md). 충돌 전 소스와 기존 캡처는 `Library/Deliver2Integration`에 보존했다. 테스트가 변경한 기존 캡처 46개 및 TimeManager는 시작 상태로 복원했고, 새 결과와 대표 Play 화면 5개를 따로 보존했다. 필수 수동 Inspector 연결이나 미저장 편집 상태는 남기지 않았다. 배치 Unity 검사는 종료됐고 숨은 Unity 서비스 프로세스만 남아 있다.

확인은 기존 MainPlay → Kitchen → 조립/포장 → Tutorial_delivery 흐름과 저장된 튜토리얼 씬의 현관 F → 노크/벨 → 직접 전달 → 봉투 선택/확정 → 수령/회수/퇴장/닫힘/이동 복귀를 사용한다. 이번 선택 통합의 남은 미해결 테스트 실패는 없다. 독립 실행 파일 빌드나 네이티브 키 입력 검토는 이번 통합에서 수행하지 않았다. 아래 이전 기록의 직접 입력 검토 제한은 이 자동 검사로 통과 처리하지 않는다. 다음 추가 작업은 현재 미커밋 변경과 이 검증 기록을 먼저 확인하고 진행한다.

## 2026-11-04 최신 · 근접 구도와 짧고 귀여운 팔 V3

**이 항목이 최신 상태다. 아래 V2 완료 기록보다 최신 씬/프리팹 및 [Closeup 검증 기록](DeliveryValidation/Closeup/README.md)을 우선한다.**

- 브랜치 `Deliver`. 작업 시작 시부터 있던 수정/미추적 파일을 보존했다. 커밋·푸시·병합하지 않았다. 현재 수정은 미커밋 상태이며 새 에셋/코드도 미추적 상태로 남겨 두었다.
- 실제 저장: `Assets/Scenes/Tutorial_delivery.unity`, `Assets/Prefabs/Tutorial/Delivery/TutorialFirstPersonPresentation.prefab`. 새 팔과 말풍선 참조, 좌/우 팔 Image, 현관 뷰포트 마스크를 씬/프리팹에 저장했다. 사용자의 수동 Inspector 연결을 남기지 않았다.
- `DeliveryCloseupSetup.cs`를 추가했다. 원래 맵의 집/닫힌 문/위치/Collider/F 기준점은 유지하고 예전 월드 `TutorialEntrance` 문 덧그림 그룹만 끈다. NPC는 논리적으로 Available이어도 근접 화면 안에서만 표시하며 월드 Renderer/Collider는 숨긴다.
- `DeliveryFirstPersonPresentation.cs`: 얼굴/봉투/손의 상대 크기를 다시 맞추고, 짧고 둥근 두 손을 봉투 양쪽 접점에 맞춰 함께 움직이게 했다. 부모 이관 때 같은 봉투의 위치/크기/각도를 보존하며, NPC 수령 → 빈손 회수 → 반응 → 방향 전환/보행 → 완전히 문 닫힘 → 이동 화면 복귀를 유지했다. 주문 판정/소비/정산을 새로 호출하지 않는다.
- 새 파일 `FirstPerson/Closeup/player_short_cute_arms_v3.png`와 좌/우 Sprite `.asset`들: 실제 복장과 짧고 통통한 비율로 보완했다. 빨간 반팔/흰 줄은 위팔 쪽, 손목/손은 맨살이다. 모든 원본과 V2는 보존했다. 프롬프트/참조/도구와 최종 경로는 [제작 기록](DeliveryValidation/Closeup/AssetGeneration.md)에 있다.
- `speech_body_without_tail_v3.png`/`RoundedSpeechBody.asset`: 기존 말풍선 그림체를 유지하고 고정 꼬리를 제거한 별도 본체. 기존 추적 꼬리를 NPC 머리 오른쪽 기준점에 연결했다.
- `TutorialDeliveryView.cs`: 벨을 가리던 근접 메뉴를 내려 겹침을 없앴다. 확대 배경이 다른 비율에서 뷰포트 밖으로 넘쳐 팔 끝이 떠 보이던 문제는 배경/NPC와 팔을 같은 1280×720 경계로 클리핑해 수정했다. 실내 이미지의 타일 반복 경계도 제거했다.
- `DeliveryCompletionTests`, `DeliveryFirstPersonTests`, 기존 Artwork/Play 검사에서 새 표시 규칙과 좌/우 팔, 부모 이관 연속성, 동일 뷰포트, 월드 NPC 부재를 검사한다. 검증 캡처는 기존 자료를 덮지 않도록 `Closeup` 하위에 분리했다.

### 실제 검증과 자료

- `Closeup/Regression.xml`: 전체 **135/135 통과**. BackendA, 주방/조리/포장/가방/주문, STAGE1, 요청 위반/잘못된 음식, 소비/완료 이벤트 한 번, 취소/재진입/중단/재개/시간/씬 종료 및 UI 입력 경로를 포함한다.
- 마지막 마스크와 말풍선 에셋 저장 후 `Closeup/FinalPresentation.xml`: 관련 **8/8 통과**. 최신 씬을 실제 Play Mode로 렌더했고 1280×720, 1280×900, 720×1280의 팔/말풍선, 실제 닫힘 이후 복귀를 확인했다.
- 초기 `Focused.xml`의 1개 실패는 캡처 해상도 변경 전후의 서로 다른 월드 좌표를 비교하던 검사였다. 부모 이관 직전/직후 같은 프레임에서 모서리 오차를 측정하도록 수정한 후 위 검사들이 통과했다. 실패 원본도 보존한다.
- 실제 단계 캡처와 **106프레임/20fps APNG**는 `Documentation/DeliveryValidation/Closeup`에 있다. MP4가 아니다. 개별 프레임은 `Library/CloseupRenderedFrames`에 보존했다.

### 직접 에디터 검토의 중단과 남은 항목

저장한 튜토리얼 씬을 다시 열고 네이티브 Unity Game View에서 Play했다. 검토 시간을 줄이기 위해 **Play 중에만** Player X를 -7.01에서 0.16으로 옮겼다. 원래 맵의 집/닫힌 문과 월드 NPC 부재는 보였다. 그러나 이 직접 검토에서는 F 안내/진입을 확인하지 못했다. 키 입력 포커스/실제 상태를 조사하려던 중 **물리적 Esc로 Computer Use가 중단되어 이후 앱 입력을 하지 않았다.** 자동 Play 검사의 진입/클릭 통과를 이 직접 입력 검증의 통과로 쓰지 않는다. 직접 검토 실패 원인은 미확정이며 실제 Game View의 CanStartInteraction 조건과 입력 상태를 먼저 확인해야 한다.

마지막 관찰은 **Unity Editor Play 중**이었다. Esc 이후의 에디터 상태는 재관찰하지 않았다. 위 X 변경은 런타임 변경이므로 씬 파일에 저장하지 않았다. 구현 코드/에셋/씬/프리팹 연결은 모두 디스크에 저장되어 있다. 미저장 편집 씬 변경은 관찰되지 않았으나, 남아 있는 Play/일시정지 상태는 다음 작업 시작 시 확인한다. 독립 플레이어 빌드/장시간 사람 플레이는 미실행이고, 별도 음원 없이 무음이며 기존 CS0436 경고가 남아 있다.

### 다음 확인 순서와 재개 첫 작업

먼저 열려 있는 에디터의 Play/일시정지 상태를 확인하고 정상 편집 상태로 돌아온다. `Tutorial_delivery.unity`에서 실제 F 안내가 안 보였던 직접 검토를 재현해, Player/doorstep의 월드 위치와 activeInHierarchy, Controller/CanAct/CanStartInteraction, 창/영수증 상태, Game View 키 포커스를 확인한다. 원인이 밝혀지면 관련 자동 검사를 보완하고 실제 입력으로 검증한다.

이후 원래 집 문 근처 F → 1 노크 또는 2 벨 → 1 직접 전달 → 봉투 선택/재선택/최종 확인 → 짧은 팔 전달 → NPC 수령/회수/반응/퇴장 → 완전 닫힘 → 원래 이동 화면을 확인한다. 기본 주문은 문 앞 배달 요청이므로 직접 전달의 요청 위반은 정상이다. 호출 없이 3 문 앞에 두기는 별도로 확인한다. 새 구도 설치 함수는 `DeliveryCloseupSetup.Build`다. 과거 V1/V2 설치 함수를 실행해 최신 배치를 덮어쓰지 않는다.

## 2026-11-04 재개 완료 — 튜토리얼 전신 전달·실내 퇴장·닫힘·복귀

**아래 2026-11-03 중단 기록의 미완료 V2를 이어 수정·저장·검증했다. 최신 기준은 이 항목과 [V2 검증 기록](DeliveryValidation/FirstPersonV2/README.md)이다.**

- 브랜치는 `Deliver`다. 재개 시의 수정/미추적 파일을 유지했고 커밋·푸시·병합하지 않았다. 새 보완 참조와 UI는 `Tutorial_delivery.unity` 및 `Assets/Prefabs/Tutorial/Delivery/TutorialFirstPersonPresentation.prefab`에 실제 저장했다. 필수 수동 Inspector 연결은 남기지 않았다.
- 현관에서 중복 계단/출입구 문틀을 제외한 Sprite를 사용해 외벽 바닥과 연결했다. 문은 원본 종횡비를 보존하면서 동일 표시 높이·경첩 위치를 사용해 열린 프레임이 바닥 밑으로 내려오던 부분을 수정했다. 원본 벽/문 PNG와 기존 `.meta`는 보존했다.
- 준비된 전신 12포즈를 재사용하고 발 기준점/실내 개구부 마스크를 보정했다. 머리부터 허리·다리·발이 보이며 실내 바닥에 서 있는 실제 렌더를 확인했다. 상반신을 늘리거나 하단을 숨기는 방식으로 완료하지 않았다.
- 짧고 둥근 팔 보완본을 뷰포트 아래에 고정했다. 동일 봉투 하나가 플레이어 쪽에서 NPC 손 기준점으로 위치·배율을 보존해 이관되고, 빈손/팔을 화면 밖으로 회수한다. 수령 포즈에 봉투를 추가로 그리지 않아 이중 표시하지 않는다.
- 머리 기준점 오른쪽 위 말풍선과 추적 꼬리를 연결하고 프레임 테두리/긴 문장 및 3개 화면 비율을 확인했다. 레터박스에서는 팔도 현관 뷰포트 하단을 따른다.
- 팔 회수 → 실제 성공/위반 반응 → 측면/뒷모습 전환 → 실내 보행/문틀 뒤 가림 → 실제 닫힘 완료 → 같은 튜토리얼 횡스크롤 화면 복귀를 확인했다. 복귀 후 월드 NPC Renderer/Collider와 복사 표시를 정리한다. Kitchen 자동 강제 이동은 추가하지 않았다.
- `PresentDelivery`의 닫힘 확인 실패 시 잠금이 남을 수 있던 `yield break`를 실제 `CloseDoor` 복구 호출로 교체했다. 씬 종료 중 파괴된 고객 Transform 접근도 보호했다. 기존 TryDeliverAccepted/판정/소비/정산/시간 규칙은 바꾸지 않았다. 미호출 문 앞 배달에는 NPC 수령·퇴장을 추가하지 않았다.

### 실제 검증·자료

- 새 `Assets/Tests/BackendB/Editor/DeliveryCompletionTests.cs` 3개가 저장된 씬에서 단계 순서, 같은 봉투의 소유 이관, 발 접지, 실제 닫힘 후 복귀, 요청 거부, 중단/재개, 중복 소비/이벤트 방지, 화면 비율을 검증한다.
- 최신 전체 135개 실행은 134개 통과였다. 남은 기존 일시정지 검사의 캡처 배율 복원 기대값을 수정한 뒤 해당 1개 재실행이 통과했다. **테스트 이름별 최신 135/135 통과, 미해결 실패 0개**이며 원본 전체/재실행 XML을 각각 보존한다. V1의 과거 통과 기록을 V2 결과로 대신 쓰지 않았다.
- [단계별 캡처와 검증 상세](DeliveryValidation/FirstPersonV2/README.md), [107프레임 연속 APNG](DeliveryValidation/FirstPersonV2/DeliverySequence.apng), [최신 결과 집계](DeliveryValidation/FirstPersonV2/VerificationSummary.json).
- 전체 검사에는 BackendA, 주방·조리·포장·봉투 인계, STAGE1/타이머/정산/재도전 및 기존 키보드·마우스 라우팅 회귀가 포함된다. 테스트가 자동 갱신한 기존 캡처와 TimeManager는 재개 시작 상태로 복원했다.

### 다시 확인할 씬·조작

`Assets/Scenes/Tutorial_delivery.unity` → Play → 현관에서 F → 1 노크 또는 2 벨 → 1 직접 전달 → 봉투 선택·확정 → 수령·팔 회수·반응·실내 퇴장·문 닫힘·이동 화면 복귀. 별도로 호출 없이 3 문 앞에 두기를 확인한다. 기본 주문은 벨 금지·문 앞 배달 요청이므로 직접 전달의 요청 위반 반응이 정상이다. 성공 경로 검증용으로 기획 원본을 바꾸지 말 것. 실제 조리 봉투는 기존 MainPlay → Kitchen → Tutorial_delivery 동선을 사용한다.

### 남은 제한과 이후 작업

런타임 검증의 미해결 실패는 없다. 별도 음원은 없어 무음이며 효과음 연결 지점만 유지한다. 팔 생성본의 사용하지 않는 4번 타일은 필요 시 별도 재제작할 수 있지만 현재 흐름은 정상 전달 포즈의 하강을 사용한다. 수동 Game View/장시간 플레이, 독립 플레이어 빌드는 미실행이다. 연속 자료는 APNG이며 MP4 인코딩은 하지 않았다. 기존 CS0436 경고는 남아 있다.

다음 작업이 생기면 이 최신 항목과 Git 상태부터 확인한다. 실제 플레이 감각/독립 빌드 QA를 하거나 기획이 바뀐 경우에만 관련 작업을 이어간다. 옛 `DeliveryFirstPersonSetup.Build`는 상반신 연결을 다시 적용할 수 있으므로 실행하지 않는다. 현재 설치 함수는 `DeliveryFirstPersonCompletionSetup.Build`이고 이미 저장되어 있다. 중단 기록의 예전 오류를 미수정 상태로 오해하지 말 것.

## 2026-11-03 작업 중단 — 튜토리얼 1인칭 전신·팔·수령·퇴장 보완 V2

**사용자 요청으로 중단했다. V2는 구현 중이며 플레이 검증을 시작하지 않았다. 아래 과거의 완료/테스트 통과 기록을 현재 V2의 검증 결과로 해석하면 안 된다.**

### 브랜치·변경 보존·저장 상태

- 프로젝트: `C:/Users/김재우/Documents/GitHub/CookAndRun_v0.1`, 브랜치: **Deliver**, Unity: **6000.0.65f1**.
- 작업 시작부터 앞선 1인칭 구현의 수정/미추적 파일이 있었다. 이를 기반으로 이어 작업했으며 기존 변경을 되돌리거나 삭제하지 않았다. 커밋·푸시·병합하지 않았다.
- 현재 코드와 보완 에셋은 디스크에 저장되어 있다. V2 설치 함수도 실행되어 `Tutorial_delivery.unity`와 `TutorialFirstPersonPresentation.prefab`의 보완 참조가 저장됐다.
- 열린 사용자 Unity는 기존 튜토리얼 결과 화면을 Play 중이었다. UI로 Play를 종료했으며 편집 상태는 별표 없는 `MainPlay`였다. 그 뒤 에디터를 정상 종료해 설치를 실행했다. 중단 시 실행 중인 Unity Editor는 없고 Unity Hub의 서비스 프로세스만 남아 있다. **알고 있는 미저장 에디터 씬/프리팹 상태는 없다.**
- 현재 미커밋 상태에는 기존 수정인 Editor asmdef, Stage1HUD, TutorialDeliveryController/View, Tutorial_delivery 씬, BackendA DeliveryInteractionLayoutTests, BackendB DeliveryArtworkTests/DeliveryPlayTests/DeliverySceneTests, BackendA/BackendB 연결 문서가 포함된다. 기존 미추적 FirstPersonSetup/Presentation/Tests, 튜토리얼 프리팹/FirstPerson 에셋/검증 캡처도 유지했다.
- 이번 V2 추가분은 `DeliveryFirstPersonCompletionSetup.cs`와 `.meta`, `FirstPerson/Completed` 보완 에셋과 `.meta`다. `DeliveryFirstPersonPresentation.cs`, `TutorialDeliveryController.cs`, 전용 프리팹과 튜토리얼 씬도 추가 수정했다. 상당수 파일은 아직 Git **미추적** 상태이므로 다른 작업 트리로 옮길 때 누락하지 말 것.

### 실제 저장한 변경과 주요 파일

- `Assets/Codes/BackendB/Runtime/DeliveryFirstPersonPresentation.cs`: 표시 코드를 V2 단계 상태로 재작성했다. Offering → Receiving → Retracting → Reacting → Turning → WalkingInside → ClosingDoor → Finished 순서, 머리 기준 말풍선/꼬리 추적, 화면 아래 고정 팔, 동일 봉투 오브젝트의 NPC 손 기준점 부모 이관 코드를 **작성했다**. 아직 정상 동작을 확인한 것은 아니다.
- `Assets/Codes/BackendB/Runtime/TutorialDeliveryController.cs`: 표시 반환 후 닫힘 상태 확인, 완료된 월드 NPC의 Renderer/Collider 정리, A 반응 종료 승인을 기다리는 기존 무한 대기 제거 및 이후 재시도 요청 코드를 추가했다. **이 마지막 Controller 수정 이후에는 Unity 컴파일도 다시 실행하지 않았다.** 기존 TryDeliverAccepted 판정/소비 경로는 유지했다.
- `Assets/Codes/BackendB/Editor/DeliveryFirstPersonCompletionSetup.cs`: 새 보완 시트만 알파 불투명 경계로 분할하고 발 기준 Pivot을 저장한다. 기존 문틀의 중복 계단을 제외한 Sprite, 기존 어두운 출입구의 내부만 사용하는 Sprite, 몸체/꼬리를 분리한 말풍선 Sprite를 별도 `.asset`으로 만들었다. 원본 PNG와 그 `.meta`를 바꾸지 않았다.
- `Assets/Sprites/Tutorial/Delivery/FirstPerson/Completed/npc_fullbody_poses_v2.png`: 내장 image_gen으로 만든 4열×3행 전신 12포즈. 원본 얼굴/복장 및 기존 걷기 시트를 참고한 대기·손 뻗기·수령 자세·성공/불만·측면 전환·뒷모습 보행 보완본이다. 봉투는 그려져 있지 않다.
- `Assets/Sprites/Tutorial/Delivery/FirstPerson/Completed/player_cute_arms_v2.png`: 사용자 피드백에 따라 기존 짧고 귀여운 주인공 비율로 다시 만든 3열×2행 보완본. 길고 사실적인 최초 팔 생성본은 프로젝트에 복사하거나 연결하지 않았다.
- 같은 `Completed` 폴더의 `PorchFrameWithoutDuplicateSteps.asset`, `InteriorOnly.asset`, `SpeechBodyWithoutFixedTail.asset`, `SpeechTail.asset`: 원본 텍스처를 참조하는 별도 Sprite 에셋. 새 그림으로 외벽 전체를 교체하지 않았다.
- `Assets/Scenes/Tutorial_delivery.unity`, `Assets/Prefabs/Tutorial/Delivery/TutorialFirstPersonPresentation.prefab`: 전신 시트/팔/발 Pivot/HeadAnchor/EnvelopeGrip/ScreenEdgeArms/추적 말풍선 꼬리와 현관 조합 참조를 설치 함수가 실제 저장했다. 공통 DeliveryPresentation 프리팹 및 STAGE1 씬에 V2를 설치하지 않았다.

### 불완전한 부분·알려진 위험

- **현재 V2를 완료 상태로 취급하지 말 것.** 새로운 전신·팔·문 접합·실내 보행·말풍선의 실제 Game View 화면은 아직 한 장도 캡처하지 않았다. 설치 성공은 시각적 완성/플레이 성공이 아니다.
- 팔 생성본 4번 타일에는 부자연스러운 손목 소매가 남아 있어 사용하지 않는다. 설치 코드가 `handFrames[4]`를 정상적인 3번 전달 포즈로 연결했다. 문 앞에 내려놓기는 해당 포즈의 이동으로 표현하도록 작성했으나 미검증이다. 필요하면 이 타일만 같은 짧고 귀여운 그림체로 재보완한다.
- NPC 발 Pivot을 불투명한 신발 영역으로 계산했지만 모든 포즈의 발 접지·신체 크기·마스크 경계가 안정적인지는 미확인이다. 전신을 다시 작게 줄이거나 하단을 가려 해결한 것으로 처리하면 안 된다.
- 봉투 부모 이관 순간의 위치/크기/각도 연속성, 손과의 접촉, 측면 전환 중 봉투 위치, 뒷모습으로 넘어갈 때 봉투 가림은 코드만 있다. 실제 관통/튀는 현상/너무 이른 숨김 여부를 확인해야 한다.
- 문틀에서 별도 계단을 제외하고 외벽 바닥과 정렬한 설치 좌표는 아직 렌더로 확인하지 않았다. 경첩 보정, 문틈, 실내 타일링, 종횡비, 접합/그림자도 검토가 필요하다.
- 말풍선은 머리 앵커로 계산하도록 바꿨지만 긴 문장/좁은 화면/HUD 회피/꼬리의 실제 방향과 Sprite 테두리의 늘어짐은 미검증이다.
- **가장 먼저 수정 검토할 코드:** `TutorialDeliveryController.PresentDelivery`의 `if(!firstPerson.DoorIsClosed)yield break;`는 예상 밖 닫힘 실패 시 `reaction`과 이동 잠금을 정리하지 않고 빠져나갈 위험이 있다. 사용자 중단 요청으로 발견 후 수정하지 않았다. 정상·오류·중단 경로에서 잠금이 남지 않도록 먼저 정리해야 한다.
- 이전 자동화 테스트에는 옛 NPC 반응 프레임 번호, 봉투 숨김 방식 및 짧은 반응 제한 시간을 검사하는 부분이 있다. 새 V2는 봉투를 숨기는 대신 같은 오브젝트를 NPC 손에 남기며 반응 프레임도 4/5로 바뀌었다. 구현에 맞는 의미 있는 기대값/중단 검증으로 갱신해야 하며, 단순히 실패 검사를 제거하지 말 것.
- 제공 음원은 없고 기존 효과음 연결 필드만 남아 있다. 기존 GameFlowController 동명 타입 CS0436 경고도 남아 있다.
- 이번 요청에서 언급한 첨부 이미지 5장은 대화 도구로 전달되지 않았다. 프로젝트 원본과 앞선 저장 캡처를 참고했다. 사용자가 추가로 제공하면 실제 참조를 확인할 것.

### 실제 실행한 검증과 미실행 범위

- V2 이전 1인칭 버전은 전체 132개 중 130개 통과 후 화면 계약 기대값을 갱신한 Artwork 4개 재실행 통과로 최신 테스트별 132/132 통과 상태였다. 원본 기록: `Documentation/DeliveryValidation/FirstPerson/README.md`, `VerificationSummary.json`. **V2 적용 후의 통과 기록이 아니다.**
- V2에서 실제 실행한 것은 Unity 배치 설치 `CookAndRun.Delivery.Editor.DeliveryFirstPersonCompletionSetup.Build`다. `Documentation/DeliveryValidation/FirstPersonV2/Setup.log`에 `FIRST_PERSON_COMPLETION_SAVED` 및 종료 코드 0이 기록됐다. 이 시점의 Presentation/설치 코드는 컴파일되어 보완 에셋 임포트와 씬/프리팹 저장까지 실행됐다.
- 그 이후 Controller의 닫힘/월드 NPC/승인 대기 처리 코드를 수정했고, 추가 컴파일·테스트·플레이는 하지 않았다.
- 기존 원본/생성 PNG를 실제로 열어 확인했으며, 새 팔의 초기 사실적인 비율을 사용자 지적에 따라 더 짧고 둥근 버전으로 재생성하고 선택했다. 선택본의 실제 게임 화면 크기/연출은 아직 확인하지 않았다.
- V2 자동화 테스트, 정상·요청 위반 전달, 거부된 요청, 중복 입력, 일시정지/재개, 비활성화/재활성화, 씬 전환/시간 종료, STAGE1·주방 회귀, 다른 해상도, 영상, 독립 빌드는 모두 아직 실행하지 않았다.

### 다음에 열 씬·조작 순서

1. 아래 재개 첫 작업을 마친 뒤 `Assets/Scenes/Tutorial_delivery.unity`를 열어 Play한다. 단독 실행의 기존 연습 봉투를 먼저 사용한다.
2. 현관 근처에서 F → 1 노크 또는 2 벨 → 문 열림/전신 대기 확인 → 1 직접 전달 → 봉투 선택 → 최종 확인.
3. 수락된 결과에만 봉투 내밀기 → NPC 손 접촉/소유 이관 → 빈손 회수 → 머리 오른쪽 위 반응 → 측면/뒷모습 전환 → 실내 보행/완전 가림 → 문 닫힘 → 기존 횡스크롤 화면 복귀와 월드 NPC 부재를 확인한다.
4. 호출 없이 3 문 앞에 두기도 별도로 확인한다. NPC 수령·퇴장을 추가하면 안 된다. 요청 위반이어도 처리 수락 결과이면 반응 후 종료하며, 처리 거부이면 봉투를 넘기면 안 된다.
5. 직접 전달 성공 표현은 실제 요청이 Hand인 주문/독립 테스트 fixture로 확인할 것. 기본 튜토리얼 주문은 벨 금지·문 앞 배달 요청이므로 직접 전달이 요청 위반으로 판정될 수 있다. 이를 연출 확인을 위해 기획 원본에서 정답으로 바꾸지 말 것.
6. 실제 조리 봉투와 튜토리얼 진행은 기존 MainPlay → 주방 조리/포장 → Tutorial_delivery 동선으로 이어 확인한다.

### 재개 첫 작업

1. 이 상태 문서와 `git status`를 다시 읽고 이후 사용자의 추가 변경을 보존한다.
2. 위 `DoorIsClosed` 실패 분기의 잠금/코루틴 정리 위험을 먼저 검토·수정한다. 다른 종료·중단 경로와 A 승인 거절 시도도 함께 확인한다.
3. 최신 Controller까지 Unity 컴파일한다. 저장된 전용 씬/프리팹 참조가 유효한지 확인한 후 V2 전용 단계/접지/봉투 연속성/닫힘 후 복귀 테스트를 추가한다.
4. 실제 저장된 씬을 Play하여 각 단계 캡처와 가능하면 연속 영상을 남기고, 팔은 사용자가 요청한 **짧고 통통한 기존 캐릭터 비율**로 보이는지 우선 확인한다.
5. 기존 설치 함수 `DeliveryFirstPersonSetup.Build`는 옛 상반신/배치를 다시 연결하므로 무심코 실행하지 말 것. V2 보완 설치 함수는 `DeliveryFirstPersonCompletionSetup.Build`이며 이미 한 번 저장했다. 재실행 전 수동 편집 변화 여부를 살필 것.

---
이하 내용은 이전 작업 기록이며 위 중단 상태를 대체하지 않는다.

> 2026-10-31 최신 기준: STAGE1은 180초(3분). 영수증 목록·상세와 전체 주문 조회 중에는 시간이 흐른다. 가방·전달 확인·개별 배달 결과, 일시정지·로딩에서는 멈춘다. 아래 이전 날짜 기록과 다르면 이 기준 및 [실행 안내](Stage1/README_KO.md)를 따른다.

## 2026-10-30 Deliver2: STAGE1 아파트 배달

- 새 본편 시작/아파트/배달 연습 씬을 저장했다. 세 고객의 랜덤 호수·요청, 하나의 가방, 주문 묶음 반복, 실제 방문 호수와 선택 주문 분리, 감액 후 완료를 연결했다.
- 기존 A 타이머/정산을 확장해 180초, 가방·전달 확인·배달 결과/페이드 시계 정지(영수증 조회는 진행), 목표 달성 후 수동 클리어, 미완료 정리, 현재 스테이지 재도전을 지원한다. 실패 시도 수익은 취소하고 진입 보유금을 복구한다.
- 기존 튜토리얼 씬/공통 UI 프리팹/Kitchen 씬/그릴·튀김기·음료 원본은 보존했다. 공통 View는 작은 인터페이스로 재사용하며 단건 튜토리얼 회귀도 통과했다.
- Unity 6000.0.65f1 전체 자동화 **68/68 통과**(STAGE1 8 + 기존 배달 28 + 조리 32). [테스트 XML](Stage1/Tests.xml).
- 실제 완성 음식 포장 생산자는 현재 Deliver2에 없어 공개 API 연결을 남겼다. 연습 씬의 명시적 연습 봉투를 본편 자동 지급으로 숨기지 않았다.
- 회색 아파트 문 열림/각 NPC 걷기 에셋은 없어서 기존 정지 그림과 짧은 등장 이동을 사용했다. 별도 그림 제작은 하지 않았다.
- 커밋·푸시·병합하지 않았다. 사람의 수동 장시간 플레이/독립 빌드는 미실행이다.
- [먼저 열 씬과 상세 연결 안내](Stage1/README_KO.md)

이하 내용은 이전 작업 기록이다.


## 2026-10-30 Deliver2: 제공 에셋 연결 · 등장 후 문 앞 배달 차단

- 제공 PNG 30개/68 Sprite를 저장된 튜토리얼 씬과 공통 프리팹에 연결했다. 가방·영수증·전달 확인·결과·문 열림/기존 NPC 걷기를 포함한다.
- 고객이 나온 뒤에는 직접 전달만 허용한다. 숨겨진 버튼·숫자 2/3·직접 함수 호출을 거부하고 봉투/주문을 보존한다. 집 안에서 호출 없는 문 앞 전달은 유지한다.
- Unity 6000.0.65f1의 별도 검증 프로젝트에서 배달 테스트 28/28 통과. 수동 플레이/독립 빌드는 미실행이다.
- STAGE1은 아직 구현하지 않았고 구현 요청용 프롬프트만 작성했다. 이번 작업을 커밋·푸시하지 않았다.
- [연결·검증 문서](DeliveryAssetPack/Integration_KO.md) / [STAGE1 구현 프롬프트](STAGE1-Implementation-Prompt.md)

이하 날짜별 내용은 이전 상태의 기록이며 현재 규칙은 위 내용을 따른다.


## 2026-10-29 Deliver2: 요청사항 상시 공개 · 말 걸기 제거

- 영수증 상세에서 주문 접수 시점부터 요청 원문을 확인한다. 호출/대화/거리/일시정지를 해제 조건으로 사용하지 않는다.
- 말 걸기 함수·상태·버튼은 제거했다. 문 안 메뉴는 1 노크 / 2 벨 / 3 문 앞, 고객 등장 후는 1 직접 전달 / 2 문 앞이며 마우스와 숫자키가 같은 경로를 사용한다.
- 기존 씬과 공통 프리팹의 말 걸기 계층만 삭제했다. 기존 블러 리소스는 호환을 위해 보존하지만 요청 표시 경로에서 렌더하지 않는다.
- 검증: Unity 6000.0.65f1, 별도 프로젝트의 CookAndRun.Delivery.Tests 26/26 통과. 호출 전/등장 후/거리 이탈/일시정지/재조회 시 원문, 두 전달 버튼과 숫자키, 중복 소비 방지 및 기존 배달 회귀를 포함한다.
- 실제 사용자의 키보드/마우스 수동 플레이와 독립 빌드는 별도 확인이 필요하다. 아래 기록은 이 변경 전 작업 이력이다.

기록일: 2026-10-29 (Asia/Seoul)
상태: **주방 기준 배달 캐릭터 그래픽 정렬 완료. 최종 조리·배달·그래픽 테스트 58/58 통과.**

## 최신 그래픽 변경

- 작업 시작 HEAD/브랜치: `573d7a2` / Deliver. 작업 시작 시 미커밋 변경은 없었다. 이번 작업으로 커밋·푸시·병합하지 않았다.
- 주방과 배달의 원본 Sprite/사용 프레임/Import/Transform/카메라를 직접 비교했다. 주방 원본·설정·씬은 변경하지 않았다.
- 배달 주인공은 원본 실루엣이 주방과 유사하지만 기존 물리 루트의 X/Y 배율이 달라 가로가 약 9.7% 눌려 있었다. 물리 루트는 보존하고 저장된 CharacterVisual 자식 Renderer에서 균일한 월드 배율 0.6187로 표시한다. 높이만 줄이거나 새 그림을 비등방 압축하지 않는다.
- NPC는 설정만으로 해결되지 않는 원화 차이가 있어 내장 image_gen으로 짧은 몸통/팔다리와 굵은 픽셀 표현의 새 16프레임 시트를 제작했다. 원래 단발·머리핀·안경·민트/노란색 복장과 인물 구분을 유지했다.
- 대기/눈 깜빡임8 + 기쁨4 + 화남4를 새 Sprite에 연결하고 발바닥/양 신발 중앙 Pivot을 정렬했다. 주인공의 실제 대기6/걷기6/달리기6 원본과 클립은 유지하며 모두 같은 시각 보정을 적용한다.
- 전체 NPC 표시 높이 1.143과 원래 접지점을 유지한다. 새 시트만 실제 픽셀 크기에 맞춘 PPU 24.05949를 사용한다. 기존 PPU/필터/압축을 일괄 변경하지 않는다.
- 결과 초상도 새 그림을 사용한다. 새 원화의 투명 여백 때문에 작아지지 않도록 공통 280×280 Sprite Rect와 초상 표시 영역 138×138을 적용했다(기존 초상 높이 135). 창/메뉴 디자인·문구·51×51 행동 아이콘·키캡·폰트·입력은 유지한다.
- 이동 속도·Rigidbody·Collider·물리 Transform·카메라·상호작용 반경·배달/정산 코드는 변경하지 않았다. 기존 .meta와 GUID도 보존했다.

## 최신 결과와 비교 화면

- [주방 실제 Play 기준](GraphicsStyle/KitchenPlayReference.png) / [배달 실제 Play 변경 후](GraphicsStyle/DeliveryPlayAligned.png)
- [원본·설정 비교, 변경 파일, 제작 원화·프레임 및 한계](GraphicsStyle/README.md)
- [생성 도구·최종 프롬프트](GraphicsStyle/Npc-Generation.md)
- [최종 테스트 XML](GraphicsStyle/GraphicsStyleTests.xml) / [보호 범위·참조 무결성](GraphicsStyle/Integrity.txt)
- Unity 6000.0.65f1 최종 실행: **2026-10-29 21:19:07~21:19:15 KST, 58/58 통과(조리32/배달26), 실패·건너뜀 0.**
- 모든 사용 프레임의 Sprite 복사/반전/정렬·발 접지, 주방 보존과 시각 균일 배율, 기존 배달 입력/영수증/가방/반응/미니맵/Kitchen 복귀 및 조리 검증을 포함한다.
- 사람이 직접 하는 장시간 물리 입력 플레이와 독립 실행 파일 빌드는 미실행이다. 실제 PlayMode·합성 입력·픽셀/피벗 검사·씬 렌더로 대체 검증했다.
- 현재 실제 사용 프레임에 필요한 추가 필수 에셋/수동 Inspector 연결은 남아 있지 않다. 엄밀한 수작업 고정 픽셀 그리드나 새 NPC 이동 프레임 제작까지 완료한 것으로 확대하지 않는다.

---
이하 내용은 이전 단계의 보존 기록이다. 이전 25개/24개 검증과 당시 화면 설명은 당시 상태이며 최신 그래픽/검증은 위 58개 결과와 GraphicsStyle/README.md를 따른다.
## 이전 단계 기록 — 메뉴와 배달 흐름

기록일: 2026-10-29 (Asia/Seoul)
상태: **캐릭터 옆 상호작용 메뉴 에셋·키보드 연결 완료. 최종 자동화 테스트 25/25 통과.**

## 최신 작업 기준

- 시작 시 Git 작업 트리는 깨끗했으며 HEAD는 `a2fa74d`(튜토리얼 배달), 브랜치는 Deliver였다. 이전 배달 흐름과 상태 문서를 읽고 실제 씬·코드·에셋을 대조해 재사용했다.
- Unity 6000.0.65f1. 범위는 BackendB 배달 UI/기존 테스트, 공통 Interaction 에셋, Tutorial_delivery 씬/공통 UI 프리팹과 문서다.
- 새 버튼 디자인을 기다리지 않고 현재 에셋으로 완료했다. 행동·입력은 이미지와 분리했으며 새 Sprite 교체가 Controller 변경을 요구하지 않는다.
- 커밋·푸시·병합은 하지 않았다. 기존 .meta/GUID·맵·NPC·Player·이동·Kitchen·Backend A·Core 판정·주문 원본·프로젝트 설정·패키지를 보존했다.

## 이번 단계 완료 사항

1. 집 안 메뉴는 위에서부터 **1 노크하기 / 2 벨 누르기 / 3 문 앞에 두기**다. 고객 등장 후에는 **1 말 걸기 / 2 직접 전달 / 3 문 앞에 두기**다. 숫자열/숫자패드와 기존 마우스 클릭 모두 지원한다.
2. F로 메뉴를 열고 Esc로 닫는다. F와 숫자를 같이 누른 프레임은 메뉴만 열고, 가방/확인 화면으로 F를 전달하지 않는다. 길게 누름, 동시 숫자, 같은 프레임의 키보드/마우스 중복 행동을 차단한다.
3. 영수증·가방·확인 창 및 닫힌 메뉴에서는 숫자 단축키를 처리하지 않는다. 기존 GameFlow의 입력 허용 상태와 일시정지를 존중한다.
4. 크림색 바탕/갈색 도트 테두리/붉은 모서리의 세로 버튼, 왼쪽 숫자 키캡, 아래 Esc 안내를 기존 actionArea에 연결했다. 큰 노란 메뉴 패널과 큰 O 포커스 표시는 메뉴에서 제거했다. 기본/강조/눌림은 SpriteSwap으로 구분한다.
5. 독립 아이콘은 60 Canvas 단위 기준의 약 15% 축소인 51×51로 표시한다. 텍스트 24와 키캡 44×48은 별도 크기이며 함께 축소하지 않았다. 아이콘/글자 포함 시트 전체를 다시 겹치거나 9-slice로 늘리지 않는다.
6. 메뉴는 오른쪽을 우선하고 가능하면 현관/고객 표시 너머에 둔다. 가장자리에서는 왼쪽으로 옮기고 화면 안으로 제한한다. 카메라/해상도 변화마다 Canvas 위치를 다시 계산한다.
7. 상단 영수증 아이콘/짧은 글자/별도 주문 수 배지와 작은 미니맵(246×136)을 저장했다. 기존 목록/블러/실시간 위치/완료 표시를 유지한다. 재료 패널은 미니맵 아래로 배치한다.
8. 튜토리얼 Cinemachine Position Composer의 화면 위치 x만 0 → -0.12로 조정했다. Player 크기·속도·Collider·맵 그림·기타 카메라 설정은 바꾸지 않았다.
9. 집 안 시작/호출 등장/호출 기록/미호출 문앞 배달/봉투 선택·취소·한 번 차감·중복 완료 차단/반응·말풍선·Kitchen 복귀는 기존 흐름을 유지한다.

## 변경·추가 파일과 참조

| 파일 | 변경 역할 |
| --- | --- |
| Assets/Codes/BackendB/Runtime/TutorialDeliveryController.cs | 숫자 입력과 상태별 ActivateInteractionSlot(1~3), 프레임 중복/모달/입력 차단 경계 |
| Assets/Codes/BackendB/Runtime/TutorialDeliveryView.cs | 마우스를 공통 실행 함수에 연결, 이미지와 행동 분리, 오른쪽 우선 메뉴 배치, HUD 참조/주문 수, O 포커스 제거 |
| 새 Assets/Codes/BackendB/Editor/DeliveryInteractionSetup.cs 및 .meta | 편집 시점 임포트·실제 경계 분할·에셋/씬/프리팹 연결·카메라 구도 저장 |
| Assets/Scenes/Tutorial_delivery.unity | 기존 Button/Player/NPC/현관 연결 유지, 새 Sprite/키캡/Esc/HUD 참조와 카메라 화면 위치 저장 |
| Assets/Prefabs/Common/Delivery/DeliveryPresentation.prefab | 동일 메뉴/HUD를 공통 표시 UI에 저장, 월드 미니맵 참조는 분리 |
| 새 Assets/Sprites/Common/Delivery/Interaction 및 .meta | 원본 PNG 5개, Sprite 분할, 빈 버튼 3상태 최소 보조 PNG와 각 .meta |
| Assets/Tests/BackendB/Editor/DeliveryPlayTests.cs | 1/2/3 매핑, F 동시 누름/길게 누름/일시정지/모달/프레임 중복, 등장 후 매핑 회귀 검증 |
| Assets/Tests/BackendB/Editor/DeliveryArtworkTests.cs | 실제 원본 해상도/분할 수/참조/아이콘 크기/기본·강조·눌림 렌더 검증 |
| Assets/Tests/BackendB/Editor/DeliveryMinimapTests.cs | 작은 미니맵의 가장자리 마커 제한을 포함하는 기대 위치 검사 |
| Documentation/BackendB-InteractionMenu.md | 에셋 분할·입력 계약·추후 새 디자인 교체 절차 |
| Documentation/BackendB-TutorialDelivery.md | 새 키 번호와 공통 실행 경로 안내 |
| Documentation/DeliveryValidation | 최신 XML, 기본/강조/눌림·화면 비율·상태별 PNG, 원본 해시/무결성 기록 |

에셋의 기본/강조/눌림 Sprite는 Button Image/Sprite State, 독립 아이콘은 ActionIcon, 숫자는 NumberKeycap, Esc는 EscKeycap, HUD는 receiptHudLabel/receiptOrderBadge/minimapHud에 연결돼 있다. 숫자와 마우스는 Controller.ActivateInteractionSlot을 사용하며 Sprite 이름이나 이미지 문구로 행동을 판정하지 않는다. **필수 수동 Inspector 연결은 남아 있지 않다.**

## 원본과 에셋 교체

- 원본 `C:\Users\김재우\Desktop\소설기 프로젝트\에셋\상호작용_1단계`는 읽기만 했다. PNG 5개는 프로젝트 복사본과 SHA-256이 모두 같다. InteractionAssetHashes.json에 기록했다.
- 버튼 시트 2172×724는 알파 경계를 확인해 9개로 분할했다. 예: 노크 기본 (48,485,662,177), 벨 기본 (48,268,662,182), 문앞 기본 (48,53,662,182). 균등 분할로 테두리를 자르지 않았다.
- 키캡 1536×1024는 1/2/3/F/Esc/체크를 각각 분할했다. 넓은 Esc 경계도 개별 지정했다. 독립 아이콘은 실제 알파 여백을 제외했다.
- 원본 버튼 시트에는 아이콘/문구가 이미 있으므로 실제 메뉴는 별도 빈 배경 보조 PNG + 독립 아이콘 + 한글 Text로 조합했다. 같은 아이콘/문구를 중복 그리지 않는다.
- 새 디자인 교체 시 Inspector의 Sprite/Sprite State와 필요 시 자식 아이콘/문구 표시만 바꾸면 된다. 문구 포함 이미지라면 해당 Text/Icon을 숨겨 중복을 피한다. 슬롯 번호/Controller 연결은 유지한다.
- 현재 에셋을 재적용하는 DeliveryInteractionSetup.Build를 추후 새 디자인 위에서 재실행할 필요는 없다. 자세한 단계는 BackendB-InteractionMenu.md를 따른다.

## 실제 최종 검증

- Unity 6000.0.65f1 배치 Editor, CookAndRun.Delivery.Tests, EditMode + EnterPlayMode 통합 실행.
- **InteractionMenuTests.xml: 2026-10-29 17:51:31~17:51:38 KST, 총 25 / 통과 25 / 실패 0 / 건너뜀 0.** 로그 InteractionMenuTests.log의 통과 종료 코드 0과 정리 완료를 확인했다.
- InteractionSetup.log에서 씬/공통 프리팹 저장 완료 및 종료 코드 0 확인. 최신 저장 후 최종 25개 검증을 다시 실행했다. 과거 24개 결과나 첫 24/25 실패 결과를 최신 결과로 취급하지 않는다.
- 합성 Keyboard 장치로 F/1/2/3/Esc, F+숫자, 길게 누름, 프레임 중복, 영수증/가방/확인/닫힘/일시정지 입력 차단, 등장 후 말 걸기/직접 전달 매핑을 검사했다. 임시 입력 설정은 복제 적용 후 복원했다.
- 마우스 경로는 저장된 UI를 렌더한 뒤 EventSystem.RaycastAll 최상위 대상의 pointerClickHandler로 검사한다. 기본/강조/눌림은 실제 Button 포인터 상태와 SpriteSwap 결과를 검사·캡처했다.
- 기존 음식/재료/행동 판정, 봉투 버전/거리/소비/중복 완료, 고객 등장/반응/비활성화 복구, 영수증 블러 실제 픽셀, 미니맵/실제 Kitchen 로드 검사도 전체 통과했다.
- 1280×900 / 1920×1080 / 720×1280 좌우 가장자리 메뉴와 미니맵 비겹침·화면 경계, 가방/미니맵 비겹침 검증 통과.
- InteractionMenuNormal/Hover/Pressed, CustomerOutsideMenu, DoorMenu720Edge1 PNG 등을 직접 열어 확인했다. 현재 스크린샷은 목표 시안을 배경으로 붙인 것이 아니라 실제 씬 UI의 렌더다.
- InteractionIntegrity.txt: 씬/프리팹 로컬 fileID와 새 GUID 참조 정상, 새 .meta 누락 없음, 기존 .meta diff 없음. TutorialDelivery 외에는 허용된 카메라 Composition.x 하나만 변경됐고 그 외 기존 블록은 HEAD와 정확히 같다.
- Backend A/Core/주문 데이터/Kitchen/설정/패키지 diff 없음. 새 C#은 BackendB 안에만 있다.

## 미실행 검증·목표 화면과의 차이

- 사람의 실제 키보드/마우스 장시간 플레이와 독립 플레이어 빌드는 미실행이다. 합성 입력·UI 레이캐스트·실제 씬 렌더/PlayMode 통합으로 대체 검증했다.
- 원본 맵의 지붕 형태·집/창문/문·램프·정원/울타리 비율은 참고 시안과 다르다. 카메라의 주인공 화면 위치와 메뉴/HUD는 조정했지만 건물 그림을 일치시키려면 별도 배경 에셋이 필요하다. 원본 맵과 Player 물리는 보존했다.
- 말 걸기/직접 전달에는 기존의 정확한 동작에 맞는 공통 아이콘과 한글 Text를 사용했다. 다른 행동에 노크 고정 이미지를 잘못 쓰지 않는다.
- 필수 구현·에셋 연결·저장 작업은 남아 있지 않다. 새 디자인 교체는 이번 완료를 막는 의존성이 아니다.

## Unity 확인 순서

1. Tutorial_delivery 씬을 직접 열고 Play한다. 처음 고객은 집 안 상태다.
2. 현관으로 이동해 F → 오른쪽 메뉴(가장자리에서는 왼쪽), 1/2/3 키캡과 Esc 안내를 확인한다.
3. 1로 노크하거나 2로 벨을 눌러 고객 등장 → 다시 F → 1 말 걸기, 상단 영수증 상세에서 요청사항 확인 → Esc.
4. 나온 고객 메뉴의 2로 직접 전달 또는 3으로 문앞 배달 → 봉투 선택/확인/확정 → 반응·결과 → Kitchen 복귀.
5. 재실행 후 호출 없이 F → 3 → 봉투-03 선택 → 확정해 기존 미호출 문앞 배달을 확인한다.
6. 버튼 위에 마우스를 올리고 누른 상태에서 강조/눌림을 확인한다. 아이콘/문구를 클릭해도 같은 행동을 실행한다.
7. 영수증/가방/확인 창에서 1/2/3으로 뒤쪽 메뉴가 실행되지 않는지, F가 최종 확인을 대신하지 않는지 확인한다.
8. Game View의 1280×900 / 1920×1080 / 720×1280과 화면 가장자리에서 배치를 확인한다.

---
이하 내용은 이전 배달 흐름 개선 단계의 보존 기록이다. 이전 기록의 24개 검증/브랜치 기준/화면 표현은 당시 상태이며, 최신 메뉴·검증·에셋 교체 계약은 위 내용과 BackendB-InteractionMenu.md를 따른다.
## 이전 단계 기록 — 배달 흐름 개선

기록일: 2026-10-29 (Asia/Seoul)
상태: **이전 단계의 기록(당시 24/24). 현재 최신 결과는 위 25/25를 따른다.**

## 1. 작업 기준과 보호 범위

- 프로젝트: `C:\Users\김재우\Documents\GitHub\CookAndRun_v0.1`
- 브랜치: `Deliver`, 기준 HEAD `da1c4e2`, Unity `6000.0.65f1`.
- 대상: `Assets/Scenes/Tutorial_delivery.unity`, BackendB 배달 코드/기존 테스트, 공통 배달 UI·에셋.
- 중단 전 변경을 유지하고 실제 코드·씬·에셋·이전 요구 첨부를 대조한 뒤 미완성 검증과 결함부터 이어서 처리했다.
- Backend A, Kitchen, 공용 Player/이동 코드, 프로젝트 설정·패키지에는 diff가 없다. 새 C#은 BackendB에만 있다.
- 씬의 기존 직렬화 블록을 비교했다. TutorialDelivery 하위 이외의 모든 기존 블록은 HEAD와 정확히 동일하며, 기존 블록 삭제는 0개다. Player/두 카메라/지면의 Unity 소수점 재직렬화 차이만 원래 문자열로 보존했다. NPC·맵·Collider 원본도 보존했다.
- 커밋·푸시·병합·원격 변경은 하지 않았다. 기존 변경/과거 검증 자료를 삭제하거나 초기화하지 않았다.

## 2. 완료된 플레이 흐름

1. 기존 고객은 Inside로 시작하며 월드 SpriteRenderer/Collider만 숨긴다. NPC를 생성하거나 삭제하지 않는다.
2. 편집 시점에 연결한 현관에 접근하면 F 안내가 나온다. F는 주인공 옆 작은 노랑/크림 픽셀 메뉴를 연다. 가장자리에서는 방향을 바꾸고 화면 안에 제한한다.
3. 집 안 메뉴는 벨/노크/문 앞에 두기다. 수락한 벨·노크는 주문별로 즉시 기록되고 Emerging 동안 중복 호출·전달을 거부한다.
4. 지연/페이드 뒤 기존 고객이 등장한다. 다시 F로 말 걸기/직접 전달/문앞 배달을 선택한다. 등장만으로 대화나 주문을 완료하지 않는다.
5. 유효한 말 걸기 이후 해당 고객의 영수증 요청사항만 선명해진다. 대화 종료·범위 이탈·일시정지·완료 시 다시 블러다. 영수증은 상단 목록/상세/목록으로/닫기를 유지한다.
6. 전달 방식 → 실제 보유 봉투 선택 → 짧은 확인 → 확정이다. 선택/취소/봉투 변경은 호출 기록을 지우지 않는다. 호출 없이 문앞 배달도 가능하다.
7. 확정 직전 거리/고객·현관 상태/보유 봉투/세션 버전/완료 여부를 재검사한다. 유효한 전달은 성공·실패 모두 한 봉투만 소비하고 한 번 완료한다. 거절된 전달은 소비하지 않는다.
8. 봉투 이동 → 월드 고객 반응 또는 집 안 고객의 결과 초상 → 실제 판정에 맞는 말풍선 → 선택적 상세 결과 → 가게 복귀를 유지한다. 미니맵은 실제 위치와 완료 상태를 표시한다.
9. 오른쪽 작은 구성품 패널은 실제 합산 수량, 재료 목록과 실제 재료의 합집합, 포함 체크/미포함 X, 아이콘 없는 재료, 개별 버거 탭, 스크롤/페이지를 표시한다.
10. 공통 PNG/한글 픽셀 글꼴/텍스트 스타일/공통 UI 프리팹을 재사용한다. 런타임에 UI·관리자·NPC를 자동 생성하지 않는다.

## 3. 이번 재개에서 마무리한 결함

- 미니맵 테스트의 과거 고객 위치 기준을 현관 기준으로 수정했다. 물리 이동 검증 이후에는 보간/충돌 영향을 분리하고 메뉴 진입·가방 표시·실제 LastResult부터 검사한 뒤 완료 마커를 검증한다.
- 영수증을 열 때 행동 메뉴/가방/확인 창과 재료 패널을 숨기고 닫을 때 기존 선택과 창을 복원한다. 배경 raycast와 Controller의 경계 검사로 뒤쪽 버튼/오래된 콜백 실행을 차단한다.
- 가방 위에 남아 있던 투명 ResultViewport가 실제 봉투 클릭을 가로채는 문제를 수정했다. 가방에서는 본문과 결과 스크롤 영역을 함께 비활성화한다.
- 등장/전달 이동/월드 반응 중 Controller 또는 루트 비활성화 후 재활성화를 검증했다. 반응 표현만 재개하고 차감/완료 이벤트를 반복하지 않는다. 반응 전 이동 단계 중단이 기존 NPC Animator를 끄지 않도록 복원 시점을 분리했다.
- 비활성화 중 결과 확인/복귀 요청을 차단하고 결과 단계의 이동 잠금을 복구한다.
- 외부 봉투 추가/제거를 열린 가방 목록에 반영하고 제거된 봉투의 선택/재료 표시를 정리한다.
- 빈 재료/음식 표시명은 같은 ID의 유효 표시명, 없으면 ID로 대체한다. 상세 결과에서는 초상을 숨겨 판정 이유와 겹치지 않게 한다.
- 공통 프리팹의 중첩 Canvas 때문에 요청사항 블러가 빈 배경으로 출력되는 문제를 수정했다. 저장된 블러 카메라/원문 Canvas를 렌더 중에만 독립시킨 뒤 finally에서 원래 계층으로 복원한다. 실제 블러 텍스처 픽셀을 검사하고 PNG를 남겼다.
- 전달 중 화면 크기가 바뀌어도 현재 월드 시작점/목적지로 봉투 위치를 다시 투영한다. 연출 넘기기 버튼은 하단으로 옮겨 캐릭터를 가리지 않게 했다.

## 4. 변경 파일과 연결

Runtime/Editor 상대 경로의 기준은 `Assets/Codes/BackendB/`다. 아래에는 중단 전 작업을 포함한 최종 범위를 기록한다.

| 파일/영역 | 역할 |
| --- | --- |
| Runtime/TutorialDeliveryController.cs | 현관·고객 상태, 주문별 호출 기록, 요청/범위 검사, 판정·완료, 중단/재개, 복귀 |
| Runtime/TutorialDeliveryView.cs | 캐릭터 옆 메뉴, 영수증 창 복원, 가방/확인, Hover, 전달·초상·말풍선·결과 |
| Runtime/DeliveryRequestBlur.cs | 실제 요청사항 본문 오프스크린 렌더/블러, 공통 UI 중첩 Canvas 처리 |
| Runtime/DeliveryItemList.cs | 합산 수량, 재료 포함/X, 이름 대체, 개별 버거/스크롤/페이지 |
| Runtime/DeliveryReceiptView.cs, DeliveryBagSlot.cs, DeliveryMinimap.cs | 영수증 실제 데이터, 봉투 연결, 기존 미니맵/글꼴 유지 |
| Runtime/TutorialDeliveryData.cs, TutorialPractice.asset | 표시용 재료 목록과 실제 이유별 고객 응답, 기존 연습 주문/봉투 유지 |
| 새 Runtime/DeliveryContentsHover.cs, DeliveryTextStyle.cs 및 .meta | 패널 진입 유지, 공통 한글 글꼴/색/크기 |
| 새 Editor/DeliveryExperienceSetup.cs 및 .meta, Editor/DeliveryArtSetup.cs | 편집 시점 씬·프리팹 저장, 이전 레이아웃 덮어쓰기 보호 |
| Assets/Scenes/Tutorial_delivery.unity | 현관/등장/직접 전달 기준점, 메뉴·영수증·결과 UI 참조 저장 |
| Assets/Tests/BackendB/Editor의 Artwork/Play/Scene/Minimap 테스트 | 기존 판정에 더해 현관 흐름/회귀/합성 입력/렌더/참조 검사 |
| Documentation/BackendB-TutorialDelivery.md, BackendB-DeliveryArtwork.md | 최종 연결·생명주기·UI/에셋 계약 |
| Documentation/DeliveryValidation | 최신 XML/PNG/참조 무결성 기록 |

저장된 참조: 기존 Player/PlayerMovement/Rigidbody2D/Animator, 기존 tutorial_NPC/SpriteRenderer/Animator, DoorstepInteraction, CustomerArrival, DeliveryInteractionAnchor, DeliveryCanvas/View, TutorialPractice, 기존 기쁨·분노 각 4프레임. Inspector의 등장 지연/페이드와 범위는 조절 가능하다. **현재 튜토리얼에 남은 필수 수동 연결은 없다.**

공통 에셋:

- `Assets/Sprites/Common/Delivery`: PNG 5개, DeliveryArtwork.asset, RequestBlur.mat, DeliveryTextStyle.asset와 .meta.
- PNG 5개는 HEAD의 이전 Tutorial 경로와 바이트·GUID 모두 동일하다. Artwork/Material은 줄바꿈 외 내용과 GUID가 동일하다. Git의 이전 경로 D/새 경로 ??는 스테이징하지 않은 이동이므로 복원/삭제하지 않는다.
- `Assets/Fonts/Common/neodgm.ttf`: Neo둥근모 v1.600. `NeoDunggeunmo-LICENSE.txt`(SIL OFL 1.1)와 .meta를 함께 보관한다.
- `Assets/Prefabs/Common/Delivery/DeliveryPresentation.prefab`: 월드/주문 참조를 Bind로 공급하는 저장된 공통 표현 UI. 다른 스테이지 자체는 이번 범위에서 수정하지 않는다.
- NPC 반응/대기와 맵은 기존 Tutorial 영역에 유지하며 외부 원본 폴더는 변경하지 않았다.

## 5. 실제 수행한 검증과 결과

### 최종 실행

- Unity 6000.0.65f1 배치 Editor에서 `CookAndRun.Delivery.Tests`의 EditMode 테스트를 실행했다. EnterPlayMode 통합 테스트를 포함한다.
- 최신 XML: `Documentation/DeliveryValidation/ResumedDeliveryTests.xml`
- 최신 로그: `Documentation/DeliveryValidation/ResumedDeliveryTests.log` (로컬 .gitignore의 *.log 대상).
- 최종 XML: **2026-10-29 14:28:53~14:29:01 KST, 총 24 / 통과 24 / 실패 0 / 건너뜀 0.**
- 초기 실패와 중간 결과를 완료로 취급하지 않았다. 과거 DoorDeliveryTests.xml(21/22), DeliveryExperienceTests.xml 등은 이전 기록이며 최신 결과가 아니다.
- 합성 입력 단독 재실행도 1/1 통과: DeliveryInputTests.xml. 최종 24개 전체 실행에도 동일 테스트가 포함돼 통과했다.
- 편집 시점 저장: ResumeSetup.log의 DOOR_DELIVERY_SAVED 및 종료 코드 0 확인. 최종 테스트 로그에서도 통과 종료와 정리 완료 확인.

### 검사 내용

- Core 음식·수량·개별 버거·필수/금지 행동, 잘못된 데이터, 복사 격리, 버전 불일치, 거리/봉투 제거 거절, 성공/실패 한 번 소비/완료.
- Inside/Emerging/Available/Completed, 벨/노크와 재호출 차단, 취소 후 기록 보존, 다른 주문 ID 분리, 미호출 문앞 배달, 등장 후 직접 전달, 정확한 응답·반응·Kitchen 실제 로드.
- 영수증 목록/상세/블러/대화 해제/이탈 재블러, 실제 블러 픽셀, 창 복원과 숨은 콜백 거부.
- 실제 중복 재료 수량, 아이콘/이름 없는 항목, 버거 전환, 패널 유지/스크롤/페이지, 외부 봉투 제거.
- 등장 중 및 전달 이동/월드 반응 중 각각 비활성화·재활성화, Animator 복원, 결과 버튼 복구, 차감/이벤트 한 번.
- 합성 Keyboard 장치로 F·ESC 입력 상태를 처리하고 실제 Controller Update 경로를 검사했다. 배치 Game View 포커스를 우회하는 입력 설정은 테스트 동안만 복제 적용하고 원래 설정을 복원했다. 프로젝트 설정은 저장하지 않았다.
- 저장된 UI를 렌더한 뒤 EventSystem.RaycastAll 최상위 대상과 pointerClickHandler로 행동 아이콘/봉투/영수증 버튼을 클릭했다. 버튼의 onClick 직접 호출만으로 클릭 성공을 주장하지 않는다.
- 미니맵 실시간/물리 위치·완료·늦은 재구독, 1280×900 / 1920×1080 / 720×1280의 가방·미니맵 비겹침, 세 비율의 좌우 메뉴 경계/미니맵 비겹침.
- 씬/공통 프리팹 Missing Script 없음, 로컬 fileID/에셋 GUID 미해결 없음, 새 에셋 .meta 누락 없음. `ResumeIntegrity.txt`에 결과 기록.
- 코드/테스트/문서 대상 git diff --check 통과. 전체 씬 검사에는 Unity가 생성하는 빈 YAML 필드의 후행 공백이 보고되며, 불필요한 씬 전체 공백 정리는 하지 않았다.

### 직접 연 주요 렌더 자료

DoorInsideMenu, CustomerOutsideMenu, DoorMenu720/1920Edge, ArtTravelBlur, ArtConversation, ArtBagTooltip, ArtConfirmation, HandBagHandoff, ArtAngryReaction, DeliveryResult, DeliveryFailureDetails, MinimapBag1280/1920/720, RequestBlurTexture PNG를 직접 열어 배치·한글·블러·반응을 확인했다. 추가 생성 파일은 검증 폴더에 있다. API/합성 입력/오프스크린 렌더 검증이며 사람의 물리 입력 검증과 구분한다.

## 6. 실행하지 않은 검증과 제한

- 사람이 직접 키보드·마우스로 플레이하는 수동 QA는 수행하지 않았다. 합성 F/ESC와 실제 UI 레이캐스트 경로를 대체 검증했다.
- 독립 플레이어 빌드/배포 환경의 글꼴과 장시간 플레이는 이번 실행에 포함하지 않았다. Editor 컴파일·PlayMode 통합·실제 Kitchen 로드까지 검증했다.
- 현재 튜토리얼 주문은 하나다. 다중 주문 본편 전체 화면이나 다른 스테이지 통합 완료로 확대해서 해석하지 않는다.
- 기존 GameFlowController 중복 타입/Cinemachine 경고는 이번 범위 밖으로 보존했다. 배달 컴파일 오류나 실패 테스트는 남아 있지 않다.
- 세로 화면은 가독성을 위해 재료 패널 최소 폭 190 Canvas 단위를 사용하므로 화면 너비의 20%를 넘을 수 있다.

## 7. Unity에서 확인하는 조작 순서

1. `Assets/Scenes/Tutorial_delivery.unity`를 직접 열고 Play한다. 처음 고객은 보이지 않아야 한다.
2. 상단 영수증 → 주문 목록 → 주문 선택. 음식/수량/총액은 보이고 요청사항만 흐린지 확인한다. 목록/닫기로 돌아온다.
3. 집 현관에 접근 → F → 옆의 작은 메뉴 확인. 범위를 벗어나거나 ESC로 닫았다 다시 연다.
4. 노크 또는 벨 → 고객 등장 대기 → 다시 F. 말 걸기 → 상단 영수증 상세에서 요청사항 확인. 대화 종료/이탈하면 다시 흐려진다.
5. 직접 전달 또는 문앞 배달 → 봉투 Hover로 오른쪽 재료 확인 → 봉투 선택 → 전달 확인. 다시 선택/닫기를 사용해도 실행한 호출 기록은 유지된다.
6. 확인 화면에서 전달 확정 → 봉투 이동/고객 반응/말풍선 → 필요 시 상세 결과 → 반응 확인 → 가게로 돌아가기. 남은 봉투는 한 개만 줄고 미니맵은 완료 표시다.
7. 씬을 다시 실행해 호출 없이 문앞 배달 → 봉투-03 → 확정하면 연습 주문의 성공 흐름과 집 안 고객의 결과 초상을 확인할 수 있다.
8. 다시 실행해 벨을 누르거나 봉투-01을 전달하면 실제 위반 이유와 실패 반응을 확인할 수 있다. 결과는 남은 봉투를 중복 차감하지 않는다.
9. Game View를 1280×900 / 1920×1080 / 720×1280으로 바꿔 메뉴 가장자리·가방·재료 패널·미니맵을 확인한다.

## 8. 남은 수동 작업과 실행 상태

- 필수 Inspector 연결/씬 저장/코드 구현 작업은 남아 있지 않다.
- 출시 전 수동 플레이 감각과 독립 빌드 QA는 위 제한 사항에 해당한다.
- Tutorial_delivery 빌드 목록/진입 설정은 요청대로 변경하지 않았다. Editor에서 직접 열어 Play한다. 기존 Kitchen 복귀는 자동화에서 확인했다.
- 테스트 Editor 프로세스는 정상 종료했고 기존 Unity Hub 프로세스는 유지했다.
- DeliveryExperienceSetup.Build 재실행은 레이아웃과 기본 등장 지연을 다시 적용하므로 이미 연결된 씬에서 재실행할 필요가 없다.


