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

## 버거 재료·서랍·추격 확장

- 내장 image_gen으로 제작한 투명 PNG는 `OddIngredients.png`(보라색 소용돌이 젤리·청록색 별 모양 크리스프), `OpenDrawer.png`, `RivalBound.png`다. Unity에서 실제 알파 영역을 기준으로 재료·서랍의 표시 범위를 정했다. 포박 자세는 공통 바닥 피벗과 표시 키를 사용한다.
- 기존 직원 도주·트레이 엎기·패티 이미지는 그대로 재생한다. `Stage4Run.prefab`은 기존 Stage 3 시작 씬의 주문 원본과 공용 HUD 연결을 재사용한다. Stage 4 배달은 기존 `Stage3_Delivery` 맵으로 진입한다.
- 재료 프롬프트는 기존 패티의 3/4 각도, 따뜻한 픽셀 명암과 외곽선을 참고한 가상의 얇은 토핑 두 개다. 왼쪽은 보라 소용돌이 젤리, 오른쪽은 청록 별 모양 크리스프이며 글자·그림자·배경 없이 알파 투명으로 요청했다.
- 서랍 프롬프트는 실제 주방 렌더의 따뜻한 붉은 금속 캐비닛을 참고한다. 앞쪽으로 열린 서랍 한 개의 어두운 안쪽과 황동 손잡이, 픽셀 질감이 보이되 주변 타일·캐릭터·배경은 그리지 않는다.
- 포박 프롬프트는 기존 트레이 엎기 시트와 같은 직원이 두 발을 모은 코믹한 자세다. 큰 햄버거 모자, 짙은 작업복, 허리의 밝은 밧줄 장식과 난처한 표정으로 상태가 구분되게 요청했다.

`Settings.asset`의 적용 목록과 `DeliveryPursuit.asset`의 적용 목록은 기본 4번이다. 버거마다 첫 정상 재료를 놓을 때 두 종류 중 하나와 1~4번째 정상 재료 사이의 등장 순서를 뽑는다. 먼저 완성하면 저장 전에 삽입한다. 트레이는 3개부터 발동하며 기본 회차당 1회다. 최대 횟수를 2 이상 또는 무제한(0)으로 바꾸면 30초 재발 대기를 사용한다. 배달에서는 가까운 1.15 월드 단위에서 F로 4초 포박할 수 있고, 풀린 뒤 0.9초 동안 다시 잡히지 않는다. 도주 속도는 초당 4 월드 단위다.
