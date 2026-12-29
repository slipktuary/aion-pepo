using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;

namespace AionPepo {
static class TextDemo {
    static void Field(Graphics g,int y,string text,bool dark,Font font){
        using(var bg=new SolidBrush(dark?Color.FromArgb(52,57,75):Color.White))
        using(var border=new Pen(dark?Color.FromArgb(149,148,219):Color.FromArgb(120,113,193),1.5f))
        using(var ink=new SolidBrush(dark?Color.WhiteSmoke:Color.FromArgb(60,64,83)))
        using(var box=new GraphicsPath()){
            box.AddArc(26,y-24,16,16,180,90);box.AddArc(478,y-24,16,16,270,90);
            box.AddArc(478,y+8,16,16,0,90);box.AddArc(26,y+8,16,16,90,90);box.CloseFigure();
            g.FillPath(bg,box);g.DrawPath(border,box);
            g.DrawString(text,font,ink,43,y-11);
        }
    }
    public static int Demo(string folder){
        var brain=new Brain();
        var m=new Motion(85){Size=131,Area=new Rectangle(0,0,520,300)};
        var latch=new TextCursorLatch();
        using(var font=new Font("Segoe UI",11))
        using(var label=new Font("Segoe UI",9,FontStyle.Bold)){
            for(int k=0;k<60*19;k++){
                double t=k/60d;
                bool dark=t>=7.4;
                bool typing=t<6.55||t>=7.65&&t<15.7;
                int x=334,y=77;
                if(t>=6.55){
                    double f=Rig.Ease((t-6.55)/1.08);
                    x+=(int)Math.Round(12*f);
                    y+=(int)Math.Round(177*f);
                }
                if(t>=15.7){
                    x-=(int)(255*Rig.Ease((t-15.7)/1.35));
                    x+=(int)(350*Rig.Ease((t-17.05)/1.18));
                    y-=(int)(112*Rig.Ease((t-15.7)/.42));
                }
                CursorKind cursor=typing?(k%42<14?CursorKind.Text:CursorKind.Hidden):CursorKind.Other;
                if(k==459)cursor=CursorKind.Text;
                bool active=latch.Update(cursor,x,y,1.0/60);
                m.Tick(x,y,1.0/60,active?Mode.Text:Mode.Follow,0,Point.Empty);
                if(k%2!=0)continue;
                using(var b=new Bitmap(520,300))using(var g=Graphics.FromImage(b)){
                    g.SmoothingMode=SmoothingMode.AntiAlias;
                    g.TextRenderingHint=System.Drawing.Text.TextRenderingHint.AntiAliasGridFit;
                    g.Clear(dark?Color.FromArgb(32,35,48):Color.FromArgb(242,243,249));
                    if(t<15.7){
                        g.DrawString(dark?"CHAT  /  46 PX LIBRES":"TEXTO  /  ESPACIO DEBAJO",label,dark?Brushes.Lavender:Brushes.DarkSlateBlue,26,16);
                        string phrase=dark?"Pepo, ¿estás ahí?":"¿Qué estás mirando, Pepo?";
                        double elapsed=Math.Max(0,t-(dark?7.65:.35));
                        string text=phrase.Substring(0,Math.Min(phrase.Length,(int)(elapsed*6)));
                        Field(g,dark?254:77,text,dark,font);
                    }else g.DrawString("CRUCE DEL PUNTERO",label,Brushes.Lavender,26,16);
                    int pad=active?0:m.Size/8;
                    using(var img=Art.Draw(m,m.Size,pad,brain))
                        g.DrawImageUnscaled(img,(int)Math.Round(m.X-m.Size*.5)-pad,(int)Math.Round(m.Y-m.Size*.5)-pad);
                    using(var pen=new Pen(Color.FromArgb(234,90,92),2)){
                        if(typing){
                            g.DrawLine(pen,x,y-8,x,y+8);
                            g.DrawLine(pen,x-4,y-9,x+4,y-9);
                            g.DrawLine(pen,x-4,y+9,x+4,y+9);
                        }else g.FillEllipse(Brushes.Tomato,x-4,y-4,8,8);
                    }
                    b.Save(Path.Combine(folder,(k/2).ToString("D3")+".png"),ImageFormat.Png);
                }
            }
        }
        return 0;
    }
}
}
