using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;
using System.Windows.Forms;
namespace AionPepo {
static class Preview {
    public static int Demo(string path){
        var m=new Motion(8){Size=115,Area=new Rectangle(0,0,520,300)};
        var c=new Context();
        var brain=new Brain();
        for(int j=0;j<60*17;j++){
            double t=j/60.0;
            double drag=Rig.Ease((t-1.8)/.85)-Rig.Ease((t-2.7)/.9);
            int move=(int)(98*drag);
            int w=(int)(101*(Rig.Ease((t-4.5)/.85)-Rig.Ease((t-5.45)/.75)));
            int h=(int)(61*(Rig.Ease((t-7)/.85)-Rig.Ease((t-7.95)/.72)));
            var r=new Rectangle(52+move,53+move/2,320+w,154+h);
            Point top=new Point(153+move,67+move/2),right=new Point(r.Right,78),bottom=new Point(316,r.Bottom);
            double f=Rig.Ease((t-3.6)/.54),b=Rig.Ease((t-6.2)/.53),a=Rig.Ease((t-8.74)/.73);
            Point p=new Point((int)Math.Round(top.X+(right.X-top.X)*f+(bottom.X-right.X)*b-88*a),
                              (int)Math.Round(top.Y+(right.Y-top.Y)*f+(bottom.Y-right.Y)*b-91*a));
            bool moving=t>=1.6&&t<3.6;
            bool resizing=(t>=4.16&&t<6.2)||(t>=6.77&&t<8.74);
            bool text=t>=9.46&&t<11.88;
            p.X+=(int)(158*Rig.Ease((t-11.88)/.72));
            if(j==96||j==250||j==407)m.Click(1);
            c.Pet=new PointF((float)m.X,(float)m.Y);
            var k=c.Observe(p,moving||resizing,r,m.Size,m.Area,moving||resizing,resizing);
            if(text)k=Mode.Text;
            double tx=p.X,ty=p.Y;
            brain.Play=t>=13;
            k=brain.Choose(text,k,Double.NaN,m.Area,m,1.0/60,ref tx,ref ty);
            m.Advance(tx,ty,1.0/60,k,0,c.Current);
            if(j%2!=0)continue;
            using(var frame=new Bitmap(520,300))using(var g=Graphics.FromImage(frame)){
                g.Clear(Color.FromArgb(28,30,42));g.SmoothingMode=SmoothingMode.AntiAlias;
                using(var bg=new SolidBrush(Color.FromArgb(46,51,72)))
                using(var title=new SolidBrush(Color.FromArgb(61,69,95)))
                using(var rim=new Pen(Color.FromArgb(139,163,201),1.5f))
                using(var line=new Pen(Color.FromArgb(96,110,142),3)){
                    g.FillRectangle(bg,r);
                    g.FillRectangle(title,r.X,r.Y,r.Width,28);
                    g.DrawRectangle(rim,r);
                    for(int z=0;z<3;z++)g.FillEllipse(Brushes.LightSteelBlue,r.Right-16-z*15,r.Top+11,5,5);
                    g.DrawLine(line,r.Left+22,r.Top+64,r.Left+112,r.Top+64);
                    g.DrawLine(line,r.Left+22,r.Top+82,r.Left+93,r.Top+82);
                }
                int pad=m.Size/8,left=(int)Math.Round(m.X-m.Size*.5)-pad,y=(int)Math.Round(m.Y-m.Size*.5)-pad;
                var region=Art.PlayBounds(m,brain,m.Size,pad);left+=region.X;y+=region.Y;
                using(var im=Art.Surface(m,m.Size,pad,brain,region)){
                    g.DrawImageUnscaled(im,left,y);
                }
                using(var pen=new Pen(Color.FromArgb(255,110,109),2)){
                    if(text){g.DrawLine(pen,p.X,p.Y-9,p.X,p.Y+9);g.DrawLine(pen,p.X-4,p.Y-9,p.X+4,p.Y-9);g.DrawLine(pen,p.X-4,p.Y+9,p.X+4,p.Y+9);}
                    else if(resizing){
                        var state=g.Save();g.TranslateTransform(p.X,p.Y);
                        if(t>6)g.RotateTransform(90);
                        g.DrawLine(pen,-10,0,10,0);
                        for(int s=-1;s<=1;s+=2){g.DrawLine(pen,10*s,0,5*s,5);g.DrawLine(pen,10*s,0,5*s,-5);}
                        g.Restore(state);
                    } else g.FillEllipse(pen.Brush,p.X-4,p.Y-4,8,8);
                }
                frame.Save(Path.Combine(path,(j/2).ToString("D3")+".png"),ImageFormat.Png);
            }
        }
        return 0;
    }
    public static void Coats(string path){
        var brain=new Brain();
        using(var b=new Bitmap(630,540))using(var g=Graphics.FromImage(b))
        using(var font=new Font("Segoe UI",10,FontStyle.Bold))
        using(var center=new StringFormat{Alignment=StringAlignment.Center}){
            g.Clear(Color.FromArgb(35,37,49));
            var m=new Motion(17){Size=160};
            for(int j=0;j<110;j++)m.Advance(607,340,1.0/60,Mode.Follow,0,new Grip());
            int initial=m.PaletteIndex;
            for(int i=0;i<9;i++){
                int x=i%3*210,y=i/3*180;
                using(var art=Art.Draw(m,160,0,brain))g.DrawImageUnscaled(art,x+25,y+2);
                g.DrawString(Art.PaletteNames[m.PaletteIndex],font,Brushes.AliceBlue,x+105,y+142,center);
                m.Click(1);
            }
            if(m.PaletteIndex!=initial||initial!=8)throw new Exception("Crema palette cycle");
            b.Save(Path.Combine(path,"chibi.png"),ImageFormat.Png);
        }
    }
    // Only this fixture changes its own test form. The pet is a read-only observer.
    sealed class TargetForm : Form {
        protected override bool ShowWithoutActivation {get{return true;}}
    }
    public static bool NativeCheck(TextWriter log){
        using(var form=new TargetForm()){
            form.Text="Pepo · Prueba de geometría";
            form.StartPosition=FormStartPosition.Manual;
            form.ShowInTaskbar=false;form.FormBorderStyle=FormBorderStyle.Sizable;
            Rectangle a=Screen.PrimaryScreen.WorkingArea;
            form.Bounds=new Rectangle(a.Left+100,a.Top+110,380,260);
            form.Show();form.Update();Application.DoEvents();
            Rectangle prev=Context.Frame(form.Handle);
            bool ok=prev.Width>0;
            var c=new Context();
            c.Observe(new Point(prev.Left+94,prev.Top+17),true,prev,84,a,false,false);
            for(int j=0;j<5;j++){
                var b=form.Bounds;
                if(j==0)b.Offset(49,23);
                if(j==1)b.Width+=33;
                if(j==2)b.Height+=41;
                if(j==3){b.X-=25;b.Width+=25;}
                if(j==4){b.Y-=23;b.Height+=23;}
                form.Bounds=b;form.Update();Application.DoEvents();
                Rectangle r=Context.Frame(form.Handle);
                if(j>0){
                    c.Reset();c.Observe(new Point(prev.Left+94,prev.Top+17),true,prev,84,a,false,false);
                }
                var k=c.Observe(new Point(r.X+94,r.Y+17),true,r,84,a,false,false);
                Edge expected=j==0||j==4?Edge.Top:j==1?Edge.Right:j==2?Edge.Bottom:Edge.Left;
                ok &= c.Current.Side==expected && k==(j==0?Mode.Ride:Mode.Push);
                log.WriteLine("Test form: "+k+" "+c.Current.Side+" "+r.Size);
                prev=r;
            }
            form.Close();return ok;
        }
    }
}
}
