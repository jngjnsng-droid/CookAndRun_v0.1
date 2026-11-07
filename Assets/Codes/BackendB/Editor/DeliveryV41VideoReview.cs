using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Video;
namespace CookAndRun.Delivery.Editor
{
    /// <summary>편집기 검토 도구. 사용자 녹화/실제 Play 출력 영상을 정상 속도로 디코드한다. 게임 씬/주문/에셋은 수정하지 않는다.</summary>
    public static class DeliveryV41VideoReview
    {
        const string Key="CNR.V41.ReferenceReview";
        static string Output=>Environment.GetEnvironmentVariable("CNR_VIDEO_REVIEW_OUTPUT")??"Documentation/AnimationV41/Reference";
        static VideoPlayer player;static RenderTexture target;static double next;static int count;static double deadline;
        public static void Start()
        {
            count=0;next=0;File.WriteAllText(Output+"Frames.csv","");Directory.CreateDirectory(Output+"Frames");SessionState.SetBool(Key,true);
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene);EditorApplication.isPlaying=true;
        }
        [InitializeOnLoadMethod] static void Resume(){if(SessionState.GetBool(Key,false))EditorApplication.update+=Tick;}
        static void Tick()
        {
            if(!EditorApplication.isPlaying)return;
            if(player==null){
                var go=new GameObject("Reference Video Decoder");player=go.AddComponent<VideoPlayer>();player.playOnAwake=false;
                player.source=VideoSource.Url;player.url=Environment.GetEnvironmentVariable("CNR_VIDEO_REVIEW_SOURCE")??"C:/Users/김재우/Desktop/녹음 2026-11-05 152630.mp4";player.audioOutputMode=VideoAudioOutputMode.None;
                player.renderMode=VideoRenderMode.RenderTexture;target=new RenderTexture(832,456,0);player.targetTexture=target;player.sendFrameReadyEvents=true;player.skipOnDrop=false;
                player.frameReady+=Frame;player.loopPointReached+=Done;player.errorReceived+=(p,e)=>{File.WriteAllText(Output+"Error.txt",e);Finish(1);};
                player.prepareCompleted+=p=>{File.WriteAllText(Output+"Info.json","{\"width\":"+p.width+",\"height\":"+p.height+",\"fps\":"+p.frameRate.ToString(System.Globalization.CultureInfo.InvariantCulture)+",\"frames\":"+p.frameCount+",\"length\":"+p.length.ToString(System.Globalization.CultureInfo.InvariantCulture)+"}");p.Play();};
                deadline=EditorApplication.timeSinceStartup+90;player.Prepare();
                var media=typeof(UnityEditor.Media.MediaEncoder).Assembly.GetTypes().Where(t=>t.FullName.Contains("MediaEncoder") || t.FullName.Contains("VideoTrackAttributes") || t.FullName.Contains("MediaRational")).ToArray();
                File.WriteAllText("Documentation/AnimationV41/MediaApi.txt",string.Join("\n",media.Select(t=>t.FullName+"\n"+string.Join("\n",t.GetConstructors().Select(c=>c.ToString()).Concat(t.GetMethods().Where(m=>m.DeclaringType==t).Select(m=>m.ToString())).Concat(t.GetFields().Select(f=>f.ToString()))))));
            }
            if(EditorApplication.timeSinceStartup>deadline){File.WriteAllText(Output+"Error.txt","Video decode timeout");Finish(1);}
            EditorApplication.QueuePlayerLoopUpdate();
        }
        static void Frame(VideoPlayer p,long frame)
        {
            if(p.time+1/p.frameRate<next)return;
            var old=RenderTexture.active;RenderTexture.active=target;var image=new Texture2D(target.width,target.height,TextureFormat.RGB24,false);image.ReadPixels(new Rect(0,0,target.width,target.height),0,0);image.Apply();RenderTexture.active=old;
            File.WriteAllBytes(Output+"Frames/"+count.ToString("D3")+".png",image.EncodeToPNG());UnityEngine.Object.Destroy(image);
            File.AppendAllText(Output+"Frames.csv",count+","+frame+","+p.time.ToString(System.Globalization.CultureInfo.InvariantCulture)+"\n");count++;next=p.time+.10;
        }
        static void Done(VideoPlayer p){Finish(0);}
        static void Finish(int code){SessionState.SetBool(Key,false);EditorApplication.update-=Tick;Debug.Log("REFERENCE_VIDEO_DECODED "+count);EditorApplication.Exit(code);}
    }
}
