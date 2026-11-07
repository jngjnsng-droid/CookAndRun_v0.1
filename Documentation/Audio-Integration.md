# 효과음 및 NPC 음성 연결

## 2026-11-05 Deliver2

사용자가 미리듣기 효과음의 적용과 NPC 성공/실패 대사의 남녀 구분을 요청했다. 새 화면, Canvas, 버튼, 이미지, 프리팹은 추가하지 않았다. `Assets/Codes/Audio`는 기존 입력과 확정 결과를 소리로 표현하며 A의 진행/정산 상태는 변경하지 않는다.

- WAV 위치: `Assets/Resources/Audio/CookAndRun`.
- 효과음 13개: 클릭, 닫기/취소, 행동 거절, 주문서 열기, 재료 추가, 버거 완성, 포장 완료, 배달 성공/실패, 스테이지 성공/실패, 패티/감자튀김 조리 시작.
- 사용자 선택 반영: `02-cancel.wav`는 C4(double-tap), `05-ingredient.wav`는 I4(board-tap). 기존 파일명과 메타 GUID를 유지해 연결 코드 변경 없이 교체했다.
- NPC 성공 대사: **배달의 황족이군요!!**
- NPC 실패 대사: **지금 장난해요?!**
- 대사는 여성/남성 성공/실패 4개 WAV로 포함한다. 런타임 인터넷/TTS 엔진/API 키는 필요 없다.
- 현재 음성은 로컬 Windows Microsoft Heami TTS로 합성한 시안이다. 여성은 pitch +1/rate 0, 남성은 pitch -7/rate -1로 렌더했다. 별도 남성 성우/남성 TTS 모델 녹음은 아니다. 목소리를 교체할 때 같은 파일명을 유지하면 코드/씬 재연결이 필요 없다.

## 호출 위치와 중복 방지

`GameAudio`는 실행 시 자동 생성되는 작동용 오브젝트와 두 AudioSource만 사용한다. 효과음과 대사는 별도 채널로 재생하며 씬/프리팹에 수동으로 붙이지 않는다. Resources 클립을 화면 종료 때 Destroy하지 않는다.

| 상황 | 연결 |
| --- | --- |
| 기존 버튼 클릭/Submit | `ButtonSound`가 런타임 연결. 기존 onClick을 수정하지 않으므로 콜백 교체 후에도 유지. 비활성/상호작용 불가 버튼은 무음. |
| 주문서/영수증 열기, ESC/닫기 | 기존 열기/닫기 경로에서 재생. 자동 상태 갱신으로 주문서를 매 프레임 재생하지 않음. |
| 재료 추가/되돌리기/완성 | 실제 추가/취소/저장 성공 후 재생. 슬롯 복원 시 재료 추가음 없음. 패티 부족과 명시적 완성 거절은 거절음. |
| 포장 완료/거절 | `TryPackSelected` 성공/실패 분기. 닫힌 창/잘못된 시점의 호출은 무음. |
| 패티/감자튀김 조리 시작 | F 입력이 사용하는 `GrillSystem.TryInteract` / `FryerSystem.TryInteract`에서 실제 Empty → Cooking 전환 성공 시 각각 `GrillStart` / `FryerStart` 재생. 조리 중 재입력, 완성품 회수, 탄 음식 폐기, 일시정지 및 거리 밖 요청에는 시작음을 재생하지 않음. |
| 배달 결과 | 확정된 `DeliveryResult`의 반응 시작에서 `PlayDelivery` 호출. 같은 객체는 한 번만 재생. 새 재도전 결과는 별도로 재생. |
| 스테이지 결과 | `GameFlowController.ChapterEnded`를 OnEnable에 구독하고 OnDisable에 해제. 현재 Session.LastResult는 초기 기준으로 읽고 과거 결과음을 재생하지 않음. |

같은 입력 프레임에 전용 동작음이 있으면 일반 클릭음은 생략한다. 배달 반응은 결과 효과음 후 0.3초에 음성을 시작하며, 확인 버튼은 기존 최소 반응 시간과 음성 길이 중 긴 쪽까지 기다린다. 기다리는 동안 기존 영업 시계 규칙은 그대로다. 결과창 재열기/컨트롤러 재활성화로 같은 음성을 반복하지 않는다. OnDisable, 씬 로드, 새 회차, 스테이지 종료에서는 재생 중인 대사를 중단한다. A가 확정한 숫자를 다시 계산하거나 재화/타이머/주문 완료 상태를 바꾸지 않는다.

## NPC 매핑

- 튜토리얼: 기존 여성 원화에 맞춰 `TutorialDeliveryController.customerVoice = Female`.
- STAGE1: `customers`와 동일 순서의 `customerVoices`: 할머니 Female / 회사원 Male / 주민 Female. 이는 기존 `Stage1Setup`의 grandmother/man/woman 원화 순서다.
- 현재 현관의 `CustomerIndex`로 음성을 고른다. 선택한 영수증이 다른 집 주문이어도 실제 현관 NPC의 목소리를 사용한다. NPC 없는 현관은 None으로 대사 오디오를 생략한다.
- 화면 말풍선도 `GameAudio.ReactionLine`의 같은 문장을 표시한다. 상세 실패 사유와 정산 숫자는 기존 결과창에 유지한다. 기존 `TutorialDeliveryData.responses`는 호환용 데이터로 보존하며 이번 반응 대사는 위 두 문장으로 통일한다.
- 원화를 변경하면 담당자가 해당 음성 필드도 함께 바꾼다. 성별 설정은 게임 판정에 쓰지 않는다.

## 검증

- 조리 시작음 추가 후 분리 복사본에서 `CookingStartAudioTests`, `GameAudioTests`, `PackingFryerRegressionTests` 총 6개 통과. 결과: `UserSettings/AudioPreviews/2026-11-05/cooking-tests.xml` (로컬 전용).
- C4/I4 교체 후 후보와 적용 파일의 SHA-256 일치를 확인했다. 이 파일 교체 검증에서는 소리를 재생하지 않았다. 이후 자동 테스트 실행 시 실제 스피커 출력은 음소거한다.

자동화 검증은 `Assets/Tests/BackendA/Editor/GameAudioTests.cs` 및 기존 `Stage0JourneyTests`, `DeliveryInteractionLayoutTests`, 조립/포장 테스트를 사용한다. 테스트용 화면은 추가하지 않는다. 음성 표현의 자연스러움/취향은 자동화 테스트가 보장하지 않는다.

Unity 6000.0.65f1 분리 복사본에서 관련 고유 테스트 23개를 검증했다. 사운드 4개, 튜토리얼 여정 3개, 배달 레이아웃 2개, 조립 오버레이 1개, 포장/튀김 회귀 1개, STAGE1 12개다. 신규 테스트의 비동기 로딩 대기와 Play Mode 도메인 재로드 시 캡처 클로저를 보완하고 실패한 항목만 재실행하여 최종 23개 모두 통과했다.

- 작업공간 결과: `Temp/audio-tests.xml`, `Temp/audio-regression-tests.xml`, `Temp/audio-customer-test.xml` (동일 테스트는 마지막 실행 결과 기준).
- 실제 튜토리얼 실패/성공 대사와 여성 음성 연결, 주문/시간/재화 보존, 다른 영수증 선택 상태의 실제 NPC 성별, 빈 현관의 무음, 스테이지 성공음의 단일 재생, 음성 중단/재시도, 비활성 버튼 무음 등을 확인했다.
- 기존 레이아웃 테스트 렌더에서 요청 대사의 표시와 잘림 여부도 확인했다. 별도 실행 파일 빌드와 사람의 청감 평가는 수행하지 않았다.
