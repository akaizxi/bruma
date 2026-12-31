// SPDX-License-Identifier: GPL-3.0-only
using System;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace Bruma.Jardin {
 // Work in source pixels. Scale and ground contact are constant across a clip.
 // A change of species only affects the paint layers and the species-specific props.
 internal sealed class MotionFrame {
    readonly int clip,w,h,x,y,poseId,noseX,noseY,chin,hip,feet,tilt,tail,profile;
    readonly double unit;
    readonly Rect canvas;
    internal readonly BitmapSource Original;
    BitmapSource coat;
    ImageBrush shirt;
    int painted=-1;
    static BitmapSource Image(int w,int h,byte[] raw){
        var image=BitmapSource.Create(w,h,96,96,PixelFormats.Bgra32,null,raw,w*4);
        image.Freeze();return image;
    }
    internal MotionFrame(int kind,int width,int height,byte[] raw,short[,] p,int i){
        clip=kind;poseId=i;w=width;h=height;canvas=new Rect(0,0,w,h);
        x=p[i,0];y=p[i,1];noseX=p[i,2];noseY=p[i,3];chin=p[i,4];hip=p[i,5];
        feet=p[i,6];tilt=p[i,7];tail=p[i,8];profile=p[i,9];
        unit=kind==0?1.72:kind==3?.49:.90;
        Original=Image(w,h,raw);
    }
    byte[] Copy(){
        var data=new byte[4*w*h];Original.CopyPixels(data,w*4,0);return data;
    }
    // Small connected marks belong to the face. An ear can touch the
    // outline, so its ink cannot be removed with a global colour key.
    bool[] FaceInk(byte[] image){
        var keep=new bool[w*h];var seen=new bool[w*h];int[] queue=new int[w*h];
        int[] dirs={-1,1,-w,w};
        for(int j=0;j<w*chin;j++){
            if(seen[j]||image[j*4+3]==0||image[j*4+1]>=144)continue;
            int count=1;queue[0]=j;seen[j]=true;
            for(int i=0;i<count;i++)foreach(int dir in dirs){
                int n=queue[i]+dir;
                if(n>=0&&n<seen.Length&&!seen[n]&&image[4*n+3]!=0&&image[4*n+1]<144){
                    queue[count++]=n;seen[n]=true;
                }
            }
            if(count>74*unit*unit||Math.Abs(j/w-noseY)>unit*18||profile==2)continue;
            for(int i=0;i<count;i++)keep[queue[i]]=true;
        }
        return keep;
    }
    bool HeartInk(byte[] data,int a,int b){
        if(clip!=MotionStrip.Heart||poseId<8||a<x+4)return false;
        for(int t=Math.Max(0,b-3);t<=Math.Min(h-1,b+3);t++)
            for(int s=Math.Max(0,a-3);s<=Math.Min(w-1,a+3);s++){
                int j=(s+t*w)*4;
                if(data[j+2]-data[j+1]>70&&data[j+3]!=0)return true;
            }
        return false;
    }
    static bool Oval(double a,double b,double rx,double ry){
        return a*a/(rx*rx)+b*b/(ry*ry)<=1;
    }
    static void Color(byte[] p,int i,int rgb){
        p[i]=(byte)rgb;p[i+1]=(byte)(rgb>>8);p[i+2]=(byte)(rgb>>16);
    }
    BitmapSource PaintCoat(int pet){
        if(pet<0)return Original;
        if(painted==pet)return coat;
        var pixels=Copy();
        var copy=(byte[])pixels.Clone();
        int baseColor=Convert.ToInt32(Atelier.Pelo(pet),16);
        bool dog=pet==Armario.Canela;
        var marks=FaceInk(pixels);
        for(int row=0;row<h;row++)for(int col=0;col<w;col++){
            int offset=(row*w+col)*4;
            bool empty=pixels[offset+3]==0;
            double dx=(col-x)/unit,dy=(row-y)/unit;
            double nx=(col-noseX)/unit,ny=(row-noseY)/unit;
            if(clip==MotionStrip.Food&&!dog&&(noseY<=88||row<123)&&HideFood(col,row)){
                Color(copy,offset,0);copy[offset+3]=0;continue;
            }
            int red=pixels[offset+2],green=pixels[offset+1],blue=pixels[offset];
            if((marks[offset/4]&&Math.Abs(dx)<37)||HeartInk(pixels,col,row))continue;
            if(!dog&&clip==MotionStrip.Food&&noseY>88&&row>=123&&row<156){
                // The original paw and the held object form a single region.
                // Rejoin the torso beneath the new paws at the same contact.
                double t=(row-123)/33.0;
                double left=tail>0?109-2*t:130-22*t;
                double right=tail>0?199+20*t:220;
                double inside=Math.Min(col-left,right-col);
                if(inside<-10){Color(copy,offset,0);copy[offset+3]=0;}
                else{Color(copy,offset,inside<0?0:baseColor);copy[offset+3]=255;}
                continue;
            }
            // Follow the outer cheek below the ears. Preserve the visible
            // eye even on the two profile frames and on a blink.
            double limit=clip==MotionStrip.Heart?50:clip==MotionStrip.Food?51:54;
            bool cap=!dog&&dy<limit;
            if(!dog&&clip==MotionStrip.Music&&dy>=limit&&dy<68&&dx>26){
                double outer=43-(dy-54)*.55;
                if(dx>outer){Color(copy,offset,0);copy[offset+3]=0;continue;}
                if(dx>outer-5.5){Color(copy,offset,0);copy[offset+3]=255;continue;}
            }
            if(!dog&&clip==MotionStrip.Music&&dx>42&&row<=chin+1){
                Color(copy,offset,0);copy[offset+3]=0;continue;
            }
            if(cap){
                double rx=clip==0?45.5:clip==3?45:clip==2?(dx<0?46.7:42):44.5;
                double ry=clip==3?42:clip==2?46:47;
                double d=dx*dx/(rx*rx)+(dy-ry)*(dy-ry)/(ry*ry);
                if(d>1){Color(copy,offset,0);copy[offset+3]=0;continue;}
                copy[offset+3]=255;
                if(d>.764){Color(copy,offset,0);continue;}
            }else{
                if(empty||red-green>36||red-blue>57)continue;
                if(green<205){
                    if(dog)Color(copy,offset,dy<51&&dy>5&&(Math.Abs(dx)>7||profile!=0)&&Math.Abs(dx)<37&&ny<3?0xB65C32:0x352027);
                    continue;
                }
            }
            int color=baseColor;
            if(pet==34){
                if(row<chin){
                    if(Oval(dx+36,dy-17,29,24))color=0x393338;
                    if(Oval(dx-32,dy-19,27,28))color=0xEF984F;
                    if(Oval(dx+29,dy-50,12,11))color=0xF6B470;
                }else{
                    if(Oval((col-hip)/unit-31,(row-chin)/unit-20,20,20))color=0x393338;
                    if(Oval((col-hip)/unit+25,(row-chin)/unit-33,13,13))color=0xEB9247;
                }
            }
            if(profile==0&&row<chin){
                if(pet==33&&Oval(nx,ny+1,13,10))color=0xFFDBAB;
                if(pet==35&&(Oval(nx,ny-5,20,8)||Oval(Math.Abs(nx)-13,ny+13,3.8,2.3)))color=0xFFF2DC;
                if(dog&&(Oval(nx,ny-1,15,10)||Oval(nx,ny+8,8,14)))color=0xFFF4D9;
                if((pet==32||pet==33||dog)&&Oval(Math.Abs(nx)-20,ny-5,5,2.8))color=dog?0xED9664:0xF1A4A0;
            }
            Color(copy,offset,color);
        }
        coat=Image(w,h,copy);painted=pet;
        return coat;
    }

    bool HideFood(int col,int row){
        if(noseY>88){
            if(row<62)return false;
            double center=tail>0?157:170;
            double half=Math.Sqrt(Math.Max(0,1-Math.Pow((row-y-71)/55.0,2)))*78;
            return Math.Abs(col-center)>half;
        }
        return row>=134&&(col<(tail>0?102:110)||col>(tail>0?211:217));
    }
    void Props(Pincel b,int pet){
        bool high=noseY>88;
        int meal=Rutina.De(pet).Menu[tail>0?2:0];
        double lx,ly,rx,ry;
        if(high){
            bool up=noseY>90;
            lx=tail>0?53:up?64:53;rx=tail>0?259:up?268:275;
            ly=tail>0?up?108:119:up?109:120;ry=ly-2;
        }else{
            lx=tail>0?72:77;rx=tail>0?243:249;
            ly=tail>0?183:177;ry=ly-1;
        }
        for(int side=-1;side<=1;side+=2){
            double a=side<0?lx:rx,v=side<0?ly:ry;
            double px=a-side*23,py=v+(high?14:-19);
            double rootX=hip+side*(high?47:50);
            double rootY=high?chin+7:chin+11;
            b.Linea(rootX,rootY,px,py,"000000",31);
            b.Linea(rootX,rootY,px,py,Atelier.Pelo(pet),15);
            b.Mover(a,v,1.23,side*(high?22:63));
            Rutina.Plato(b,meal);b.Fin();
        }
    }
    // A cutout in source coordinates keeps sleeves inside the changing body
    // outline and leaves the paws, heart and food in front of the fabric.
    void Wear(Pincel b,int id,bool collar){
        if(shirt==null){
            var mask=Copy();
            for(int j=0;j<mask.Length;j+=4){
                int cx=j/4%w,cy=j/4/w;
                double d=(double)(cy-chin)/Math.Max(1,feet-chin);
                double mid=hip+(x-hip)*Math.Max(0,1-d*2)*.6;
                double side=Math.Abs(cx-mid)/unit;
                bool inside=d>=0&&d<.77&&side<(d<.35?18+d*24:29);
                if(clip==MotionStrip.Heart&&d<.39&&Math.Abs(cx-x)<9)inside=false;
                if(clip==MotionStrip.Music&&cx<hip-5&&d<.33)inside=false;
                if(mask[j+1]<200||mask[j]<180||!inside)mask[j+3]=0;
            }
            shirt=new ImageBrush(Image(w,h,mask)){Viewport=canvas,ViewportUnits=BrushMappingMode.Absolute,Stretch=Stretch.Fill};
            shirt.Freeze();
        }
        b.d.PushOpacityMask(shirt);
        double k=(feet-chin)/57.0;
        b.Mover(hip,chin-14*k,.91*unit,0,k);
        Atelier.Tela(b,id,collar);b.Fin();b.Fin();
        if(id==51||id==57){
            b.Mover(hip,chin-14*k,.86*unit,0,k);
            Coleccion.Falda(b,id);b.Fin();
        }
    }
    internal void Paint(Pincel b,int[] outfit){
        int pet=outfit[4];
        bool longEars=pet==32,hat=outfit[0]>=0;
        double size=clip==0?.666:clip==1?1.414:clip==2?1.31:1.745;
        double topRoom=hat?36:longEars?32:pet==34||pet==35?18:pet==33?11:0;
        if(topRoom>0)size=Math.Min(size,194/(h+unit*topRoom));
        double center=clip==3?33:w*.5;
        b.Mover(110-center*size,199-(h-3)*size,size);
        var pose=Baile.Quieto;
        if(!Armario.Dog(pet)){
            if(tail!=0){
                double tx=hip+tail*(clip==0?38:clip==3?33:32)*unit;
                double ty=clip==0&&noseY>88?feet-25*unit:feet-17*unit;
                b.Mover(tx,ty,-tail*unit,0,unit);
                b.Mover(-pose.cola.X,-pose.cola.Y);
                Atelier.Colita(b,pose,pet,Atelier.Pelo(pet));b.Fin();b.Fin();
            }
            double yaw=profile==1?1:profile==-1?-1:0;
            double turn=clip==MotionStrip.Heart?yaw*7:clip==MotionStrip.Music?-3:0;
            b.Mover(x+turn*unit,y+unit,unit*(1-.18*Math.Abs(yaw)),tilt,unit);
            b.Mover(-pose.Cima.X,-pose.Cima.Y);
            Atelier.Orejas(b,pose,pet,Atelier.Pelo(pet),0,(hip-x)/(22*unit));
            b.Fin();b.Fin();
        }
        b.d.DrawImage(PaintCoat(pet),canvas);
        if(outfit[3]>=0)Wear(b,outfit[3],outfit[1]<0);
        if(outfit[1]>=0){
            b.Mover((hip+x)*.5,chin,unit*(clip==3&&poseId>=7?.72:1),tilt*.5);
            b.Mover(-pose.Cuello.X,-pose.Cuello.Y);
            Ajuste.Cuello(b,pose,pet,outfit[1]);b.Fin();b.Fin();
        }
        if(pet>=0&&profile==0&&!(clip==3&&poseId>=8)){
            b.Mover(noseX,noseY,unit,tilt);
            if(pet==34){
                b.Forma("M-20 0 L-26 -2 M-20 4 L-26 6 M20 0 L26 -2 M20 4 L26 6",null,"221E24",1.8);
                b.Forma("M-6 3 Q-4 7 0 3 Q4 7 6 3",null,"211E24",1.8);
            }else if(pet!=35)b.Forma("M0 2 L0 4 M-5 5 Q-3 8 0 4 Q2 8 5 5",null,"2B1D24",1.8);
            b.Fin();
        }
        if(clip==MotionStrip.Food&&!Armario.Dog(pet))Props(b,pet);
        if(hat){
            b.Mover(x,y+3*unit,unit,tilt);
            b.Mover(-pose.Cima.X,-pose.Cima.Y);
            Ajuste.Cabeza(b,pose,pet,outfit[0]);b.Fin();b.Fin();
        }
        b.Fin();
    }
 }
}
