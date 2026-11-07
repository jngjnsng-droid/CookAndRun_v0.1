# 2026-11-03 튜토리얼 1인칭 검증

Unity `6000.0.65f1`, 브랜치 `Deliver`에서 실행했다. 시작 시 미커밋 변경은 없었다. 커밋·푸시·병합은 수행하지 않았다.

## 실행 결과

- 신규 `DeliveryFirstPersonTests` 3개 통과. 저장된 씬/프리팹 참조와 STAGE1 분리, 메뉴 취소·재진입, 노크·벨, 일시정지, 비활성화·재개, 직접 전달, 문 앞 배달, 실제 판정 이유, 중복 소비/이벤트 방지, 같은 배달 씬의 이동 화면 복귀를 검증했다.
- 전체 EditMode Test Runner에서 **132개 실행, 130개 통과**: `FinalRegression.xml`. 남은 2개는 기존 숨겨진 `primary` 확인 버튼의 활성 상태를 검사하던 기대값이었다. 새 `returnButton`을 검사하도록 갱신한 뒤 `DeliveryArtworkTests` **4개 모두 재실행 통과**: `ArtworkRetest.xml`.
- 최신 결과를 테스트 이름별로 합친 `VerificationSummary.json`: **132개 중 132개 통과, 미해결 실패 0개**. 이는 한 번의 전체 실행에서 132개가 모두 통과했다는 의미가 아니다. 원본 XML은 각각 보존한다.
- 전체 실행에는 BackendA, 조리·포장·가방의 원자적 인계, 음식/요청 위반 판정, 중복 정산 방지, STAGE1 왕복/시간/마감/재도전, 영수증·미니맵·숫자키/F/Esc/마우스 라우팅 검증이 포함된다.

## 에셋·씬 보존

- `AssetAudit.json`: 제공 원본 32/32개가 원본 manifest SHA-256과 일치한다. 재실행은 프로젝트 루트에서 `python Documentation/DeliveryValidation/FirstPerson/audit_assets.py`.
- 신규 복사 PNG는 배경·손·정면 NPC·말풍선 4개다. 문·문틀·출입구·봉투·버튼·가방·영수증은 동일 해시의 프로젝트 에셋을 재사용했다. 기존 Sprite 파일/.meta/GUID를 변경하지 않았다.
- 기존 씬 오브젝트 ID 제거 0개. 기존 수정 대상은 Controller/View의 새 참조와 Canvas 자식 목록이다. 나머지는 추가된 튜토리얼 표시 오브젝트다.
- STAGE1 씬과 공통 DeliveryPresentation 프리팹은 변경하지 않았다. 테스트가 자동 갱신한 기존 PNG와 TimeManager 설정은 시작 상태로 복원했다. 이번 실행의 참조 캡처는 `RegressionCaptures`에 따로 보관했다.

## 화면 확인과 제한

Unity 그래픽 장치를 사용하는 배치 Play Mode에서 Canvas를 실제 렌더링했고, UI 레이캐스트의 최상위 대상에 포인터 클릭을 전달해 버튼 경로를 검증했다. `../FirstPersonClosed.png`, `../FirstPersonKnock.png`, `../FirstPersonBell.png`, `../FirstPersonCustomer.png`, `../FirstPersonHandOff.png`, `../FirstPersonDoorSuccess.png`, `../FirstPersonDoorFailure.png`가 대표 캡처다. NPC 수령/성공·실패 표정과 영수증·가방·해상도별 캡처는 `RegressionCaptures/Documentation/DeliveryValidation`에 있다.

실제 에디터 창에서의 수동 Game View 키보드·마우스 조작, 독립 플레이어 빌드, 장시간 플레이는 수행하지 않았다. 프로젝트/패키지에 재사용할 음원이 없어 무음이며 효과음 연결 필드를 남겼다. 기존 동명 GameFlowController의 CS0436 경고는 남아 있다.

실행 순서와 표시 연결은 [FirstPerson-Delivery.md](../../FirstPerson-Delivery.md)를 참고한다.
