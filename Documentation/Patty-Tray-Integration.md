# 완성 패티 트레이

Kitchen의 빈 트레이(채소 바로 왼쪽) 앞에서 F를 누르면 공용 인벤토리의 완성 패티를 전부 옮긴다. 음료와 감자튀김은 순서를 유지한다. 패티가 없으면 안내를 숨기며, 가장 가까운 조리 기구 하나만 F를 처리한다. 일시정지·로딩·게임방법 창·SetInputBlocked(true) 동안 이동하지 않는다.

기존 cookedPatty와 제공된 ‘패티 내려놓기’ 이미지를 사용한다. 한 층에 왼쪽/오른쪽 두 개를 표시하고 세 번째부터 위층에 쌓는다. 배치는 KitchenCookingConfig의 pattyTrayCenter/PattyWidth/ColumnSpacing/LayerHeight(원본 맵 픽셀)로 조절한다. 씬 원본은 변경하지 않는다.

## 조립 화면 연결

`PattyTrayStock.Instance.Count`가 트레이에 저장된 완성 패티 수(개)다. 조립 확정 시 `PattyTrayStock.Instance.TryConsume(amount)`를 한 번 호출한다. 성공하면 true와 저장/Changed, 수량 부족·0 이하이면 false이며 차감하지 않는다. 인벤토리의 CookedPattyCount와 합쳐서 중복 차감하지 않는다.

화면 OnEnable에서 Changed를 구독하고 Count를 즉시 읽는다. OnDisable에서 구독을 해제한다. 이벤트 인자는 저장 후의 현재 개수(개)이며 표시만 갱신한다. 이미 만들어진 트레이 표시도 이 이벤트로 갱신된다. 조립 화면에서 다시 Kitchen으로 돌아오면 저장된 수량으로 층을 복원한다.

내려놓기 입력은 PattyTrayStation.TryDeposit()을 통한다. 거리/차단/우선순위 판정 실패는 0, 성공은 이동 개수다. 제조/포장 화면이 열리면 다른 조리 기구와 함께 SetInputBlocked(true), 닫을 때 false를 전달한다.

트레이 수량은 현재 게임 실행 중에만 메모리에 보관한다. Kitchen→조립 화면→Kitchen 씬 이동에는 유지하며, Play를 종료 후 다시 시작하거나 앱을 새로 실행하면 0개로 초기화한다. Domain Reload를 꺼도 동일하다. 이전 버전의 PlayerPrefs 트레이 저장 키는 실행 시작 시 제거한다. 새 챕터 진입만으로는 초기화하지 않는다. 공용 인벤토리는 기존대로 씬/Play 재시작 시 비워진다.
