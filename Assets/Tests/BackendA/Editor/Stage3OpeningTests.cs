using System;
using System.Collections;
using System.Linq;
using System.Reflection;
using CookAndRun.Delivery;
using CookAndRun.Progression;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;
using Object=UnityEngine.Object;
using Flow=CookAndRun.Progression.GameFlowController;

public sealed class Stage3OpeningTests
{
    static T Field<T>(object o,string name)=>(T)o.GetType().GetField(name,BindingFlags.Public|BindingFlags.NonPublic|BindingFlags.Instance).GetValue(o);

    [Test] public void ImportedSheetAndBannerUseOriginalPixelsAndUniformScale()
    {
        var settings=Resources.Load<ScriptableObject>("Stage3OpeningSettings");Assert.IsNotNull(settings);
        var frames=Field<Sprite[]>(settings,"characterFrames");Assert.AreEqual(12,frames.Length);
        foreach(var f in frames)
        {
            Assert.AreEqual(new Vector2(362,362),f.rect.size);Assert.AreEqual(100,f.pixelsPerUnit);
            var importer=(TextureImporter)AssetImporter.GetAtPath(AssetDatabase.GetAssetPath(f));
            Assert.AreEqual(FilterMode.Point,importer.filterMode);Assert.IsFalse(importer.mipmapEnabled);
            Assert.AreEqual(TextureImporterCompression.Uncompressed,importer.textureCompression);
        }
        Assert.AreEqual(4,Field<Sprite[]>(settings,"meetingFrames").Length);Assert.IsNotNull(Field<Texture2D>(settings,"tutorialBubble"));
    }

    [Test] public void EveryFrameKeepsItsVisibleFeetCenteredAndGrounded()
    {
        var settings=Resources.Load<ScriptableObject>("Stage3OpeningSettings");
        var frames=Field<Sprite[]>(settings,"characterFrames");
        var sheet=new Texture2D(2,2);
        try
        {
            Assert.IsTrue(ImageConversion.LoadImage(sheet,System.IO.File.ReadAllBytes(AssetDatabase.GetAssetPath(frames[0]))));
            var pixels=sheet.GetPixels32();
            foreach(var frame in frames)
            {
                int minX=362,maxX=-1,minY=362;
                // 원본 발 영역의 실제 불투명 픽셀을 측정한다. 임포터의 하드코딩 배열과 비교하지 않는다.
                for(int y=0;y<87;y++)for(int x=0;x<362;x++)
                {
                    if(pixels[((int)frame.rect.y+y)*sheet.width+(int)frame.rect.x+x].a<=180)continue;
                    minX=Math.Min(minX,x);maxX=Math.Max(maxX,x);minY=Math.Min(minY,y);
                }
                Assert.GreaterOrEqual(maxX,minX,frame.name);
                Assert.AreEqual((minX+maxX+1)*.5f,frame.pivot.x,.01f,frame.name+" 발 중심");
                Assert.AreEqual(minY,frame.pivot.y,.01f,frame.name+" 접지선");
            }
        }
        finally { Object.DestroyImmediate(sheet); }
    }
}
