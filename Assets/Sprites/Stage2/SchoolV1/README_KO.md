# 학교 Stage2 원화

사용자 요청에 따라 built-in `image_gen`으로 제작했다. 기존 Stage1/튜토리얼 원화는 교체하지 않았다.

- `school_corridor_wide.png`: 교실 5개. 초기 시안보다 문 사이의 벽 구간을 넓힌 버전.
- `SchoolCorridorExpanded.asset / .mat`: 기존 복도 PNG를 그대로 참조하는 표시 메시/머티리얼. 2026-11-11 요청으로 문·게시판 폭을 보존한 채 빈 벽과 양끝 구간을 늘렸다. 원본의 픽셀/슬라이스는 수정하지 않는다. 생성/배치는 `SchoolCorridorLayout`에서 관리하며 맵·바닥·경계·문·명패·봉투를 함께 이동한다.
- `teacher_fierce_walk_4.png`: 사용자가 확정한 선생님. 배가 나온 대머리 중년 남성, 작은 안경, 회초리, 살짝 드러난 배, 험악한 표정. 손이 겹치지 않도록 회초리를 든 한 손만 보이고 다른 팔은 등 뒤에 둔다. 4×1 보행 시트.
- `student_boy_16.png`, `student_girl_16.png`, `student_sly_16.png`: 4×4 동작 시트. 마지막 안경 학생은 사용자 요청의 곁눈질·비대칭 미소를 적용했다.
- `school_open_entry.png`: 초기 열린 교실의 1인칭 배경. 보존 원본.
- `school_open_entry_no_bell.png`: 원본의 벨만 제거한 사본. [프롬프트](no-bell-prompt.json). 학교 아트 참조에 연결하며 최신 학교 플레이는 3인칭 문 앞 배달을 사용한다.
- `school_door_8.png`: 4×2 문 열림/닫힘 시트.
- `classroom_hide_view.png`: 초기 1인칭 은신 시안 보존본. 최신 은신은 복도 카메라를 유지하며 별도 창문 화면을 사용하지 않는다.
- `stage_selection_school2.png`: 사용자 승인으로 기존 지도의 학교/주택가를 맞바꾼 사본. 2번 학교, 3번 주택가이며 나머지 목적지와 버튼 좌표를 유지한다. 원본 지도는 보존한다.
- `SchoolDeliveryArt.asset`: 프레임·불투명 영역·봉투 수령 접점·문 경첩·기존 플레이어 손 에셋 연결.

학생 프레임 순서: 대기, 눈 깜빡임, 빈손, 봉투 받기, 봉투 들기, 기쁨, 불만, 팔에 안기, 평상시 문 잡기/당기기/닫기 4프레임, 화난 문 닫기 4프레임.

최종 프롬프트: [복도·선생님](prompts.json), [학생·문·교실](additional_prompts.json), [선택 지도](selection-map-prompt.json). 생성 후 PNG를 이 저장소에 복사했으며 런타임에 외부 생성 폴더를 참조하지 않는다.

임포트·씬 연결 도구: `CookAndRun/Stage2/Build School Scenes`. 기존 Stage1 씬을 읽어 학교용 사본에만 저장한다. 이후 Inspector에서 직접 조정한 학교 씬을 재생성할 때에는 현재 변경분을 먼저 확인한다.
