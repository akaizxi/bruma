// SPDX-License-Identifier: GPL-3.0-only
using System;
using System.Windows;

namespace Bruma.Jardin {
 internal sealed partial class Mochi {
    internal bool Playing,Busy;
    internal int DanceStyle;
    internal double Beat,DemoUntil=-1;
    double phase,greet=-10;
    internal bool Greeting {get{return Tiempo-greet<1.55 && !Casa.Dormido && Sueno==0;}}
    internal void Greet(){if(!Casa.Dormido&&Sueno==0&&Tiempo-Bocado>1.6)greet=Tiempo;}
    internal void TryDance(){greet=-10;phase=0;DemoUntil=Tiempo+3.2;}
    void MusicStep(double dt,bool playingGame){
        bool free=!Casa.Dormido&&Sueno==0&&!playingGame&&!Busy&&Tiempo-Bocado>1.86;
        if(!free){greet=-10;DemoUntil=-1;Beat=0;}
        bool on=free&&!Greeting&&(Playing||Tiempo<DemoUntil);
        Beat=L(Beat+(on?5:-4)*dt);
        if(Beat>0)phase+=dt;else phase=0;
    }
    static Pose Step(double x,double y,double tilt,double left,double right,double foot,double look){
        var pose=Baile.Crear(x,y,tilt,left,right,foot);
        for(int i=0;i<3;i++)pose.cara[i].X+=look;
        pose.izq[3].Y+=look*.64;pose.der[3].Y-=look*.64;
        return pose;
    }
    // Contacts, passing positions and holds. The feet alternate support on the same baseline.
    static readonly Pose[][] loops={
      new[]{
        Step(0,2,0,.3,.3,0,0),Step(-6,4,-.08,.12,.75,.1,-3),Step(-10,-3,-.14,.25,1,.92,-6),
        Step(-9,-4,-.1,.2,1,1,-6),Step(-4,2,-.03,.12,.5,.45,-4),Step(-5,4,.03,.3,.35,0,-2),
        Step(-9,-1,-.09,.35,.83,.72,-5),Step(-10,-2,-.12,.22,.9,.9,-6),Step(-4,2,-.04,.05,.42,.22,-3),Step(0,3,0,.1,.1,0,0),
        Step(4,1,.05,.68,.08,-.22,3),Step(8,-3,.11,.92,.23,-.9,5),Step(9,-4,.14,1,.24,-1,6),
        Step(6,2,.08,.6,.1,-.42,4),Step(4,4,0,.35,.3,0,1),Step(7,0,.11,.82,.2,-.6,5),
        Step(10,-2,.12,.96,.22,-.96,7),Step(9,-2,.1,.9,.16,-.84,6),Step(6,1,.06,.52,.22,-.36,2),Step(2,3,.03,.3,.3,0,0)
      },
      new[]{
        Step(0,4,.02,0,0,0,0),Step(-5,2,-.12,.12,.05,.52,-2),Step(-7,-5,-.12,.56,.27,1,-5),
        Step(-6,-4,-.08,.5,.24,.9,-6),Step(-1,2,-.01,.11,.11,.1,-1),Step(4,4,.1,.03,.12,-.3,3),
        Step(7,-5,.13,.27,.56,-1,5),Step(6,-4,.08,.24,.5,-.84,6),Step(2,1,.01,.07,.09,0,1),
        Step(0,5,.02,.15,.15,0,0),Step(0,-4,0,.75,.75,0,0),Step(0,-2,0,.52,.52,0,0)
      },
      new[]{
        Step(0,2,0,0,0,0,0),Step(-3,4,-.04,.12,.12,0,-1),Step(-4,-4,-.06,.97,.98,.64,-2),
        Step(-3,-3,-.03,1,1,.5,-1),Step(0,2,0,0,0,0,0),Step(3,4,.04,.12,.12,0,1),
        Step(4,-4,.06,.98,.97,-.64,2),Step(3,-3,.03,1,1,-.5,1)
      }
    };
    internal static Pose Loop(int style,double time){
        var frames=loops[style];
        double pos=(time/(style==0?.08:style==1?.09:.112))%frames.Length;
        int i=(int)pos;
        return Pose.Mezclar(frames[i],frames[(i+1)%frames.Length],Suave(pos-i));
    }
    double Turn {get{return 2*Math.PI*Suave((Tiempo-greet)/.89);}}
    bool TurningBack {get{return Math.Cos(Turn)<-.25;}}
    Pose Perform(Pose pose,ref double eyes){
        if(Greeting){
            double t=Tiempo-greet;
            double s=Math.Sin(Turn),hop=Math.Sin(Math.Min(1,t/.89)*Math.PI);
            var spin=Step(s*5,-8*hop,.09*s,.2,.2,s,-16*s);
            foreach(var part in new[]{spin.cabeza,spin.izq,spin.der,spin.cara,spin.cuerpo,spin.brazoI,spin.brazoD})
                for(int i=0;i<part.Length;i++)part[i].X=89+(part[i].X-89)*(1-.22*s*s);
            eyes=Gesto(t-.83,.1,.35,.21);
            return Pose.Mezclar(pose,spin,Gesto(t,.1,1.18,.27));
        }
        if(Beat<=0)return pose;
        eyes*=1-Beat;
        return Pose.Mezclar(pose,Loop(DanceStyle,phase),Suave(Beat));
    }
    static void Back(Pincel b,Pose f,int[] outfit){
        f.BackView(b,outfit[4],outfit[3]);
    }
    void Props(Pincel b,Pose pose){
        if(Greeting){
            double t=Tiempo-greet-.72;
            if(t>0){
                double u=Suave(t/.83);
                b.Alfa(Gesto(t,.13,.4,.3));b.Corazon(110+33*u,113-62*u,1.15+.54*u,"FF7977");b.Fin();
            }
        }else if(DanceStyle==2&&Beat>0){
            b.Alfa(Suave(Beat));
            foreach(int side in new[]{-1,1}){
                var hand=side<0?pose.brazoI:pose.brazoD;
                var tip=Pose.Entre(hand[2],hand[3],.5);
                double lift=L((121-tip.Y)/28);
                b.Mover(tip.X,tip.Y,.88,side*(140-lift*109));
                b.Linea(0,1,0,-18,Pincel.T,7);b.Linea(0,1,0,-18,"FFCF66",3);
                b.E(0,-23,10,13,"FFB44B",Pincel.T,3.3);
                b.Forma("M-9 -21 Q0 -16 9 -21",null,"FFF1AD",4);
                b.E(-3,-28,2.1,3,"FFFFCC");b.Fin();
            }
            b.Fin();
        }
    }
 }
 internal sealed partial class Pose {
    internal void BackView(Pincel b,int animal,int outfit){
        string fur=Atelier.Pelo(animal);
        Trazo(b,brazoI,false,1,fur);Trazo(b,brazoD,false,-1,fur);
        Trazo(b,cuerpo,false,0,fur,outfit,-1,animal==34?2:0);
        if(animal>=0)Atelier.Orejas(b,this,animal,fur);
        Trazo(b,cabeza,false,0,fur,-1,-1,animal==34?1:0);
        if(animal<0){Trazo(b,izq,true);Trazo(b,der,true);}
        b.E(89,130,10,8,animal<0?"D47735":fur,"38242C",3.6);
    }
 }
}
