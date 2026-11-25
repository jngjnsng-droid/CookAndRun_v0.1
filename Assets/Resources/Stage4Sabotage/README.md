# Stage 4 트레이 방해 표시 에셋

## 현재 연결된 스프라이트

- Assets/Sprites/Stage4/Kitchen (Stage4_Thief_Crawl_Rise.png, Stage4_Thief_Tray_Throw.png) — 조리대 복원 패치, 경쟁사 직원 등장·기상, 트레이 엎기 이미지
- Assets/Sprites/Stage4/Ingredients — 장난감 자동차, 김치, 된장 이미지와 이전 재료 표시용 아틀라스
- Assets/Sprites/Stage4/Delivery — 경쟁사 직원 배달·도주·포박 스프라이트
- 주방과 배달의 달리기는 공용 Resources/Stage3Tug/ThiefRevealedMotionV1.png를 참조한다. Settings와 DeliveryPursuit는 그림을 Unity 에셋 참조로 연결한다.

## 제작 및 적용 기록

- 제작: 내장 `image_gen` 도구, 실제 알파 투명 PNG. 기존 원본은 덮어쓰지 않았다.
- `RivalTrayOverturnV1.png`: 보존한 이전 4프레임 엎기 동작. 1536×1024, 상단 512px만 사용, 384px 너비 4열, 발 기준 y=501(위에서, exclusive). 모든 프레임 동일 크기·발 피벗을 사용하며 프레임마다 확대/축소하지 않는다.
- `EmptyPattyTrayV1.png`: 새 빈 금속 트레이. 기존 배경에 이미 그려진 트레이는 변경하지 않고 엎는 순간에만 회전 표시한다.
- 재사용: `Resources/Stage3Tug/ThiefRevealedMotionV1.png`의 첫 6개 도주 포즈와 `KitchenCookingConfig.cookedPatty`. 기존 직원의 버거 모자·검은 작업복·짧은 신체 비율을 유지한다.
- 적용: `KitchenCookingSetup` → `KitchenTraySabotage.Connect`가 Stage 4의 Kitchen에 표시를 연결한다. 현재 문 출입 연출과 설정은 아래 갱신 내용을 따른다.
- 발동 조건은 Stage 4에서 트레이 3개 이상, 한 회차에 한 번이다. 조립·배달의 별도 방해 기능은 아래 확장 기록을 따른다.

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

`Settings.asset`의 적용 목록과 `DeliveryPursuit.asset`의 적용 목록은 기본 4번이다. 버거마다 첫 정상 재료를 놓을 때 두 종류 중 하나와 1~4번째 정상 재료 사이의 등장 순서를 뽑는다. 먼저 완성하면 저장 전에 삽입한다. 트레이는 3개부터 발동하며 기본 회차당 1회다. 최대 횟수를 2 이상 또는 무제한(0)으로 바꾸면 30초 재발 대기를 사용한다. 공원 12번지에서 경쟁사 직원이 위장 배달을 시작한다. 처음 직원이 화면에 보이고 조작 가능할 때 10초 게이지를 시작한다. 접근하면 도망간다. 플레이어와 가로 거리 8 월드 단위 이상이 1초간 이어지면 착지 후 가까운 주민에게 위장 배달하러 간다. 이탈 조건은 DeliveryPursuit의 loseChaseDistance와 loseChaseSeconds에서 조절한다. 지상 잡기 범위 안에서 F를 누르면 12초간 포박한다. 포획 시간은 1인칭 배달 중에도 흐른다. 풀려나면 현재 위치에서 가장 가까운 주민에게 달려가 도착 후 그 주민의 봉투 인계 자세와 10초 게이지를 사용한다. 타이머는 일시정지와 로딩 중 멈추고 씬 왕복에서 남은 시간을 유지한다. 세 주문을 정확하게 배달하고 현재 직원을 포획했을 때 클리어한다.


## 패티 조리대 오른쪽 문 출입 연출 (2026-11-18)

- 새 투명 PNG `RivalWalkV1.png`: 1536×1024, 상단 360px를 256px 너비 6칸으로 사용한다. 모든 칸의 발바닥 기준 y=338, 접지 기준 x=146, 신체 높이 306px다. 짧은 보폭, 낮은 무릎과 반대 팔 동작으로 접근용 걷기를 구분했다.
- 새 투명 PNG `RivalCabinetMotionV1.png`: 1536×1024, 384×512 크기 4열×2행. 윗줄은 몸을 낮춘 문 출입/일어서기, 아랫줄은 높은 트레이를 향해 손을 뻗어 엎는 4포즈다. 윗줄 발 기준 y=497, 아랫줄 y=467이며 접지점 차이는 스프라이트 피벗으로 보정한다. 프레임마다 배율을 정규화하지 않는다. 문 안쪽의 80% 원근 크기에서 앞으로 걸어 나올 때 부드럽게 기본 크기가 된다.
- 문은 기존 `Sprites/Backgrounds/verification_restored.png`의 패티 조리대 오른쪽 아래 금속 문을 재사용한다. 원본 2048×682 맵의 아래쪽 기준 Rect(211,166,174,77)만 런타임에 잘라 경첩을 축으로 여닫고, 어두운 내부와 문틀 가림을 별도 표시한다. 원본 배경·Kitchen 씬 파일·닫힌 문 이미지는 수정하지 않았다. 이전 `OpenDrawer.png` 표시는 더 이상 실행하지 않는다.
- `Settings.asset`: 문 열기 0.45초, 등장 0.9초, 닫기 0.3초, 접근 3/도주 7 월드 단위/초, 걸음 주기 거리 1.25/2.1, 엎기 0.85초. 지정 트레이 앞에서 짧게 발돋움하며 엎고, 같은 바닥 경로를 빠르게 돌아와 문 안으로 완전히 가려진 뒤 사라진다.
- 주인공의 실제 이동 거리 기반 동작 갱신을 참고했다. 바닥 높이를 기존 충돌체에서 읽고 같은 레이어 규칙의 BoxCast로 벽/기구를 검사한다. 멈추면 프레임 진행과 발소리도 멈춘다. 패티 손실은 기존 `SpillAll()`만 한 번 호출한다. 버거/배달/수동 조리/인벤토리 원본은 변경하지 않았다.
- 제작 도구: 내장 `image_gen`, 실제 알파 투명 출력. 원본 및 사용하지 않은 시안은 덮어쓰지 않았다. Unity의 기존 Stage 3 도주 스프라이트·빈 트레이·완성 패티는 그대로 재사용한다.

### 최종 제작 프롬프트

**걷기** (기존 경쟁사 직원 시안을 편집 대상으로 사용)

Use case: identity-preserve. Asset type: production Unity 2D six-frame walking sprite atlas, actual alpha transparent PNG. Edit target is the provided six-frame rival employee sheet. Preserve exactly the same orange burger hat, swept charcoal hair, sly face, dark zippered work outfit, thick pixel outlines, warm shading, character size, six equal 256px columns on 1536x1024 canvas. Change only the leg and arm poses into a natural SLOW WALK: short relaxed alternating steps, knees stay LOW, one boot always on the ground in every frame, torso upright, small opposite arm swings. No running poses, high knees, airborne poses or jumping. Six distinct consecutive poses for a smooth looping rightward walk. Use top 360px only. Fixed foot sole baseline y=338 from top, fixed head top y=36 and fixed horizontal root x=128 in each cell; body art height 302px; allow tiny head bob only. Everything below y=360 transparent. No tray, no other props, no ground shadow, no backdrop, no labels or guides. Preserve genuine transparent alpha outside the character.

**문 출입·엎기** (기존 `RivalTrayOverturnV1.png`를 외형·그림체 기준으로 사용)

Use case: identity-preserve. Asset type: Unity 2D rival cabinet exit and high tray flipping character animation sheet. Input is the authoritative rival character identity/style reference, not a pose to repeat. Keep orange burger hat with sesame, slick dark hair, sly face, charcoal work suit, gloves, boots, short big-head body proportions, warm pixel shaded thick dark outlines. Transparent PNG 1536x1024 divided into FOUR columns and TWO rows, each frame 384x512. Every frame same character scale, horizontal foot/root x=192 and soles at y=500 within its row. Right-facing. Top row: 1 very low crouch squeezing from under-counter cabinet, head/hat begins at local y=320, boots baseline500; 2 lower crouch headtop250; 3 almost-standing headtop150; 4 fully standing relaxed headtop80. Keep same HEAD/HAT SIZE across all poses; only joints fold to crouch, no scaling. Bottom row: four clear continuous tray-flip gestures from standing position: 1 look up and raise right hand, 2 both arms reaching diagonally up-right with hands at local (310,85), 3 vigorous shove upward-right hands at (330,40), 4 follow-through hands lowering. Body/face near x192, standing hat top80, planted boots baseline500. The counter tray is ABOVE head height; arms must reach UP, not waist level. Draw character ONLY, no tray, food, cabinet, ground, text, frame lines, shadow, glow or background. All empty pixels actual alpha0, preserve four by two grid and fixed foot roots.


### 이번 연출 검증 결과

Unity 6000.0.65f1의 별도 프로젝트/별도 프로필에서 자동 플레이 검사 5개를 통과했다. Stage 4 실제 선택 → Kitchen → 문 열기/등장 → 바닥 이동/장애물 앞 정지 → 트레이 엎기/한 번만 손실 → 더 빠른 도주 → 문 안으로 가려진 뒤 닫기까지 실행했다. 일시정지, Making_Burger 왕복 이어 재생, Stage_Select 이탈 후 이전 작업 미실행, 같은 회차 중복 방지, Stage 1 미발동을 확인했다. 기존 Stage 4 조립·포장·주문 배달·직원 잡기 연계 검사도 통과했다. 실제 씬 카메라의 1280×720 캡처로 문 가림, 바닥 발 위치와 트레이 접촉을 확인했다. 수동 키보드·마우스 플레이와 실행 파일 빌드는 수행하지 않았다. 사용자 저장 데이터를 초기화하지 않았다.


## 독립 트레이를 직접 들고 엎은 뒤 왼쪽으로 도주 (2026-11-18)

- `KitchenCountertopRestoredV1.png`: 내장 image_gen으로 기존 배경에서 패티 트레이만 제거한 별도 복원본이다. 이 이미지의 원본 맵 Rect(614,278,156,65) 영역만 Stage 4의 배경 패치로 표시한다. 그 밖의 배경 픽셀과 다른 스테이지의 공용 배경은 변경하지 않는다.
- 기존 배경의 트레이는 Rect(617,282,148,54)와 테두리 다각형을 사용한 `Stage4IndependentPattyTray` 스프라이트 오브젝트로 재사용한다. `Stage4PattyTrayPose`가 위치와 회전을 관리하고, 기존 저장소 수량으로 만든 패티도 같은 자세를 따라간다. 새 트레이 그림으로 외형을 바꾸지 않는다.
- `RivalTrayLiftV1.png`: 내장 image_gen으로 제작한 실제 알파 투명 8프레임 시트, 1536×1024 / 384×512의 4열×2행이다. 손 뻗기 → 잡기 → 들어 올리기 → 기울이기 → 놓기 → 도주 준비를 표시한다. 윗줄 발 기준 y=494, 아랫줄 y=479, 공통 뿌리 x=188로 보정했다. 손 접점은 Settings의 픽셀 좌표로 연결하며 손 앞부분만 별도 표시하여 트레이 테두리를 잡은 가림 관계를 유지한다.
- `Settings.asset`: 동작 1.6초, 패티 분리 각도 70도, 빈 트레이 복귀 0.45초. 접근 3 / 도주 7 월드 단위/초와 기존 발동 조건(Stage 4, 트레이 3개 이상, 회차당 한 번)은 유지한다.
- 트레이가 기울기 전에는 실제 패티 표시가 함께 움직인다. 충분히 기울면 전부 실제 위치에서 낙하하며 기존 `SpillAll()`로 트레이 수량만 한 번 비운다. 8개 표시 제한은 없고 새로 입고된 재고는 추가 차감하지 않는다. 도주는 왼쪽 카메라 경계 밖까지 같은 바닥·충돌 규칙을 사용한다.

### 제작 프롬프트: 조리대 복원

Use case: precise-object-edit. Edit target: the supplied 2048x682 Unity 2D kitchen background. Create a Stage 4 background variant. Remove ONLY the single EMPTY shallow silver rectangular patty serving tray immediately RIGHT of the two-basket fryer and LEFT of the lettuce container, at original pixels x=616..768, y=344..403 counted from TOP LEFT. Restore a continuous brushed stainless-steel countertop in that small location, matching the existing neighboring work surface, perspective, warm lighting and pixel texture. Keep the fryer, its baskets, the lettuce, all doors, handles, wall tiles, refrigerator, lights, cabinets, floor and every other pixel composition unchanged. Do NOT remove other ingredient containers. This is NOT a sink: after removal the tray location must be a flat solid steel countertop, with no basin, no inset, no rim, no tray-shaped outline and no dark cavity. No new objects, characters, labels or text. Match original very wide 2048x682 canvas and framing exactly, do not crop, zoom or rearrange anything. Output opaque PNG.

### 제작 프롬프트: 직원 들기 동작의 최종 편집

Edit target: the supplied 8-frame rival employee sprite atlas. Preserve character identity, clothes, burger hat, pixel art style and 4x2 grid on 1536x1024 transparent PNG. Correct ONLY pose framing and arm reach. The previous arms were at face height; they MUST reach ABOVE THE TOP OF THE BURGER HAT to grip a high countertop tray. Make each character's normal standing body occupy local y=200 through y=496, hat top y=200, soles y=496, root x=160, same size in ALL eight cells. Leave the upper 200px for raised hands. Frames1,2,3,4,5: BOTH ARMS EXTENDED UPWARD OVERHEAD, hands above the hat at local y=80..140, leaning slightly toward the right. Each gripping palm clearly visible at x=260..300, above the burger hat; not in front of the face. Frame0 reaching diagonally up-right toward that same overhead position. Frame1 catches high tray at palm(290,130); frame2 lift higher palm(290,90); frame3 palm(280,70); frame4 tilt wrists palm(270,70); frame5 tip wrists downward palm(270,90). Frame6 opens fingers and releases overhead at palm(280,140); frame7 lowers arms and looks left ready to run. The tray is NOT drawn; hands curl around its invisible near rim. Keep feet fixed at baseline and exact same head/body size across all frames. Do not draw any tray, food or other objects. Absolute transparent alpha outside characters; remove any haze, glow, gray backdrop or shadows. No lettering, no grid.


### 프레임 기준과 적용 검증

최종 들기 PNG는 1536×1024의 4열×2행이며 셀은 384×512다. 실제 발바닥 피벗은 x=188, 윗줄 y=494/아랫줄 y=479(각 셀의 위쪽 원점)로 맞췄다. 손 접점은 최종 이미지에서 측정한 `Settings.trayHandPixels` 값이다. 같은 PNG에서 손 부분만 앞쪽 레이어로 다시 표시해 트레이 가장자리와 손의 가림 관계를 맞춘다.

Unity 6000.0.65f1 별도 프로젝트·별도 프로필에서 관련 검사 8개를 통과했다. Stage 4 선택 → 문 등장 → 접근/장애물 앞 정지 → 트레이 잡기/들기 → 9개 패티와 함께 45도로 기울기 → 임계 각도에서 실제 위치·회전으로 9개 낙하/재고 한 번만 손실 → 왼쪽 화면 밖 퇴장을 자동 플레이로 실행했다. 트레이를 들던 중 일시정지와 Making_Burger 왕복, 이후 입고된 패티 보존, 재시작 시 표시 단일 생성, Stage 1의 기존 배경/표시, 기존 조립·포장·주문 배달·경쟁 직원 잡기 연계 및 트레이 상태 검사를 확인했다. 실제 씬 카메라의 1280×720 캡처로 손 접점, 비워진 조리대와 패티의 동반 회전·낙하를 확인했다. 수동 키보드·마우스 조작 플레이와 실행 파일 빌드는 수행하지 않았다. 사용자 저장 데이터를 초기화하지 않았다.


## 사진 동작 참고 · 투척 후 독립 비행 · 화면 비율별 퇴장 보완

- 새 투명 PNG `RivalTrayThrowV2.png`를 내장 image_gen으로 제작했다. 사용자 사진은 넓게 버틴 자세, 힘껏 들어 올린 뒤 손을 펼치는 동작만 참고했다. 기존 버거 모자/검은 작업복/직원 외형과 게임의 픽셀 색감은 유지했다. 이전 V1 이미지는 보존한다.
- 1536×1024, 384×512 크기 4열×2행. 모든 포즈의 발 피벗 x=188/y=482(셀 위쪽 원점), 기준 신체 높이 353px. 손 접점은 최종 시트에서 측정한 `Settings.trayHandPixels`다. 준비 → 잡기 → 들어 올리기 → 반동 → 기울여 밀기 → 손 펴기 → 마무리 → 왼쪽 전환 순서다.
- 등장 첫 프레임부터 문 안쪽과 앞쪽 공간을 합친 SpriteMask로 가린다. 도중에 마스크를 끄거나 캐릭터를 80%에서 확대하지 않는다. 발 높이는 걷는 바닥과 같고 모든 구간의 신체 높이를 작업대 손 접점 기준으로 동일하게 맞춘다.
- 손에서 놓는 5번 포즈에서만 `SpillAll()`을 실행한다. 기존 패티는 그때의 실제 위치/회전에서 위로 날아가고, 트레이는 독립된 초기 속도·중력·각속도로 0.9초 비행하여 조리대에 착지한다. 비행 중 이후 입고된 패티는 조리대의 고정 표시 루트에 연결하여 투척에 끼어들지 않게 한다.
- 왼쪽 고정 지도 목표점 대신 카메라의 현재 경계와 전체 SpriteRenderer Bounds로 목표/완료를 판정한다. 직원 퇴장 때만 투명 `SideConfider1`을 제외하며, 실제 장애물과 플레이어 경계 자체는 유지한다. 시간 제한에 따른 중간 제거는 하지 않는다.
- 최종 관련 검사 10항목을 통과했다. 실제 연속 캡처 영상/화면과 범위·확인 방법은 `Documentation/Verification/Stage4RivalThrow/Verification.md`에 보관했다.

### 새 동작 제작 프롬프트 (내장 image_gen)

Use case: identity-preserve. Asset type: production Unity 2D eight-pose tray THROW sprite atlas, actual transparent PNG. Image with cat throwing table is ACTION REFERENCE ONLY: wide planted stance, forceful overhead upward flip and open hands at release; NEVER draw a cat or copy photo style. Existing rival employee sprite sheet is authoritative character identity and art style: keep orange sesame burger hat, swept charcoal hair, sly face, charcoal work suit, gloves and boots, short large-headed cooking-game proportions, warm coarse pixel shading and bold dark outlines. New atlas 1536x1024 with exactly four equal384px columns and two512px rows, eight consecutive frames. SAME character size throughout, boot baseline local y=493, body root x=188, normal standing hat top aroundy=125; do not scale poses. Face right until final recovery looks left. Frames left-to-right: 0 brief anticipation with bent knees and arms ready; 1 both hands curl to GRIP an invisible tray near head height to right; 2 LIFT tray higher overhead; 3 cock body backward preparing upward flip; 4 forceful overhead forward/upward push with braced wide legs, wrists tilt; 5 THROW RELEASE: both arms drive upward and fingers SPREAD OPEN above burger hat, like reference cat, no clenched grip; 6 open-hand follow-through with weight shift; 7 lower arms and turn body/eyes left ready to RUN. Frame1..4 near gloved palm clearly visible for attaching a separate tray. Hands and arms must change clearly between frames, not repeat same raised pose. Feet stationary on baseline except natural knee bend; no jumping, no airborne character. Draw CHARACTER ONLY: no tray, no food, no table, no floor, no shadows, no glow, no backdrop, no text or guides. All outside pixels alpha zero.

### 잡기/들기 손 위치 보완 프롬프트

Edit ONLY frames 1 and 2 of this transparent 4-column x2-row 1536x1024 rival employee atlas (numbered0..7 reading order). Keep frames0,3,4,5,6,7 and the character identity, feet, head size, palette and framing unchanged. Frame1 (top row SECOND cell) must GRIP a high counter tray with both fists ABOVE FACE at local y=160, near fist x=245: arms up like top row FOURTH cell, not arms horizontal. Frame2 (top row THIRD cell) must LIFT higher: both fists local y=125, near fist x=240, above hat brow. Keep boots exactly on existing baseline and body same size. Same chunky pixel-style hands with fingers curled around an invisible tray. No tray or food drawn. Preserve final open-palm overhead throwing pose inspired by the cat reference. True transparent background, no shadow or glow, no labels or cell lines.


## 문 열림과 동시에 엎드려 기어 나온 뒤 일어나기

- 새 `RivalProneCrawlRiseV1.png`를 내장 image_gen으로 제작했다. 실제 크기 1774×887, 4열×2행이며 기어가기 4포즈/일어나기 4포즈를 포함한다. 원본 캐릭터의 버거 모자·짙은 작업복·얼굴·장갑·부츠와 따뜻한 외곽선 표현을 참고했다. 이전 등장/걷기/투척/도주 원본은 덮어쓰지 않았다.
- 런타임에서 각 443×443 영역을 사용하며 시작 위치는 원본 크기의 열/행 비율을 반올림하여 구한다. 바닥 피벗 x=222, 각 프레임의 실제 접촉 y는 윗줄 407/412/412/407, 아랫줄 423/423/420/419(해당 셀 위쪽 원점)다. 정상 신체 높이 395px를 기준으로 동일 배율로 재생한다.
- 문은 기본 0.25초에 열리고 열리는 동안 이미 기어가기 시작한다. 속도는 기존 걷기의 65%, 최소 기어가기 시간은 기존 emergeSeconds를 사용한다. 완전히 나온 뒤 동일한 위치에서 1초에 걸쳐 팔로 받치기 → 무릎 세우기 → 몸 펴기 → 서기를 재생한다. 단계별 기다림이나 이미지 전체 회전/배율 애니메이션은 사용하지 않는다.
- 문 안쪽/바깥쪽에 같은 스프라이트의 각 영역을 별도 마스크로 표시하여 문짝의 앞뒤 가림을 유지한다. 실제 몸 두 개를 생성하거나 별도 위치로 이동시키지 않으며, 두 표시의 위치·포즈·배율은 동일하다. 씬 이탈/회차 초기화는 두 표시 모두 숨긴다.
- 기존 Stage 4/패티 3개 이상/회차당 1회 조건, 트레이 방해의 실제 재고 1회 손실 및 조립·배달 처리는 유지했다. 전체 11항목과 문 가림 보완 후 관련 4항목 재검이 통과했다. 최신 실제 영상/확대 화면과 검증 범위는 `Documentation/Verification/Stage4RivalThrow/Verification.md`에 있다.

### 새 제작 프롬프트 (내장 image_gen)

Use case: identity-preserve. Asset type: production Unity 2D PRONE CRAWL then GET UP sprite animation atlas. The reference is character identity/art style only. SAME rival man, orange sesame hamburger hat, swept dark hair, sly face, charcoal work jacket/pants, gloves and boots, big head and short body, warm pixel shading with thick dark outline. Canvas exactly 2048x1024, FOUR columns and TWO rows, each cell512x512. Eight different poses, fixed scale, grounded pelvis/root at x=256, ground/contact baseline y=496 in EVERY CELL, normal standing height about406px (hat topy90), same head size throughout. Face RIGHT in all frames. TOP ROW is a FOUR-frame looping ARMY BELLY CRAWL: character lies fully HORIZONTAL ON HIS STOMACH, belly/chest close to ground, legs stretched behind to LEFT, gloved forearms pull him to RIGHT, head kept low and looking right. Alternate reaching/pulling forearms and dragging legs so these are visibly different consecutive crawl poses. This is NOT a crouch, not kneeling, not sitting, not just a rotated standing person. Use generous horizontal room; no part cut off. BOTTOM ROW is FOUR getting-up transition poses: 1 both palms press ground below shoulders to prop CHEST UP while belly/hips stay low; 2 bring a KNEE under the body, hands still support; 3 half-standing with one planted boot and body bent forward; 4 fully UPRIGHT, hands relaxed, ready to walk right. Keep hip center x256 and the actual lowest hands/knees/boots on baseline496 so transitions do not jump. Use real joint bends and distinct silhouettes, not scaling or rotating the full character. No tray, no food, no cabinet, no ground/floor, no cast shadow, no glow, no grid/labels. ACTUAL transparent PNG with alpha zero outside character, not a drawn checkerboard.
