using System;
using System.IO;
using UnityEditor;
using UnityEditor.Media;
using UnityEngine;
using Unity.Collections;
namespace CookAndRun.Delivery.Editor
{
    /// <summary>Play 검사가 실제 카메라로 저장한 프레임만 원래 속도(30fps) MP4로 묶는다. 참고 합성 이미지나 에셋은 사용하지 않는다.</summary>
    public static class DeliveryV41MediaExport
    {
        [Serializable] class Info {public int frames,fps,width,height;}
        [Serializable] class AudioInfo {public int sampleRate,channels;}
        [MenuItem("CookAndRun/개발 도구/배달/이전 버전 작업/v4.1 플레이 영상 내보내기")]
        public static void Build()
        {
            string root=(Environment.GetEnvironmentVariable("CNR_DELIVERY_REVIEW_ROOT")??"Documentation/AnimationV41").TrimEnd('/')+"/";Directory.CreateDirectory(root+"Media");
            string labels=Environment.GetEnvironmentVariable("CNR_DELIVERY_REVIEW_LABELS")??"Calm,Angry,Doorstep";
            foreach(string label in labels.Split(',')){
                var info=JsonUtility.FromJson<Info>(File.ReadAllText(root+label+"Info.json"));
                var texture=new Texture2D(info.width,info.height,TextureFormat.RGBA32,false);
                var loaded=new Texture2D(2,2,TextureFormat.RGBA32,false);
                var attributes=new VideoTrackAttributes{frameRate=new MediaRational(info.fps),width=(uint)info.width,height=(uint)info.height,includeAlpha=false,bitRateMode=VideoBitrateMode.High};
                var audioInfo=JsonUtility.FromJson<AudioInfo>(File.ReadAllText(root+label+"Audio.json"));
                using(var encoder=new MediaEncoder(root+"Media/"+label+".mp4",attributes,new AudioTrackAttributes{sampleRate=new MediaRational(audioInfo.sampleRate),channelCount=(ushort)audioInfo.channels,language="kor"}))
                using(var input=new BinaryReader(File.OpenRead(root+label+".f32"))){
                    for(int i=0;i<info.frames;i++){
                        loaded.LoadImage(File.ReadAllBytes(root+"Captures/"+label+"/"+i.ToString("D4")+".png"));texture.SetPixels32(loaded.GetPixels32());texture.Apply();if(!encoder.AddFrame(texture))throw new Exception("Cannot encode "+label+" frame "+i);
                        int count=(audioInfo.sampleRate/info.fps)*audioInfo.channels;var samples=new NativeArray<float>(count,Allocator.Temp);
                        try{for(int j=0;j<count;j++)samples[j]=input.BaseStream.Position<input.BaseStream.Length?input.ReadSingle():0;if(!encoder.AddSamples(samples))throw new Exception("Cannot encode actual Play audio");}finally{samples.Dispose();}
                        if(i%60==0)Debug.Log("V41_ENCODE "+label+" "+i);
                    }
                }
                UnityEngine.Object.DestroyImmediate(texture);UnityEngine.Object.DestroyImmediate(loaded);Debug.Log("V41_MOVIE "+label+" "+info.frames+" frames @ "+info.fps);
            }
        }
    }
}
