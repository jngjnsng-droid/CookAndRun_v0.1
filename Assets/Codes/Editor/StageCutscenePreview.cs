using CookAndRun.Progression;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using SessionState=UnityEditor.SessionState;

/// <summary>기존 연출을 직접 재생하는 에디터 메뉴. 플레이 시작 씬만 임시 지정하며 저장된 씬은 수정하지 않는다.</summary>
[InitializeOnLoad]
public static class StageCutscenePreview
{
    const string Pending="CookAndRun.CutscenePreview.Pending", Ending="CookAndRun.CutscenePreview.Ending", Previous="CookAndRun.CutscenePreview.Previous";
    static StageCutscenePreview(){EditorApplication.playModeStateChanged+=Changed;}
    [MenuItem("CookAndRun/Tutorial/Preview Opening")] static void Tutorial()=>Open(0,false);
    [MenuItem("CookAndRun/Tutorial/Preview Ending")] static void TutorialEnding()=>Open(0,true);
    [MenuItem("CookAndRun/Stage 1/Preview Opening")] static void Opening1()=>Open(1,false);
    [MenuItem("CookAndRun/Stage 2/Preview Opening")] static void Opening2()=>Open(2,false);
    [MenuItem("CookAndRun/Stage 3/Preview Opening")] static void Opening3()=>Open(3,false);
    [MenuItem("CookAndRun/Stage 4/Preview Opening")] static void Opening4()=>Open(4,false);
    [MenuItem("CookAndRun/Stage 1/Preview Ending")] static void Ending1()=>Open(1,true);
    [MenuItem("CookAndRun/Stage 2/Preview Ending")] static void Ending2()=>Open(2,true);
    [MenuItem("CookAndRun/Stage 3/Preview Ending")] static void Ending3()=>Open(3,true);
    [MenuItem("CookAndRun/Stage 4/Preview Ending")] static void Ending4()=>Open(4,true);
    [MenuItem("CookAndRun/Stage 5/Preview Ending")] static void Ending5()=>Open(5,true);
    [MenuItem("CookAndRun/Tutorial/Preview Opening",true)]
    [MenuItem("CookAndRun/Tutorial/Preview Ending",true)]
    [MenuItem("CookAndRun/Stage 1/Preview Opening",true)]
    [MenuItem("CookAndRun/Stage 1/Preview Ending",true)]
    [MenuItem("CookAndRun/Stage 2/Preview Opening",true)]
    [MenuItem("CookAndRun/Stage 2/Preview Ending",true)]
    [MenuItem("CookAndRun/Stage 3/Preview Opening",true)]
    [MenuItem("CookAndRun/Stage 3/Preview Ending",true)]
    [MenuItem("CookAndRun/Stage 4/Preview Opening",true)]
    [MenuItem("CookAndRun/Stage 4/Preview Ending",true)]
    [MenuItem("CookAndRun/Stage 5/Preview Opening",true)]
    [MenuItem("CookAndRun/Stage 5/Preview Ending",true)]
    static bool CanPreview()=>!EditorApplication.isPlayingOrWillChangePlaymode;
    /// <summary>프론트 메뉴 호출: stage=0~5, ending=true는 0~5 종료 연출. 재생 중/잘못된 인자는 무시한다. 저장 확인은 Unity 표준 흐름을 따른다.</summary>
    public static void Open(int stage,bool ending)
    {
        if(EditorApplication.isPlayingOrWillChangePlaymode || stage<0 || stage>5)return;
        if(!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())return;
        string path="Assets/Scenes/"+(stage==0?"Stage_Select":ending?"Stage1_Start":stage==1?"Stage_Select":"Stage"+stage+"_Start")+".unity";
        var scene=AssetDatabase.LoadAssetAtPath<SceneAsset>(path);
        if(scene==null){Debug.LogError("미리보기 씬을 찾을 수 없습니다: "+path);return;}
        SessionState.SetString(Previous,AssetDatabase.GetAssetPath(EditorSceneManager.playModeStartScene));
        SessionState.SetBool(Pending,true);SessionState.SetInt(Ending,ending?(stage==0?-3:stage):stage==0?-2:stage==1?-1:0);
        EditorSceneManager.playModeStartScene=scene;
        EditorApplication.isPlaying=true;
    }
    static void Changed(PlayModeStateChange state)
    {
        if(!SessionState.GetBool(Pending,false))return;
        if(state==PlayModeStateChange.EnteredPlayMode){GameplayLoadingBridge.BeginEditorCutscenePreview(0);EditorApplication.update+=Prepare;}
        if(state==PlayModeStateChange.EnteredEditMode){
            EditorApplication.update-=Prepare;
            EditorSceneManager.playModeStartScene=AssetDatabase.LoadAssetAtPath<SceneAsset>(SessionState.GetString(Previous,""));
            SessionState.SetBool(Pending,false);
        }
    }
    static void Prepare()
    {
        if(!EditorApplication.isPlaying)return;
        int request=SessionState.GetInt(Ending,0);
        if(request>0 && SceneManager.GetActiveScene().name!="Kitchen")return;
        if(GameplayLoadingBridge.BeginEditorCutscenePreview(request))EditorApplication.update-=Prepare;
    }
}
