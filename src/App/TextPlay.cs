using System;
namespace AionPepo {
    // This clock is local to the pose, not restarted by clicks or cursor hiding.
    // Feet move with the body, so a pounce travels toward the I-beam in world space.
    sealed class TextPlay {
        enum Act { Hunt, Listen, Tap }
        Act act;
        readonly Random random;
        double elapsed,wait,beat,face=1;
        int turns;
        public double Profile,Hunt,Wiggle,Leap,Land,Tap,Look,Ear,Offset,Raise;
        public int Actions {get{return turns;}}
        public TextPlay(Random source){random=source;}
        static double Window(double t,double start,double inTime,double end,double outTime){
            return Rig.Ease((t-start)/inTime)*(1-Rig.Ease((t-end)/outTime));
        }
        public void Start(double side){
            elapsed=0;wait=1.55;act=Act.Hunt;turns=0;beat=1;face=-side;
        }
        public void Decay(double dt){
            double f=Math.Exp(-17*dt);
            Hunt*=f;Wiggle*=f;Leap*=f;Land*=f;Tap*=f;Look*=f;Ear*=f;Raise*=f;Profile*=f;Offset*=f;
        }
        public double Advance(double dt,bool lateral,double side,double gain){
            elapsed+=dt;
            double t=(elapsed-wait)/beat;
            double end=act==Act.Hunt?3.72:act==Act.Listen?2.46:2.84;
            if(t>end){
                turns++;
                // Give the cat a quiet interval. Never repeat the same gesture.
                if(act==Act.Hunt)act=random.Next(2)==0?Act.Listen:Act.Tap;
                else if(turns%2==0)act=Act.Hunt;
                else act=act==Act.Tap?Act.Listen:Act.Tap;
                elapsed=0;wait=1.4+random.NextDouble()*1.9;beat=.9+.2*random.NextDouble();
                face=-face;t=-wait;
            }
            double sign=lateral?-side:face;
            bool hunt=act==Act.Hunt;
            Profile=Window(t,0,.56,end-.68,.68);
            Hunt=hunt?Window(t,.65,.55,1.87,.20):0;
            Wiggle=hunt?Math.Sin((t-1)*16)*Window(t,.98,.24,1.78,.16):0;
            double air=Math.Max(0,Math.Min(1,(t-1.95)/.48));
            Leap=hunt?4*air*(1-air):0;
            Land=hunt?Window(t,2.34,.13,2.49,.27):0;
            Tap=act==Act.Tap?Window(t,.86,.24,1.34,.38):0;
            Look=act==Act.Listen?Window(t,.5,.42,1.27,.46):0;
            Ear=Math.Sin(elapsed*15)*(Window(t,-1,.15,-.74,.2)+Look*.55);
            Raise=lateral?0:Window(t,-1.32,.27,-.72,.4);
            // Take a small step away, pause low, spring back, then settle.
            double back=hunt?.37*Window(t,.12,.86,1.88,.41):.15*Profile;
            double forward=hunt?.11*Window(t,1.96,.35,2.61,.61):0;
            Offset=sign*(forward-back)*gain;
            double flank=sign>0?.15:-Math.PI-.15;
            double front=flank+sign*1.02;
            if(lateral)return flank+sign*(.5*(1-Profile)+.54*Look);
            return -Math.PI*.5+(flank+Math.PI*.5)*Profile+(front-flank)*Look;
        }
    }

    sealed class TextArrival {
        bool active,sideDock,detour;
        double age,side,travelTime;
        int stage;
        public double Hop;
        public readonly TextPlay Play;
        public TextArrival(Random source){Play=new TextPlay(source);}
        public bool Ready {get{return active&&stage==2;}}
        public bool Beside {get{return active&&sideDock;}}
        public void Leave(double dt){
            active=false;detour=false;age=travelTime=0;stage=0;
            Hop*=Math.Exp(-16*dt);Play.Decay(dt);
        }
        static double Limit(double x,double a,double b){return Math.Max(a,Math.Min(b,x));}
        public void Guide(Motion m,double x,double y,double dt,ref double tx,ref double ty,ref double direction){
            double n=m.Size,margin=n*.5;
            double gap=m.Area.Bottom-y;
            double required=n+TextGeometry.Clearance;
            double left=m.Area.Left+margin,right=m.Area.Right-margin;
            double lane=n*.92+54;
            if(!active){
                active=true;side=m.X<x?-1:1;
                sideDock=gap<required;
                if(side>0&&x+lane>right)side=-1;
                if(side<0&&x-lane<left)side=1;
                Play.Start(side);
            }
            // Hysteresis keeps the berth stable when a chat grows by a few pixels.
            bool wasBeside=sideDock;
            if(gap<required)sideDock=true;
            else if(gap>required+16)sideDock=false;
            if(sideDock&&((side<0&&x-lane<left-12)||(side>0&&x+lane>right+12))){
                if((side<0&&right-x>=lane)||(side>0&&x-left>=lane))side=-side;
            }
            double sideX=Limit(x+side*lane,left,right);
            double home=sideDock?sideX:Limit(x,left,right);
            double landing=sideDock?y-22-.35*n:y+margin+TextGeometry.Clearance;
            landing=Limit(landing,m.Area.Top+margin,m.Area.Bottom-.36*n-3);
            age+=dt;
            tx=m.X;ty=m.Y;direction=m.Angle;
            if(age<.055){Play.Decay(dt);return;}
            double aim=sideDock?(side<0?.23:Math.PI-.23):-Math.PI*.5;
            direction=aim;
            if(stage==0){
                tx=sideX;ty=landing;
                if(!sideDock&&m.Y<y-n*.23&&Math.Abs(m.X-x)<n*.52+25&&age<.45)
                    ty=Math.Max(m.Area.Top+margin,y-n*.38);
                if(Math.Abs(m.Y-landing)<=n*.07&&Math.Abs(m.X-home)<=lane*1.2)stage=1;
            }
            if(stage==1){
                travelTime+=dt;
                double u=Math.Min(1,travelTime/.33);
                Hop=Math.Pow(Math.Sin(Math.PI*u),2)*(sideDock?.54:1);
                tx=home;ty=landing;
                if(u>=1){stage=2;Hop=0;}
            }
            if(stage!=2){Play.Decay(dt);return;}
            if(wasBeside!=sideDock)detour=true;
            direction=Play.Advance(dt,sideDock,side,sideDock?.68:1);
            tx=Limit(home+n*Play.Offset,left,right);
            ty=landing;
            if(detour){
                // Move to the free lane before crossing the current line.
                if(Math.Abs(m.X-sideX)>n*.26&&Math.Abs(m.Y-landing)>n*.30){
                    tx=sideX;ty=m.Y;
                }else if(Math.Abs(m.Y-landing)>n*.12)tx=sideX;
                else detour=false;
            }
        }
    }
}
