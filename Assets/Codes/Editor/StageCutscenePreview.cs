using CookAndRun.Progression;
using CookAndRun.Delivery;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using SessionState=UnityEditor.SessionState;

/// <summary>스테이지 실제 플레이와 기존 연출 미리보기의 공통 에디터 실행 메뉴. 플레이 시작 씬만 임시 지정하며 저장된 씬은 수정하지 않는다.</summary>
[InitializeOnLoad]
public static class StageCutscenePreview
{
    const string Pending="CookAndRun.CutscenePreview.Pending", Ending="CookAndRun.CutscenePreview.Ending", Previous="CookAndRun.CutscenePreview.Previous";
    const string PlayStage="CookAndRun.CutscenePreview.PlayStage";
    const int Room3DeliveryRequest = -4;
    const string Room3Menu = "CookAndRun/연출 미리보기/5 최종전/제3대기실 배달";
    [MenuItem(Room3Menu,false,102)]
    static void OpenRoom3Delivery() => Launch("Assets/Scenes/Stage5_Delivery_Practice.unity",Room3DeliveryRequest,-1);
    [MenuItem(Room3Menu,true)]
    static bool CanOpenRoom3Delivery() => CanPreview();
    static StageCutscenePreview(){EditorApplication.playModeStateChanged+=Changed;}
    [MenuItem("CookAndRun/플레이/0 튜토리얼",false,1)] static void Play0()=>OpenStage(0);
    [MenuItem("CookAndRun/플레이/1 아파트",false,2)] static void Play1()=>OpenStage(1);
    [MenuItem("CookAndRun/플레이/2 학교",false,3)] static void Play2()=>OpenStage(2);
    [MenuItem("CookAndRun/플레이/3 주택가",false,4)] static void Play3()=>OpenStage(3);
    [MenuItem("CookAndRun/플레이/4 공원",false,5)] static void Play4()=>OpenStage(4);
    [MenuItem("CookAndRun/플레이/5 최종전",false,6)] static void Play5()=>OpenStage(5);
    [MenuItem("CookAndRun/플레이/0 튜토리얼",true)]
    [MenuItem("CookAndRun/플레이/1 아파트",true)]
    [MenuItem("CookAndRun/플레이/2 학교",true)]
    [MenuItem("CookAndRun/플레이/3 주택가",true)]
    [MenuItem("CookAndRun/플레이/4 공원",true)]
    [MenuItem("CookAndRun/플레이/5 최종전",true)]
    static bool CanPlayStage()=>!EditorApplication.isPlayingOrWillChangePlaymode;
    [MenuItem("CookAndRun/연출 미리보기/0 튜토리얼/오프닝",false,100)] static void Tutorial()=>Open(0,false);
    [MenuItem("CookAndRun/연출 미리보기/0 튜토리얼/완료 후 지도 소개",false,101)] static void TutorialEnding()=>Open(0,true);
    [MenuItem("CookAndRun/연출 미리보기/1 아파트/오프닝",false,100)] static void Opening1()=>Open(1,false);
    [MenuItem("CookAndRun/연출 미리보기/2 학교/오프닝",false,100)] static void Opening2()=>Open(2,false);
    [MenuItem("CookAndRun/연출 미리보기/3 주택가/오프닝",false,100)] static void Opening3()=>Open(3,false);
    [MenuItem("CookAndRun/연출 미리보기/4 공원/오프닝",false,100)] static void Opening4()=>Open(4,false);
    [MenuItem("CookAndRun/연출 미리보기/5 최종전/오프닝",false,100)] static void Opening5()=>Open(5,false);
    [MenuItem("CookAndRun/연출 미리보기/1 아파트/엔딩",false,101)] static void Ending1()=>Open(1,true);
    [MenuItem("CookAndRun/연출 미리보기/2 학교/엔딩",false,101)] static void Ending2()=>Open(2,true);
    [MenuItem("CookAndRun/연출 미리보기/3 주택가/엔딩",false,101)] static void Ending3()=>Open(3,true);
    [MenuItem("CookAndRun/연출 미리보기/4 공원/엔딩",false,101)] static void Ending4()=>Open(4,true);
    [MenuItem("CookAndRun/연출 미리보기/5 최종전/엔딩",false,101)] static void Ending5()=>Open(5,true);
    [MenuItem("CookAndRun/연출 미리보기/0 튜토리얼/오프닝",true)]
    [MenuItem("CookAndRun/연출 미리보기/0 튜토리얼/완료 후 지도 소개",true)]
    [MenuItem("CookAndRun/연출 미리보기/1 아파트/오프닝",true)]
    [MenuItem("CookAndRun/연출 미리보기/1 아파트/엔딩",true)]
    [MenuItem("CookAndRun/연출 미리보기/2 학교/오프닝",true)]
    [MenuItem("CookAndRun/연출 미리보기/2 학교/엔딩",true)]
    [MenuItem("CookAndRun/연출 미리보기/3 주택가/오프닝",true)]
    [MenuItem("CookAndRun/연출 미리보기/3 주택가/엔딩",true)]
    [MenuItem("CookAndRun/연출 미리보기/4 공원/오프닝",true)]
    [MenuItem("CookAndRun/연출 미리보기/4 공원/엔딩",true)]
    [MenuItem("CookAndRun/연출 미리보기/5 최종전/오프닝",true)]
    [MenuItem("CookAndRun/연출 미리보기/5 최종전/엔딩",true)]
    static bool CanPreview()=>!EditorApplication.isPlayingOrWillChangePlaymode;
    /// <summary>프론트 메뉴 호출: stage=0~5, ending=true는 0~5 종료 연출. 재생 중/잘못된 인자는 무시한다. 저장 확인은 Unity 표준 흐름을 따른다.</summary>
    public static void Open(int stage,bool ending)
    {
        if(EditorApplication.isPlayingOrWillChangePlaymode || stage<0 || stage>5)return;
        string path="Assets/Scenes/"+(stage==0?"Stage_Select":ending?"Stage1_Start":stage==1?"Stage_Select":"Stage"+stage+"_Start")+".unity";
        Launch(path,ending?(stage==0?-3:stage):stage==0?-2:stage==1?-1:0,-1);
    }
    /// <summary>에디터 메뉴: 0~5번을 실제 선택 경로로 실행한다. 재생 중/잘못된 번호는 무시한다.
    /// 원래 열린 씬과 Play 시작 씬은 종료 후 유지하며 수정한 씬은 Unity 저장 확인을 따른다.</summary>
    public static void OpenStage(int stage)
    {
        if(EditorApplication.isPlayingOrWillChangePlaymode || stage<0 || stage>5)return;
        Launch("Assets/Scenes/Stage_Select.unity",0,stage);
    }
    static void Launch(string path,int previewRequest,int playStage)
    {
        if(!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())return;
        var scene=AssetDatabase.LoadAssetAtPath<SceneAsset>(path);
        if(scene==null){Debug.LogError("미리보기 씬을 찾을 수 없습니다: "+path);return;}
        SessionState.SetString(Previous,AssetDatabase.GetAssetPath(EditorSceneManager.playModeStartScene));
        SessionState.SetBool(Pending,true);SessionState.SetInt(Ending,previewRequest);SessionState.SetInt(PlayStage,playStage);
        EditorSceneManager.playModeStartScene=scene;
        EditorApplication.isPlaying=true;
    }
    static void Changed(PlayModeStateChange state)
    {
        if(!SessionState.GetBool(Pending,false))return;
        if(state==PlayModeStateChange.EnteredPlayMode){
            int stage=SessionState.GetInt(PlayStage,-1);
            if(stage>=0) {
                if(!GameplayLoadingBridge.BeginEditorStagePlay(stage))EditorApplication.update+=Prepare;
            } else {
                if(SessionState.GetInt(Ending,0)!=Room3DeliveryRequest) GameplayLoadingBridge.BeginEditorCutscenePreview(0);
                EditorApplication.update+=Prepare;
            }
        }
        if(state==PlayModeStateChange.EnteredEditMode){
            EditorApplication.update-=Prepare;
            EditorSceneManager.playModeStartScene=AssetDatabase.LoadAssetAtPath<SceneAsset>(SessionState.GetString(Previous,""));
            SessionState.SetBool(Pending,false);
        }
    }
    [MenuItem("CookAndRun/메뉴 사용 안내",false,2000)]
    static void Help()
    {
        EditorUtility.DisplayDialog("CookAndRun 메뉴 안내",
            "플레이: 튜토리얼과 1~5스테이지를 오프닝부터 실제 게임까지 실행합니다. 개별 플레이의 재화·클리어는 저장하지 않습니다.\n\n" +
            "연출 미리보기: 오프닝과 엔딩을 확인합니다. 5 최종전의 제3대기실 배달은 문 앞에서 시작해 직접 봉투를 전달합니다. 4스테이지는 엔딩 후 결산까지, 튜토리얼은 완료 후 지도 소개를 보여 줍니다.\n\n" +
            "개발 도구: 기존 씬·에셋을 연결하거나 재구성하는 제작용 명령입니다. 플레이하려면 위의 플레이 메뉴를 사용하세요. 이전 버전 작업은 별도로 묶었습니다.\n\n" +
            "개별 플레이와 미리보기는 Unity 재생 중지로 종료합니다. 원래 열린 씬과 Play 시작 씬 설정으로 돌아옵니다.", "확인");
    }
    static void Prepare()
    {
        if(!EditorApplication.isPlaying)return;
        int stage=SessionState.GetInt(PlayStage,-1);
        if(stage>=0) {
            if(GameplayLoadingBridge.BeginEditorStagePlay(stage))EditorApplication.update-=Prepare;
            return;
        }
        int request=SessionState.GetInt(Ending,0);
        if(request==Room3DeliveryRequest) {
            var flow=GameplayLoadingBridge.BusinessFlow;
            var run=Stage1Run.Instance;
            if(SceneManager.GetActiveScene().name!="Stage5_Delivery_Practice" || flow==null || !flow.IsDeliveryPractice ||
                !flow.CanAcceptActions || flow.IsClockSuspended || GameplayLoadingBridge.IsTransitionActive ||
                run?.Batch?.Delivery.BagCount!=3)return;
            var hall=Object.FindFirstObjectByType<StudioDeliveryHall>();
            if(hall==null)return;
            EditorApplication.update-=Prepare;
            if(!PrepareRoom3(run,hall.GetComponent<Stage1DeliveryController>()))
                Debug.LogError("제3대기실 연습 회차를 준비할 수 없습니다.");
            return;
        }
        if(request>0 && SceneManager.GetActiveScene().name!="Kitchen")return;
        if(GameplayLoadingBridge.BeginEditorCutscenePreview(request))EditorApplication.update-=Prepare;
    }
    // 전용 연습 회차의 앞 두 배달만 정산한다. 마지막 봉투와 문 앞 F 입력은 실제 플레이 흐름에 남긴다.
    static bool PrepareRoom3(Stage1Run run, Stage1DeliveryController scene)
    {
        var flow=GameplayLoadingBridge.BusinessFlow;
        var delivery=run.Batch.Delivery;
        for(int room=1;room<=3;room++)
        {
            if(!flow.RecordStudioEncounter(run.AttemptToken,room) || !flow.ResolveStudioEncounter(run.AttemptToken,room,true))return false;
            if(room==3)break;
            int index=System.Array.IndexOf(run.Batch.Rooms,100+room);
            if(index<0)return false;
            string id=run.Batch.OrderIds[index];
            var order=delivery.ReadOrder(id);
            int? change=order.payment==DeliveryPayment.Cash ? (int?)(order.cashReceived-order.displayPrice) : null;
            if(!delivery.TryDeliverAccepted(id,id,DeliveryAction.Hand,delivery.Revision,true,
                result=>run.Settle(result,100+room,run.AttemptToken),null,out _,out _,change,order.payment))return false;
            run.NotifyChanged();
            flow.PublishStage1Settlement();
        }
        var position=scene.player.position;
        position.x=scene.doors[2].position.x;
        scene.playerBody.position=position;
        scene.player.position=position;
        return true;
    }

}
