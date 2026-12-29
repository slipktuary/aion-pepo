using System;
using System.IO;
using System.Drawing;
using System.Drawing.Drawing2D;
namespace AionPepo {
static class ContactTests {
    static void Require(bool ok,string name){if(!ok)throw new Exception(name);}
    static Rectangle screen=new Rectangle(-1920,0,1920,1080);
    static Point Pointer(Rectangle r,int i,int wobble){
        int x=r.Left+r.Width/2,y=r.Top+r.Height/2;
        switch(i){
            case 0:return new Point(r.Left+260+wobble,r.Top+18);
            case 1:return new Point(x+wobble,r.Top);
            case 2:return new Point(r.Right,y+wobble);
            case 3:return new Point(x+wobble,r.Bottom);
            case 4:return new Point(r.Left,y+wobble);
            case 5:return new Point(r.Left,r.Top);
            case 6:return new Point(r.Right,r.Top);
            case 7:return new Point(r.Right,r.Bottom);
            default:return new Point(r.Left,r.Bottom);
        }
    }
    static Rectangle Window(int i,int shift){
        var r=new Rectangle(-1430,250,640,430);
        if(i==0){r.Offset(shift,shift/2);return r;}
        int l=r.Left,t=r.Top,b=r.Bottom,rt=r.Right;
        if(i==1||i==5||i==6)t+=shift;
        if(i==2||i==6||i==7)rt+=shift;
        if(i==3||i==7||i==8)b+=shift;
        if(i==4||i==5||i==8)l+=shift;
        return Rectangle.FromLTRB(l,t,rt,b);
    }
    static void GuardTest(Bitmap b,int x,int y,bool text){

        for(int j=-10;j<=10;j+=2)for(int i=-10;i<=10;i+=2){
            int xx=x+i,yy=y+j;
            if(xx>=0&&xx<b.Width&&yy>=0&&yy<b.Height)Require(b.GetPixel(xx,yy).A==0,"pointer covered");
        }
    }
    public static void Run(TextWriter log,string path){
        var brain=new Brain();
        var context=new Context();
        var start=Window(0,0);
        context.Observe(new Point(-1200,340),true,start,84,screen,false,false);
        Require(context.Observe(new Point(-1170,360),true,start,84,screen,false,false)==Mode.Drag,"ordinary drag");
        context.Reset();
        Require(context.Observe(Pointer(start,4,0),true,start,84,screen,true,true)==Mode.Push,"start resize");
        double peak=0,minimum=10000,first=0;int checks=0;
        foreach(int fps in new[]{30,60,144})foreach(int n in new[]{48,84,145})for(int i=0;i<9;i++){
            var c=new Context();var m=new Motion(37){Size=n,Area=screen};
            Point initial=Pointer(start,i,0);
            for(int j=0;j<fps/2;j++)m.Advance(initial.X,initial.Y,1.0/fps,Mode.Follow,0,new Grip());
            c.Observe(initial,true,start,n,screen,false,i!=0);
            int delta=0;
            for(int j=1;j<=fps*2;j++){
                double time=j/(double)fps;
                int shift=1+(int)Math.Round(76*Math.Sin(4.3*time));
                Rectangle r=Window(i,shift);
                Point p=Pointer(r,i,(int)(16*Math.Sin(10*time)));
                c.Pet=new PointF((float)m.X,(float)m.Y);
                Mode k=c.Observe(p,true,r,n,screen,true,i!=0);
                Require(k==(i==0?Mode.Ride:Mode.Push),"wrong movement");
                var grip=c.Current;
                int tangent=grip.Horizontal?grip.Anchor.X-r.Left:grip.Anchor.Y-r.Top;
                if(i==6||i==7)tangent=r.Right-grip.Anchor.X;
                if(j==1)delta=tangent;
                Require(tangent==delta,"tangent drift, gesture "+i);
                int side=i==0||i==1||i==5||i==6?r.Top:i==2?r.Right:i==4?r.Left:r.Bottom;
                Require((grip.Horizontal?grip.Anchor.Y:grip.Anchor.X)==side,"wrong edge");
                bool fixedBefore=m.Anchor.Fixed;
                m.Advance(p.X,p.Y,1.0/fps,k,0,grip);
                if(!fixedBefore&&m.Anchor.Fixed)first=Math.Max(first,time);
                if(time>.55)Require(m.Anchor.Fixed,"slow grip");
                if(!m.Anchor.Fixed||j%Math.Max(1,fps/12)!=0)continue;
                int pad=n/8,ox=(int)Math.Round(m.X-n*.5)-pad,oy=(int)Math.Round(m.Y-n*.5)-pad;
                using(var b=Art.Draw(m,n,pad,brain)){
                    GuardTest(b,p.X-ox,p.Y-oy,false);
                    for(int finger=0;finger<2;finger++){
                        var actual=m.Anchor.Drawn[finger];var goal=grip.Paw(finger==0?-1:1,n);
                        double err=Motion.Len(actual.X-goal.X,actual.Y-goal.Y);
                        peak=Math.Max(peak,err);
                        minimum=Math.Min(minimum,Motion.Len(actual.X-p.X,actual.Y-p.Y));
                        int x=(int)Math.Round(goal.X)-ox,y=(int)Math.Round(goal.Y)-oy;
                        Require(b.GetPixel(x,y).A>180,"missing paw pixels");
                        checks++;
                    }
                }
            }
            Require(c.Observe(initial,false,start,n,screen,false,false)==Mode.Follow&&!c.Current.Valid,"stale contact");
            m.Advance(initial.X,initial.Y,1.0/fps,Mode.Follow,0,c.Current);
            Require(!m.Anchor.Fixed&&m.Jump>0,"release");
        }
        log.WriteLine("Grip: {0} rendered paw samples, max pre-raster error {1:F4}px, minimum paw-to-pointer {2:F1}px, latest lock {3:F3}s",checks,peak,minimum,first);
        Require(peak<.01&&minimum>25&&checks>2000,"contact");
        double hop=0;
        foreach(int n in new[]{48,84,145}){
            var m=new Motion(2){Size=n};
            for(int j=0;j<165;j++){
                double x=m.X,y=m.Y;
                bool text=j>=20;
                int mx=600,my=text?720:130;
                m.Tick(mx,my,1.0/60,text?Mode.Text:Mode.Follow,0,Point.Empty);
                if(j>0)Require(Motion.Len(m.X-x,m.Y-y)<36,"jumped on text");
                if(j==20)Require(Motion.Len(m.X-x,m.Y-y)<.5,"first frame pop");
                hop=Math.Max(hop,m.Entry.Hop);
                using(var b=Art.Draw(m,n,0,brain)){
                    GuardTest(b,mx-(int)Math.Round(m.X-n*.5),my-(int)Math.Round(m.Y-n*.5),text);
                    if(j>130)for(int yy=0;yy<n;yy++)for(int xx=0;xx<n;xx++){
                        if(b.GetPixel(xx,yy).A>0)Require(m.Y-n*.5+yy>my+7,"text margin");
                    }
                }
            }
            Require(m.Entry.Ready&&Math.Abs(m.X-600)<.1&&Math.Abs(m.Y-728-n*.5)<.1,"text arrival");
            // A fast crossing can outrun the pet. Check recovery instead of clipping it.
            for(int j=0;j<160;j++){
                int mx=j<100?600+(int)(180*Math.Cos(j*.21)):600,my=720;
                m.Tick(mx,my,1.0/60,Mode.Follow,0,Point.Empty);
                if(j==159)using(var b=Art.Draw(m,n,0,brain))GuardTest(b,mx-(int)Math.Round(m.X-n*.5),my-(int)Math.Round(m.Y-n*.5),false);
            }
        }
        Require(hop>.97,"missing entry hop");
        log.WriteLine("PASS text entry from above, continuous coordinates, hop, safe margin and pointer recovery");
        var ballCat=new Motion(14);var game=new Brain{Play=true};
        int gameFrames=0;
        for(int frame=0;frame<180;frame++){
            double x=320,y=300;
            Mode mode=game.Choose(false,Mode.Follow,double.NaN,new Rectangle(0,0,850,600),ballCat,.016,ref x,ref y);
            ballCat.Advance(x,y,.016,mode,0,new Grip());
            var bounds=Art.PlayBounds(ballCat,game,84,10);
            using(var image=Art.Surface(ballCat,84,10,game,bounds)){
                int bx=(int)Math.Round(52+x-ballCat.X)-bounds.X,by=(int)Math.Round(52+y-ballCat.Y)-bounds.Y;
                Require(image.GetPixel(bx,by).A>180,"missing yarn");
            }
            if(mode==Mode.Search)gameFrames++;
        }
        Require(gameFrames>0,"game cycle");
        log.WriteLine("PASS yarn rendered in 180 frames including search");
    }
}
}
