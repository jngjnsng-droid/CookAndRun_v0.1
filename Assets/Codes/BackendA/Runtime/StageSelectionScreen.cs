using Flow = CookAndRun.Progression.GameFlowController;
using UnityEngine;

/// <summary>프론트의 저장된 버튼 연결만 담당한다. 재화/시간/진행 변경은 A 관리자에 위임한다.</summary>
public sealed class StageSelectionScreen : MonoBehaviour
{
    /// <summary>프론트: 기존 스테이지 아틀라스의 클리어 리본을 편집 시 연결한다. 미연결은 표시만 생략한다.</summary>
    public GameObject tutorialClearBadge;
    Flow flow;
    void OnEnable()
    {
        flow=Flow.EnsureExists();flow.Changed+=Refresh;
        Refresh();
    }
    void OnDisable() {if(flow!=null)flow.Changed-=Refresh;}
    void Refresh() {if(tutorialClearBadge!=null)tutorialClearBadge.SetActive(flow!=null && flow.TutorialCleared);}
    /// <summary>프론트: 스테이지 버튼 OnClick에 0~5 정수 연결. 전환 거절 시 현재 화면을 유지한다.
    /// 시간/주문은 관리자와 Stage1Entry가 시작하므로 여기서 추가 변경하지 않는다.</summary>
    public void SelectStage(int stageNumber) => Flow.EnsureExists().TrySelectStage(stageNumber);

    /// <summary>프론트: 준비 씬의 돌아가기 버튼 OnClick. 인자/반환값 없음, 전환 중이면 현재 화면 유지.</summary>
    public void ReturnToSelection() => Flow.EnsureExists().ReturnToStageSelection();

    /// <summary>프론트: 기존 상점 버튼 OnClick. 관리자에 진입을 요청하며 재화/구매를 직접 변경하지 않는다.</summary>
    public void OpenStore() => Flow.EnsureExists().OpenStore();

    /// <summary>프론트: 선택 화면의 뒤로 버튼 OnClick. 인자/반환값 없음, 시작했던 메인 메뉴로 이동한다.</summary>
    public void ReturnToMenu() => Flow.EnsureExists().ReturnToMenu();
}
