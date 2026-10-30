# NPC 원화 제작 기록

- 사용 도구: 내장 `image_gen` (imagegen 스킬). CLI/API 대체 경로는 사용하지 않았다.
- 최종 프로젝트 파일: `Assets/Sprites/Tutorial/StyleAligned/tutorial_npc_kitchen_style.png`.
- 첫 참조: `Assets/Sprites/Player/Player_Sprite_0.png` — 주방의 비율/픽셀 표현 기준. 주방 원본은 변경하지 않음.
- 인물/복장 참조: 기존 `tutorial_npc_idle_v2.png`, `Delivery/tutorial_npc_reactions.png`.
- 1차 초안 뒤 2차에서 픽셀 단계를 더 굵게 하고 대기 프레임의 증기를 없앴다. 원본/초안 파일은 덮어쓰지 않았고 최종 선택본만 프로젝트의 새 경로에 복사했다.
- 최종 출력은 1254×1254 RGBA, 대기8/기쁨4/화남4. 실제 알파 경계로 분할하고, 최종 Sprite Rect는 발바닥 중심의 280×280 공통 범위다. 원화의 픽셀은 추가로 늘이거나 누르거나 양자화하지 않았다.
- 생성 시안은 프롬프트의 모든 수치를 자동으로 보장하는 형식이 아니므로 실제 해상도·여백·프레임별 Pivot과 참조는 Unity에서 별도 검사/연결했다.

## 최종 편집 프롬프트

> Edit target: image1, the 4x4 woman NPC sprite sheet. Style reference only: image2 kitchen boy sprite pixel density. Preserve the exact woman identity, compact big head/short body proportions, mint cardigan/cream shirt/yellow skirt/brown shoes, auburn bob/yellow clip/round glasses, all 16 poses and four reaction rows from image1. Make the raster genuinely more chunky pixel art to match kitchen: coherent coarse square pixel grid equivalent about 70-80 pixels standing height, dark 1-logical-pixel brown outline with stair steps, hard-edged shapes and flat 2-3 shade ramps per material, remove all smooth gradients/antialiasing. This is a production atlas, not painted illustration. Fix only idle row 2 column 2: closed gentle mouth and NO steam puff (steam only allowed in the bottom angry row). EVERY character completely contained in its own evenly spaced 4 by 4 cell, large TRANSPARENT gaps around all sides. Final square canvas, exactly 4 columns x4 rows. Keep each sprite only 65-70 percent of its cell height, same size in all cells and same horizontal shoe baseline within every cell; no crossing a cell edge. Keep all heads same scale, planted shoes consistent. Top two rows eight neutral breathing/blink frames; third row 4 happy; fourth row 4 angry with red forehead mark and small white steam puffs only there. Transparent alpha background, no floor shadow, no grid, no labels or text. Do not alter kitchen image or include the boy.

## 연결 계약

원화 제작은 표시 리소스만 교체한다. `TutorialDeliveryController`의 대화/호출/전달/반응 타이밍과 `PlayerMovement` 입력은 변경하지 않는다. NPC 클립/반응 배열과 초기 결과 초상만 새 Sprite에 연결한다. 주방/공용 Player 스프라이트는 기존 파일과 GUID를 그대로 사용한다.
