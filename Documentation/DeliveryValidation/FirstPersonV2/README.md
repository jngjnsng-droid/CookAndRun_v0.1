# 2026-11-04 튜토리얼 전신 배달·퇴장 검증

브랜치 `Deliver`, Unity `6000.0.65f1`. 기존 미커밋 변경을 이어서 수정했으며 커밋·푸시·병합하지 않았다.

## 실제 결과

- 저장된 `Tutorial_delivery.unity`를 Unity 배치 **Play Mode**로 실행하고 실제 그래픽 장치로 렌더링했다. 새 `DeliveryCompletionTests` 3개가 전달/소유 이관/팔 회수/반응/방향 전환/뒷모습 보행/문 닫힘/월드 복귀 순서를 검사한다.
- 최신 전체 실행 `Regression.xml`: **135개 실행, 134개 통과, 1개 실패**. 실패는 기존 일시정지 검사가 캡처 후 Canvas 배율 복원 전의 팔 로컬 좌표를 비교한 것이었다. 정지 상태에서 배치가 반영된 뒤 포즈를 비교하도록 수정하고 `PauseRetest.xml`에서 **1/1 재실행 통과**했다.
- `VerificationSummary.json`은 테스트 이름별 최신 결과를 합쳐 **135/135 통과, 미해결 실패 0개**다. 한 번의 전체 실행에서 모두 통과했다는 뜻은 아니다. 원본 XML은 별도로 유지한다.
- 정상 전달은 기존 Artwork 테스트의 Hand 요청 fixture로, 요청 위반·잘못된 음식은 실제 판정 이유로 확인한다. 기본 튜토리얼 주문은 문 앞 배달 요청이므로 직접 전달 시 요청 위반 반응이 정상이다. 기획 에셋의 정답을 바꾸지 않았다.
- 거부된 오래된 봉투는 수령 연출을 시작하지 않는다. 수락된 전달은 비활성화/재개/연타에도 봉투와 완료 이벤트가 각각 한 번이며, 미호출 문 앞 배달에는 NPC나 퇴장이 없다.
- 명시적 일시정지/재개, 씬 종료의 파괴된 NPC 참조 정리, 1280×720 / 1280×900 / 720×1280의 팔/말풍선, 기존 BackendA·조리/포장·STAGE1 회귀를 포함한다.

## 실제 플레이 화면

- [닫힌 문과 외벽](00-Closed.png), [전신·발 접지](01-FullBody.png)
- [수령 순간](Phase-Receiving.png), [반응·머리 기준 말풍선](Phase-Reacting.png)
- [방향 전환](Phase-Turning.png), [뒷모습 실내 보행](Phase-WalkingInside.png), [문 닫힘](Phase-ClosingDoor.png)
- [횡스크롤 복귀·월드 NPC 부재](08-WorldReturn.png)
- [세로 비율의 팔](Arms-720x1280.png), [세로 비율의 말풍선](Speech-720x1280.png)
- [107프레임 연속 재생 APNG](DeliverySequence.apng): 20fps 고정 Play 캡처, 마지막 복귀 화면 포함, 약 7MB. 무음 애니메이션 이미지이며 MP4 파일은 아니다. PNG 청크 CRC 및 각 프레임 압축 데이터 길이 검증도 수행했다.

`SequenceInfo.json`에 실제 단계 순서와 프레임 수를 저장했다. 원본 개별 프레임은 저장소 크기를 줄이기 위해 로컬 `Library/FirstPersonV2RenderedFrames`에 보존했고, 최종 APNG와 주요 단계 캡처는 이 문서 폴더에 있다. 테스트를 다시 실행하면 `Sequence`가 생성된다. Windows PowerShell에서 `Add-Type -Path Documentation/DeliveryValidation/FirstPersonV2/MakePreview.cs -ReferencedAssemblies System.Drawing` 후 `[DeliveryPreview]::Build((Join-Path (Get-Location) 'Documentation/DeliveryValidation/FirstPersonV2'))`로 APNG를 재생성할 수 있다.

## 보존과 범위

전용 씬/프리팹에 새 참조를 저장했다. 기존 원본 PNG/.meta, A 판정/정산/시간 코드, Delivery Core, STAGE1 씬 및 공통 DeliveryPresentation 프리팹은 변경하지 않았다. 테스트가 갱신한 기존 PNG 48개는 재개 시점 백업으로 복원했고 이번 실행의 결과는 `RegressionCaptures`에 별도 보존했다. TimeManager의 에디터 자동 업그레이드도 시작 상태로 복원했다.

원래 상반신/팔 원본은 그대로 남기고 기존에 준비한 `FirstPerson/Completed` 전신 12포즈 및 짧고 귀여운 팔 보완본을 연결했다. 부자연스러운 손목 소매가 있는 팔 4번 타일은 사용하지 않으며 정상 전달 포즈의 하강으로 문 앞 배달을 표현한다. 기존 문틀의 중복 계단/출입구 테두리를 제외한 Sprite를 사용하고, 원본 벽 이미지는 다시 그리지 않았다.

## 남은 제한

이번 검증은 저장된 씬의 배치 Play·합성 입력·UI 레이캐스트·실제 렌더링이다. 사람의 수동 Game View 조작/장시간 플레이 및 독립 플레이어 빌드는 수행하지 않았다. 세로 화면은 종횡비를 유지하는 레터박스이며 팔은 실제 현관 뷰포트 하단에서 이어진다. 별도 음원이 없어 무음이고 연결 필드만 남아 있다. 기존 동명 GameFlowController CS0436 경고는 유지했다.
