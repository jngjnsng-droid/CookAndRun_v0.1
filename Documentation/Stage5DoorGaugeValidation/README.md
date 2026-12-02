# 제2대기실 문틀 수정 및 3번 공용 쟁탈 게이지 검증

- Unity 6000.0.65f1 격리 프로젝트 EditMode, 최종 23/23 통과 (Results.xml).
- 이식 출처: Test/origin/Test 81cb509c906529cb2f2140c2ba4e2c89c7d881a3. StudioGuestDoorway와 StudioDoorwayVisibilityTests는 해당 커밋과 동일하다.
- Stage5HallPlayTests: 본편/연습 성공, 문 안의 수령·봉투 접점·바닥·동일 전신 유지, 게이지 표시와 실제 연타, 실패·재시도 검증.
- StudioDoorwayVisibilityTests: 문짝/주민 가시성 및 2대기실 수령 단계별 마스크·문설주·픽셀 범위 검증.
- Stage5DeliveryRaceTests: 기존 방 진행과 3번 동일 게이지 규칙(50 시작, 초당 -20, 새 입력 +5, 유지 키·정지 차단, 100 종료) 검증.
- NPC 수정은 관련 파일/검증만 이식했으며 Test 전체 브랜치를 병합하지 않았다.
