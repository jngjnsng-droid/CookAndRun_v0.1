# 이동 추격 및 F 회피 검증

- Unity 6000.0.65f1 격리 프로젝트 EditMode. Results.xml: 3/3 통과.
- 본편 세 방 배달, 연습 세 방 배달/세션 복원, 3번 피격 후 네 발 기기/배달을 검증했다.
- 추격 동안 PlayerMovement 활성·실제 전진·CanAcceptActions·넓은 카메라가 유지된다. 직원이 더 가까워진 뒤에만 조우와 이동 잠금/줌인을 시작한다. 판정과 연출은 같은 Rigidbody2D 좌표를 사용한다.
- F 키캡과 머리 위 F 안내, Space 무시, 초록 구간 F 반격, 이른 F 피격, 기존 회복·기기·도주·VIP 수령을 확인했다.
- MovingKickApproach.png는 이동 추격 뒤 근접하여 발차기로 전환되는 순간의 실제 월드 카메라 캡처다(UI 오버레이 제외).
