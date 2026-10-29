# 배달 시스템 작업 상태

기록일: 2026-10-29 (Asia/Seoul)
상태: **재개 작업 완료. 구현·씬/공통 UI 연결 저장, 최종 배달 자동화 테스트 24/24 통과.**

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
