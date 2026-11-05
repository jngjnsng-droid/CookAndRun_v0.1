// Lossless changed-rectangle APNG packaging of Unity-rendered frames. No game art is modified.
using System;
using System.IO;
using System.Text;
using System.Drawing;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;
using System.Collections.Generic;
public static class DeliveryAnimationPreview
{
    static uint[] table=CreateTable();
    static uint[] CreateTable(){var a=new uint[256];for(uint i=0;i<256;i++){uint c=i;for(int k=0;k<8;k++)c=(c&1)!=0?0xedb88320^(c>>1):c>>1;a[i]=c;}return a;}
    static void Number(Stream s,uint n){s.WriteByte((byte)(n>>24));s.WriteByte((byte)(n>>16));s.WriteByte((byte)(n>>8));s.WriteByte((byte)n);}
    static uint Read(byte[] b,int i){return (uint)(b[i]<<24|b[i+1]<<16|b[i+2]<<8|b[i+3]);}
    static void Chunk(Stream s,string type,byte[] bytes){Number(s,(uint)bytes.Length);var name=Encoding.ASCII.GetBytes(type);s.Write(name,0,4);s.Write(bytes,0,bytes.Length);uint crc=0xffffffff;foreach(byte b in name)crc=table[(crc^b)&255]^(crc>>8);foreach(byte b in bytes)crc=table[(crc^b)&255]^(crc>>8);Number(s,crc^0xffffffff);}
    static byte[] Idat(byte[] png){using(var m=new MemoryStream()){for(int i=8;i<png.Length;){int n=(int)Read(png,i);if(Encoding.ASCII.GetString(png,i+4,4)=="IDAT")m.Write(png,i+8,n);i+=n+12;}return m.ToArray();}}
    public static string Build(string folder,int fps)
    {
        var files=Directory.GetFiles(Path.Combine(folder,"Sequence"),"*.png");Array.Sort(files,StringComparer.Ordinal);
        var info=File.ReadAllText(Path.Combine(folder,"SequenceInfo.json"));int marker=info.IndexOf("\"frames\":")+9;int end=info.IndexOf(',',marker);int count=int.Parse(info.Substring(marker,end-marker));
        byte[] old=null;int stride=0;uint sequence=0;string output=Path.Combine(folder,"DeliverySequence.apng");
        using(var stream=File.Create(output)){
            byte[] first=File.ReadAllBytes(files[0]);stream.Write(first,0,8);var header=new byte[13];Array.Copy(first,16,header,0,13);Chunk(stream,"IHDR",header);
            using(var ctl=new MemoryStream()){Number(ctl,(uint)count);Number(ctl,0);Chunk(stream,"acTL",ctl.ToArray());}
            for(int frame=0;frame<count;frame++)using(var image=new Bitmap(files[frame])){
                int w=image.Width,h=image.Height;var data=image.LockBits(new Rectangle(0,0,w,h),ImageLockMode.ReadOnly,PixelFormat.Format24bppRgb);stride=data.Stride;
                var pixels=new byte[stride*h];Marshal.Copy(data.Scan0,pixels,0,pixels.Length);image.UnlockBits(data);
                int left=0,top=0,right=w-1,bottom=h-1;
                if(old!=null){left=w;top=h;right=bottom=-1;for(int y=0;y<h;y++){int start=y*stride,firstChange=0,last=w*3-1;while(firstChange<=last&&pixels[start+firstChange]==old[start+firstChange])firstChange++;if(firstChange>last)continue;while(pixels[start+last]==old[start+last])last--;left=Math.Min(left,firstChange/3);right=Math.Max(right,last/3);top=Math.Min(top,y);bottom=Math.Max(bottom,y);}if(right<0)left=top=right=bottom=0;}
                var rect=new Rectangle(left,top,right-left+1,bottom-top+1);byte[] encoded;
                using(var crop=image.Clone(rect,PixelFormat.Format24bppRgb))using(var png=new MemoryStream()){crop.Save(png,ImageFormat.Png);encoded=Idat(png.ToArray());}
                using(var ctl=new MemoryStream()){
                    Number(ctl,sequence++);Number(ctl,(uint)rect.Width);Number(ctl,(uint)rect.Height);Number(ctl,(uint)left);Number(ctl,(uint)top);
                    ctl.WriteByte(0);ctl.WriteByte((byte)(frame==count-1?fps:1));ctl.WriteByte(0);ctl.WriteByte((byte)fps);ctl.WriteByte(0);ctl.WriteByte(0);Chunk(stream,"fcTL",ctl.ToArray());
                }
                if(frame==0)Chunk(stream,"IDAT",encoded);else using(var payload=new MemoryStream()){Number(payload,sequence++);payload.Write(encoded,0,encoded.Length);Chunk(stream,"fdAT",payload.ToArray());}
                old=pixels;
            }
            Chunk(stream,"IEND",new byte[0]);
        }
        return count+" frames / "+fps+" fps / "+new FileInfo(output).Length+" bytes";
    }
}
