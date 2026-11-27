# 5스테이지 최종 엔딩 연결

## 실행 경로

- `GameFlowController.IsStage5EndingPending`은 기존 A의 5번 성공 예약일 때만 true다. 현재 프로젝트의 성공 규칙은 실제 주문 한 건 정산이며, 5번 요리 대결 AI/점수 판정은 아직 구현되지 않았다. 이 변경은 새 대결 승패 규칙을 추가하지 않는다.
- 실제 정산 성공 예약과 시간 종료 시 `LastResult.Passed`인 경로 모두 최종 엔딩을 거친다. 실패 결과/재도전 경로는 유지한다.
- 프론트 `Stage5Ending`은 시작 때 회차 토큰을 보관한다. `GameFlowController.Changed` 구독은 OnEnable, 해제는 OnDisable에서 하고 새 화면은 즉시 현재 상태를 읽는다. 이 연출은 영속 오브젝트 한 개가 Update에서 예약을 관찰한다.
- A의 `CanAcceptActions`, `IsClockSuspended`, 기존 timeScale 적용으로 입력/조리/타이머/새 주문을 잠근다. 프론트가 Session·재화·점수를 변경하지 않는다.
- 정상 종료/Space 스킵/비활성화는 `CompleteStage5Ending(token)`으로 기존 클리어 저장·결과·ChapterEnded를 한 번만 확정한다. 이전 토큰/중복/실패/로딩은 false다. 회차 변경은 완료 요청 없이 표현만 정리한다.
- 기존 결과 HUD가 있으면 공통 `SceneTransition.RevealResult`를 통해 결과 화면으로 연결한다. HUD가 없는 5번 독립 미리보기에서는 최종 검정 화면에 `타이틀로` 버튼만 제공하고 `GameplayLoadingBridge.ReturnToMenu()`를 호출한다. 다음 스테이지나 배달은 시작하지 않는다.

## 표현 설정과 에셋

`Assets/Resources/Stage5EndingSettings.asset`에서 대사, 1부터 시작하는 프레임 번호, 유지 시간(초), 원래 주방의 위치/키 비율을 조절한다. 마지막 대사는 `Stage5Ending.FinalLine`의 **좋아, 오늘도 시작해볼까?**로 고정한다.

원본은 모두 `Assets/Sprites/stage5/ending`에 있다. 원본 PNG 픽셀은 수정하지 않는다.

| 역할 | 파일명 끝 | 분할 |
|---|---|---|
| 대표 엔딩 | CEO 셰프의 여덟 가지 반응-1.png | 4×2 |
| 대결 주인공 | 요리사 라이벌 대결의 8컷 엔딩-2.png | 4×2 |
| 사회자 반응(보존, 현재 연출 미사용) | 마이크 든 TV 진행자, 두 표정-3.png | 2×1 |
| 평소 복장 주인공 | 요리사의 조용한 에필로그-4.png | 4×2 |
| 폐점 외관 | 영업 종료한 라이벌 버거 매장-5.png | 전체 |
| 증거 | 배달 가방과 주방 침입 증거-6.png | 전체 |
| 후속 기사 | 영업 종료 후속 보도 스마트폰-7.png | 전체 |
| 첫 기사 | 스마트폰 속 배달 방해 단독 보도-8.png | 전체 |

- `Stage5EndingSetup`은 정수 경계를 공유해 1774×887 등 나누어떨어지지 않는 시트도 누락 없이 분할한다. 불투명 발 위치를 피벗으로 측정하고 시트별 고정 PPU를 사용한다. 포즈마다 확대하지 않으며 좌우 반전도 하지 않는다.
- 대결 주방/사회자 발표는 `Stage5OpeningSettings`, 원래 주방은 기존 `verification_restored.png` Sprite, 주문음은 기존 `22-order-arrived`를 재사용한다.
- `CookAndRun > Stage 5 > Connect Ending Assets`는 연결만 갱신하고 기존 대사/시간 조정과 씬을 보존한다.
- `CookAndRun > Stage 5 > Preview Ending`은 기존 저장 차단 미리보기 경로를 사용한다. 실제 저장 재화/클리어는 변경하지 않는다.

## 순서와 기본 시간

우승 발표(정적 0.9초) → 약속 거부(두 인물 구도 유지) → 첫 스마트폰 화면이 완전히 켜진 뒤 2초 → 같은 화면에서 전송 강조 → 대표의 “너… 그걸 어떻게…!” 반응 → 첫 기사 4.5초 → **며칠 뒤…** 1.3초 → 후속 기사 4.5초 → 폐점 외관 2.5초 → 평소 빨간 앞치마 주인공의 주방 독백 → 주문음 한 번 → 마지막 미소 2초 → 화면/BGM 1.8초 암전.

기존 대사 방식처럼 전체 문장을 즉시 표시한다. 일반 대사는 설정 유지 시간과 글자 수 기반 읽기 시간 중 긴 쪽을 사용한다. 마지막 대사 뒤에는 추가 독백·배달복·이동을 넣지 않는다. 증거 전송은 이미지 강조만 수행하며 네트워크/외부 서비스와 연결하지 않는다.

별도 연출 카메라/월드와 기존 말풍선을 사용한다. 휴대폰과 폐점 이미지는 preserveAspect로 전체를 보여준다. 배경은 동일 비율로 표시하고 카메라로 구도를 잡는다. 기존 카메라/Canvas/재생 중 오디오 상태를 보관하고 스킵·종료·재진입 시 복원한다.

## 자동화 검증

`Assets/Tests/BackendA/Editor/Stage5EndingTests.cs`에서 에셋 분할·발 피벗, 성공/실패 분기, 전체 순서와 마지막 미소 유지, 주문음 한 번, 시간·재화 동결, 여러 구간의 스킵·토큰·단일 완료, 씬 재진입/비활성화 정리를 검사한다. 기존 `StageCutscenePreviewTests`도 5번의 Space 스킵 경로를 포함한다. 실제 요리 대결 점수 시스템을 통한 플레이 검증은 해당 시스템 구현 이후 필요하다.


검증 결과: 전용 테스트 5개 통과, 기존 미리보기 테스트 3개 통과. 최종 UI 레이어 수정 후 전체 재생을 기본 속도로 다시 실행해 통과했다(약 90초). [테스트 결과](Stage5EndingValidation/Tests.xml), [최종 전체 재생](Stage5EndingValidation/FullPlayback.xml).

실제 캡처로 [대결장 배치](Stage5EndingValidation/Refusal.png), [증거 전체](Stage5EndingValidation/Evidence.png), [세로 화면 증거](Stage5EndingValidation/EvidencePortrait.png), [시간 경과](Stage5EndingValidation/DaysLater.png), [마지막 미소/대사](Stage5EndingValidation/FinalSmile.png)를 확인했다. 자동 검증은 batchmode로 음소거되므로 스피커를 통한 실제 음량/음색 확인은 수행하지 않았다.

연출 수정 검증: 대화 중 사회자 컷 없음, 첫 휴대폰 표시 완료 후 약 2초 뒤 같은 화면에서 전송, 이후 대표 반응 순서로 전체 재생 테스트 통과. 여러 구간 스킵 검사도 통과했다. 최신 전체 재생 결과는 위 FullPlayback.xml에 반영했다.

Game View 검은 화면 수정: 전용 레이어의 SpriteRenderer에 URP Unlit 재질을 명시하여 주방 조명 없이도 배경과 인물이 표시되도록 했다. 생성한 재질은 종료 시 함께 해제한다. GUI 에디터에서 주방 프리뷰의 실제 ScreenCapture로 문제 재현(수정 전 실패) 및 수정 후 통과를 확인했다. [실제 Game View](Stage5EndingValidation/GameView.png), [회귀 검사 결과](Stage5EndingValidation/GameView.xml). 수동 Camera.Render 캡처와 구별하여 검증한다.
