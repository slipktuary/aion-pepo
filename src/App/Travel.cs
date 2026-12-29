using System;
using System.Drawing;
namespace AionPepo {
sealed class Attachment {
    public Grip Target;
    public double Weight,Force;
    public bool Fixed { get { return Target.Valid && Weight>=.99999; } }
    public readonly PointF[] Drawn=new PointF[2];
    double age,dx,dy,duration,bendX,bendY;
    Point previous;
    public void Set(Grip grip,Motion m,double dt,double mouseX,double mouseY){
        if(!grip.Valid){Target=grip;age=Weight=Force=0;return;}
        double x=grip.Anchor.X-grip.NX*grip.Offset*m.Size/120;
        double y=grip.Anchor.Y-grip.NY*grip.Offset*m.Size/120;
        double mx=grip.Anchor.X-previous.X,my=grip.Anchor.Y-previous.Y;
        if(!Target.Valid||Target.Id!=grip.Id||Target.Side!=grip.Side||Motion.Len(mx,my)>Math.Max(105,4200*dt)){
            // Approach in window-local coordinates. A window snap starts another approach.
            dx=m.X-x;dy=m.Y-y;
            duration=Math.Max(.195,.106+Motion.Len(dx,dy)/1580);
            // Bend the approach away from the pointer if the straight route crosses it.
            bendX=bendY=0;
            double projection=((mouseX-x)*dx+(mouseY-y)*dy)/Math.Max(1,dx*dx+dy*dy);
            if(projection>0 && projection<1){
                double cx=x+dx*projection-mouseX,cy=y+dy*projection-mouseY;
                double radius=m.Size*.61+17;
                if(Motion.Len(cx,cy)<radius){
                    double desired=(radius-Motion.Len(cx,cy))/Math.Max(.55,4*projection*(1-projection));
                    if(Motion.Len(cx,cy)<4){cx=-grip.NX;cy=-grip.NY;}
                    double norm=Math.Max(1,Motion.Len(cx,cy));
                    bendX=desired*cx/norm;bendY=desired*cy/norm;
                    if(x+dx*projection+bendX<m.Area.Left+radius||x+dx*projection+bendX>m.Area.Right-radius||
                       y+dy*projection+bendY<m.Area.Top+radius||y+dy*projection+bendY>m.Area.Bottom-radius){
                        bendX=-bendX;bendY=-bendY;
                    }
                    duration+=.07;
                }
            }
            age=Weight=Force=0;mx=my=0;
        }
        Target=grip;previous=grip.Anchor;age+=dt;
        double normal=(mx*grip.NX+my*grip.NY)/dt;
        Force+=(Math.Max(-1,Math.Min(1,normal/330))-Force)*(1-Math.Exp(-15*dt));
        double remain=1-Rig.Ease(age/duration);
        // Only the body flexes. Never filter the measured position of the paws.
        double stretch=Force*m.Size*.036;
        double curve=4*remain*(1-remain);
        m.X=x+dx*remain-stretch*grip.NX+bendX*curve;
        m.Y=y+dy*remain-stretch*grip.NY+bendY*curve;
        m.VX=m.VY=m.Speed=m.Brake=m.Jump=m.Reach=m.Idle=0;
        double align=Rig.Ease((1.02-Math.Abs(Motion.Wrap(grip.Heading-m.Angle)))/.76);
        double reach=Rig.Ease(1-Motion.Len(m.X-x,m.Y-y)/(m.Size*.30));
        Weight=Math.Max(Weight,align*Rig.Ease((age-duration*.53)/(duration*.47))*(remain>0?reach:1));
    }
}
// Input affects motion only. Never make a hole in the bitmap under the cursor.
sealed class PointerSpace {
    double hold,awayX,awayY;
    public void Predict(Motion m,double x,double y,double vx,double vy,double dt){
        hold=Math.Max(0,hold-dt);
        double speed=Motion.Len(vx,vy);
        if(speed<32||speed>5800)return;
        double dx=m.X-x,dy=m.Y-y,ux=vx/speed,uy=vy/speed;
        double along=dx*ux+dy*uy,cross=dy*ux-dx*uy;
        double safe=Radius(m.Size);
        if(along<0||along>safe+Math.Min(.15*speed,2*m.Size)||Math.Abs(cross)>safe*.85)return;
        // Choose the open half-plane once and keep it throughout a pass.
        if(hold<=0){
            double sign=Math.Abs(cross)>safe*.13?Math.Sign(cross):(ux>=0?1:-1);
            awayX=-uy*sign;awayY=ux*sign;
            if(m.X+awayX*safe<m.Area.Left+m.Size*.42||m.X+awayX*safe>m.Area.Right-m.Size*.42||
               m.Y+awayY*safe<m.Area.Top+m.Size*.42||m.Y+awayY*safe>m.Area.Bottom-m.Size*.42){
                awayX=-awayX;awayY=-awayY;
            }
        }
        hold=.19;
    }
    public bool Evading{get{return hold>0;}}
    public static double Radius(int size){return 15+.46*size;}
    public static void Detour(Motion m,double mx,double my,ref double tx,ref double ty){
        double ax=m.X-mx,ay=m.Y-my,d=Math.Max(.01,Motion.Len(ax,ay));
        double r=m.Size*.52+22;
        double bx=tx-mx,by=ty-my;
        double goal=Math.Max(1,Motion.Len(bx,by));
        if(goal<r){
            double a=goal<3?Math.Atan2(ay,ax):Math.Atan2(by,bx);
            bx=r*Math.Cos(a);by=r*Math.Sin(a);
            tx=mx+bx;ty=my+by;
        }
        double vx=bx-ax,vy=by-ay;
        double nearest=-(ax*vx+ay*vy)/Math.Max(1,vx*vx+vy*vy);
        if(nearest>0&&nearest<1&&Motion.Len(ax+nearest*vx,ay+nearest*vy)<r*.93){
            double step=Math.Sign(ax*by-ay*bx);
            if(step==0)step=1;
            double a=Math.Atan2(ay,ax)+step*.83;
            tx=mx+Math.Cos(a)*(r+22);ty=my+Math.Sin(a)*(r+22);
        }else if(d<r*.95&&goal<r){
            tx=mx+ax*r/d;ty=my+ay*r/d;
        }
        double margin=m.Size*.39;
        tx=Math.Max(m.Area.Left+margin,Math.Min(m.Area.Right-margin,tx));
        ty=Math.Max(m.Area.Top+margin,Math.Min(m.Area.Bottom-margin,ty));
    }
    public void Steer(Motion m,double x,double y,double d,ref double tx,ref double ty){
        double n=m.Size,r=Radius(m.Size);
        if(hold>0){
            double overlap=(m.X-x)*awayX+(m.Y-y)*awayY;
            double correction=Math.Max(0,r+4-overlap);
            double mix=Rig.Ease(hold/.08);
            tx+=(m.X+awayX*correction-tx)*mix;
            ty+=(m.Y+awayY*correction-ty)*mix;
        }else if(d<r){
            double nx=d>.5?(m.X-x)/d:-Math.Cos(m.Angle);
            double ny=d>.5?(m.Y-y)/d:-Math.Sin(m.Angle);
            tx=x+nx*(r+6);ty=y+ny*(r+6);
        }
        if(m.Area.Contains((int)x,(int)y)&&m.Area.Contains((int)m.X,(int)m.Y)){
            double pad=.43*n;
            tx=Math.Max(m.Area.Left+pad,Math.Min(m.Area.Right-pad,tx));
            ty=Math.Max(m.Area.Top+pad,Math.Min(m.Area.Bottom-pad,ty));
            if(Motion.Len(tx-x,ty-y)<r-1){
                // Prefer the roomier axis on a screen corner.
                if(x-m.Area.Left<r||m.Area.Right-x<r)tx=x+(x-m.Area.Left<r?1:-1)*(r+5);
                else ty=y+(y-m.Area.Top<r?1:-1)*(r+5);
            }
        }
    }
}
}
