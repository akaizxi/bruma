// SPDX-License-Identifier: GPL-3.0-only
using System;
using System.Windows;

namespace Bruma.Jardin {
 internal sealed partial class Pose {
    // All landmarks use the same 177-unit drawing board as the keyboard animation.
    // The paw centre is also the socket for food, a sponge or a heart.
    static Point[] Paw(double x,double y,double u,double v){
        var root=new Point(x,y);var end=new Point(u,v);
        Vector dir=end-root;
        if(dir.Length<1)dir=new Vector(0,1);
        dir.Normalize();
        var normal=new Vector(-dir.Y,dir.X);
        return new[]{root+normal*8,Entre(root,end,.63)+normal*8,end+normal*7+dir*2,
            end+dir*7.7,end-normal*7+dir*2,root-normal*8};
    }
    static Point[] Transform(Point[] points,double cx,double cy,double dx,double dy,double radians,double scale){
        var result=new Point[points.Length];
        double sn=Math.Sin(radians),cs=Math.Cos(radians);
        for(int j=0;j<points.Length;j++){
            double x=(points[j].X-cx)*scale,y=points[j].Y-cy;
            result[j]=new Point(cx+dx+x*cs-y*sn,cy+dy+x*sn+y*cs);
        }
        return result;
    }
    static Pose Parts(double x,double y,double degrees,double gaze,double sway,Point[] body,Point[] left,Point[] right,
                      double tx,double ty,double width=1){
        var r=Baile.Quieto;
        double angle=degrees*Math.PI/180;
        var h=Transform(r.cabeza,89,88,x,y,angle,width);
        var eyes=Transform(r.cara,89,88,x+gaze,y,angle,width*(1-Math.Abs(gaze)*.011));
        var near=Transform(r.izq,89,88,x,y,angle,width);
        var far=Transform(r.der,89,88,x,y,angle,width);
        near=Transform(near,near[0].X,near[0].Y,0,0,sway*.018,1);
        far=Transform(far,far[0].X,far[0].Y,0,0,sway*.018,1);
        return new Pose(h,eyes,near,far,body,left,right,tx,ty);
    }
    static Point[] Feet(double x,double y,double hips,int foot,double bounce){
        var body=(Point[])Baile.Quieto.cuerpo.Clone();
        for(int j=0;j<body.Length;j++){
            var pt=body[j];
            double bottom=Descanso.S(pt.Y,110,151);
            double leg=foot==0?0:j<=6&&foot>0?1:j>=9&&foot<0?-1:0;
            double shift=x*(1-bottom)+hips*bottom;
            // The free paw crosses in front while the supporting paw stays on the ground.
            body[j]=new Point(pt.X+shift+leg*10*bottom,pt.Y+y*(1-bottom)-Math.Abs(leg)*9*bottom-bounce);
        }
        return body;
    }
    internal static Pose Dance(int i){
        var m=Flipbook.Music;
        double x=m[i,0],y=m[i,1],hip=m[i,2],foot=m[i,5],ear=m[i,6];
        double twist=m[i,8]*.17,tx=89+m[i,3]*1.21,ty=106+m[i,4]*1.2;
        // Side-on weight transfer. The planted leg and the far heel have separate contacts.
        var body=P(70+x,87+y,64+x,107+y,66+x,119+y,61+hip*.45,138-foot,62+hip*.43,151-foot,
            78+hip*.37,155-foot,88+hip*.4,148-foot*.52,99+hip*.43,149,108+hip*.39,156,
            119+hip*.41,151,122+hip,137-foot,117+x,111+y,111+x,87+y);
        var arm=Paw(82+x,102+y,68+x+twist,116+y-twist*.53);
        var behind=Paw(91+x,100+y,86+x,112+y);
        var pose=Parts(x,y,1.5,-15,0,body,arm,behind,tx,ty);
        pose.izq=Transform(P(109,34,100,46,102,61,115,65,123,57,121,42),109,36,x,y,ear*.015,.94);
        pose.der=Transform(P(113,38,106,41,107,52,118,54,124,45,122,39),115,42,x,y,0,1);
        return pose;
    }
    internal static Pose Shuffle(int i){
        var m=Flipbook.Steps;
        double x=m[i,0],y=m[i,1],look=m[i,2],lean=m[i,3],hip=m[i,4];
        bool up=m[i,6]==1,side=m[i,7]==1;
        var left=Paw(63+x,99+y,up?53+x:54+hip,up?103+y:118+y);
        var right=Paw(119+x,97+y,up?128+x:129+hip,up?102+y:116+y);
        return Parts(x,y,lean,look,lean*1.8,Feet(x,y,hip,m[i,5],Math.Max(0,m[i,8])),left,right,
            look>0?54+hip:126+hip,128+y,side?.93:1);
    }
    internal static Pose Request(int i){
        var m=Flipbook.Hungry;
        double x=m[i,0],y=m[i,1],look=m[i,2]-x;
        bool up=m[i,4]==1;
        double v=up?94+m[i,6]*5:124-m[i,6]*3;
        var a=Paw(64+x,102+y,up?41:51,v);
        var d=Paw(116+x,102+y,up?137:127,v);
        return Parts(x,y,m[i,3],look,up?14:-3,Feet(x,y,x*.45,0,up?1:0),a,d,
            m[i,5]==1?54:127,126+y);
    }
    internal static Pose Turn(int i){
        var m=Flipbook.Heart;
        int key=m[i,0];
        bool side=key==1||key==4;
        double face=key==1?19:key==4?-19:key>=13?-5:0;
        double x=m[i,1]-3,y=m[i,2],width=side?.77:1;
        var body=Feet(x,y,0,i<11?(i%2==0?1:-1):0,0);
        if(side)body=Transform(body,90,125,0,0,0,.7);
        Point[] left=Paw(side?75:65,103,side?87:key>=13?50:82,key>=13?92:116);
        Point[] right=Paw(side?106:114,103,key>=13?129:key==12?113:95,key>=13?82:116);
        return Parts(x,y,key>=12?-5:0,face,i<10?10:-3,body,left,right,
            side?(key==1?62:116):91,134,width);
    }
    internal static Pose Wash(int k,bool rinse){
        // Scrub, lean into the water, shake once to each side and settle.
        int[] lean=rinse?new[]{0,5,9,6,0,-7,-10,-5,0,2,1,0}:new[]{-6,-3,0,5,8,6,3,-1,-6,-9,-8,-6};
        double a=lean[k],b=lean[(k+4)%12];
        return Parts(a*.52,rinse?4+b*.34:b*.56,a,0,b*1.6,Feet(a*.4,1,0,0,0),
            Paw(64,101,rinse?52:58,rinse?106-b:85+b),Paw(115,101,rinse?126:122,rinse?106+b:85-b),125,135);
    }
    internal void BackView(Pincel b,int id,int suit){
        string fur=Atelier.Pelo(id);
        Trazo(b,brazoI,false,1,fur);Trazo(b,brazoD,false,-1,fur);
        Trazo(b,cuerpo,false,0,fur,suit,-1,id==34?2:0);
        if(!Armario.Dog(id))Atelier.Orejas(b,this,id,fur);
        Trazo(b,cabeza,false,0,fur,-1,-1,id==34?1:0);
        if(Armario.Dog(id)){
            Trazo(b,izq,true,0,fur);Trazo(b,der,true,0,fur);
            b.E(89,130,7,6,id<0?"000000":"B86035");
        }else Atelier.Colita(b,this,id,fur);
    }
    internal void Plead(Pincel b,double intensity){
        b.Alfa(intensity);
        foreach(int j in new[]{0,2}){
            var pt=cara[j];double sign=j-1;
            b.E(pt.X,pt.Y,6.2,7,"211A22");
            b.E(pt.X-1.9,pt.Y-2.5,2.55,2.35,"FFFFFF");
            b.E(pt.X+1.8,pt.Y+3.4,1.35,1.35,"FFEFCE");
            b.E(pt.X+6*sign,pt.Y+9,5.3,2.6,"F6A6AA");
            b.Linea(pt.X,pt.Y-10,pt.X-4*sign,pt.Y-12,"4D3937",1.8);
        }
        b.Fin();
    }
 }
}
