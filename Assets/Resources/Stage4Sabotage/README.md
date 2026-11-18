# Stage 4 트레이 방해 표시 에셋

- 제작: 내장 `image_gen` 도구, 실제 알파 투명 PNG. 기존 원본은 덮어쓰지 않았다.
- `RivalTrayOverturnV1.png`: 새 4프레임 엎기 동작. 1536×1024, 상단 512px만 사용, 384px 너비 4열, 발 기준 y=501(위에서, exclusive). 모든 프레임 동일 크기·발 피벗을 사용하며 프레임마다 확대/축소하지 않는다.
- `EmptyPattyTrayV1.png`: 새 빈 금속 트레이. 기존 배경에 이미 그려진 트레이는 변경하지 않고 엎는 순간에만 회전 표시한다.
- 재사용: `Resources/Stage3Tug/ThiefRevealedMotionV1.png`의 첫 6개 도주 포즈와 `KitchenCookingConfig.cookedPatty`. 기존 직원의 버거 모자·검은 작업복·짧은 신체 비율을 유지한다.
- 적용: `KitchenCookingSetup` → `KitchenTraySabotage.Connect`가 Stage 4의 Kitchen에 표시를 연결한다. `Settings.asset`의 접근/엎기/퇴장 시간과 표시 크기를 Inspector에서 조절한다.
- 사용자 확정 범위: Stage 4에서 트레이 3개 이상일 때 한 회차에 한 번 엎고 퇴장. 이상한 재료·서랍 등장·포박은 이번 구현에서 제외한다.

## 제작 프롬프트

### 직원 동작 (내장 image_gen, 투명 배경)

Production Unity 2D sprite animation atlas. Use the existing Stage 3 revealed employee motion sheet as authoritative identity/proportion reference and the rival assistant portrait only to clarify the hamburger hat and sly face. Same short rival employee, charcoal work jacket, gloves and boots, swept dark hair, orange sesame burger hat with cheese and patty. Four equal columns, single top row on 1536×1024 canvas; artwork only in top512px with fixed scale and foot baseline, lower half transparent. Left-facing reach toward a waist-height tray; scoop and shove left; upward-left flipping gesture; satisfied follow-through. Arms/lean visibly change, no repeated translated pose. Match thick dark outlines, warm shading and coarse pixel texture. No actual tray, food, beanie, courier, bags, rope, text, grid, shadow, glow or haze; all empty pixels alpha zero.

### 빈 트레이 (내장 image_gen, 투명 배경)

Single empty shallow rectangular stainless-steel serving tray. Existing cooked-patty asset is a warm pixel-style/shading reference only; draw no food. Chunky pixel-like cozy cooking-game style, dark charcoal/brown outline, warm gray brushed metal and cream highlights. Slightly top-down side view with inside/front lip/rolled rounded edges, long axis horizontal, generous transparent margins. No handles, labels, buttons, backdrop, floor shadow or other objects. Actual transparent alpha background.

## 적용 검증

Unity 6000.0.65f1의 별도 프로젝트·프로필에서 관련 자동 검사 11개를 통과했다. 새 `Stage4TraySabotageTests`는 실제 Stage 4 버튼 → Kitchen, 2개 대기/3개 발동, 일시정지, 조립 씬 왕복, 수량과 기존 트레이 표시 제거, 인벤토리 패티 보존, 같은 회차 중복 방지, 새 회차 재발동 및 Stage 1 미발동을 확인한다. 기존 Stage 3 클리어/해금·선택 화면·트레이 상태·두 자동 조리 기계 회귀도 통과했다. 실제 씬 카메라의 1280×720 렌더로 카운터 가림과 엎기 표시를 확인했다. 수동 키보드 플레이나 별도 실행 파일 빌드는 하지 않았다. 사용자 프로필은 초기화하지 않았다.
