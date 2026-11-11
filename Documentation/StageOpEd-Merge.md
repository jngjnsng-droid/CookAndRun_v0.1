# stage_op_ed → stage2 병합 검증 · 2026-11-11

## 병합 결정

- 현재 학교 수정은 `567441e`로 먼저 보존하고 `origin/stage_op_ed`의 `99824f4`를 병합했다. 원격 푸시는 하지 않았다.
- 사용자 답변: 수동 클리어 버튼 대신 자동 엔딩, 선택 지도는 `stage_op_ed`의 새 원화 사용.
- 학교의 180초/목표 30,000원/주문당 10,000원, 주문 다양성, 걷기 전용, 3인칭 은신, 노크 후 또는 조용히 문 앞 배달, 발각 시 전체 실패·재도전을 유지했다.
- 학교 오프닝은 `Stage2_Start`의 실제 학교 Run을 거쳐 주방에 진입한다. 첫 학교 주문은 연출 완료 후 한 번 생성된다. 엔딩 완료 후 클리어·해금·결과를 한 번 기록하며 보상을 중복 지급하지 않는다.
- Windows의 `Stage2`/`stage2` 폴더 충돌은 새 연출 에셋을 `Assets/Sprites/Stage2/Cinematics`에 배치해 해결했다. 원본 PNG와 GUID를 모두 보존하고 에디터 연결 경로를 갱신했다. 기존 학교 원화도 남아 있다.

## 검증 결과

Unity 6000.0.65f1의 별도 복사본에서 숨김 창·무음으로 실행했다. 검증용 productName을 분리해 사용자 저장값을 건드리지 않았다. 최신 결과 기준 고유 **53개 전부 통과**했다.

| 검사 | 통과 |
| --- | --- |
| SceneTransitionTests | 2/2 |
| Stage1CustomerInteractionTests | 7/7 |
| Stage1DeliveryTests | 12/12 |
| Stage1EndingTests | 5/5 |
| Stage1FoodJudgementTests | 3/3 |
| Stage2EndingTests | 7/7 |
| Stage2OpeningTests | 4/4 |
| Stage2SchoolTests | 7/7 |
| StageFailureScreenTests | 1/1 |
| StageSelectionAppearanceTests | 2/2 |
| StageSelectionTests | 3/3 |

- 첫 실행 25개 중 19개 통과. 엔딩 6개는 검사 준비 중 빈 가방의 출발 버튼 제한으로 실패했다. 검사에서 학교 씬을 직접 로드하고 실제 봉투/정산을 준비하도록 수정했으며 게임의 출발 제한은 바꾸지 않았다.
- 회귀 재실행은 35개 중 34개 통과했다. 기존 손님 검사 하나가 세 번째 배달 후 새 주문을 기대하던 부분을 승인된 자동 엔딩으로 수정하고 해당 항목을 재검증했다. `summary.json`은 동일 테스트의 최신 결과만 집계하고 세 XML은 초기 실패 이력을 포함해 보존한다.
- 전체 오프닝·엔딩, 스킵·재진입, 이전 토큰/중복 완료 거부, 시간 종료 성공/실패, 첫 주문 단일 생성, 학교 세 건의 30,000원 정산과 3번 해금, 발각 실패/재도전, 기존 Stage1 상호작용을 검사했다.
- 원화 바이트/GUID 보존, Git 충돌 표식·대소문자 중복 경로, 에셋 GUID 중복도 확인했다.
- 별도 실행 파일 빌드, 스피커 청취, 사용자의 수동 전체 플레이는 수행하지 않았다.

결과: [집계](StageOpEdMergeValidation/summary.json), [첫 실행](StageOpEdMergeValidation/merge-tests.xml), [회귀·재실행](StageOpEdMergeValidation/regression-tests.xml), [손님 최종 검사](StageOpEdMergeValidation/customer-final.xml).

## 병합본 렌더 확인

오프닝 뒤 주방 03:00, 새 지도에서 학교 클리어 표시, 엔딩 리뷰/최종 30,000원·3건 성공 결과를 확인했다.

![학교 오프닝](StageOpEdMergeValidation/SchoolOpening.png)
![학교 주문 시작](StageOpEdMergeValidation/SchoolOrdersReady.png)
![새 지도 클리어](StageOpEdMergeValidation/SchoolClearMap.png)
![학교 엔딩 리뷰](StageOpEdMergeValidation/SchoolEndingReviews.png)
![학교 엔딩 결과](StageOpEdMergeValidation/SchoolEndingResult.png)
