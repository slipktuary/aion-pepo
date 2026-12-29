using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;
namespace AionPepo {
static class TextTests {
    static void Assert(bool pass,string why){ if(!pass)throw new InvalidOperationException(why); }
    public static void Check(TextWriter log,string path){
        int samples=0,low=0;
        double minGap=1000;
        var brain=new Brain();
        foreach(int n in new[]{48,84,145})foreach(int spare in new[]{24,38,60,92,160,380})
        foreach(int column in new[]{-1919,-940,-2}){
            var m=new Motion(22){Size=n,Area=new Rectangle(-1920,-80,1920,1040)};
            int y=m.Area.Bottom-spare,x=column;
            var latch=new TextCursorLatch();
            bool lateral=spare<n+8;
            bool hunt=false,jump=false,profile=false;
            for(int k=0;k<750;k++){
                var shape=k%55==0?CursorKind.Text:k%3==0?CursorKind.Other:CursorKind.Hidden;
                bool text=latch.Update(shape,x,y,1.0/60);
                Assert(text,"lost text cursor");
                if(k%71==0)m.Click(1);
                m.Tick(x,y,1.0/60,Mode.Text,0,Point.Empty);
                if(k==0)Assert(spare<n+8?m.Y<y-20:m.Y>=y+n*.5+7,"startup over line");
                if(k<90)continue;
                Assert(m.Entry.Ready&&m.Entry.Beside==lateral,"bad placement");
                var pose=m.Rig.Sample(m);
                hunt|=pose.hunt>.85;jump|=pose.air>.94;profile|=Math.Abs(Math.Cos(m.Angle))>.93;
                if(k%18!=0)continue;
                using(var b=Art.Draw(m,n,0,brain)){
                    int ox=(int)Math.Round(m.X-n*.5),oy=(int)Math.Round(m.Y-n*.5),visible=0;
                    for(int j=0;j<n;j+=2)for(int i=0;i<n;i+=2){
                        var c=b.GetPixel(i,j);
                        if(c.A<=50)continue;
                        int xx=ox+i,yy=oy+j;
                        Assert(m.Area.Contains(xx,yy),"outside desktop");
                        Assert(Math.Abs(xx-x)>40||Math.Abs(yy-y)>=8,"covered insertion point");
                        if(!lateral){
                            Assert(yy>=y+8,"text crossing at size "+n+" frame "+k);
                            minGap=Math.Min(minGap,yy-y);
                        }else Assert(yy<=y-10,"bottom chat overlap");
                        visible++;
                    }
                    Assert(visible>n*n*.014,"empty pet");
                    samples++;if(lateral)low++;
                }
            }
            Assert(hunt&&jump&&profile&&m.Entry.Play.Actions>=2,"missing text gesture");
            Assert(Math.Abs(m.TextClock-12.5)<.001,"clock reset");
        }
        log.WriteLine("Text: {0} renders, {1} lateral, all visible. Minimum measured clearance below line {2}px. 54 cases at 12.5 s each.",samples,low,minGap);
        foreach(int fps in new[]{30,60,144}){
            var m=new Motion(5){Size=84,Area=new Rectangle(0,0,1366,728)};
            int changes=0;
            for(int i=0;i<fps*20;i++){
                bool last=m.Entry.Beside;
                int gap=i<fps*3?160:i<fps*5?34:i<fps*11?(i%2==0?94:90):170;
                double x=m.X,y=m.Y;
                m.Tick(652,728-gap,1.0/fps,Mode.Text,0,Point.Empty);
                if(i>0)Assert(Motion.Len(x-m.X,y-m.Y)*fps<2101,"placement snap");
                if(m.Entry.Beside!=last)changes++;
            }
            Assert(changes==2&&!m.Entry.Beside&&m.Entry.Ready,"unstable edge placement");
        }
        log.WriteLine("PASS chat expanded and contracted, 30/60/144 fps, no mode flapping at 90/94px");
        // Rendering at rest is independent of pointer coordinates. Test all pixels,
        // including anti-aliased edges, without clearing a zone around a pointer.
        var pet=new Motion(6){Size=120};
        for(int j=0;j<120;j++)pet.Tick(420,180,1.0/60,Mode.Follow,0,Point.Empty);
        pet.AimX=0;pet.AimY=0;
        using(var near=Art.Draw(pet,120,15,brain)){
            pet.AimX=800;pet.AimY=900;
            using(var far=Art.Draw(pet,120,15,brain)){
                for(int j=0;j<150;j++)for(int i=0;i<150;i++)
                    Assert(near.GetPixel(i,j)==far.GetPixel(i,j),"pointer mask");
            }
        }
        log.WriteLine("PASS 22500 equal pixels with near/far mouse at same pose");
        using(var sheet=new Bitmap(960,352))
        using(var g=Graphics.FromImage(sheet)){
            for(int row=0;row<2;row++){
                var m=new Motion(6){Size=134,Area=new Rectangle(0,0,960,480)};
                g.FillRectangle(row==0?Brushes.WhiteSmoke:Brushes.MidnightBlue,0,row*176,960,176);
                for(int i=0;i<360;i++){
                    m.Tick(484,row==0?121:430,1.0/60,Mode.Text,0,Point.Empty);
                    int k=Array.IndexOf(new int[]{70,167,218,239,253,317},i);
                    if(k>=0)using(var img=Art.Draw(m,134,0,brain))g.DrawImageUnscaled(img,13+160*k,row*176+22);
                }
            }
            sheet.Save(Path.Combine(path,"gestos.png"),ImageFormat.Png);
        }
    }
}
}
