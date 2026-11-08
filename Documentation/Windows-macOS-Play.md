# Windows·macOS 공용 Unity 프로젝트

- 두 컴퓨터에서 Unity Hub로 **Unity 6000.0.65f1**을 설치하고 저장소의 프로젝트 루트를 연다. 기준 버전은 `ProjectSettings/ProjectVersion.txt`다.
- `Assets/Scenes/MainPlay.unity`를 열어 Play한다. `Kitchen`과 `Making_Burger`를 직접 열어 확인하는 기존 방식도 유지한다.
- 각 컴퓨터에서 Unity가 패키지와 `Library`를 다시 구성하도록 기다린다. `Library`, `Temp`, `obj`, `UserSettings`는 다른 OS에서 복사하거나 Git에 추가하지 않는다.
- 에셋 파일·폴더와 코드에서 참조하는 경로의 대소문자를 동일하게 유지한다. Windows에서 금지되는 문자(`<>:"\|?*`)를 파일명에 사용하지 않는다.
- 배달 에셋 편집 도구는 `Assets` 안에 커밋된 원본 PNG를 사용한다. 개인 바탕화면이나 특정 Windows 사용자 폴더는 필요하지 않다. 원본이 누락되면 도구가 씬·에셋을 변경하기 전에 해당 경로를 알려준다.
- `CookAndRun/Delivery`와 `CookAndRun/Stage1`의 에셋 재구성 메뉴는 기존 제작 도구다. 프로젝트를 열고 Play하기 위해 다시 실행할 필요는 없다.

이 변경은 같은 프로젝트를 두 OS의 Unity Editor에서 사용하는 범위다. 배포용 Windows/macOS 실행 파일 빌드는 포함하지 않는다.
