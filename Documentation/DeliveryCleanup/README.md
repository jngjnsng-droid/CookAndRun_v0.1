# 튜토리얼 배달 미사용 참조 정리 · 2026-11-06

브랜치 `Deliver`, 시작 HEAD `3b993c2`. 기존 v4/v4.1/v4.2/Cutscene 미커밋 변경을 보존했다. 커밋·푸시·병합·스테이징·영상 녹화는 하지 않았다. 이번 정리는 화면/게임 규칙을 변경하지 않는다.

## 삭제한 파일

| 파일 | 근거 |
| --- | --- |
| `Assets/Sprites/Tutorial/Delivery/FirstPerson/Completed/SpeechBodyWithoutFixedTail.asset` 및 `.meta` | GUID `0ec0895a703c9f949a0952f2599307b0`의 외부 저장 참조 0개. Assets/Packages/ProjectSettings 전체에서 파일명·Sprite 이름의 실행/설정 참조 0개. 에디터 Crop 생성 호출에도 이 이름은 없다. 현재 말풍선은 `Closeup/RoundedSpeechBody.asset`이며, 이 Sprite는 이전 크롭 부산물이다. |

실제 삭제는 Sprite 1개와 대응 meta 1개(총 5,298 bytes)다. 원본 PNG와 현재 말풍선·꼬리는 보존했다. 사용자에게서 받은 원본 에셋 폴더는 변경하지 않았다. 시작 상태 및 삭제 직전의 정확한 사본은 `Library/DeliveryCleanup/BeforeStatus.txt`, `BeforeHashes.json`, `Removed/`에 있다. Library는 Git 보관 대상이 아니므로 재생성/삭제 시 이 사본은 사라질 수 있다.

## 조사 범위와 유지한 후보

`ReferenceScan.json`은 정리 전 파일별 조사다. Delivery/BackendB 관련 파일 211개의 GUID 및 문자열 참조를 기록했으며, 참조를 찾을 때는 Assets/ProjectSettings/Packages 전체를 검색했다. 문자열 0개만으로 C#이나 테스트를 미사용으로 판정하지 않았다. 이후 에디터의 조합 경로와 진입점, Resources 로딩, 테스트를 직접 대조했다.

Unity 의존성 검사는 튜토리얼/공통/Stage1 프리팹과 주방/아파트를 포함한 씬·프리팹 전체 18개를 대상으로 수행했다. 결과는 `UnityBefore.json`, `UnityAfter.json`이다. 전후 **모든 루트의 의존성이 동일**하다. Stage1_Delivery 및 Practice는 튜토리얼과 배달 관련 의존성 54개씩을 공유한다. 공통 가방·영수증·버튼·폰트·주인공 애니메이션은 유지했다.

| 남긴 항목 | 유지 이유 |
| --- | --- |
| `Closeup/Arm{0,1}Pose{0,3,4,5}.asset` 8개 | GUID 참조는 없지만 `DeliveryCloseupSetup.Half`가 `"Arm"+side+"Pose"+pose+".asset"`으로 로드한다. 단순 파일명 검색의 누락 사례다. |
| FirstPerson/Entrance/Completed/Closeup의 이전 PNG, 크롭 Sprite | 현재 씬/프리팹의 저장 필드, 원본 텍스처 참조 또는 이전 연결 도구에서 사용한다. 폴더 단위로 삭제하지 않았다. |
| AnimationPackV3의 문·손·NPC·봉투 | 현재 프로필의 기반 설정과 프리팹의 저장 참조, V3 예비 경로 및 테스트에서 사용한다. V3 partial에는 최신 경로도 호출하는 NPC·봉투 처리 함수가 있다. |
| AnimationPackV4의 handle grip 크롭 및 변형 컴포넌트 | 최신 Cutscene 경로에서는 꺼지지만 저장 참조, 비 Cutscene 예비 경로, 연결 도구/검사가 남아 있다. 비활성이라는 이유만으로 지우지 않았다. |
| `AnimationV41/TutorialMotionV41.asset`, `AnimationV42/TutorialMotionV42.asset` | 최신 씬의 직접 프로필은 아니지만 다음 버전 설정 도구가 이전 설정을 이름으로 로드한다. |
| `TutorialGroundDelivery.prefab` | `DeliveryMotionV4Setup`이 저장·연결하는 바닥 봉투 프리팹이다. |
| 이전 Setup/Review/Export 코드, 테스트/asmdef | MenuItem·CLI executeMethod 진입점 또는 자동 검색되는 테스트이며, 코드 호출 수 0만으로 폐기할 수 없다. 최신 코드의 예비 분기까지 완전히 폐기한다는 근거가 없으므로 유지했다. |
| `Resources/DeliveryUiArtwork.asset`, `DeliveryTextStyle.asset` | Resources 이름 로딩, Stage1 및 폰트 연결 도구/검사에서 사용한다. |
| `SoftWoodKnock.wav`, `BrassBell.wav` | 최신 저장 프로필/표시에서 노크·벨에 실제 연결돼 있다. 미사용이라고 확정할 음원은 없었다. |

참조 없는 것으로 확정할 수 있는 런타임 코드/음원은 발견하지 못해 삭제하지 않았다. 과거 작업 문서에 삭제한 Sprite를 언급한 부분은 당시 이력이며 현재 실행 참조가 아니므로 이력을 덮어쓰지 않았다.

## 실제 연결 경로

- `Tutorial_delivery.unity`의 Controller.Update → F → OpenOrder → firstPerson.Open → view 행동 메뉴. 취소/재진입/이동 잠금은 기존 Controller를 그대로 사용한다.
- 최신 `motionPack`은 `CutsceneV1/TutorialCutsceneMotion.asset`, `cutscenePack`은 `CutscenePack.asset`. 벨은 CallV4 → CallV41 → BellCutscene, 새 손/눌림 종/BrassBell 및 Cutscene 문 순서를 사용한다.
- 노크는 CallV41의 v4 포즈/접촉 소리, 직접 전달은 HandoffV4 → HandoffV41 → HandoffRigidV42, 내려놓기는 PlaceV4 → PlaceRigidV42로 연결된다.
- 기존 선택/확인/판정이 수락된 뒤 PresentDelivery → DeliverV4로 표시한다. 직접 전달은 실제 결과의 반응 → CloseDoorV41 → Cutscene 문 역순 → 완전 닫힘 → 횡스크롤 복귀다. 문 앞 배달에는 NPC 수령/닫기를 추가하지 않는다.
- Core 판정·호출 기록·소비·정산·시간 정책과 Controller/View/런타임 코드는 이번 정리에서 수정하지 않았다.

## 검증 결과와 제한

- Unity 6000.0.65f1 batch 컴파일 및 의존성 감사 성공: `AuditBefore-Retry.log`, `AuditAfter.log`. 최초 감사 실행은 다른 Unity 인스턴스 사용 중 오류로 실행되지 않았고, 재시도 후 정상 종료했다.
- 전체 씬·프리팹 18개의 누락 스크립트 0개. 모든 비활성 자식도 검사했다. 씬·프리팹 Component 및 ScriptableObject의 ObjectReference 검사에서 **배달 관련 누락 0개**.
- 전역 설정에는 기존 누락 후보 7개가 있다: `Assets/Settings/Lit2DSceneTemplate.scenetemplate`의 dependency 1개, `Renderer2D.asset`의 probeVolume 디버그 셰이더/메시/텍스처 6개. 해당 파일의 시작/종료 SHA가 같고 삭제 GUID와 무관하다. 범위 밖 설정은 고치지 않았다. 따라서 프로젝트 전체 깨진 참조가 0개라고 보고하지 않는다.
- `DeliveryCutsceneTests` **2/2 통과**, `PlayResults.xml`/`Play.log`. 현재 저장 씬을 실제 Play한 자동 입력 테스트다. 벨 버튼 → 접촉/눌림/AudioSource → 문 열림 → 직접 전달 → 실제 오배달 판정 → angry 유지/문 닫힘 → 월드 복귀, 이동 복구, 봉투 1개 소비·완료 이벤트 1회를 확인했다. 저장 프리팹/에셋 참조도 검사했다.
- 기존 테스트가 남기는 내부 정지 화면 3개는 `Library/CutsceneV1`에 있으며 Open/Closing을 열어 확인했다. 영상/오디오 녹화는 하지 않았다. 네이티브 수동 F 입력, 정상 반응 분기, 노크/문 앞 배달의 추가 재생과 전체 회귀는 이번에 실행하지 않았다. 이 경로들의 코드·참조는 변경하지 않았다.
- 테스트 후 TimeManager를 시작 사본과 동일하게 복구했다. `Verification.json`의 삭제 2개를 제외한 시작 Assets/Packages/ProjectSettings 파일 해시는 전부 동일하다. 기존 사용자 씬·프리팹·코드·에셋 변경은 그대로다. 새 작업 파일은 감사 도구 `DeliveryReferenceAudit.cs/.meta`와 본 기록뿐이다.

다음 수동 확인: `Assets/Scenes/Tutorial_delivery.unity` Play → 현관 F → 2 벨 → 1 직접 전달 → 봉투 선택/최종 확인 → 문 완전 닫힘/이동 복구. 기본 주문이 문 앞 요청이므로 직접 전달은 angry가 정상이다. 더 큰 정리를 원할 때 가장 먼저 할 일은 예전 Setup/예비 표시 경로를 폐기할 범위를 결정하는 것이다. 현재는 실제 참조가 남아 있어 안전 삭제 대상으로 분류하지 않았다.

감사 도구는 `CookAndRun.Delivery.Editor.DeliveryReferenceAudit.Run`으로 재실행할 수 있다. `CNR_DELIVERY_AUDIT_OUTPUT` 환경변수로 JSON 출력 경로를 지정한다. 감사는 씬·프리팹을 열어 읽지만 저장하지 않는다.
