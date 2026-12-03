# 제3대기실 날아차기 · 반격

- 제작 도구: 내장 image_gen, 투명 PNG 1536×1024.
- 저장: `Assets/Sprites/Stage5/Characters/Protagonist/Resources/Stage5/KickCounterV1.png`.
- 참조: `Secretary_Kick.png`의 비니·줄무늬 직원, `ProtagonistIdleWalkV4.png`의 배달원.
- 6열×3행: 오른쪽으로 달려와 발차기하는 직원 6장, 왼쪽으로 반격하는 배달원 6장, 맞고 날아가는 직원 6장.
- 발차기와 반격에는 행별 공통 바닥 피벗을 사용한다. 맞고 날아가는 자세는 몸 중심 피벗으로 회전시키고, 몸 전체가 화면 왼쪽 밖으로 나간 뒤 숨긴다.
- 3대기실 피격 후 넘어짐·기기는 기존 `CourierGroundV7.png`를 재사용한다. 2대기실 왼쪽 도주는 기존 `StaffFleeV1.png` 아이돌 행을 수평 반전해 사용한다.

## 생성 프롬프트

```text
Use case: stylized-concept. Transparent production pixel-art game animation atlas, EXACTLY 1536x1024, SIX columns and THREE rows, 18 isolated whole-body sprites, consistent dark outlines and chibi proportions matching reference characters. No text, backdrop, floor, shadow, impact bursts or extra objects. Each character completely within a 256x341 cell, generous transparent margins. Image 1 is the rival staff: gray knit beanie, swept dark purple hair, thin moustache, rainbow striped long-sleeve shirt, BLUE trousers, black sneakers. Image 2 courier wears beige sesame burger-bun hat with green lettuce/yellow cheese, short dark hair, neutral IVORY WHITE chef coat and WHITE trousers, brown shoes. Preserve reference identity and colors; no red/pink courier outfit. ROW 1 six-frame striped rival running and FLYING KICK to the RIGHT: 0 running right, 1 crouched spring with knees bent, 2 jump with leading RIGHT-pointing shoe extended, 3 full horizontal flying side kick right, 4 continued full extension, 5 landing recovery crouch. Enemy faces RIGHT in every frame, soles and limb anatomy readable. ROW 2 six-frame courier COUNTER flying kick to the LEFT: 0 pivots left with irritated determined brows, 1 bends knees ready, 2 leaps to LEFT with raised bent leg, 3 powerful leftward flying kick with left shoe extended toward left edge, 4 full left kick extension, 5 returns upright planted feet facing LEFT. Courier expressions determined, small clenched mouth, no added particles. ROW 3 six-frame striped rival being struck and knocked BACK toward LEFT: 0 startled impact arms wide, 1 recoils torso left, 2 folds knees and curls, 3 tucked torso legs bent, 4 dazed loose-limbed recoil, 5 curled knocked-away pose; all are airborne tumbling BODY SHAPES (engine will continuously rotate them), no swirl lines or stars. Do not draw any other character, weapons or bags in cells. Preserve consistent head and torso scale across all frames, true transparent alpha and clean opaque character interiors. Smooth continuous readable poses for running, jumping, counter kick and hit recoil.
```
