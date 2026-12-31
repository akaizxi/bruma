// SPDX-License-Identifier: GPL-3.0-only
using System;
using System.Windows;

namespace Bruma.Jardin {
 internal sealed partial class Mochi {
    internal bool Playing,Busy;
    internal int DanceStyle;
    internal double Beat,DemoUntil=-1;
    double phase,greet=-10,begin;
    int current,oneShot=-1;
    internal bool Greeting{get{return Tiempo-greet<Flipbook.Heart.Duration*.001&&!Casa.Dormido&&Sueno==0;}}
    internal bool Acting{get{return Greeting||Beat>0||Tiempo<DemoUntil;}}
    internal bool Free{get{return !Casa.Dormido&&Sueno<=0&&Tiempo-Bocado>1.86&&!Busy;}}
    internal void Greet(){
        if(!Free)return;
        greet=Tiempo;DemoUntil=-1;Beat=0;
    }
    internal void TryDance(){Preview(DanceStyle);}
    internal void Preview(int style){
        if(!Free)return;
        greet=-10;phase=0;begin=Tiempo;current=oneShot=style;
        DemoUntil=Tiempo+Track(style).Duration*.001;Beat=1;
    }
    internal void Quiet(){
        Playing=false;greet=-10;DemoUntil=-1;Beat=phase=0;oneShot=-1;
    }
    internal static Flipbook Track(int style){
        return style==0?Flipbook.Music:style==1?Flipbook.Steps:Flipbook.Hungry;
    }
    void MusicStep(double dt,bool playingGame){
        if(!Free||playingGame){
            greet=-10;DemoUntil=-1;Beat=0;oneShot=-1;return;
        }
        if(Greeting){Beat=0;return;}
        bool preview=Tiempo<DemoUntil;
        bool on=Playing||preview;
        int target=preview?oneShot:DanceStyle;
        if(on&&(Beat<=0||target!=current)){
            current=target;begin=Tiempo;phase=0;
        }
        if(on)phase=Tiempo-begin;
        Beat=StripEnded?0:L(Beat+(on?8:-6)*dt);
        if(Beat==0)oneShot=-1;
    }
    int HeartIndex{get{return Flipbook.Heart.Index(Tiempo-greet);}}
    bool TurningBack{get{int f=Flipbook.Heart[HeartIndex,0];return f==2||f==3;}}
    internal static Pose Loop(int style,double time){
        int i=Track(style).Index(time);
        return style==0?Pose.Dance(i):style==1?Pose.Shuffle(i):Pose.Request(i);
    }
    Pose Perform(Pose original,ref double eyes){
        if(Greeting){
            double t=Tiempo-greet;
            eyes=0;
            return Pose.Mezclar(original,Pose.Turn(HeartIndex),Gesto(t,.057,1.68,.133));
        }
        if(Beat<=0)return original;
        eyes=current==0?Flipbook.Music[Flipbook.Music.Index(phase),7]*Beat:eyes*(1-Beat);
        return Pose.Mezclar(original,Loop(current,phase),Suave(Beat));
    }
    void Props(Pincel b,Pose pose,int animal){
        if(Greeting){
            int index=HeartIndex;
            if(index<10)return;
            double opacity=Gesto(Tiempo-greet-.7,.12,.86,.18);
            pose.Plead(b,opacity);
            if(index>=12){
                double x=89+Flipbook.Heart[index,3],y=73+Flipbook.Heart[index,4];
                b.Alfa(opacity);b.Corazon(x,y,index==12?.67:1.64,"FA7583");
                if(index==13){
                    b.Linea(x+16,y-22,x+20,y-27,"E35F68",3);
                    b.Linea(x+23,y-13,x+30,y-16,"E35F68",3);
                }
                b.Fin();
            }
        }else if(Beat>0&&current>=2){
            int i=Flipbook.Hungry.Index(phase);
            bool high=Flipbook.Hungry[i,4]==1;
            b.Alfa(Suave(Beat));
            foreach(int side in new[]{-1,1}){
                var hand=side<0?pose.brazoI:pose.brazoD;
                var tip=Pose.Entre(hand[2],hand[3],.5);
                if(current==3){
                    int food=Rutina.De(animal).Menu[Flipbook.Hungry[i,5]==0?2:0];
                    b.Mover(tip.X+side*10,tip.Y+(high?-9:7),.49,side*(high?28:57));
                    Rutina.Plato(b,food);b.Fin();
                }else{
                    b.Mover(tip.X,tip.Y,.73,side*(high?41:145));
                    b.Linea(0,1,0,-18,Pincel.T,7);b.Linea(0,1,0,-18,"FFCF66",3);
                    b.E(0,-23,10,13,"FFB44B",Pincel.T,3.3);
                    b.Forma("M-9 -21 Q0 -16 9 -21",null,"FFF1AD",4);
                    b.E(-3,-28,2.1,3,"FFFFCC");b.Fin();
                }
            }
            b.Fin();
        }
    }
 }

 internal sealed class Moments {
    internal static readonly string[] Notes={"Que tengas un lindo día","Te extraño","Estoy orgulloso de vos","Gracias por cuidarme","Un abrazo para vos"};
    readonly Random random;
    int previous=-1;
    double nextNote,nextStep,nextFood,available;
    internal Moments(Random rng){
        random=rng;nextNote=random.Next(900,1801);nextStep=random.Next(150,421);nextFood=18;
    }
    internal string Note(){
        int index=random.Next(Notes.Length-1);
        if(index>=previous&&previous>=0)index++;
        previous=index;return Notes[index];
    }
    internal string Check(Mochi pet,bool notes,bool steps){
        double now=pet.Tiempo;
        if(now<available||!pet.Free||pet.Acting||pet.Playing||pet.Bailando||now-pet.Caricia<3)return null;
        if(pet.Casa.Datos.Saciedad<=30&&now>=nextFood){
            available=now+24;nextFood=now+1200;pet.Preview(3);return "¿Comemos algo?";
        }
        if(notes&&now>=nextNote){
            available=now+30;nextNote=now+random.Next(1500,2701);pet.Greet();return Note();
        }
        if(steps&&now>=nextStep){
            available=now+25;nextStep=now+random.Next(240,541);pet.Preview(1);
        }
        return null;
    }
 }
}
