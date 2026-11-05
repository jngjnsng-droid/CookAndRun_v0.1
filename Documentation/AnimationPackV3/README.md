# 실제 Delivery_Animation_Assets_v3 연결 · 2026-11-05

`Deliver` / HEAD `c83c00a`. 작업 시작 당시의 수정·미추적 파일을 유지했다. 커밋·푸시·병합·스테이징하지 않는다. 시작 상태와 수정 전 주요 파일은 `Library/AnimationPackV3/BeforeStatus.txt`, `Before/`에 보관했다.

## 저장된 연결

- 씬: `Assets/Scenes/Tutorial_delivery.unity`
- 프리팹: `Assets/Prefabs/Tutorial/Delivery/TutorialFirstPersonPresentation.prefab`
- 표시 전용 설정: `Assets/Sprites/Tutorial/Delivery/AnimationPackV3/DeliveryAnimationPack.asset`
- 설치/재연결: `CookAndRun > Delivery > Connect Downloaded Animation Pack v3` (`DeliveryAnimationPackSetup.Build`). 예전 `Apply Cute Closeup`/`Complete Tutorial Handoff And Exit`를 재실행하면 이전 팩으로 되돌아가므로 이번 팩에는 사용하지 않는다.

원본 위치는 `C:/Users/김재우/Documents/Codex/2026-11-03/new-chat/outputs/Delivery_Animation_Assets_v3`다. README와 manifest, References의 실제 화면·원래 맵·복장 및 실제 PNG를 확인했다. PNG 5장은 원본 SHA256 그대로 복사했다. Props의 봉투는 기존 `Assets/Sprites/Common/Delivery/Process/delivery_envelope.png`와 동일하여 텍스처를 재사용하고 별도 Sprite 참조만 만들었다. 원본·이전 보완본·기존 GUID는 보존한다. Preview 합성본은 사용하지 않는다. [해시/컨트롤러 보존 검사](PreservationAudit.json).

manifest의 Unity Rect 전체를 사용한다. NPC는 1254×1254이며 셀 폭/높이 313·314를 그대로 유지한다. 개별 타이트 크롭이나 종횡비 변경은 하지 않는다. NPC 피벗은 실제 머리 수평 중심과 발 바닥을 등록하고, 문은 실제 왼쪽 경첩을 등록한다. 문 전체 셀에 같은 균일 배율을 사용하고 배경 개구부의 마스크에 넣었다.

`porch_open_base.png`가 유일한 현관 배경이다. 기존 DarkDoorway/ForegroundFrame 및 월드 TutorialEntrance 덧그림은 비활성화했다. 원래 월드 집·문과 현관 상호작용 기준점은 보존한다. NPC는 가까운 구도로 배치했으며 다리는 화면 아래로 자연스럽게 이어진다. 기존 상반신 그림의 절단면을 숨긴 방식이 아니다.

## 표시 흐름과 게임 상태

새 표시 코드는 `DeliveryFirstPersonAnimationV3.cs`, 설정은 `DeliveryAnimationAssetPack.cs`다. 기존 Presentation에서 새 팩이 연결된 튜토리얼에만 분기한다. 공통/STAGE1에는 새 팩을 연결하지 않는다.

노크 0~7과 문 열림 0~7, 닫힘 7~0을 재생한다. 전달 0~7은 한 셀에 양팔이 있으므로 한 Image만 사용하고 이전 RightShortArm/좌우 분할 Sprite를 중복 표시하지 않는다. 별도 봉투는 손의 접점을 따라 움직인다. NPC 0~3에서 준비·접촉한 뒤 3→4와 동시에 별도 봉투를 숨기고 그려진 봉투로 전환한다. 빈손 4~7 회수 후 실제 판정의 5/6 반응을 표시하고 8→9→10→11 회전, 12~15 보행 반복, 실내 오른쪽 깊이 방향 이동 및 문틀 뒤 완전 가림, 문 닫힘 완료, 월드 복귀로 이어진다.

Controller의 기존 승인·호출 기록·봉투 revision 검사·단일 소비·결과 이벤트·A 완료 통지는 변경하지 않았다. 애니메이션 코드에서 주문·재화·소비·정산을 호출하지 않는다. scaled deltaTime을 사용하므로 명시적 일시정지는 유지하고 비활성화/재개도 기존 Controller가 처리한다. 호출 없는 문 앞 배달에는 NPC 수령·회전·보행을 재생하지 않는다. 주방 복귀는 기존 별도 버튼/동선을 유지한다.

반응/말풍선/기존 UI의 Cafe24 Ssurround 글꼴을 유지한다. 요청 원문과 실제 감액 사유를 표시하며 임의 금액을 추가하지 않는다.

## 검증 자료

초기 연결 검증 `Focused-Retry.xml`: 3/3 통과. 정확한 Rect/저장 참조, 노크·문 8프레임 재생, 실제 씬의 전달~닫힘~월드 복귀를 확인했다. 초기 설치 저장 순서 오류와 테스트 어셈블리 참조 오류는 각각 수정 후 재실행했다. 실패 로그도 보존한다.

전체 회귀 및 최종 화면 검증 결과는 이 문서의 최종 검증 항목에 별도로 기록한다. 단순 PNG 확인을 플레이 검증으로 간주하지 않는다.

## 조작과 제한

`Tutorial_delivery`를 열고 Play → 원래 집 문 앞까지 이동 → F → 1 노크 또는 2 벨 → NPC 등장 후 1 직접 전달 → 봉투 선택 → 최종 확인 → 회수·반응·회전·실내 보행·문 닫힘 후 자동 월드 복귀. 취소·재진입 시 기존 노크/벨 기록을 유지한다. 호출 없이 3을 고르면 문 앞 배달이다. 기본 연습 주문은 문 앞 배달 요청이므로 직접 전달하면 요청 위반 반응이 정상이다. 성공/실패는 실제 음식·요청 판정을 따른다.

새 팩에는 벨 손가락 시트와 음원이 없다. 벨은 기존 짧은 맨손 포인팅 Sprite를 재사용한다. 프로젝트에도 적합한 오디오 파일이 없어 무음이며 기존 `knockSound/bellSound/deliverySound` 연결 지점은 남겨 두었다. PNG 재생성이나 원본 수정은 하지 않았다. 원본 Props 봉투와 NPC에 그려진 봉투는 세부 실루엣이 완전히 같은 그림은 아니며, 교체 시 실제 불투명 접점/크기를 맞춘다.
