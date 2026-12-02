# 5스테이지 첫 다리걸기 에셋

2026-12-02. 기본 내장 image_gen 사용. 기존 원본은 덮어쓰지 않았다.

## V7: 모자/조리복 원색 유지

최신 주인공은 `Assets/Sprites/Stage5/Characters/Protagonist/Resources/Stage5/CourierGroundV7.png`다. 내장 image_gen으로 V6의 모자/조리복/신발 색상을 평상시 `ProtagonistIdleWalkV4`/`ProtagonistRunV3` 기준에 맞췄다. 기존 원본과 동작·표정은 보존한다. 배경 샘플의 alpha=0을 확인했다.

18포즈 전체에서 모자는 연한 베이지, 조리복은 중성 아이보리/회색·베이지 그림자로 통일했다. 붉은/분홍/살몬빛 옷 그림자를 제거했다. 피부·붉은 입·갈색 외곽선은 보존하며, 원본 공유 재질 틴트와 분리한 흰색 비조명 표시로 재생한다.

직원 원화는 기존 그대로 두고 대기/공격/도주의 기준 키를 10% 늘렸다. 발 바닥 높이와 접촉점도 같은 기준 키를 사용한다.

최종 편집 프롬프트 (대상 V6 / 색상 참조: 평상시 정지·걷기 V4, 달리기 V3):

> COLOR-CONSISTENCY FIX ONLY. Edit image1 the 6x3 falling/crawling chef atlas. Images2 and3 are authoritative NORMAL character color references. The error is a RED/PINK/SALMON tint on the hat and white chef uniform in image1. Recolor ONLY the hat, white chef coat/apron/pants and shoes in ALL EIGHTEEN poses to MATCH the NORMAL colors in images2/3: chef uniform is neutral warm IVORY WHITE with soft neutral gray/taupe/beige shadows, NOT pink, NOT salmon, NOT red reflected lighting; hamburger bun hat is light cream beige with ivory sesame highlights and neutral tan shading, NOT orange-red or pink; lettuce green and cheese yellow match references; shoes same normal dark brown. Keep consistent exact same garment base colors across every pose including belly-down impact, push-up and crawl. Preserve all image1 poses, exact 6x3 cell layout, canvas 1536x1024, pixel positions, anatomy, line art, skin, hair, and ALL facial expressions (bottom-row LEFT eye > and right open eye and round red mouth) unchanged. Do not remove or change mouth red, natural skin or brown outlines. Preserve crisp true zero-alpha transparent background: EVERY blank area alpha=0, no gradient, no glow, no background shadows. No redesign, no new objects, no text. Final production sprite atlas with normal hat and uniform palette maintained continuously.

## V6: 왼쪽 눈 찡그림

V6 주인공 원본은 `Assets/Sprites/Stage5/Characters/Protagonist/Resources/Stage5/CourierGroundV6.png`다. 내장 image_gen으로 V5의 기는 6프레임에서 화면 왼쪽 눈(귀에 가까운 눈)만 `>` 모양으로 감도록 편집했다. 반대쪽 눈, 달리기 눈썹과 둥근 입, 몸 동작은 유지한다. 튜토리얼 땀은 기존 원본을 그대로 표시한다. 이전 에셋은 보존했다.

착지 후 엎드림은 1초이며 이후 기존 일어나기 0.8초를 거쳐 총 1.8초 뒤 이동한다. 기는 속도 45%, 낙법 0.44초와 직원 도주는 유지한다.

최종 편집 프롬프트 (대상 V5):

> Precise edit of this exact 6x3 chef sprite animation atlas. Change ONLY ONE EYE in each of the six BOTTOM ROW crawling sprites: replace the eye on the LEFT SIDE OF THE IMAGE FACE (the eye nearer the ear/back of head) with a tightly squeezed shut BLACK chevron shaped exactly like the greater-than symbol >, two short straight black diagonal strokes meeting at a point toward the right/nose. This should clearly read as one strained shut eye >. Keep the OTHER eye on the right side open as the same small vertical black rectangular eye. Keep eyebrows and small round red O mouth unchanged. Preserve all 18 body poses, faces except that single eye, scale, outlines, clothes, hats, exact canvas size and 6x3 grid positions, and true alpha transparency. All TOP TWO ROWS must remain unchanged. No sweat beads, no extra expression lines, no cheek blush, no other changes, no background, no text.


V6 투명 배경 최종 보정 프롬프트:

> BACKGROUND REMOVAL ONLY. This 6x3 game sprite atlas accidentally contains a semi-opaque BROWN GRADIENT/GLOW behind the characters. Remove EVERY brown/black background pixel and ALL background halos/shadows to TRUE ZERO-ALPHA TRANSPARENCY throughout the canvas, including around and between all limbs and under feet. Keep ALL 18 chef characters perfectly unchanged with exact poses, sizes, positions, brown outlines and clothing. CRITICAL preserve the bottom-row left eyes shaped > and right open eyes and round red mouths exactly. Preserve exact 1536x1024 canvas and grid positions. Output an actual RGBA cutout: only character silhouettes opaque, EVERY blank area alpha=0, NO semi-transparent background gradient, NO brown glow, NO floor, NO added shadow, NO text, NO painted checkerboard. This is a technical transparent sprite cleanup, not a redesign.

## V5: 튜토리얼 원본 땀 사용

V5 주인공 원본은 `Assets/Sprites/Stage5/Characters/Protagonist/Resources/Stage5/CourierGroundV5.png`다. 내장 image_gen으로 V4에서 얼굴에 붙어 있던 민트색 땀만 제거했다. 표정과 자세는 유지했고 이전 원본은 보존했다.

실제 땀은 **튜토리얼 원본** `Assets/Sprites/Player/Player_Sprite_run0.png`를 `StudioCast.tutorialRunSweatSource`로 직접 참조한다. `Player0.run`의 6컷과 같은 순서/12fps로, 각 셀의 파란 땀 영역만 표시한다. 원본 PNG/Importer/Animator를 수정하지 않으며 별도 생성 땀 이미지나 사본은 사용하지 않는다. 고정 기준점으로 잘라 원본의 한두 방울 배치 변화도 유지하고, 실제 이동 중 머리 위에만 표시한다. 분사·회전·페이드 궤적은 제거했다.

첫 방 착지 후 회복은 3초에서 1.1초로 줄였다. 약 0.2초 뒤부터 몸을 일으키며, 세 번째 방의 회복은 3초를 유지한다. 수치는 구현 조절 값이다.

V5 최종 편집 프롬프트 (대상 V4):

> Edit target: this exact 6x3 chef animation atlas. Remove ONLY the tiny CYAN SWEAT BEAD painted on the temple/hairline in each of the bottom row six crawling sprites. Fill that tiny spot with the matching existing skin/hair color and outline. Keep every facial expression exactly unchanged: open rectangular eyes, short straight eyebrows and small round red mouth. Keep ALL 18 body poses, dimensions, cell positions, scale, character outlines, hats, clothes, ALL top two rows, original alpha transparency identical. Do not add any sweat or drops elsewhere: the game will render its original tutorial sweat separately. No other change, no background, no text.

## V4: 달리기 표정과 직원의 오른쪽 도주

V4 주인공 원본은 `Assets/Sprites/Stage5/Characters/Protagonist/Resources/Stage5/CourierGroundV4.png`다. 직원 도주 원본은 같은 폴더의 `StaffFleeV1.png`다. 내장 image_gen으로 제작했으며 이전 원본은 보존했다.

- 기는 얼굴만 `ProtagonistRunV3.png`의 짧은 검정 눈썹, 뜬 사각 눈, 작은 둥근 붉은 입으로 맞췄다. 걱정 주름·처진 눈꺼풀·붉은 볼은 제거하고, 관자놀이 땀과 기존 몸 동작은 유지했다.
- 직원 도주 시트는 6열 × 3행이다. 위에서부터 민소매 직원, 분홍 의상 직원(자기 노란 가방), 줄무늬 직원의 오른쪽 달리기다. 같은 행에서 발 바닥 기준과 배율을 맞추고 이동 거리에 따라 프레임을 고른다. 몸 전체가 카메라 밖으로 나간 뒤 표시를 마친다.
- 낙법은 접촉 후 0.44초로 단축했다. 기는 이동 속도 50%와 땀방울, 회복/배달 판정은 유지한다. 숫자는 구현 조절 값이다.

주인공 최종 프롬프트 (편집 대상: V3 / 표정 참조: 달리기 V3):

> Edit target is image1, the EXACT 6 columns by 3 rows chef sprite atlas. Image2 is ONLY the required facial expression reference. Preserve image1 exact canvas dimensions, layout, all body poses, hat, costume, positions and scales, palms-and-knees crawl anatomy, all top TWO rows unchanged. Change ONLY the facial expressions in the BOTTOM row six crawling sprites to EXACTLY MATCH image2 RUNNING face: simple short thick straight black eyebrows angled slightly inward/down at the inner corners (determined effort), simple small vertical rectangular black eyes FULLY OPEN, small ROUND red O-shaped mouth. Copy the same eye shapes, eyebrow shapes, and mouth shape from image2, adjusted to image1 face scale. NO droopy eyelids, NO shut eyes, NO curved worried eyebrows, NO wrinkles or forehead furrows, NO rosy flushed cheeks, NO grimace. Keep small cyan sweat beads at temples, and preserve all current body animation and true alpha transparency. This is the normal RUNNING face reused while crawling, not a new exhausted expression. No new background, no text.

도주 최종 프롬프트 (참조: `Secretary_TankIdle.png`, `Secretary_Idol.png`, `Secretary_StripeIdle.png`):

> Create production game RUN animation atlas, true transparent PNG, landscape 1536x1024. EXACTLY SIX columns x THREE rows, 18 isolated full-body sprites. Each row is a six-frame smooth looping RUNNING RIGHT sequence, toe-off, airborne, contact, opposite toe-off, airborne, contact, alternating arms and legs, elbows bent, natural forward lean. Preserve EXACT character identity, proportions, face, outfits, palette and warm hand drawn dark-outline chibi art from corresponding reference. ROW1 only reference1: slim adult male rival, gray knit cap, swept brown hair, WHITE TANK TOP, black trousers and black shoes, running RIGHT with sly determined face. ROW2 only reference2: the pink bow and pink uniform disguised rival, swept brown hair, running RIGHT, holding their OWN small yellow handbag close to body with one hand while opposite arm pumps. No delivery bag. ROW3 only reference3: gray cap male in MULTICOLOR STRIPED shirt, blue trousers, white shoes, running RIGHT. Each cell has identical camera and consistent body/head scale within that row, common ground baseline at 90% of each row, preserve head heights across the cycle with small natural airborne bob. Generous empty margins, no body crosses a cell boundary, no cut off limbs. NO walking, NO standing poses, NO text, NO numbers, NO grid, NO ground, NO glow or shadow halos, NO scenery, true zero-alpha background. Complete leg cycles that clearly read as RUNNING away.

## V3: 발 접촉 후 낙법, 지친 표정과 땀

V3 주인공 원본은 `Assets/Sprites/Stage5/Characters/Protagonist/Resources/Stage5/CourierGroundV3.png`다. 별도 땀방울은 같은 폴더의 `CrawlSweatV1.png`다. 내장 image_gen으로 제작했고 기존 V2는 보존했다.

- 기는 6프레임의 얼굴을 지친 표정으로 변경했다. 눈썹을 찡그리고 눈을 반쯤 감으며 헐떡이는 입과 붉어진 볼, 머리카락 옆의 청록색 땀을 추가했다. 기존 넘어짐/몸 일으키기 12포즈와 네 발 자세는 유지했다.
- 실제 이동 중에는 별도 땀방울 3개가 관자놀이에서 뒤로 흩어지며 떨어진다. 좌우 방향을 따르고 정지 후 짧게 사라진다. 영업 시계로 재생하며 UI를 추가하지 않는다.
- 실패 후 직원의 뻗은 신발 앞끝까지 먼저 접근한다. 낙법 첫 포즈의 앞 신발을 그 위치에 맞춘 뒤 낙법 시계를 시작하므로 입력 실패 순간에 공중에서 먼저 넘어지지 않는다. 접촉 전에는 전용 낙법 표시를 켜지 않는다.
- 이동 속도는 걷기의 50%(직전 65%)다. 낙법/일어나기/문 배달과 A의 상태 변경 요청 경로는 유지한다. 연출 수치는 조절 값이다.

표정 원본 최종 프롬프트 (편집 대상: V2):

> Edit target: this exact 6 columns by 3 rows chef animation atlas. Preserve EXACT canvas size, 6x3 cell layout, positions, all body poses, floor baselines, scale, costume, hamburger hat, linework and all top TWO rows unchanged. Change ONLY the bottom row six hands-and-knees crawling poses: give the boy a clearly exhausted strained expression in EVERY frame: inward raised knitted eyebrows, half closed weary eyes, open small panting mouth, subtle flushed cheeks; visible pale cyan sweat beads touching his temple/cheek beside the hairline. Animate his weary facial effort subtly across the six frames. Keep belly raised, palms and knees supporting him, same poses and anatomy. NO lying prone. No detached droplets outside character (those will be separate game particles). Preserve true alpha transparency and original character silhouette except tiny attached sweat beads on temples. No backdrop, no glow, no grid, no text. Final production sprite atlas matching original.

땀방울 최종 프롬프트:

> Production game particle sprite atlas on true transparent alpha background: exactly THREE equal square cells in one horizontal row, 1536x512 landscape. Each cell contains ONE small cyan sweat droplet in the center, isolated with generous blank margins. Cell1 upright short tear drop, cell2 slightly stretched tear tilted 20 degrees, cell3 small round droplet. Bright pale cyan center with dark teal thin hand drawn outline and one tiny white shine, clean readable silhouette suitable for a warm hand drawn chibi chef game. No face, no character, no other objects, no text, no ground, no glow, no background color, NO checkerboard painted on image. Consistent stroke thickness.

## V2: 철푸덕 착지 후 네 발로 이동

V2 원본은 `Assets/Sprites/Stage5/Characters/Protagonist/Resources/Stage5/CourierGroundV2.png`다. V1은 기존 직원/음표 연결과 이전 원본 보존을 위해 유지한다.

- 6열 × 3행. 첫 행은 발이 걸림→팔 뻗기→손 짚기→팔꿈치 접힘→철푸덕 엎드림 6컷, 둘째 행은 엎드림→손바닥 지지→상체 밀어 올리기→무릎 당기기→네 발 준비 6컷, 셋째 행은 손바닥·무릎으로 기어가기 6컷이다. 배와 골반을 바닥에서 들어 올리며 포복하지 않는다.
- 낙법은 0.66초이며 그 뒤 A의 기존 3초 회복 시간을 사용한다. 착지 후 잠깐 엎드려 있다가 회복 종료 0.9초 전부터 0.12초 간격으로 몸을 일으킨다. 회복 단계 진입 시 낙법 프레임을 되감지 않는다. 이후 문까지 걷기의 65%로 이동한다. 모두 이번 구현의 조절 값이다.
- 각 셀에서 가장 큰 연결 영역인 본체의 alpha 경계를 자르되, 가로 피벗은 공통 셀 중심을 유지한다. 셀 가장자리에 섞인 이웃 신발 조각을 제외한다. 팔을 뻗는 프레임마다 외곽 중심으로 재정렬해 몸이 좌우로 튀는 문제를 피하고, 바닥과 원화 배율을 유지한다.
- 생성은 내장 image_gen, 참조는 V1의 주인공 외형이다. PNG는 실제 alpha/Point/Read-Write/무압축으로 가져온다. 씬·프리팹 연결은 추가하지 않는다.

최종 생성 프롬프트:

> Use the chef boy in reference as IDENTITY AND STYLE reference ONLY. Create a NEW production animation sprite atlas, transparent PNG, 1536x1024 landscape, EXACTLY 6 columns by 3 rows, 18 separate equal rectangular cells. ONLY this one chibi chef boy facing RIGHT: hamburger hat, black hair, white double breasted chef uniform and apron, brown shoes, warm hand-drawn shading and dark brown outlines. No rival. Critical: smooth anatomically redrawn consecutive animation, consistent face, hat/head size, body size and linework in every cell. No rotated standing cutout. All 18 figures fully inside their cells with generous clear margins. Feet/hands floor contact baseline exactly 90% down EACH row cell. No floor drawn. ROW 1, six consecutive FALL poses, left to right: 1 walking foot catches with slight forward pitch arms begin reaching; 2 torso leans further, rear foot leaves floor; 3 torso nearly horizontal falling forward with arms extended down and knees flexed; 4 palms make floor contact elbows slightly bent, knees trailing; 5 elbows collapse, chest and belly descend to floor; 6 flat belly-down splat, cheek near hands, legs trailing, hat remains on. ROW 2, six consecutive RECOVERY poses, left to right: 1 same flat belly-down splat as row1 frame6; 2 palms planted under shoulders head lifts a little; 3 elbows halfway straighten lifting chest, hips still down; 4 chest raised on straight arms while one knee draws beneath belly; 5 both knees underneath hips torso lifted clear of floor; 6 stable ALL FOURS stance palms AND KNEES supporting body, upper legs vertical, back horizontal, belly clearly elevated above floor. ROW 3, six consecutive loopable HANDS AND KNEES CRAWL poses: palms and knees alternate reach and weight shift, slight hip/shoulder counterrotation, moving RIGHT with head raised. EVERY crawl pose MUST have belly and pelvis lifted well off floor on extended arms and bent knees, like a toddler crawling, NOT prone army crawling, NOT forearm crawling, NOT lying flat. First and last crawl poses smoothly connect. Head remains same physical scale in all rows. True alpha transparency in all blank areas, NO background colors, NO glow, NO shadow halos, NO grid, NO text, NO numbering, NO music notes, NO bags, NO detached body parts.

## V1 원본 기록

- `Assets/Sprites/Stage5/Characters/Protagonist/Resources/Stage5/TripAndCrawlV1.png`: 4열 × 3행, 위에서부터 넘어짐 4컷 / 엎드려 기기 4컷 / 경쟁사 직원 휘파람 2컷과 다리 내밀기 2컷. 런타임에서 각 셀의 alpha 경계를 읽어 분할하며 바닥과 동일 배율을 유지한다.
- `Assets/Sprites/Stage5/Characters/Protagonist/Resources/Stage5/WhistleNotesV1.png`: 3열 × 1행 검정 음표. 최종 원본도 검정이며 SpriteRenderer 색상도 검정 `(0,0,0)`으로 고정한다.

두 PNG는 실제 alpha가 있는 투명 에셋이다. Point 필터, Read/Write, 무압축, 밉맵 없음으로 기존 이동 시트의 임포트 설정을 재사용한다. 런타임 Sprite는 화면 종료 시 해제한다. 씬/프리팹의 추가 Inspector 연결 없이 Resources에서 불러온다.

캐릭터 시트의 실제 행 경계는 위에서 0%, 34%, 62%, 100%다. 생성 결과의 여백이 균일하지 않아 이 경계로 나눈 다음 불투명 영역을 자른다. 높이를 단순 3등분하면 기는 행 아래에 직원 모자 조각이 섞인다. 시트를 교체할 때는 경계와 기준 배율도 확인한다.

## 생성 프롬프트

참조 1: `ProtagonistIdleWalkV4.png` (주인공 외형과 화풍). 참조 2: `Secretary_TankIdle.png` (직원 외형).

> Create a production game animation sprite atlas on transparent background, landscape 1536x1024, EXACT uniform 4 columns x 3 rows (12 equal cells). No text, no grid, no scenery. Match the reference hand drawn chibi game art, dark brown outlines, warm shading, exact character identities. Row 1 and row 2: ONLY the white chef boy from reference 1 with hamburger hat, white double breasted chef uniform, brown shoes, facing RIGHT. Row 1 columns 1-4 consecutive natural falling poses: foot caught, torso pitching forward with arms reaching, knees buckling with hands catching floor, elbows bending as belly settles on floor. Each is anatomically redrawn NOT a rotated standing sprite. Row 2 columns 1-4 consecutive looping belly crawl poses, legs trailing LEFT head RIGHT, body fully prone low to floor, alternating forearm reach then pull with slight knee push, keeping same body scale and head size. No dropped bag, hat stays on, no injury. Row 3 ONLY the slim male rival from reference 2, gray knit cap, brown swept hair, white tank top, dark trousers black shoes, facing LEFT. Col1 relaxed leaning backwards against an implied wall (DO NOT draw wall), puckered whistling lips eyes glancing left, hands casually behind body. Col2 same idle with subtle head glance. Col3 shifts weight and slyly extends leftward leg. Col4 fully extended leg to trip passing chef. All frames isolated within their equal cells with consistent ground baseline at 92 percent cell height, full body including hat and shoes, generous transparent margins, consistent scale within each character's sequence. No speech, no music symbols, no other objects.

최종 투명 배경 보정 프롬프트:

> Edit target: this exact 4 by 3 game sprite atlas. Remove ALL the brown/black gradient background and all background glow/shadow. Replace background with true zero-alpha transparency including all spaces between limbs. Keep all 12 characters, all exact poses, sizes, positions, outlines, colors, cell layout and canvas dimensions unchanged. Output actual transparent PNG cutout sprite atlas. NO colored backdrop, NO floor, NO shadows outside bodies, NO checkerboard painted into image.

음표 최초 프롬프트:

> Game sprite atlas: three small musical notes, each isolated on TRUE transparent zero-alpha background. Landscape canvas, exactly three equal square cells in one horizontal row. One eighth note ♪ in cell 1, one pair beamed eighth notes ♫ in cell 2, one eighth note ♪ in cell 3. Cheerful warm ivory yellow filled notes with thick dark brown outline matching hand drawn chibi game art. Clean highly legible silhouettes, no face, no text, no shadows, no background glow, no other objects, generous transparent margins. Used as a tiny whistle visual particle from a character's mouth.

사용자의 검정색 지정에 따른 최종 보정 프롬프트:

> Change ONLY the color of the three musical note sprites to pure solid BLACK (#000000) silhouettes. Remove the yellow fill and brown outline distinction: all opaque parts must be black. Preserve exact shapes, exact positions, exact 3-column atlas layout and dimensions, smooth alpha edges, and TRUE transparent background. No backdrop, no glow, no painted checkerboard. Final asset: three BLACK musical notes on actual zero-alpha transparency.
