# 1스테이지 엔딩 연결

## 동작

실제 배달 세 건을 정산하고 기존 목표 금액을 채우면 자동 시작한다. 마지막 전달 직후 엔딩으로 넘어가므로 마지막 NPC의 별도 결과 확인 버튼은 기다리지 않는다. 입력/조리/영업 시간을 잠그고 주방으로 복귀한 뒤 기쁨(팔을 펼친 자세에서 말풍선 3초) → 피로/하품(졸음 대사 2초)/쓰러짐 → 수면 → 서서히 암전 → 휴대폰 화면 페이드 인 → 리뷰 → 암전 → 기존 성공 결과창으로 이어진다. 추가 보상은 없다.

세 건을 마쳤지만 감액 때문에 목표에 미달한 경우에는 기존 추가 주문과 제한 시간 규칙을 유지한다. 첫 세 건으로 목표에 도달하면 새 주문 묶음을 만들지 않는다.

Space를 1.5초 길게 눌러 스킵할 수 있다. 로딩 도중 스킵해도 주방 복귀를 마친 뒤 완료하며, 같은 회차의 중복 완료 요청은 무시한다. 기존 오프닝에는 공통 컷신 타임라인/스킵 API가 없어 기존 코루틴·플레이어 캡처/복원·카메라 제어 구조를 따르고, 공통 씬 로더를 재사용했다.

## Inspector

`Assets/Resources/Stage1EndingSettings.asset`에 모든 참조를 연결했다. 씬 수동 부착은 필요 없다.

| 항목 | 초기 설정 |
| --- | --- |
| characterFrames | 제공 캐릭터 12프레임, 좌상단부터 행 우선 |
| phoneBefore / phoneAfter | 제공 휴대폰 알림 전/후 |
| notificationSound | 기존 `22-order-arrived.wav` 1회 재사용; 교체/해제 가능 |
| fadeSeconds / zoomSeconds / finalFadeSeconds | 0.45 / 1 / 1.2초 |
| durationMultiplier | 기본 연출 시간 ×1.25 (대사 제외) |
| dialogueSeconds / sleepSeconds | 기쁨 대사 실제 3초 / 수면 기본 1.8초 |
| sleepyDialogueSeconds | 하품 후 대사 실제 2초 (배율 제외) |
| sleepFadeSeconds | 기본 1.2초 ×1.25 = 실제 1.5초 암전 |
| phoneQuietSeconds / reviewSeconds | 0.7 / 3.5초 |
| frameSeconds / sleepFrameSeconds | 1~10번 개별 유지 시간 / 수면 교대 0.4초 |
| characterScale / cameraPadding | 균일 배율 0.97 / 전체 프레임 경계 여백 1.2 |
| actorOffset | 기존 주방 플레이어 발 위치 기준 월드 오프셋 (0,0) |
| phoneScreenFraction | 화면 폭·높이 안쪽 88% 영역에서 비율 유지 |
| allowSpaceSkip | true |

설정을 재연결하려면 `CookAndRun > Stage 1 > Connect Ending Assets`를 실행한다. 설정 에셋이 없는 최초 임포트에서도 자동 생성한다. 재연결은 제공된 엔딩 이미지 두 장만 임포트하고 시간 조정값은 보존한다.

## 원본 검사와 분할

캐릭터 원본 1448×1086을 362×362 셀로 분할했다. 실제 불투명 픽셀의 바닥은 셀 상단 기준 첫 줄 322, 둘째 줄 323, 셋째 줄 306이다. 모든 프레임 X 피벗은 180px로 고정하고 Y 피벗을 40/39/56px로 맞췄다. 그림 자체의 기울어짐과 쓰러짐 이동은 남기고 바닥 높이만 보정한다. 모든 프레임 100 PPU, 동일 Transform X/Y 배율이며 프레임별 크기 정규화는 없다. 카메라는 모든 프레임의 합친 경계와 화면 비율을 기준으로 확대하여 모자·손·누운 몸체를 포함한다.

휴대폰 원본 1774×887의 두 테두리는 같은 533×860 크기다. Unity 좌하단 기준 `(214,14,533,860)`과 `(1027,14,533,860)`으로 잘라 중앙 피벗으로 맞췄다. 이미지에 리뷰 제목/별/본문이 이미 있어 추가 Text는 만들지 않는다. Point, 압축 None, Mipmap 끔, NPOT 크기 보존을 적용했다. 제공 PNG 픽셀은 변경하지 않았다.

## 변경 파일

- A: `GameFlowController.cs`, `GameplayLoadingBridge.cs` — 자동 판정/회차 검증/입력·시간 잠금/완료 API.
- B: `Stage1Run.cs`, `Stage1DeliveryController.cs`, `Stage1HUD.cs` — 다음 주문 차단, 마지막 반응 정리, 클리어 버튼 숨김 및 클릭 연결 제거.
- 프론트: `Stage1Ending.cs`, `Stage1EndingSettings.cs`, `Stage1EndingSetup.cs`, `SceneTransition.cs` — 연출/Inspector 설정/이미지 분할/주방 복귀.
- 에셋: `Stage1EndingSettings.asset` 및 메타, 제공 PNG 두 장의 메타. 기존 씬·프리팹은 수정하지 않았다.
- 테스트: `Stage1EndingTests.cs` 추가, 기존 결과/음향/해금 테스트의 수동 클리어 준비를 세 건 정산+엔딩 완료 방식으로 변경.
- 문서: `BackendA-Integration.md`, `Stage1-Delivery-Agreement.md`, 이 문서.

## 검증

Unity 6000.0.65f1의 별도 프로젝트 복사본에서 실행하며 사용자가 열어 둔 에디터를 종료하지 않는다. 자동화 결과와 화면 캡처는 `Documentation/Stage1EndingValidation`에 보관한다. 실제 입력 장치로 처음부터 조리·배달하는 수동 플레이 및 스피커에서의 알림음 청취는 별도 확인이 필요하다.


렌더 캡처: [기쁨](Stage1EndingValidation/Joy.png), [수면](Stage1EndingValidation/Sleep.png), [알림 전](Stage1EndingValidation/PhoneBefore.png), [리뷰](Stage1EndingValidation/Review.png), [4:3 리뷰](Stage1EndingValidation/Review4x3.png), [세로 리뷰](Stage1EndingValidation/ReviewPortrait.png).

회귀 검증: `RegressionTests.xml`의 30개 중 28개 통과. 실패 2개는 변경 전 HEAD 코드에서도 동일하게 재현했다(`BaselineFailures.xml`). 하나는 기존 오프닝 테스트의 주문창 폭 기대값 276과 실제 820의 차이이며, 다른 하나는 기존 빈 배달지 음성 기대값 None과 실제 Male의 차이다. 엔딩 범위와 무관한 기존 동작/기대값은 수정하지 않았다.

최종 코드 검증: `EndingTests.xml` **5/5 통과**. 실제 세 고객 전달 후 자동 예약, 금액 미달 시 계속 진행, 정상 엔딩 전체 재생, 스킵 후 주방 복귀, 타이머/입력 잠금, 보상·클리어 중복 방지, 캐릭터/휴대폰 분할 설정을 확인했다. 기쁨/수면 구도와 1280×720·1024×768·720×1280 휴대폰 캡처를 직접 확인했다. `git diff --check`도 통과했다.

엔딩 대사는 기존 `Assets/Sprites/Tutorial/Opening/SpeechBubble.png` 이미지와 공용 한글 폰트를 사용한다. 네 번째 캐릭터 프레임을 유지하며 “아싸, 다행히 이번 달은 버틸 수 있겠다!! 점점 어떻게 해야 할지 감이 잡히는걸!?”을 표시한다. 상단 말풍선과 캐릭터가 겹치지 않도록 카메라 구도에 여백을 둔다.

속도·대사·암전 수정 후 Unity 6000.0.65f1 복사본에서 `Stage1EndingTests` 5/5 통과. 대사 문구/표시 중 자세 유지/기쁨 3초·졸음 2초 설정, 수면 후 중간 암전 알파와 스마트폰 페이드 인, 전체 완료 및 스킵을 검증했다. 렌더 캡처도 갱신했다.

하품(일곱 번째 프레임) 동작 뒤에는 같은 말풍선에 “오늘 너무 무리했나... 잠이 오네...”를 실제 2초간 표시한 뒤 쓰러짐과 수면으로 이어진다. 기쁨 대사는 실제 3초로 유지한다.
