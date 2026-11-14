> 2026-11-15 Test 통합: 사용자 확인에 따라 학교도 수익과 무관하게 주문 3건 정산 → 클리어 확인 → 엔딩을 사용합니다. 아래 제작 시점의 30,000원 자동 엔딩 설명보다 이 항목이 우선합니다. 다른 스테이지는 Test 구현을 유지합니다.

# 학교 행동 버튼 원화와 접근 경고 (2026-11-14)

## 변경 이유와 연결

이전 학교 버튼은 일반 9-slice 테두리 위에 Cafe24 본문 글꼴·키캡·아이콘을 별도로 표시했다. 사용자 참고 사진의 튜토리얼 버튼은 굵은 글자와 키캡·아이콘을 포함한 완성 원화이므로 형태가 달랐다.

기존 튜토리얼 PNG를 입력으로 학교용 원화 5종을 만들었다. 각 PNG에는 일반·강조·눌림 상태가 세로로 들어 있다. 투명 픽셀은 보존하고, Unity Sprite 메타데이터에서 상태별 영역을 지정한다. 튜토리얼 원본 PNG는 수정하지 않았다.

| 버튼 | 저장된 PNG | 참조한 튜토리얼 PNG |
| --- | --- | --- |
| 1 문 앞에 놓기 | `Assets/Sprites/Common/Delivery/Interaction/ui_school_door_states.png` | `ui_action_leave_at_door_3_states.png` |
| 2 선결제 전달 | `Assets/Sprites/Common/Delivery/Interaction/ui_school_prepaid_states.png` | `ui_action_hand_over_1_states.png` |
| 3 현금 받고 전달 | `Assets/Sprites/Common/Delivery/Interaction/ui_school_cash_states.png` | `ui_action_hand_over_1_states.png` |
| 1 노크 O | `Assets/Sprites/Common/Delivery/Interaction/ui_school_knock_yes_states.png` | `ui_action_knock_1_states.png` |
| 2 노크 X | `Assets/Sprites/Common/Delivery/Interaction/ui_school_knock_no_states.png` | `ui_action_knock_1_states.png` |

`DeliveryAssetPack.asset`의 `schoolDoorstep / schoolPrepaid / schoolCash / schoolKnockYes / schoolKnockNo`가 각각 세 Sprite를 참조한다. `TutorialDeliveryView`는 원화의 SpriteSwap을 적용하고 이전 텍스트·키캡·아이콘 자식은 숨긴다. 클릭 콜백, 숫자키, 기존 크기·배치와 방식 → 노크 → 가방 순서는 유지한다. 노크 단계의 뒤로 가기에는 기존 `assetPack.back` 원화를 쓴다.

경고등은 선생님까지의 직선 거리 ÷ 현재 속도로 계산하는 기존 값을 그대로 읽는다. 7초 초과는 꺼짐, 5초 초과~7초 이하는 노랑, 5초 이하는 빨강이다. 실제 발각 범위·순찰 속도·방향 추첨은 변경하지 않는다. 경고등 본문과 학교 배달 설명창도 7초/5초로 표시한다.

## 최종 제작 프롬프트

사용한 도구는 기본 내장 `image_gen`이며 CLI/API는 사용하지 않았다. 각 참조 PNG를 직접 편집 입력으로 사용했고 `transparent_background=true`로 요청했다. 아래 공통 프롬프트에서 `{number}`, `{caption}`, `{icon}`을 변형 표의 값으로 치환해 5회 호출했다.

```text
Use case: text-localization. Edit target: supplied original Cook & Run tutorial button sprite sheet. Create a production game button sprite sheet, not a mockup. Preserve the original golden stepped pixel border, cream fill, chunky very heavy dark-brown block Korean lettering, keycap rendering, icon scale, transparent background, and the same three vertically stacked states (normal, bright highlighted, darker pressed). All three rows must be identical in geometry and text. Change the left keycap number to "{number}" and replace the center label EXACTLY with "{caption}". {icon} Keep the original physical button aspect ratio near 5:1, do not stretch it wider for longer text; slightly tighten lettering to fit longer labels. Leave at least 16 transparent pixels between rows. No headings, annotations, shadows outside the original outline, extra controls, extra buttons, or additional text. Output exactly these three button states in a single PNG with genuine transparent alpha. This must look like the same original tutorial asset artist made the variant. Retain crisp pixel edges and large bold lettering; do not substitute a thin modern font.
```

| number | caption | icon |
| --- | --- | --- |
| 1 | 문 앞에 놓기 | Keep the original bag beside a doorway icon exactly. |
| 2 | 선결제 전달 | Keep the original two hands giving a bag icon exactly. |
| 3 | 현금 받고 전달 | Keep the two hands giving a bag icon, adding one small golden coin beside it in the same pixel-art style. |
| 1 | 노크 O | Keep the original hand knocking a door icon exactly. The last character is the Latin capital O, not Korean 오. |
| 2 | 노크 X | Keep the original hand knocking a door icon, with a small red X to indicate no knocking. Last character is Latin capital X. |

생성된 현금 버튼에는 추가 동전이 생기지 않았지만, 현금이라는 문구와 전달 아이콘이 명확하여 이 원화를 채택했다. 사용자 요청의 기능·문구에는 영향이 없다. 생성 원본과 프로젝트 저장본의 매핑은 로컬 `UserSettings/Stage2TutorialMatch/school-art-manifest.json`에 있다.

## 검증

분리된 Unity 프로젝트에서 게임 테스트 4개가 통과했다(`UserSettings/Stage2TutorialMatch/art-warning.xml`). 학교 방식/노크 선택, 원화 3상태 연결, 봉투 선택 전후의 입력 제한, 취소 시 봉투 보존, 노크 누락 감액, 현금 정산, 경고등의 7초·5초 경계값, 거리 조회가 순찰을 바꾸지 않는지를 확인했다. 별도 게임 화면을 추가하지 않고 실제 학교 화면을 1280×720 및 960×540으로 캡처했다. 버튼 글자·키캡·아이콘이 중복되지 않고, 경고등과 현금창이 겹치지 않는 것을 확인했다.

같은 실행의 `ExportDoorstepVideo` 1개는 실제 게임 프레임을 추출하는 미디어 절차이며 위 게임 테스트 수에는 포함하지 않는다. 검증 당시에는 로컬 변경으로 보관했고, 이후 사용자의 푸시 요청에 따라 앞서 작업한 학교 배달 순서·연출 변경과 함께 `stage2`에 반영한다. 영상 파일은 로컬 전달물로 유지한다.

발표용 버튼 수정본은 `UserSettings/Stage2TutorialMatch/CookAndRun_Stage2_Highlights_ActionArt.mp4`다. 새 버튼이 적용된 실제 게임 프레임을 이전 하이라이트의 선택 장면에 합성했다. 1920×1080, 30fps, 75.43초(2,263프레임)이며 전체 디코딩 검사를 통과했고 오디오 스트림 해시도 이전 영상과 같다. 원본 녹화와 이전 수정본은 보존한다.

바탕 화면의 `스테이지2_발표용_하이라이트_75초_버튼수정본.mp4`로 복사하고 SHA-256 일치를 확인했다. 마지막 선택 장면의 자막도 ‘배달 방식과 노크 여부 선택…!’으로 현재 순서에 맞췄다.
