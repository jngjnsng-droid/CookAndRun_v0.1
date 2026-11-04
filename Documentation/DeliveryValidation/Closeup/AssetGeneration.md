# 근접 배달 보완 에셋 제작 기록

2026-11-04. 내장 `image_gen` 도구를 사용했다. 원본 PNG와 기존 V2는 보존한다. 참고 시안 전체를 게임 배경으로 사용하지 않았다.

## 짧고 귀여운 팔

저장: `Assets/Sprites/Tutorial/Delivery/FirstPerson/Closeup/player_short_cute_arms_v3.png`.

참조: 실제 `Reference/approved_player_outfit.png`, 기존 `Completed/npc_fullbody_poses_v2.png`의 픽셀 그림체. 최초 생성본은 채택하지 않고 아래 편집으로 팔을 줄였다. 최종 생성 경로의 파일명은 `exec-99821757-7c9e-41ca-88a4-b44f17470e54.png`다.

최종 프롬프트:

> Edit target is reference 1 six-pose sprite atlas. Reference 2 is STRICT anatomy and outfit authority for this cute chibi pixel game. Keep atlas 3 columns x 2 rows and pose order. Fix two things only: remove ALL brown/red glow and shadows outside arms so every surrounding pixel is completely transparent; substantially SHORTEN the bare forearms, make elbows rounded and bent outward in foreshortening, short plump chibi arms and SMALL mitten-shaped cute hands like reference2. The hands should look cuddly and stubby, not realistic anatomical hands. Forearm exposed length should be only about 1.2 times fist length, not long straight human arms. Keep red short sleeve high on upper arm ending above elbow at bottom outside corner, white stripe on sleeve ONLY; bare wrists, no cuffs/gloves. 6 tiles: paired curled gripping hands, single knocking fist, single pointing bell finger, paired curled gripping hands reaching slightly, paired lowered gripping hands, paired gently releasing curled small hands. Keep exactly same tile cell bounds aligned at bottom, all limbs safely within their own tile, no objects/envelope/text/background. Dark brown chunky pixel outline, 3 simple flat warm colors; no gradients or realistic rendering. True transparent alpha around arms with NO drop shadow, NO colored haze.

3×2 셀의 실제 알파 경계를 Sprite로 분할한다. 쌍 팔 포즈는 별도 좌/우 Sprite `.asset`으로 원본 텍스처를 참조하며, 종횡비를 유지한 채 봉투의 양옆 접점에 배치한다. 반투명 픽셀의 RGB는 갈색일 수 있고 실제 alpha는 거의 0이다. PNG alpha를 보존하며 JPEG로 합성하지 않았다.

## 추적 말풍선 본체

저장: `Assets/Sprites/Tutorial/Delivery/FirstPerson/Closeup/speech_body_without_tail_v3.png` 및 이를 참조하는 `RoundedSpeechBody.asset`.

최종 생성 파일: `exec-c6d7f21c-466e-42d1-a07d-8b66c17745d2.png`. 원본 `ui_npc_speech_bubble.png`를 참조해 본체에서 고정 꼬리만 제거했다. 추적 꼬리는 기존 원본을 별도 Sprite로 재사용한다.

프롬프트:

> Precise object edit. Preserve this existing game's pixel-art cream/gold/dark brown speech bubble design, outlines and simple rounded rectangular body. Remove the triangular speech tail completely and restore a continuous horizontal bottom border there. No triangular protrusions anywhere. No text, icons or anything else. Symmetric pill-like rounded rectangle with its entire border complete. Tight transparent margin 8 pixels. Match existing chunky pixel edge style and cream fill, dark brown outer edge and narrow gold inner edge exactly. Output true transparent alpha outside the single tail-free bubble, no cast shadow or glow.
