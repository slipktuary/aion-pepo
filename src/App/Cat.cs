using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
namespace AionPepo {
static partial class Art {
    // Cubic outlines share a 120-unit coordinate system. The pen remains round
    // at small sizes. Paths may be open at the shoulder or at the ear root.
    sealed class Line : IDisposable {
        readonly GraphicsPath path=new GraphicsPath();
        float x,y;
        public Line(float x,float y){ this.x=x;this.y=y; }
        public Line C(float a,float b,float c,float d,float e,float f){
            path.AddBezier(x,y,a,b,c,d,e,f); x=e;y=f;return this;
        }
        public Line L(float a,float b){path.AddLine(x,y,a,b);x=a;y=b;return this;}
        public void Paint(Graphics g,Color color){
            using(var brush=new SolidBrush(color))g.FillPath(brush,path);
        }
        public void Edge(Graphics g,Color color,float width){
            using(var pen=new Pen(color,width)){
                pen.StartCap=pen.EndCap=LineCap.Round;pen.LineJoin=LineJoin.Round;
                g.DrawPath(pen,path);
            }
        }
        public void Dispose(){path.Dispose();}
    }
    static float Smooth(double a){return (float)Rig.Ease(a);}
    static float Blend(float a,float b,float t){return a+(b-a)*t;}
    static Color Tint(Color a,Color b,float f){
        f=Math.Min(1,Math.Max(0,f));
        return Color.FromArgb((int)Blend(a.R,b.R,f),(int)Blend(a.G,b.G,f),(int)Blend(a.B,b.B,f));
    }
    static Color Fade(Color a,float alpha){return Color.FromArgb((int)(255*Math.Max(0,Math.Min(1,alpha))),a);}
    static void Arc(Graphics g,Color c,float w,float x,float y,float ax,float ay,float bx,float by,float ex,float ey){
        using(var l=new Line(x,y))l.C(ax,ay,bx,by,ex,ey).Edge(g,c,w);
    }
    sealed class Cat {
        readonly Motion m;
        readonly Rig.Pose p;
        readonly Graphics g;
        readonly Color fur,shadow,milk,stripe,eye,blush,shade,ink;
        readonly bool vanilla;
        readonly float u,v,cu,cv,hu,hv,t,seat,rear,side;
        float rx,ry,sx,sy,hx,hy;
        readonly int originX,originY;
        const float outline=1.62f;
        public Cat(Graphics graphics,Motion motion,int n,int pad){
            originX=(int)Math.Round(motion.X-n*.5)-pad;
            originY=(int)Math.Round(motion.Y-n*.5)-pad;
            m=motion;g=graphics;p=m.Rig.Sample(m);
            int i=m.PaletteIndex;
            vanilla=i==PaletteCount-1;
            fur=Shade(i,0);milk=Shade(i,2);stripe=Shade(i,1);eye=Shade(i,3);
            ink=vanilla?Color.FromArgb(56,39,40):Ink;
            shadow=Tint(fur,stripe,.59f);shade=Tint(fur,stripe,.26f);
            blush=Tint(fur,Color.FromArgb(241,137,133),.64f);
            t=(float)m.Time;
            u=(float)Math.Cos(m.Rig.spine);v=(float)Math.Sin(m.Rig.spine);
            cu=(float)Math.Cos(m.Rig.hips);cv=(float)Math.Sin(m.Rig.hips);
            hu=(float)Math.Cos(m.Rig.head);hv=(float)Math.Sin(m.Rig.head);
            seat=p.sit;rear=p.raise;side=Math.Abs(u);
            float sway=p.stride*1.5f*(1-side);
            rx=-(14+3*p.stretch+2*p.hunt)*cu*(1-.79f*seat)+sway+2.4f*p.wiggle;
            ry=5-6*cv+seat*14+p.nap*6+p.breath*.62f-1.8f*p.hunt+1.4f*p.wiggle;
            sx=(13+4*p.stretch+2.4f*p.hunt)*u*(1-.52f*seat)-sway;
            sy=3+5*v+8*p.stretch+8*p.nap+7*p.hunt-10*seat-6*rear-4*p.carry+p.shift*2;
            hx=sx+8.5f*hu*(1-.48f*seat)-5*p.grip*u;
            hy=-11+4*v+17*p.nap+11*p.stretch+11*p.hunt-1.7f*p.focus+5*p.lick+p.breath*.72f
                -14*seat-3*rear-3*p.carry+2.3f*p.shift-p.walk*Math.Abs(p.step);
        }
        public void Draw(){
            float air=14*p.air;
            float radius=26+side*5+seat*2-air*.42f;
            Oval(g,Fade(Ink,.23f*(1-p.grip)*(1-p.carry)*(1-air/23)), -radius,25+seat*6,2*radius,7,false);
            g.TranslateTransform(0,29-air);
            g.ScaleTransform(1+p.squash*.48f,1-p.squash);
            g.TranslateTransform(0,-29);
            Tail();
            // Paint the far limbs first, retaining the same contact points as
            // they pass behind the haunches on the way to the rear view.
            int near=u>=0?1:-1;
            float front=Smooth((v+.50f)/.29f);
            float other=Smooth((v-.22f)/.26f);
            float farHip=Smooth((-.39f-v)/.32f);
            if(farHip<1)Hind(-near);
            if(other<1)Fore(-near);
            if(front<1)Fore(near);
            Torso();
            Hind(near);
            if(farHip>0)Hind(-near,farHip);
            if(front>0)Fore(near,front);
            if(other>0)Fore(-near,other);
            Head();
            // Show both toes over the rim, even when the cheek occludes the wrist.
            if(m.Anchor.Target.Valid&&m.Anchor.Weight>.2){
                var points=new[]{m.Anchor.Drawn[0],m.Anchor.Drawn[1]};
                for(int k=0;k<2;k++)points[k]=P(points[k].X-originX,points[k].Y-originY);
                using(var inv=g.Transform){inv.Invert();inv.TransformPoints(points);}
                foreach(PointF tip in points)Foot(tip.X,tip.Y,5.8f,vanilla?fur:milk,Smooth((m.Anchor.Weight-.2)/.8));
            }
        }
        void Tail(){
            float wave=(float)Math.Sin(t*2.45)*3.8f+6*p.wiggle;
            float offset=(float)m.Rig.TailBend;

            float ex=offset*(34+seat*4)+wave;
            float ey=-16+wave+seat*11+28*p.nap+4*p.step*p.walk+9*p.hunt;
            float middle=offset*(51-3*seat)+wave;
            using(var tail=new Line(rx,ry+3)){
                tail.C(middle,ry+28-6*seat,middle,ey-10,ex,ey)
                    .C(ex-5*offset,ey+3,ex-3*offset,ey+6,ex,ey+5);
                tail.Edge(g,ink,13+seat*2);
                tail.Edge(g,shadow,10+seat*2);
                g.TranslateTransform(0,-1);
                tail.Edge(g,fur,7.7f+seat*2);
                g.TranslateTransform(0,1);
            }
        }
        void Torso(){
            float widen=seat*6+p.nap*3;
            float mid=(sx+rx)*.5f,span=Math.Abs(sx-rx)*.5f+16+widen;
            float bias=(sx-rx)/(float)Math.Sqrt(42+(sx-rx)*(sx-rx));
            float back=(ry+sy)*.5f,dy=(sy-ry)*.5f*bias;
            float left=mid-span,right=mid+span;
            float ly=back-dy+6*seat,dyR=back+dy+6*seat;
            float baseY=back+16+10*seat+rear;
            float crest=back-16-3*seat-4*rear-2*p.carry+1.3f*p.stride;
            float neck=Blend(mid,sx,.54f);
            using(var body=new Line(left,ly)){
                body.C(left,ly-12,left+5+seat*6,crest+2,neck,crest)
                    .C(right-5-seat*6,crest-1,right,dyR-12,right,dyR)
                    .C(right,dyR+13,right-8,baseY+1,mid,baseY)
                    .C(left+8,baseY,left,ly+11,left,ly);
                body.Paint(g,fur);body.Edge(g,ink,outline);
            }
            float bib=Smooth((v+.76f)/.9f);
            if(bib>.01){
                float x=sx-u*3;
                using(var chest=new Line(x-10,sy-6)){
                    chest.C(x-16,sy+2,x-10,sy+10,x-6,sy+11)
                         .L(x-6,sy+9).C(x-4,sy+12,x-1,sy+14,x+2,sy+15)
                         .L(x+1,sy+12).C(x+11,sy+14,x+14,sy+1,x+11,sy-6);
                    chest.Paint(g,Fade(milk,bib*(vanilla?.49f:1)));
                }
            }
            for(int j=-1;j<=1;j+=2){
                float x=rx*.78f+j*4.5f,y=ry-10;
                Arc(g,Fade(stripe,(vanilla?.42f:.94f)*(1-seat)),2.75f,x,y,x+1*u,y+1,x+4*u,y+5,x+3*u,y+7);
            }
            // Tufts break up the join between the cheeks and the chest.
            float ruff=Math.Max(seat,rear*.78f);
            if(ruff>.01)for(int j=-1;j<=1;j+=2){
                var state=g.Save();g.TranslateTransform(sx,sy);g.ScaleTransform(j,1);
                using(var tufts=new Line(10,-7)){
                    tufts.C(12,-3,15,-2,17,0).L(14,1).L(16,3).L(13,3).C(15,5,15,6,15,7);
                    tufts.Paint(g,Fade(fur,ruff));tufts.Edge(g,Fade(ink,ruff),1.32f);
                }
                g.Restore(state);
            }
        }
        void Hind(int j,float coverage=1){
            float swing=(float)Math.Sin(m.Phase+j*Math.PI*.5+.68);
            float lift=Math.Max(0,swing)*p.walk;
            float spread=10-6*Math.Abs(cu)+seat*6;
            float x=rx+j*spread-j*p.stride*cu*8-3*cu*(1-seat)+4*cu*p.air+2*j*seat;
            float y=23-2*cv-8*lift+seat*9+4*p.carry+2*j*p.stride*cv;
            if(j*cu<0)y-=2*side*(1-seat);
            y=Blend(y,24,p.nap);
            float thigh=rx+j*(7-3*Math.Abs(cu)+seat*6);
            float y0=ry+2.6f;
            float knee=thigh+cu*8-3*p.stride;
            float facing=Smooth((.55f-v)/.7f);
            float opacity=seat+(1-seat)*(.42f+.58f*facing);
            Color color=Tint(shadow,fur,opacity);
            using(var leg=new Line(thigh-7,y0)){
                leg.C(thigh-10,y0+6,x-7,y-2,x-5,y+1)
                    .C(x-4,y+4,x+5,y+4,x+5,y)
                    .C(x+6,y-4,knee+8,y0+1,thigh+6,y0-2);
                // Continue the haunch into the ankle even when the paw is far behind.
                if(coverage>.98)Stroke(g,color,8,P(thigh,y0),P(x,y));
                leg.Paint(g,Fade(color,coverage));
                leg.Edge(g,Fade(ink,coverage),outline);
            }
            Foot(x,y,7+seat,vanilla?fur:milk,coverage);
        }
        void Foot(float x,float y,float w,Color c,float coverage){
            using(var toes=new Line(x-w,y+1)){
                toes.C(x-w,y-6,x+w*.86f,y-7,x+w,y+1)
                    .C(x+w*1.14f,y+6,x-w,y+6,x-w,y+1);
                toes.Paint(g,Fade(c,coverage));toes.Edge(g,Fade(ink,coverage),1.4f);
            }
            Arc(g,Fade(ink,.64f*coverage),.85f,x-2,y+3.5f,x-2.8f,y+2,x-2.2f,y+1,x-1.7f,y+.5f);
        }
        void Fore(int j,float coverage=1){
            float swing=j*(float)Math.Cos(m.Phase);
            float lift=Math.Max(0,swing)*p.walk;
            float x0=sx+j*(10-6*side);
            float y0=sy+5+4*seat;
            float px=x0+j*p.stride*9*u+9*p.stretch*u-3.5f*j*seat;
            float py=23+2*v-9*lift+5*seat+6*p.carry+3*j*p.stride*v;
            if(j*u<0)py-=2.6f*side*(1-seat);
            py=Blend(py,24,p.nap);
            float reach=p.swat*(j==(m.AimX<0?-1:1)?1:.09f);
            float d=(float)Math.Max(1,Motion.Len(m.AimX,m.AimY));
            px=Blend(px,(float)m.AimX/d*47,reach);
            py=Blend(py,(float)m.AimY/d*34+7,reach);
            px+=p.air*(u*8-j*3);
            py-=p.air*6;
            if(j==1){px=Blend(px,hx+5*hu,p.lick);py=Blend(py,hy+19,p.lick);}
            px=Blend(px,sx+j*6-5*u,p.nap);
            float length=(float)Motion.Len(px-x0,py-y0);
            float limit=22+8*seat;
            if(length>limit){px=x0+(px-x0)*limit/length;py=y0+(py-y0)*limit/length;}
            if(j==(u>0?1:-1)){
                px+=u*(6*p.hunt+15*p.tap);
                py-=12*p.tap;
            }
            float tip=-28-6*p.grip+5*j*p.climb+3*p.push;
            px=Blend(px,j*22,p.hands);
            py=Blend(py,tip,p.hands);
            // Solve the end point in the actual drawing transform. Body squash,
            // rounding the desktop location and changing size must not move the grip.
            if(m.Anchor.Target.Valid && m.Anchor.Weight>0){
                var contact=m.Anchor.Target.Paw(j,m.Size);
                var point=new[]{P(contact.X-originX,contact.Y-originY)};
                using(var inv=g.Transform){inv.Invert();inv.TransformPoints(point);}
                float w=(float)m.Anchor.Weight;
                px=Blend(px,point[0].X,w);py=Blend(py,point[0].Y,w);
                var check=new[]{P(px,py)};
                using(var transform=g.Transform)transform.TransformPoints(check);
                m.Anchor.Drawn[j<0?0:1]=P(check[0].X+originX,check[0].Y+originY);
            }
            if(!m.Anchor.Target.Horizontal&&m.Anchor.Weight>.01){
                float w=(float)m.Anchor.Weight;
                float midX=Blend(x0,px,.5f);
                float midY=Blend(y0,py,.5f)+w*(5-3*p.push)*j;
                using(var limb=new Line(x0,y0)){
                    limb.C(midX,midY+2,midX,midY,px,py);
                    limb.Edge(g,Fade(ink,coverage),10.8f);
                    limb.Edge(g,Fade(fur,coverage),7.7f);
                }
                Foot(px,py,5.5f,vanilla?fur:milk,coverage);return;
            }
            float bend=j*p.hands*7-u*(2+4*lift);
            float elbow=Blend(x0,px,.54f)+bend;
            float ey=Blend(y0,py,.5f);
            using(var arm=new Line(x0-5.5f,y0)){
                arm.C(elbow-6,ey,px-4,py-3,px-4.2f,py)
                   .C(px-3,py+4,px+4,py+4,px+4.3f,py)
                   .C(px+4,py-3,elbow+5,ey,x0+5.2f,y0);
                arm.Paint(g,Fade(fur,coverage));arm.Edge(g,Fade(ink,coverage),1.55f);
            }
            Foot(px,py,5.8f,vanilla?fur:milk,coverage);
        }
        void Head(){
            var state=g.Save();g.TranslateTransform(hx,hy);
            g.RotateTransform(p.roll+hu*2+9*p.smile+9*p.lick+7*p.nap);
            float size=1+seat*.105f;
            g.ScaleTransform(size,size);
            float front=Smooth((hv+.58f)/.88f);
            for(int j=-1;j<=1;j+=2){
                var save=g.Save();g.ScaleTransform(j,1);
                float tip=20.5f+seat*1.7f+2*hu*j+1.6f*j*p.twitch;
                float y=-25-1.4f*seat+j*p.twitch*2+3*p.nap+4*p.hunt;
                using(var ear=new Line(6,-12)){
                    ear.C(9,-16,tip-4,y,tip-1,y).C(tip+2,y-1,tip+1,-9,19,-4)
                       .L(17,0).L(6,-12);
                    ear.Paint(g,fur);ear.Edge(g,ink,outline);
                }
                using(var inner=new Line(11,-12)){
                    inner.C(14,-15,tip-2,y+3,tip-.7f,y+4)
                        .C(tip,y+6,19,-8,17,-6).L(14,-8).L(16,-10);
                    inner.Paint(g,Fade(vanilla?stripe:blush,front*.92f));
                }
                g.Restore(save);
            }
            // A rounded forehead, flared cheeks and a shallow chin.
            using(var head=new Line(-21,-3)){
                head.C(-18,-12,-11,-17,-1,-17).C(8,-17,17,-14,21,-4)
                    .C(28,12,13,17,0,17).C(-13,17,-27,11,-21,-3);
                head.Paint(g,shade);head.Edge(g,ink,outline);
                g.TranslateTransform(0,-.95f);g.ScaleTransform(.982f,.94f);
                head.Paint(g,fur);
                g.ScaleTransform(1/.982f,1/.94f);g.TranslateTransform(0,.95f);
            }
            for(int i=-1;i<=1;i++){
                float x=i*6+hu*3;
                Arc(g,Fade(stripe,vanilla?.43f:.98f),2.35f,x,-14+Math.Abs(i),x,-13,x-i,-10,x-i,-9);
            }
            float turn=Smooth((hv+.65f)/.94f);
            float cx=hu*(8.2f+8*(1-turn));
            float smile=p.smile;
            float blink=(float)Rig.Ease((.105-Math.Abs(Math.Sin(t*.79)))/.08);
            float closed=Math.Max(Math.Max(p.nap,blink*(1-p.hunt)),smile);
            float nose=cx+hu*2;
            float visible=Smooth((hv+.47f)/.34f);
            if(visible>.001){
                float wide=11*visible;
                Oval(g,Fade(milk,visible*(vanilla?.26f:1)),nose-wide,2,wide*2,11,false);
            }
            for(int j=-1;j<=1;j+=2){
                // The far eye goes around the cheek first, never through the near eye.
                bool far=j*hu>0;
                float vis=far?Smooth((hv-.01f)/.39f):Smooth((hv+.56f)/.35f);
                if(vis<=.10)continue;
                float x=cx+j*(8.4f-.9f*Math.Abs(hu)),y=-1+hv*1.5f-.85f*p.look;
                x=Blend(Math.Sign(hu)*19,x,vis);
                float open=(1-closed)*(1-.15f*p.hunt);
                float w=(3.7f-.55f*Math.Abs(hu))*vis;
                float intensity=Smooth(vis*4);
                if(open>.02){
                    float eyeHeight=open*Smooth(vis*2.1f);
                    Oval(g,Fade(ink,intensity),x-w,y-4.8f*eyeHeight,w*2,9.6f*eyeHeight,false);
                    Oval(g,Fade(eye,intensity),x-w*.67f,y-3*eyeHeight,w*1.34f,6.1f*eyeHeight,false);
                    Oval(g,Fade(ink,intensity),x-w*.34f+hu*.8f*vis,y-2.8f*eyeHeight,w*.69f,4.7f*eyeHeight,false);
                    Oval(g,Fade(Color.White,intensity),x-w*.64f,y-3.25f*eyeHeight,w*.69f,2.5f*eyeHeight,false);
                }
                float curve=Blend(2,-2.95f,smile);
                Arc(g,Fade(ink,vis*closed),1.53f,x-4*vis,y+.4f,x-2*vis,y+curve,x+1*vis,y+curve,x+4*vis,y+.4f);
                Oval(g,Fade(blush,vis*(.48f+.28f*smile)),x-3,4.4f,6,2.2f,false);
                for(int k=0;k<2;k++){
                    float from=13+j*hu*2;
                    Arc(g,Fade(ink,vis*.8f),.83f,j*from,4+k*2,j*17,3+k*3,j*21,3+k*3,j*(27-3*k),1+k*7);
                }
            }
            if(visible>.001){
                Oval(g,Fade(vanilla?ink:Pink,visible),nose-2.1f,2.4f,4.2f,2.5f,false);
                if(smile>.015){
                    using(var mouth=new Line(nose-4,7)){
                        mouth.C(nose-3,7+7*smile,nose+3,7+7*smile,nose+4,7).L(nose,6);
                        mouth.Paint(g,Fade(ink,visible));
                    }
                    Oval(g,Fade(blush,visible),nose-2.35f,7+2*smile,4.7f,2.5f*smile,false);
                }
                for(int j=-1;j<=1;j+=2)
                    Arc(g,Fade(ink,visible),1.25f,nose,6,nose+j*1.4f,7.5f,nose+j*3,8,nose+j*4.6f,6.4f);
                if(p.lick>.02)Oval(g,Fade(blush,visible),nose-2,7,4,p.lick*(5+3*(float)Math.Sin(11*t)),false);
            }
            g.Restore(state);
        }
    }
    public static Bitmap Draw(Motion m,int n,int pad,Brain brain){
        return Surface(m,n,pad,brain,new Rectangle(0,0,n+2*pad,n+2*pad));
    }
    // The ball and pet share a tight rectangular bitmap. Do not allocate
    // a large square twice their distance in each direction.
    public static Rectangle PlayBounds(Motion m,Brain brain,int n,int pad){
        Rectangle local=new Rectangle(0,0,n+2*pad,n+2*pad);
        if(m.State!=Mode.Yarn&&m.State!=Mode.Search)return local;
        int x=(int)Math.Round(pad+n*.5+brain.BX-m.X),y=(int)Math.Round(pad+n*.5+brain.BY-m.Y);
        if(Motion.Len(brain.BX-m.X,brain.BY-m.Y)>480)return local;
        int radius=(int)Math.Ceiling(n*.30);
        return Rectangle.Union(local,new Rectangle(x-radius,y-radius,2*radius,2*radius));
    }
    public static Bitmap Surface(Motion m,int n,int pad,Brain brain,Rectangle region){
        Bitmap b=new Bitmap(region.Width,region.Height,PixelFormat.Format32bppPArgb);
        using(Graphics g=Graphics.FromImage(b)){
            g.SmoothingMode=SmoothingMode.AntiAlias;
            g.PixelOffsetMode=PixelOffsetMode.HighQuality;
            g.TranslateTransform(pad+n*.5f-region.Left,pad+n*.5f-region.Top);g.ScaleTransform(n/120f,n/120f);
            new Cat(g,m,n,pad).Draw();
            if(m.State==Mode.Yarn||m.State==Mode.Search){
                g.ResetTransform();g.TranslateTransform((float)(pad+n*.5+brain.BX-m.X-region.Left),(float)(pad+n*.5+brain.BY-m.Y-region.Top));
                g.ScaleTransform(n/84f,n/84f);g.RotateTransform((float)(brain.BX*4));
                Stroke(g,Pink,2,P(0,7),P(15,11),P(20,7));Oval(g,Pink,-10,-10,20,20);
                for(int j=-1;j<=1;j++)Stroke(g,Shade(0,2),1.2f,P(-6,j*4-2),P(0,j*4+2),P(6,j*4+3));
            }
        }
        return b;
    }
}
}
