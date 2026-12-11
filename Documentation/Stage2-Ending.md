# 2스테이지 엔딩 연결

## 실행 경로와 판정

현재 2번은 `ProgressionSettings`의 목표 금액/정확도를 사용한다. 정산이 확정된 뒤 `PublishStage1Settlement()`가 현재 챕터 번호를 보고 `TryClearStage2()`로 엔딩을 예약한다. 목표/정확도가 충족되면 마지막 배달 직후 시작한다. 학교의 확정 설정은 목표 30,000원, 주문당 10,000원이므로 감액 없는 경우 세 번째 배달에서 시작한다. 주문 수를 엔딩 조건으로 하드코딩하지 않으며 추가 보상은 지급하지 않는다.

시간 종료로 먼저 성공 결과가 계산된 경우에도 결과 화면/해금/`ChapterEnded`를 보류하고 같은 엔딩을 실행한다. 금액 미달 실패는 기존 실패 흐름을 유지한다.

예약 → 입력/시계 잠금 → 짧은 암전 → 기존 Kitchen 복귀 → 리뷰/기합 연출 → 암전 → `CompleteStage2Ending(RunId)` → 기존 성공 결과창 순서다. 기존 결과창의 선택 화면 연결을 유지하며 다음 스테이지를 자동 시작하지 않는다. 주문 정산 수익은 이미 지급된 금액이며 엔딩에서 추가 지급하지 않는다. 클리어 기록/3번 해금/결과 이벤트는 완료 때 한 번만 처리한다.

`IsEndingPending`은 1·2번 공통 잠금이며 기존 `IsStage1EndingPending`은 1번 예약 조회로 유지한다. 공통 로더는 엔딩의 자체 암전 아래 주방을 로드하며 오토바이 로딩을 겹치지 않는다. B는 다음 주문 생성과 NPC 반응을 중단하고 HUD/결과 패널은 엔딩 종료까지 숨긴다.

## 연출과 시간

자동 진행이며 모든 연출은 `Time.unscaledDeltaTime`을 사용한다. 입력/조리/배달과 제한 시간은 멈추며 Time.timeScale=0에서도 실행된다. 기존 말풍선/한글 폰트/자동 대사 진행 형식을 사용하고 타이핑 효과는 추가하지 않았다.

- 1~2번: 숨 돌리기·땀 닦기.
- 3~4번: 휴대폰을 꺼내며 카메라 확대. “정신없이 일만 하다 보니까 리뷰를 챙겨보지 못했네…” 2.6초.
- 5~6번: 놀라기·다시 확인. “어…? 리뷰가 이렇게 많이?!” 1.6초.
- 휴대폰 상단을 0.8초 보여준 뒤 동그란판다 → 배고픈참새 → 해피쿼카 순서로 카드 등장. 각 카드 0.3초 등장 + 2.6초 읽기. 앞 카드가 위로 밀려 일부 남고 마지막에 조금 더 스크롤한 뒤 정지한다.
- 7~9번: 뿌듯한 미소 → 휴대폰 내리기/넣기.
- 10번: “좋아! 앞으로 이렇게만 하자!” 1.8초.
- 11~12번: “아자아자!”에 맞춘 두 박자. Scale은 그대로 두고 월드 Y 위치를 0.045만큼 작게 움직인다.
- 마지막 웃는 자세 1초 → 1.2초 암전 → 결과창.

기본 설정 합계 약 **24.9초**(씬 로딩 제외). Space를 1.5초 길게 눌러 어느 시점이든 스킵할 수 있으며 주방 로딩을 마친 뒤 결과로 연결한다. 같은 토큰의 중복 완료나 이전 회차 콜백은 무시한다.

## 원본 검사와 에셋

- 캐릭터: 제공된 `좋은 리뷰에 주먹 불끈-1.png`, 1448×1086, 4×3의 362px 셀. 실제 동작을 확인해 행 우선으로 연결했다. 9번 그림에는 아직 휴대폰이 살짝 보이므로 원본 그대로 사용하고 10번 전환에서 사라진다. 11~12번은 차이가 작아 위치 이동 두 박자로 보완한다.
- 모든 프레임은 100 PPU/동일 X/Y 배율. 발 아래 15px의 실제 접촉 범위 중심을 X 피벗으로 사용하고 바닥 y=315~317을 Y 피벗에 반영했다. 원본의 행 내 좌우 위치 차이를 피벗으로 보정하며 그림 크기는 프레임별로 정규화하지 않는다.
- 휴대폰 후보 3장 중 빈 목록 영역이 넓은 `우리 가게 리뷰 앱 화면-3.png` 한 장을 선택했다. 1024×1536 원본의 갈색 배경과 테두리를 보존하고 어두운 갈색 배경 위에 배치한다. 배경 제거/원본 픽셀 수정은 하지 않았다.
- 카드: `픽셀 아트 리뷰 카드 3종-2.png`, 1214×1295. 원본 좌상단 기준 `(104,39,1007,378)`, `(104,458,1007,380)`, `(104,877,1007,380)`으로 경계 여백을 포함해 분할했다. 닉네임·별점·리뷰 문구는 원본을 그대로 표시하며 Text를 중복 생성하지 않는다.
- `새 리뷰 28개`/5.0은 휴대폰 이미지 속 연출이다. 주문·리뷰 데이터 28건을 만들지 않는다.
- Point/압축 None/Mipmap 끔/NPOT 보존/최대 4096. 기존 씬/프리팹과 원본 PNG는 재저장하지 않는다.

## UI와 Inspector

`Assets/Resources/Stage2EndingSettings.asset`에 캐릭터 12장, 선택 휴대폰, 카드 3장, 기존 `04-order-paper` 카드 효과음을 연결했다. 별도 놀람 전용 음원이 없어 `surpriseSound`는 None이며 무음으로 정상 진행한다. 새 수동 연결은 필요 없다.

- `frameSeconds`: 프레임별 유지 시간(11·12번은 각각 기합 한 박자). `checkDialogueSeconds / surpriseDialogueSeconds / resolveDialogueSeconds`: 대사 시간.
- `phoneHeaderSeconds / cardEnterSeconds / cardReadSeconds / listFinalMoveSeconds / listFinalHoldSeconds`: 리뷰 시간.
- `cameraPadding / zoomSeconds / characterScale / actorOffset`: 구도와 캐릭터 크기·위치.
- `frameSeconds[10..11] / cheerLift / finalHoldSeconds / finalFadeSeconds`: 두 박자와 마무리.
- `phoneScreenFraction / phoneBackdrop`: 화면 크기·배경. 휴대폰은 AspectRatioFitter의 FitInParent로 전체 비율을 보존한다.
- `reviewViewportMin / reviewViewportMax`: 휴대폰 내 빈 영역의 정규화 좌표. RectMask2D로 목록만 잘라내며 상단 제목/평점은 고정한다.
- `cardCenterY / cardStep / cardRise / listFinalScroll`: 카드 정렬·스크롤. 카드 자체도 종횡비를 보존한다.
- `surpriseSound / cardSound`와 볼륨은 선택 사항. None이면 무음. 휴대폰 누락 시 캐릭터 연출만 진행하고, 필수 캐릭터 누락 시 주방 복귀 뒤 결과로 안전하게 연결한다.
- 재연결 메뉴: `CookAndRun > Stage 2 > Connect Ending Assets`. 기존 타이밍/대사/선택 효과음 조정값을 보존한다.

## 변경 파일

- 프론트 신규: `Assets/Codes/Opening/Stage2Ending.cs`, `Stage2EndingSettings.cs`.
- 에셋 연결: `Assets/Codes/Editor/Stage2EndingSetup.cs`, `Assets/Resources/Stage2EndingSettings.asset`, 사용한 stage2 PNG 세 장의 임포트 메타.
- A: `Assets/Codes/BackendA/Runtime/GameFlowController.cs`, `GameplayLoadingBridge.cs` — 예약/공통 잠금/주방 복귀/한 번 완료/성공 결과 보류.
- B: `Assets/Codes/BackendB/Runtime/Stage1Run.cs`, `Stage1DeliveryController.cs`, `Stage1HUD.cs` — 엔딩 중 주문/반응/결과 표시 차단.
- 전환: `Assets/Codes/Presentation/SceneTransition.cs` — 2번도 자체 암전 아래 주방 복귀.
- 테스트: `Assets/Tests/BackendA/Editor/Stage2EndingTests.cs`.
- 문서: 이 문서, `Documentation/BackendA-Integration.md`, `Stage2EndingValidation` 결과/캡처.

## 검증 범위

자동화는 별도 프로젝트 복사본 Unity 6000.0.65f1에서 실행한다. 학교 세 건 배달의 목표 달성, 정상 전체 재생, 주방 복귀 중/리뷰 중 스킵, 휴대폰·선택 효과음 누락, 금액 미달 실패, 시간 종료 성공의 결과/해금 보류, 완료 중복 거부, 추가 보상 없음, 카드 순서/마스킹/이미지 비율을 검사한다.

학교 통합 후 최신 결과는 [StageOpEd-Merge.md](StageOpEd-Merge.md)를 따른다. 아래 수치는 병합 전 엔딩 브랜치 기록이다. 자동 검증은 실제 키보드 수동 전체 플레이나 스피커 음량 청취를 대신하지 않는다.

최종 검증: 엔딩 전용 **7/7 통과**(`EndingTests.xml`), 1번 엔딩·2번 오프닝·주문·소개 흐름을 포함한 **20/20 통과**(`RegressionTests.xml`). 기합의 프레임별 시간 설정 정리 후 전체 재생 **1/1 재통과**(`FinalPlayback.xml`). 1280×720, 1024×768, 720×1280의 휴대폰/리뷰 캡처와 대사/기합/성공 결과 화면을 확인했다. `git diff --check` 통과.

엔딩만 미리 보려면 Unity Test Runner의 EditMode에서 `Stage2EndingTests.FullEndingShowsThreeReviewsThenCommitsSuccessOnce`를 Run Selected하고 Game 탭을 본다. 테스트는 준비와 배달 정산을 자동 처리하며 종료 후 Play 모드를 끝낸다.
