# Deliver2 → Deliver 선택 통합 · 2026-11-04

이 문서는 첫 통합(`89a7de6`)의 기록이다. 이후 새 푸시와 폰트의 최신 상태는 [추가 통합 기록](../Deliver2FontIntegration/README.md)을 우선한다.

기준 `Deliver`는 `c83c00a299a74764497163d8a766dfe6a10c6217`, 가져온 원격 최신 `origin/Deliver2`는 `89a7de629d24b1ad8b60037fc7beb0167ced1fd4`다. `git fetch origin Deliver2`로 확인했다. 공통 기준은 `2e84c2d`다. 시작 시 작업 트리는 깨끗했다. 커밋·푸시·병합 커밋을 만들거나 인덱스에 스테이징하지 않고 **Deliver 작업 트리**에 반영했다.

## 반영 범위

- 버거 조립 초안/슬롯/패티 예약·완성 처리, 조립 오버레이와 주방 복귀, 기존 프리팹/씬 연결.
- 튀김 상태의 씬 왕복 유지, 포장 창에서 실제 음식 상세 보기, 그릴/패티/재고 연결.
- 공통 씬 전환과 로딩 애니메이션, 메뉴 및 스테이지 초기화 시 전환 완료 대기.
- 가방의 봉투 선택 상세 고정, 음식별 실제 구성 조회, 짧은 봉투 표시 이름, 한글 본문/확인 창/정산 가독성, 주방 출발 버튼 표시.
- 실제 확정된 정산을 읽는 `SettlementSummary`, 새 UI의 `InteractionTarget` 표시 계약. 두 컨트롤러의 기존 F 진입 기준과 같은 현관을 반환하도록 결합했다.
- 관련 리소스/폰트/라이선스/테스트/연결 문서. 개인 편집기 설정 `.vscode/settings.json`은 반영하지 않았다.

## Deliver에서 유지한 배달

- `Tutorial_delivery.unity`, 전용 `TutorialFirstPersonPresentation.prefab`, 튜토리얼 배달 에셋, `DeliveryFirstPersonPresentation`, `TutorialEntrancePresentation`, V3 설치 코드는 기준 Deliver와 동일하다.
- 튜토리얼의 현관 F 진입/거리, 숫자키·마우스 공통 경로와 중복 입력 거부, 호출 기록/취소, 가방·확인, 수령/팔 회수/반응/퇴장/문 닫힘/횡스크롤 복귀를 유지했다. `TutorialDeliveryController` 변경은 표시용 읽기 전용 속성 2개뿐이다.
- STAGE1의 현관 탐색/진입/직접 전달 거리, 완료 현관 처리, 호출/가방/판정/소비/정산/반응 타이밍은 Deliver 경로다. 컨트롤러에는 정산 읽기 속성을 추가하고 이전 결과 상세 버튼의 중복 표시 리스너만 제거했다.
- Deliver2의 NPC 중심 F 진입 거리, 완료 현관 메뉴 차단, 월드 봉투 크기/위치 변경, 직접 전달 연출 대상/대기 시간 변경은 제외했다. 관련 테스트도 Deliver 계약과 새 UI 표시를 함께 검사하도록 결합했다.
- 새 공통 UI가 튜토리얼의 1인칭 메뉴/HUD/말풍선 구도를 덮지 않도록 기존 분기를 보존했다. 튜토리얼에 STAGE1의 큰 정산 결과 창을 새로 적용하지 않았다.

## 검증 상태

Unity `6000.0.65f1` 컴파일 오류 없음. 에셋 `.meta` GUID 중복 0개. `git diff --check` 통과. [보존 비교](PreservationAudit.json)에서 배달 Core/1인칭 파일 및 두 Controller의 상호작용 로직 보존을 확인했다.

- `Regression.xml`: 전체 **142개 실행, 141개 통과, 1개 실패**. 새 조립 슬롯/패티 예약, 주방/튀김/포장/씬 전환, BackendA 진행/시간/정산, 기존 1인칭 배달 단계/중단/재개/중복 소비 방지, STAGE1, UI 레이캐스트와 화면 비율을 포함한다.
- 실패는 Deliver2 검사가 노크 직후 메뉴가 닫혀 있다고 가정한 부분이다. Deliver는 노크 완료 후 직접 전달 메뉴를 유지한다. 게임 코드는 바꾸지 않고, 메뉴 유지 확인 → 닫기 → 호출 기록 보존 → 문 반경 밖 진입 거부 → 현관에서 F 재진입을 명시하도록 검사를 결합했다.
- `InteractionRetest.xml`: 해당 **1개 재실행 통과**. [테스트별 최신 집계](VerificationSummary.json)는 **142/142 통과, 미해결 실패 0개**다. 한 번의 전체 실행에서 142개가 모두 통과했다는 뜻은 아니며 원본 XML을 모두 보존한다.
- 실제 Play 렌더 자료: [버거 초안 슬롯](Captures/BurgerDraftSlots.png), [포장 음식 상세](Captures/PackingFoodDetails.png), [기존 1인칭 전달](Captures/PreservedFirstPersonHandoff.png), [STAGE1 정산](Captures/Stage1Settlement.png), [튜토리얼 F 안내](Captures/TutorialFPrompt.png).
- 독립 플레이어 빌드와 네이티브 키 입력 수동 검토는 이번 통합에서 수행하지 않았다. 기존 CS0436 동명 타입 경고가 남아 있다. 이전 작업 문서의 직접 입력 검토 제한을 이 자동 검사로 통과 처리하지 않는다.

기존 검증 이미지/보고서 364개는 `Library/Deliver2Integration/BeforeCaptures`에 먼저 보존했다. 테스트가 변경한 기존 캡처 46개와 새 원본 캡처 157개는 `Library/Deliver2Integration/GeneratedCaptures`에 따로 보존했다. 기존 캡처 46개 및 TimeManager의 에디터 자동 변환은 시작 시점 파일로 복원했다. 위 대표 화면 5개는 이번 검증 폴더에 남겼다. 선택 통합의 원본/공통 기준/텍스트 충돌 전 사본도 `Library/Deliver2Integration`에 있다.

## 확인 경로

기존 MainPlay → Kitchen → 버거 조립/포장 → 튜토리얼 배달 흐름을 사용한다. 배달만 확인하려면 저장된 `Assets/Scenes/Tutorial_delivery.unity`를 Play하고 현관 F → 노크/벨 → 직접 전달 → 봉투 선택/확정 → 수령/회수/퇴장/문 닫힘/이동 복귀를 따른다. 호출 없이 문 앞에 두기는 별도 경로다. 본편은 기존 Stage1_Start/Stage1_Delivery 및 Practice 씬을 사용한다.
