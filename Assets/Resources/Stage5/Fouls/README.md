# 5번 주방 부정행위 에셋

`Employee.png`는 최종 첨부된 3스테이지 도둑의 길고 마른 비율과 픽셀 질감을 유지한 경쟁사 검정 조리 유니폼이다. 머리·몸을 사장 체형처럼 둥글게 바꾸지 않는다. 손은 비워 두며 뒤집개·음식·추가 소품을 사용하지 않는다.

- 직원 시트: 6열 × 3행. 위에서부터 기본/작은 빈손 작업 6컷, 오른쪽 이동 6컷, 왼쪽 이동 6컷. 각 셀의 발과 알파 경계를 런타임에서 읽는다.
- 직원은 그림의 비율을 유지한 채 주인공 기준 키의 1.35배로 배치한다. 부모 오브젝트의 축척은 보정해 실제 화면에서 작아지지 않게 한다. 신고 직후에는 오른쪽 이동 프레임으로 주방 밖까지 달아나며, 카드 제재 중이나 종료 후에 다시 나타나지 않는다. 도주 시간은 A의 `ReportElapsedSeconds`를 읽어 일시정지와 씬 복귀에서도 같은 위치를 복원한다.
- 심판 시트: 4열 × 2행. 위 행 오른쪽 달리기 4컷. 아래 행 기본/주머니/카드 꺼내기/옐로카드 들기. 카드가 포함된 마지막 두 컷만 판정 때 사용한다.
- `ReportVoice.wav`: `여기 부정행위해요!!`의 임시 한국어 음성. Windows의 Microsoft Heami Desktop으로 생성했다. 정식 캐릭터 녹음이 준비되면 같은 리소스 이름으로 교체하면 된다. 별도 음성 속도 보정은 적용하지 않는다.
- PNG는 투명 알파, Point 필터, Read/Write 활성화, 밉맵/압축 비활성화로 가져온다. `Stage5FoulTextureImport`는 이 폴더만 설정하며 다른 팀원의 그림은 바꾸지 않는다.
- `Stage5KitchenFoulPresentation`이 기존 실제 생중계에 같은 월드 캐릭터를 표시한다. UI가 사장 게이지나 제재 시간을 직접 바꾸면 안 된다.
- 직원은 신고가 수락되거나 사장이 배달을 출발할 때까지 계속 돕는다. 기존의 시간 경과에 따른 자동 퇴장은 사용하지 않으며, 도움 중에는 사장의 진행 가속도 계속 유지된다.

## 이미지 제작

기본 내장 `image_gen` 도구를 사용했다. 프로젝트에는 아래 최종 파일만 복사해 사용하며 생성 캐시 경로에는 의존하지 않는다. 실제 배경 투명 알파를 유지한다.

### 직원 최종 프롬프트

Reference: 사용자가 최종 첨부한 검정 비니·가죽 의상의 길고 마른 도둑 시트. Identity, texture, anatomy reference.

> Use the attached thief character as strict IDENTITY, TEXTURE and ANATOMY reference. Preserve exactly his tall thin body, long narrow legs, long arms, angular face, swept dark hair with forward curl, head/body ratio and pixel-edged textured shading. No chibi proportions, no big head, no short squat legs, no rounded body. Change ONLY clothes into the rival kitchen's charcoal black double breasted cook uniform with small black apron and dark black burger-shaped chef hat with yellow cheese. Keep his slender silhouette. Both hands EMPTY, no spatula, utensils, tools or food. Production sprite sheet 6 columns x3 rows, 18 equal cells, landscape 1792x1024 PNG. Row1 six idle/breathing/very small empty-handed working poses facing left. Row2 six walking-right cycle poses with natural long-leg stride. Row3 six walking-left poses. Full body wholly within each cell, same exact slim proportions and fixed feet baseline, pixel-style rough dark brown outlines, muted dark purple charcoal shadows, same drawing technique as attached. Actual transparent alpha background, no shadows or glows, no captions or grid. Priority is looking like the EXACT original thin thief in a uniform, not like a different young or chibi character.

### 심판 제작 프롬프트

Reference: 기존 `Stage5/Rival` 원화는 그림 질감만 참고한다.

> Create a transparent PNG sprite animation atlas for a 2D Korean cooking comedy game. Match reference art style only: warm hand painted chibi figure, thick dark brown outline, soft flat shading, side view feet baseline. NEW character a friendly stern adult tournament referee with short dark hair, black and white vertically striped referee shirt, black pants, black shoes, whistle on lanyard. Exact atlas layout 4 columns by 2 rows, 8 equal cells, image 1536x1024. One full body figure per cell, consistent scale and identity, generous transparent padding, fixed soles baseline. Top row left to right: 4 distinct running cycle poses facing RIGHT. Bottom row left to right: stand facing right neutral; reach for pocket; raise bright YELLOW card high with extended arm facing right; hold the yellow card high sternly. All card and limbs within respective cells, no captions, no text, no grid, actual transparent background.

최종 편집 프롬프트:

> Edit this animation atlas only. Remove ALL brown/black background and ALL glow/halos around figures, replacing background with genuine fully transparent alpha (not painted transparency). Preserve exact 1536x1024 4-column by 2-row grid, all eight poses, clothing, props and figure positions. Flat crisp cutout character sprites only. No ground shadows. Keep referee visually distinct from boss: clean-shaven face without moustache, short dark brown hair, preserve black white shirt, whistle and yellow cards.
