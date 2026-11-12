using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using CookAndRun.Delivery;
using Flow=CookAndRun.Progression.GameFlowController;
/// <summary>기존 Game View에서 줄다리기를 정지해 그림/접점을 검토한다. 별도 테스트 UI나 씬을 만들지 않는다.</summary>
public static class Stage3TugReview
{
    public static void Open()
    {
        EditorSceneManager.OpenScene("Assets/Scenes/Stage3_Delivery_Practice.unity");
        EditorApplication.update+=Review;EditorApplication.isPlaying=true;
    }
    static void Review()
    {
        if(!EditorApplication.isPlaying)return;
        var c=Object.FindFirstObjectByType<Stage1DeliveryController>();var run=Stage1Run.Instance;
        if(c==null || run==null || run.Batch==null || c.GetComponent<Stage3TugView>()==null)return;
        if(!run.Tug.Encountered) {
            c.player.position=new Vector3(Mathf.Lerp(c.doors[1].position.x,c.doors[2].position.x,.52f),c.player.position.y,0);
            return;
        }
        if(!run.Tug.Active) {
            if(run.Tug.Phase==CookAndRun.Progression.ThiefEncounterPhase.Chasing)
                c.player.position=new Vector3(Mathf.MoveTowards(c.player.position.x,(float)run.Tug.ThiefX,.08f),c.player.position.y,0);
            return;
        }
        Flow.Instance.SetPaused(true);EditorApplication.update-=Review;
        var view=EditorWindow.GetWindow(System.Type.GetType("UnityEditor.GameView,UnityEditor"));view.Focus();
        Debug.Log("STAGE3_TUG_REVIEW_READY");
    }
}
