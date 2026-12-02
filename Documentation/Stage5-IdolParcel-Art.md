# 제2대기실 아이돌 직원 · 음식 봉투 쟁탈

- 도구: 내장 `image_gen` (투명 배경), 1536×1024 PNG.
- 저장: `Assets/Sprites/Stage5/Characters/Protagonist/Resources/Stage5/IdolParcelV1.png`.
- 참조: `Secretary_Idol.png`의 분홍 리본·아이돌 의상과 `ProtagonistIdleWalkV4.png`의 배달원 외형.
- 6열×3행: 첫 행 응원 춤 6장, 둘째 행 직원의 왼쪽 잡기·당기기·놓기 6장, 셋째 행 배달원의 오른쪽 저항·회수 6장.
- 캐릭터에 봉투를 그려 넣지 않았다. 기존 `delivery_envelope.png`의 음식 종이 봉투 하나를 별도 렌더러로 두 손 사이에 연결한다. 보온 배달 가방은 쟁탈하지 않는다.
- 춤은 7fps이며 행별 공통 바닥 피벗과 고정 픽셀 배율을 사용한다. 직원 키는 제1대기실의 SecretaryHeight 기준이다. 직원 장갑·배달원 손의 프레임별 픽셀 접점에 봉투 윗변 양 모서리를 정렬한다.

## 생성 프롬프트

```text
Use case: stylized-concept. Production transparent 2D game sprite atlas, pixel-art chibi animation matching both reference identities exactly. Output exactly 1536x1024, SIX equal columns and THREE equal rows (18 distinct frames), each character entirely within its own 256x341 cell, broad transparent gutters. No text, grid, environment, floor, shadows, motion trails or bag. Image 1 is the pink idol-disguised rival employee, same swept dark hair with huge pink bow, eye makeup, pink gold-trim idol jacket and pleated skirt, black gloves, white boots, SAME body and head size in all poses. Image 2 is the courier: sesame burger bun cap with lettuce and cheese, dark hair, cream WHITE chef jacket and WHITE trousers, brown shoes. Preserve original neutral ivory and beige palette, NO red/pink uniform on courier. ROW 1: six-frame looping idol cheer dance, whole body facing three-quarter LEFT, both hands waving above head, side-to-side knee bends, alternating heel lifts, smiling enthusiastically. NO bag in dance. ROW 2: six-frame LEFT-facing rival grabbing/tugging sequence: reach both gloved hands to LEFT at waist height, grab imaginary strap, bend knees, lean torso BACK toward right to pull, rock between 3 strained pulling poses, final release recoil. Empty closed fists/hand grip clearly readable at far left of body; NO object drawn. ROW 3: six-frame RIGHT-facing courier resistance sequence: startled turns hands toward right at waist height, grip imaginary strap with both hands, plant feet and bend knees, lean torso BACK toward left, two strained tug poses, final relieved reclaim. Empty hands, NO BAG drawn because a shared bag will be attached between both pairs of hands in engine. BOTH pulling characters keep SAME ground baseline about 315px within row, hands approx 210px down. Consistent anatomy, silhouettes, dark brown outlines, fully opaque character interiors and genuinely transparent background. Fit every extremity within cell with generous gaps. Smooth small changes of pose between consecutive frames. Do not copy any other reference poses; create anatomically plausible expressive dancing and tugging.
```
