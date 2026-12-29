using System;
using System.Drawing;
using System.Runtime.InteropServices;
namespace AionPepo {
enum Mode { Follow, Text, Carry, Drag, Ride, Push, Climb, Shelf, Yarn, Search }
sealed class Brain {
 public bool Carry,Play;
 public double BX,BY;
 double vx,vy,wait;
 bool active;
 public Mode Choose(bool text,Mode gesture,double shelf,Rectangle area,Motion m,double dt,ref double x,ref double y){
   if(text||Carry||gesture!=Mode.Follow||!Play)active=false;
   if(text)return Mode.Text;
   if(Carry)return Mode.Carry;
   if(gesture!=Mode.Follow)return gesture;
   if(!Play)return double.IsNaN(shelf)?Mode.Follow:Mode.Shelf;
   m.Player=new PointF((float)x,(float)y);
   if(!active){
     double direction=x>area.Left+area.Width*.5?-1:1;
     BX=x+direction*(m.Size+50);
     BY=y+(y<area.Top+area.Height*.5?1:-1)*(.72*m.Size+26);
     vx=65*direction;vy=20;wait=0;active=true;
   }
   BX+=vx*dt;BY+=vy*dt;
   if(BX<area.Left+18||BX>area.Right-18)vx=-vx;
   if(BY<area.Top+18||BY>area.Bottom-18)vy=-vy;
   BX=Math.Max(area.Left+18,Math.Min(area.Right-18,BX));
   BY=Math.Max(area.Top+18,Math.Min(area.Bottom-18,BY));
   // Bounce away from a stationary pointer before the chasing cat reaches it.
   double dx=BX-x,dy=BY-y,d=Math.Max(.01,Motion.Len(dx,dy)),normal=(vx*dx+vy*dy)/d;
   if(d<m.Size*.76+28 && normal<0){
     vx-=1.9*normal*dx/d;vy-=1.9*normal*dy/d;
   }
   if(d<m.Size*.64+24&&Math.Abs(normal)<32){
     double away=d>.1?Math.Atan2(dy,dx):0;
     vx+=500*Math.Cos(away)*dt;vy+=500*Math.Sin(away)*dt;
   }
   vx*=Math.Exp(-1.65*dt);vy*=Math.Exp(-1.65*dt);wait-=dt;
   if(wait<=0&&Motion.Len(BX-m.X,BY-m.Y)<m.Size*.49){
     vx=BX>area.Right-160?-370:BX<area.Left+160?370:BX>m.X?370:-370;
     vy=BY>area.Bottom-120?-165:BY<area.Top+120?165:150*Math.Cos(m.Time*3);
     wait=1.45;m.Reach=.36;
   }
   x=BX;y=BY;
   return wait>.55&&wait<1.12?Mode.Search:Mode.Yarn;
 }
}
sealed class Motion {
 public Mode State;
 public int Size=84,PaletteIndex=Art.PaletteCount-1;
 public bool FixedCoat;
 public PointF Player;
 public readonly Attachment Anchor=new Attachment();
 public readonly TextArrival Entry;
 public Rectangle Area=new Rectangle(-100000,-100000,200000,200000);
 readonly PointerSpace avoidance=new PointerSpace();
 double px0,py0;
 public static bool IsHolding(Mode s){return s==Mode.Ride||s==Mode.Push||s==Mode.Climb;}
 public double X,Y,VX,VY,Angle,Tail,Phase,Time,TextClock,Jump,Reach,Idle,Speed,Brake,AimX,AimY;
 public readonly Rig Rig;
 public Motion(){ Rig=new Rig();Entry=new TextArrival(new Random()); }
 internal Motion(int seed){ Rig=new Rig(new Random(seed));Entry=new TextArrival(new Random(seed+37)); }
 // Fixed pose for the contact sheet only. Warm up secondary movement.
 internal void Turntable(double a){
   Angle=Tail=a;Time=.9;Idle=0;Speed=YawRate=0;
   for(int n=0;n<90;n++)Rig.Update(this,1.0/120);
 }
 public double YawRate;
 int shelfSide=1;
 double shelfAim, shelfAnchor;
 // Turn the whole animal. Angular inertia prevents a one-frame reversal of gaze.
 void Turn(double target,double dt){
   double error=Wrap(target-Angle);
   if(Math.Abs(error)>Math.PI-.08 && Math.Abs(YawRate)>.4 && YawRate*error<0)
      error-=Math.Sign(error)*2*Math.PI;
   double maxTurn=8.4;
   double desired=Math.Max(-maxTurn,Math.Min(maxTurn,9.5*error));
   YawRate+=(desired-YawRate)*(1-Math.Exp(-34*dt));
   Angle+=YawRate*dt;
   Tail+=Wrap(Angle-Tail)*(1-Math.Exp(-7.5*dt));
 }
 bool started;
 double cooldown,quiet,lastX,lastY,restAngle,stillX,stillY,restTime;
 public static double Len(double x,double y){return Math.Sqrt(x*x+y*y);}
 public static double Wrap(double a){return Math.Atan2(Math.Sin(a),Math.Cos(a));}
 public void Click(int n){if(!FixedCoat)PaletteIndex=(PaletteIndex+n)%Art.PaletteCount;if(State==Mode.Shelf)Reach=.34;else if(State==Mode.Follow&&Jump<=0)Jump=.48;}
 public void Tick(double x,double y,double dt,Mode mode,double shelf,Point edge){
   Advance(x,y,dt,mode,shelf,new Grip{Side=IsHolding(mode)?Edge.Top:Edge.None,Anchor=edge});
 }
 public void Advance(double x,double y,double dt,Mode mode,double shelf,Grip grip){
   if(!started){
      X=x-Size*.55-13;Y=y+10;px0=x;py0=y;started=true;
      if(mode==Mode.Text){
        // There is no previous visual position on the very first frame.
        // Spawn on the open side, clear of the line even at a bottom corner.
        bool low=Area.Bottom-y<Size+TextGeometry.Clearance;
        int sign=x-Area.Left<Area.Right-x?1:-1;
        X=x+sign*(low?Size*.92+54:Size*.54);
        X=Math.Max(Area.Left+Size*.5,Math.Min(Area.Right-Size*.5,X));
        Y=low?y-22-.35*Size:y+Size*.5+TextGeometry.Clearance;
        Y=Math.Max(Area.Top+Size*.5,Math.Min(Area.Bottom-Size*.36-3,Y));
        Angle=Tail=low?(sign<0?.23:Math.PI-.23):-Math.PI*.5;
      }
   }
   if(mode==Mode.Follow||mode==Mode.Drag)
      avoidance.Predict(this,x,y,(x-px0)/dt,(y-py0)/dt,dt);
   else avoidance.Predict(this,x,y,0,0,dt);
   px0=x;py0=y;
   if(mode!=Mode.Text)Entry.Leave(dt);
   Anchor.Set(IsHolding(mode)?grip:new Grip(),this,dt,x,y);
   if((State==Mode.Push||State==Mode.Ride||State==Mode.Climb||State==Mode.Carry)&&(mode==Mode.Follow||mode==Mode.Shelf||mode==Mode.Yarn))Jump=.48;
   if(mode==Mode.Shelf&&State!=mode){
     shelfSide=Math.Cos(Angle)<0?-1:1;
     shelfAim=shelfSide;shelfAnchor=x;
   }
   State=mode;
   int count=Math.Max(1,(int)Math.Ceiling(dt*120));
   for(int i=0;i<count;i++)Step(x,y,dt/count,shelf);
 }
 void Step(double x,double y,double dt,double shelf){
   Time+=dt;cooldown-=dt;Jump=Math.Max(0,Jump-dt);Reach=Math.Max(0,Reach-dt);
   double dx=x-X,dy=y-Y,d=Len(dx,dy),a=d>.1?Math.Atan2(dy,dx):Angle;
   if(Len(x-lastX,y-lastY)>.05){quiet=0;lastX=x;lastY=y;}
   else quiet+=dt;
   if(d>Size*.19)restAngle=a;
   if(Len(x-stillX,y-stillY)>Math.Max(2,Size*.032)){restTime=0;stillX=x;stillY=y;}
   else restTime+=dt;
   double gap=State==Mode.Yarn?Size*.42:Size*.56+13;
   if(Anchor.Target.Valid){
     AimX=Anchor.Target.Anchor.X-X;AimY=Anchor.Target.Anchor.Y-Y;
     Turn(Anchor.Target.Heading,dt);Rig.Update(this,dt);return;
   }
   double tx=x-gap*Math.Cos(a),ty=y-gap*Math.Sin(a);
   if(Math.Abs(d-gap)<2){tx=X;ty=Y;}
   if(State==Mode.Follow||State==Mode.Drag)
       avoidance.Steer(this,x,y,d,ref tx,ref ty);
   switch(State){
    case Mode.Text:
     TextClock+=dt;Jump=Reach=0;
     Entry.Guide(this,x,y,dt,ref tx,ref ty,ref a);break;
    case Mode.Shelf:
     if(Math.Abs(x-shelfAnchor)>Size*.14){
       shelfSide=x<shelfAnchor?-1:1;
       shelfAnchor=x;
     }
     shelfAim+=(shelfSide-shelfAim)*(1-Math.Exp(-9*dt));
     tx=x-(Size*.56+18)*shelfAim;ty=shelf;
     a=shelfSide<0?Math.PI:0;
     break;
    case Mode.Carry:tx=x;ty=y+Size*.22;a=Math.PI/2;Jump=0;break;
    case Mode.Search:tx=X;ty=Y;a=Math.PI/2+Math.Sin(Time*9);break;

   }
   if(State==Mode.Drag)Jump=0;
   AimX=x-X;AimY=y-Y;
   if((State==Mode.Shelf||State==Mode.Drag)&&cooldown<=0&&d<Size&&Idle<1&&Speed<Size*1.7&&Math.Abs(YawRate)<2.2&&Math.Abs(Wrap(a-Angle))<.45&&Jump<=0){Reach=.34;cooldown=.86;}
   if(State==Mode.Yarn||State==Mode.Search)
     PointerSpace.Detour(this,Player.X,Player.Y,ref tx,ref ty);
   // Critically damped tracking with bounded acceleration and braking distance.
   double ex=tx-X,ey=ty-Y,r=Len(ex,ey),k=State==Mode.Carry?34:State==Mode.Text?24:avoidance.Evading?26:16;
   double gain=Math.Min(k*.5,Math.Min(2100,Math.Sqrt(15000*r))/Math.Max(.001,r));
   double ax=(ex*gain-VX)*2*k,ay=(ey*gain-VY)*2*k;
   double h=dt*Math.Min(1,14500/Math.Max(1,Len(ax,ay)));
   VX+=ax*h;VY+=ay*h;X+=VX*dt;Y+=VY*dt;
   double speed=Len(VX,VY);
   Brake+=(Math.Min(1,Math.Max(0,(Speed-speed)/dt/3500))-Brake)*(1-Math.Exp(-14*dt));
   Speed=speed;
   if(State==Mode.Follow){
     if(speed>65&&d>gap&&VX*dx+VY*dy>0)a=Math.Atan2(VY,VX);
     else if(d<Size*.085)a=Angle;
     else if(d<Size*.22 && Math.Abs(Wrap(a-Angle))>2.85)
       a=Angle+(dy<=0?-1:1)*(Math.Cos(Angle)<0?-1:1)*2.84;
   }
   if(State==Mode.Follow && Idle>.72 && restTime>.55){
     double seatYaw=Math.PI*.5-Math.Cos(restAngle)*.30;
     a+=Wrap(seatYaw-a)*Rig.Ease((Idle-.72)/.52);
   }
   Turn(a,dt);
   double cadence=Math.Min(29,speed/Size*9.3);
   Phase+=Math.Max(cadence,Math.Abs(YawRate)*2.15)*dt;
   Idle=speed<6&&restTime>.08&&Jump==0&&(State==Mode.Follow||State==Mode.Shelf)?Idle+dt:0;
   Rig.Update(this,dt);
 }
}
}
