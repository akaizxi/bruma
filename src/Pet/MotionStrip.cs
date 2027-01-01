// SPDX-License-Identifier: GPL-3.0-only
using System;
using System.IO;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Runtime.InteropServices;
using Drawing = System.Drawing;
using Imaging = System.Drawing.Imaging;

namespace Bruma.Jardin {
 // The build supplies four clips. A missing clip falls back to its drawn poses.
 // Decode full transparent frames off the UI thread. Holds share one frozen image.
 internal sealed class MotionStrip {
    readonly string file;
    readonly int width,height;
    readonly byte[] indices;
    readonly Flipbook timing;
    readonly short[,] positions;
    readonly int kind;
    internal const int Food=0,Steps=1,Music=2,Heart=3;
    internal static readonly MotionStrip[] All={
        new MotionStrip(Food,"food",317,224,Flipbook.Hungry,MotionLayout.Food,MotionLayout.FoodIndex),
        new MotionStrip(Steps,"steps",109,122,Flipbook.Steps,MotionLayout.Steps,MotionLayout.StepsIndex),
        new MotionStrip(Music,"music",111,139,Flipbook.Music,MotionLayout.Music,MotionLayout.MusicIndex),
        new MotionStrip(Heart,"heart",95,88,Flipbook.Heart,MotionLayout.Heart,MotionLayout.HeartIndex)
    };
    MotionStrip(int type,string name,int w,int h,Flipbook clip,short[,] layout,byte[] order){
        kind=type;file=name+".gif";width=w;height=h;indices=order;positions=layout;timing=clip;
    }
    internal static readonly string DirectoryName=Path.Combine(Programa.Directorio,"PetMotion");
    static readonly Lazy<Task> loader=new Lazy<Task>(()=>Task.Run(delegate{
        foreach(int i in new[]{Music,Heart,Steps,Food})All[i].Load(Path.Combine(DirectoryName,All[i].file));
    }));
    internal static Task Prepare(){return loader.Value;}
    volatile MotionFrame[] frames;
    internal bool Ready{get{return frames!=null;}}
    internal MotionFrame Frame(int index){
        var all=frames;return all==null?null:all[indices[index]];
    }
    static byte[] Pixels(Drawing.Image source,int width,int height){
        using(var copy=new Drawing.Bitmap(width,height)){
            using(var g=Drawing.Graphics.FromImage(copy))g.DrawImageUnscaled(source,0,0);
            var bits=copy.LockBits(new Drawing.Rectangle(0,0,width,height),Imaging.ImageLockMode.ReadOnly,Imaging.PixelFormat.Format32bppArgb);
            try{
                byte[] bytes=new byte[width*height*4];
                Marshal.Copy(bits.Scan0,bytes,0,bytes.Length);return bytes;
            }finally{copy.UnlockBits(bits);}
        }
    }
    void Load(string path){
        try{
            if(!File.Exists(path))return;
            var output=new MotionFrame[positions.GetLength(0)];
            using(var input=File.OpenRead(path)){
                if(input.Length<14||input.Length>2097152)return;
                var header=new byte[10];
                if(input.Read(header,0,10)!=10||header[0]!=71||header[1]!=73||header[2]!=70||
                   BitConverter.ToUInt16(header,6)!=width||BitConverter.ToUInt16(header,8)!=height)return;
                input.Position=0;
                using(var gif=Drawing.Image.FromStream(input,false,true)){
                    var dim=Imaging.FrameDimension.Time;
                    if(gif.GetFrameCount(dim)!=timing.Count||indices.Length!=timing.Count)return;
                    var delays=gif.GetPropertyItem(0x5100).Value;
                    if(delays.Length!=4*timing.Count)return;
                    for(int i=0;i<timing.Count;i++){
                        int next=i+1==timing.Count?timing.Duration:timing.Start(i+1);
                        if(BitConverter.ToInt32(delays,i*4)*10!=next-timing.Start(i))return;
                        int id=indices[i];
                        if(output[id]!=null)continue;
                        gif.SelectActiveFrame(dim,i);
                        output[id]=new MotionFrame(kind,width,height,Pixels(gif,width,height),positions,id);
                    }
                }
            }
            frames=output;
        }catch(IOException){}catch(UnauthorizedAccessException){}catch(ExternalException){}
         catch(ArgumentException){}catch(OutOfMemoryException){}catch(NotSupportedException){}
    }
 }

 internal sealed partial class Mochi {
    bool StripEnded{
        get{
            if(Playing||Tiempo<DemoUntil||current==2||Beat<=0)return false;
            int clip=current==3?MotionStrip.Food:current==1?MotionStrip.Steps:MotionStrip.Music;
            return MotionStrip.All[clip].Ready;
        }
    }
    bool PlayStrip(Pincel b,int[] clothes,bool shadow){
        if(!Greeting&&(Beat<=0||current==2||(!Playing&&Tiempo>=DemoUntil)))return false;
        int clip=Greeting?MotionStrip.Heart:current==3?MotionStrip.Food:current==1?MotionStrip.Steps:MotionStrip.Music;
        var frame=MotionStrip.All[clip].Frame(Greeting?HeartIndex:Track(current).Index(phase));
        if(frame==null)return false;
        if(shadow)b.E(110,199,42,5.3,"25302322");
        frame.Paint(b,clothes);
        if(clothes[2]>=0)Extra(b,clothes[2],Tiempo);
        return true;
    }
 }
}
