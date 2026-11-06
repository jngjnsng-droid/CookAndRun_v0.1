using System;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
namespace CookAndRun.Delivery.Editor
{
    /// <summary>저장된 씬을 정상 속도로 수동 검토한다. 시작 위치만 런타임에 문 앞으로 옮기며 주문/판정/씬 파일은 변경하지 않는다.</summary>
    public static class DeliveryV41GameViewReview
    {
        const string Key="CNR.V41.GameViewReview",Folder="Documentation/AnimationV41/NativeGameView/";
        static string last="";static bool opening,closing;static int serial;
        [MenuItem("CookAndRun/Delivery/Review Saved v4.1 In Game View")]
        public static void Open()
        {
            Directory.CreateDirectory(Folder);File.WriteAllText(Folder+"Timeline.csv","time,phase,doorAngle,remainingBags,moveEnabled,worldNpc\n");
            EditorSceneManager.OpenScene("Assets/Scenes/Tutorial_delivery.unity");SessionState.SetBool(Key,true);Resume();EditorApplication.isPlaying=true;
        }
        [InitializeOnLoadMethod] static void Resume()
        {
            if(!SessionState.GetBool(Key,false))return;
            EditorApplication.playModeStateChanged-=State;EditorApplication.playModeStateChanged+=State;
        }
        static void State(PlayModeStateChange state)
        {
            if(state==PlayModeStateChange.EnteredPlayMode)EditorApplication.delayCall+=()=>{
                var c=UnityEngine.Object.FindFirstObjectByType<TutorialDeliveryController>();if(c==null)return;
                c.player.position=new Vector3(c.doorstep.position.x-.15f,c.player.position.y,c.player.position.z);c.playerBody.linearVelocity=Vector2.zero;c.playerBody.simulated=true;c.playerMovement.enabled=true;
                EditorWindow.GetWindow(Type.GetType("UnityEditor.GameView,UnityEditor")).Focus();EditorApplication.update+=Observe;
                Debug.Log("V41_NATIVE_READY: actual saved scene, physics enabled; use physical F/Esc/keys/buttons");
            };
            if(state==PlayModeStateChange.ExitingPlayMode){SessionState.SetBool(Key,false);EditorApplication.update-=Observe;EditorApplication.playModeStateChanged-=State;}
        }
        static void Shot(string label){ScreenCapture.CaptureScreenshot(Folder+(serial++).ToString("D2")+"-"+label+".png");}
        static void Observe()
        {
            if(!EditorApplication.isPlaying || EditorApplication.isPaused)return;var c=UnityEngine.Object.FindFirstObjectByType<TutorialDeliveryController>();if(c==null)return;var p=c.firstPerson;
            string phase=p.Phase.ToString();
            if(phase!=last){last=phase;Shot(phase);File.AppendAllText(Folder+"Timeline.csv",$"{Time.time:F3},{phase},{p.DoorAngle:F3},{c.RemainingBags},{c.playerMovement.enabled},{c.npcRenderer.enabled}\n");}
            if(!opening&&p.Phase==DeliveryPresentationPhase.Calling&&p.DoorAngle>15&&p.DoorAngle<70){opening=true;Shot("DoorOpening");}
            if(!closing&&p.Phase==DeliveryPresentationPhase.ClosingDoor&&p.DoorAngle<55&&p.DoorAngle>15){closing=true;Shot("DoorOccludingConnectedArm");}
        }
    }
}
