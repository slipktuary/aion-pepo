using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using System.IO;
using System.Diagnostics;
using System.Threading;

namespace AionPepo
{
  enum Pose { Idle, Walk, Pounce, Sleep, Swat }
  sealed class Motion
  {
    public double X,Y,Phase,Still,Jump,Swat,Cooldown; public bool Perched; public bool Right=true,Started=false; public Pose Pose; public int PaletteIndex;
    public void Click(int count){if(count>0){PaletteIndex=(PaletteIndex+count)%Art.PaletteCount;if(Perched){Swat=.34;Cooldown=.7;Jump=0;}else Jump=.42;Still=0;}}
    public double Tilt,Speed,LastMX,LastMY; public double Gap=40;
    public void Tick(double mx,double my,double dt,double perchY=Double.NaN)
    {
      dt=Math.Max(.001,Math.Min(dt,.10));
      if(!Started){X=mx-Gap;Y=my+8;LastMX=mx;LastMY=my;Started=true;}
      double mouseMotion=Math.Sqrt((mx-LastMX)*(mx-LastMX)+(my-LastMY)*(my-LastMY));LastMX=mx;LastMY=my;
      double dx=mx-X,dy=my-Y,dist=Math.Sqrt(dx*dx+dy*dy);
      Cooldown=Math.Max(0,Cooldown-dt);Swat=Math.Max(0,Swat-dt);
      if(!Double.IsNaN(perchY)){
        Perched=true;
        if(Jump>0){Jump=0;Swat=.34;Cooldown=.7;}
        if(Math.Abs(dx)>6)Right=dx>0;
        double goal=mx-(Right?1:-1)*Gap*.54;
        double step=(goal-X)*(1-Math.Exp(-26*dt)); double limit=3500*dt;
        if(Math.Abs(goal-X)<.75)step=0;
        step=Math.Max(-limit,Math.Min(limit,step));X+=step;
        // Land on the shelf with feet on the visible bar edge and never sink below it.
        Y=Math.Min(perchY,Y+(perchY-Y)*(1-Math.Exp(-27*dt)));
        if(Math.Abs(Y-perchY)<.8)Y=perchY;
        Speed=Math.Abs(step)/dt;Tilt*=Math.Exp(-22*dt);
        if(mouseMotion>.65||Speed>9){Still=0;Phase+=dt*Math.Min(32,6+Speed*.064);}
        else{Still+=dt;Phase+=dt*2;}
        // Paw animation only, never injects a mouse click.
        double shoulderX=X+(Right?1:-1)*Gap*.30,shoulderY=Y+Gap*.20;
        double aimDistance=Math.Sqrt((mx-shoulderX)*(mx-shoulderX)+(my-shoulderY)*(my-shoulderY));
        if(Cooldown<=0&&Still<1.5&&aimDistance<Gap*1.15&&Math.Abs(Y-perchY)<3){
          Swat=.34;Cooldown=.72;
        }
        Pose=Swat>0?Pose.Swat:Speed>9?Pose.Walk:Still>4?Pose.Sleep:Pose.Idle;
        return;
      }
      Perched=false;Swat=0;
      if(dist>0.01){
        // Radial chase from ANY direction, with a small orbit gap around the exact cursor hotspot.
        double step=(dist-Gap)*(1-Math.Exp(-22*dt));
        double limit=3600*dt;step=Math.Max(-limit,Math.Min(limit,step));
        if(Math.Abs(dist-Gap)<.65)step=0;
        X+=dx/dist*step;Y+=dy/dist*step;
        Speed=Math.Abs(step)/dt;
        if((Speed>12||mouseMotion>1)&&Math.Abs(dx)>4)Right=dx>0;
        double target=(Speed>15||mouseMotion>1)?Math.Max(-26,Math.Min(26,Math.Atan2(dy,Math.Abs(dx))*180/Math.PI*(Right?1:-1))):0;
        Tilt+=(target-Tilt)*(1-Math.Exp(-15*dt));
      } else {X=mx-Gap;Y=my;Speed=0;}
      if(mouseMotion>.65||Speed>7){Still=0;Phase+=dt*Math.Min(32,6+Speed*.065);}
      else {Still+=dt;Phase+=dt*2;}
      Jump=Math.Max(0,Jump-dt);
      Pose=Jump>0?Pose.Pounce:Speed>7?Pose.Walk:Still>4?Pose.Sleep:Pose.Idle;
    }
  }

  static class TaskbarGeometry
  {
    // Work area excludes reserved taskbar: detect an actually reserved lower edge.
    public static double Perch(Rectangle bounds,Rectangle work,int mouseY,int size,bool latched){
      int height=bounds.Bottom-work.Bottom;
      if(height<8||height>bounds.Height/3)return Double.NaN;
      double threshold=latched?Math.Max(100,size*1.45):Math.Max(60,size*.90);
      if(mouseY<work.Bottom-threshold||mouseY>=bounds.Bottom)return Double.NaN;
      return work.Bottom-size*.25;
    }
  }
  static class SwatAim
  {
    public static PointF Tip(PointF shoulder,PointF target,double remaining){
      double dx=target.X-shoulder.X,dy=target.Y-shoulder.Y,d=Math.Sqrt(dx*dx+dy*dy);
      if(d>36){dx*=36/d;dy*=36/d;}
      // Quick attack, short contact at target, then gentle retraction.
      double t=Math.Max(0,Math.Min(1,1-remaining/.34));
      double extend=t<.32?t/.32:t<.55?1:(1-t)/.45;
      extend=extend*extend*(3-2*extend);
      return new PointF(shoulder.X+(float)(7+(dx-7)*extend),shoulder.Y+(float)(9+(dy-9)*extend));
    }
  }
  static class Art
  {
    static Color Ink=Color.FromArgb(55,39,52),Pink=Color.FromArgb(240,122,132);
    public static readonly string[] PaletteNames={"Pepo","Lavanda","Laguna","Menta","Frutilla","Noche","Sol","Perla"};
    static readonly int[,] Palettes={
      {0xf29842,0xb4572f,0xffe4b1,0x72dd9b},
      {0xa98bf5,0x634ab5,0xe7dbff,0xb4f8be},
      {0x57aae7,0x2a63ad,0xcaf1ff,0xffd580},
      {0x61caa4,0x248171,0xd5fae1,0xffe8a2},
      {0xee779b,0xac376c,0xffdae6,0x91ecd3},
      {0x696f99,0x3a3f62,0xcdd7eb,0xffdb79},
      {0xfbcb5a,0xc38020,0xfff2c0,0x7ce5c1},
      {0xe0e1eb,0x999ebb,0xfffaf4,0x74b8f7}
    };
    public static int PaletteCount{get{return PaletteNames.Length;}}
    static Color Shade(int palette,int slot){return Color.FromArgb(unchecked((int)0xff000000)|Palettes[palette,slot]);}
    static void Oval(Graphics g,Color c,float x,float y,float w,float h,bool border=true){
      using(var b=new SolidBrush(c))g.FillEllipse(b,x,y,w,h);
      if(border)using(var p=new Pen(Ink,1.65f))g.DrawEllipse(p,x,y,w,h);
    }
    static void Stroke(Graphics g,Color color,float width,params PointF[] points){
      using(var p=new Pen(color,width)){p.StartCap=LineCap.Round;p.EndCap=LineCap.Round;p.LineJoin=LineJoin.Round;g.DrawLines(p,points);}
    }
    static PointF P(float x,float y){return new PointF(x,y);}
    static void Poly(Graphics g,Color c,params PointF[] points){
      using(var b=new SolidBrush(c))g.FillPolygon(b,points);
      using(var p=new Pen(Ink,1.6f)){p.LineJoin=LineJoin.Round;g.DrawPolygon(p,points);}
    }
    public static Bitmap Frame(Pose pose,double phase,bool right,double jump,int size,int palette=0,double tilt=0,int padding=0,double aimX=Double.NaN,double aimY=Double.NaN)
    {
      palette=((palette%PaletteCount)+PaletteCount)%PaletteCount;
      Color Orange=Shade(palette,0),Dark=Shade(palette,1),Cream=Shade(palette,2),Green=Shade(palette,3);
      var image=new Bitmap(size+padding*2,size+padding*2,PixelFormat.Format32bppPArgb);
      using(Graphics g=Graphics.FromImage(image)){
        g.Clear(Color.Transparent);g.SmoothingMode=SmoothingMode.AntiAlias;g.PixelOffsetMode=PixelOffsetMode.HighQuality;
        g.TranslateTransform(padding,padding);g.ScaleTransform(size/120f,size/120f);g.TranslateTransform(10,10);
        if(!right){g.TranslateTransform(100,0);g.ScaleTransform(-1,1);}
        float lift=pose==Pose.Pounce?(float)(16*Math.Sin(Math.PI*Math.Min(1,jump/.42))):pose==Pose.Walk?(float)Math.Abs(Math.Sin(phase))*3:0;
        Oval(g,Color.FromArgb(42,0,0,0),20,75,65,10,false);
        g.TranslateTransform(0,-lift);
        g.TranslateTransform(50,52);g.RotateTransform((float)(right?tilt:-tilt));g.TranslateTransform(-50,-52);
        // Lean from the rear paws, keeping the hind foot on the shelf as the front paw reaches.
        if(pose==Pose.Swat&&!Double.IsNaN(aimX)&&!Double.IsNaN(aimY)){
          var desired=new[]{P((float)aimX,(float)aimY)};
          using(var inv=g.Transform){inv.Invert();inv.TransformPoints(desired);}
          double dx=desired[0].X-67,dy=desired[0].Y-61;
          double angle=Math.Max(-25,Math.Min(25,Math.Atan2(dy,Math.Max(6,Math.Abs(dx)))*180/Math.PI));
          if(dx<0)angle*=.45;
          double t=Math.Max(0,Math.Min(1,1-jump/.34));
          double e=t<.32?t/.32:t<.55?1:(1-t)/.45;e=e*e*(3-2*e);
          g.TranslateTransform(35,78);g.RotateTransform((float)(angle*e));g.TranslateTransform(-35,-78);
        }
        bool sleeping=pose==Pose.Sleep;
        float sway=sleeping?0:(float)Math.Sin(phase*.7)*4;
        using(var tail=new GraphicsPath()){
          tail.AddBezier(P(30,56),P(6,65+sway),P(9,31-sway),P(23,35-sway));
          using(var p=new Pen(Ink,9)){p.StartCap=LineCap.Round;p.EndCap=LineCap.Round;g.DrawPath(p,tail);}
          using(var p=new Pen(Orange,6.3f)){p.StartCap=LineCap.Round;p.EndCap=LineCap.Round;g.DrawPath(p,tail);}
        }
        if(sleeping){
          Oval(g,Orange,25,49,51,27);
          Oval(g,Cream,34,54,34,18,false);
          Oval(g,Orange,54,49,29,24);
          Poly(g,Orange,P(58,54),P(57,40),P(68,49));
          Poly(g,Orange,P(73,50),P(81,41),P(83,55));
          Stroke(g,Ink,1.9f,P(66,58),P(71,60),P(75,58));
          Oval(g,Pink,77,61,4,3,false);
          using(var f=new Font("Segoe UI",8,FontStyle.Bold))using(var b=new SolidBrush(Color.FromArgb(245,185,197)))
          {g.DrawString("z",f,b,80,21);g.DrawString("Z",f,b,86,9);}
        }else{
          float step=pose==Pose.Walk?(float)Math.Sin(phase)*5:0;
          Oval(g,Dark,32+step,66,13,12);
          Oval(g,Dark,57-step,66,13,12);
          Oval(g,Orange,23,41,50,33);
          Oval(g,Cream,48,51,21,23,false);
          Stroke(g,Dark,3.0f,P(35,45),P(38,52),P(38,55));
          Stroke(g,Dark,3.0f,P(44,43),P(46,49),P(46,54));
          Oval(g,Orange,28-step,65,14,14);
          Oval(g,Cream,29-step,73,13,7);
          Oval(g,Orange,60+step,64,13,14);
          Oval(g,Cream,60+step,72,13,7);
          Poly(g,Orange,P(54,34),P(52,15),P(66,26));
          Poly(g,Orange,P(76,26),P(88,15),P(89,36));
          Poly(g,Pink,P(55,21),P(57,31),P(63,28));
          Poly(g,Pink,P(84,21),P(78,29),P(86,31));
          Oval(g,Orange,51,25,40,32);
          Oval(g,Cream,66,42,23,12,false);
          Stroke(g,Dark,2.2f,P(65,28),P(68,33));
          Stroke(g,Dark,2.2f,P(73,27),P(74,32));
          Stroke(g,Dark,2.2f,P(80,28),P(79,33));
          Oval(g,Ink,62,36,6.9f,8.4f,false);
          Oval(g,Green,63.2f,37.2f,4.2f,5.7f,false);
          Oval(g,Color.White,63.8f,37.4f,1.5f,2,false);
          Oval(g,Ink,80,36,6,8,false);
          Oval(g,Green,81,37,3.8f,5.5f,false);
          Oval(g,Color.White,81.5f,37.2f,1.4f,1.8f,false);
          Oval(g,Pink,80,45,5.5f,4,false);
          Stroke(g,Ink,1.4f,P(82,49),P(80,51),P(77,50));
          Stroke(g,Ink,1.2f,P(58,48),P(51,46));
          Stroke(g,Ink,1.2f,P(58,51),P(50,52));
          if(pose==Pose.Swat){
            PointF shoulder=P(67,61),target=P(90,92);
            if(!Double.IsNaN(aimX)&&!Double.IsNaN(aimY)){
              var points=new[]{P((float)aimX,(float)aimY)};
              using(var inverse=g.Transform){inverse.Invert();inverse.TransformPoints(points);}
              target=points[0];
            }
            PointF tip=SwatAim.Tip(shoulder,target,jump);
            float vx=tip.X-shoulder.X,vy=tip.Y-shoulder.Y;
            float length=(float)Math.Max(1,Math.Sqrt(vx*vx+vy*vy)),nx=-vy/length,ny=vx/length;
            float bend=Math.Min(6,length*.16f);
            PointF c1=P(shoulder.X+vx*.30f+nx*bend,shoulder.Y+vy*.30f+ny*bend);
            PointF c2=P(shoulder.X+vx*.72f+nx*bend*.55f,shoulder.Y+vy*.72f+ny*bend*.55f);
            using(var arm=new GraphicsPath()){
              arm.AddBezier(shoulder,c1,c2,tip);
              using(var outline=new Pen(Ink,11)){outline.StartCap=LineCap.Round;outline.EndCap=LineCap.Round;g.DrawPath(outline,arm);}
              using(var fur=new Pen(Orange,7.3f)){fur.StartCap=LineCap.Round;fur.EndCap=LineCap.Round;g.DrawPath(fur,arm);}
            }
            Oval(g,Cream,tip.X-5.7f,tip.Y-5.1f,11.4f,10.2f);
            if(length>17){
              // Small motion marks around the actual moving paw, not a fixed target.
              Stroke(g,Color.FromArgb(200,255,218,160),1.5f,P(tip.X-vx/length*7+nx*8,tip.Y-vy/length*7+ny*8),P(tip.X+nx*9,tip.Y+ny*9));
              Stroke(g,Color.FromArgb(160,255,218,160),1.3f,P(tip.X-vx/length*9-nx*8,tip.Y-vy/length*9-ny*8),P(tip.X-nx*9,tip.Y-ny*9));
            }
          }
          if(pose==Pose.Pounce){
            Oval(g,Orange,76,58,14,12);Oval(g,Cream,83,59,12,10);
            Stroke(g,Color.FromArgb(255,221,115),2.5f,P(89,13),P(94,8));
            Stroke(g,Color.FromArgb(255,221,115),2.5f,P(91,28),P(98,27));
          }
        }
      }
      return image;
    }
  }
  static class Native
  {
    [StructLayout(LayoutKind.Sequential)]public struct Pt{public int X,Y;public Pt(int x,int y){X=x;Y=y;}}
    [StructLayout(LayoutKind.Sequential)]public struct Sz{public int X,Y;public Sz(int x,int y){X=x;Y=y;}}
    [StructLayout(LayoutKind.Sequential,Pack=1)]public struct Blend{public byte Op,Flags,Alpha,Format;}
    [DllImport("user32.dll")]public static extern bool GetCursorPos(out Pt p);
    [StructLayout(LayoutKind.Sequential)]public struct RawDevice{public ushort UsagePage,Usage;public uint Flags;public IntPtr Target;}
    [StructLayout(LayoutKind.Sequential)]public struct RawHeader{public uint Type,Size;public IntPtr Device,WParam;}
    [DllImport("user32.dll",SetLastError=true)]public static extern bool RegisterRawInputDevices(RawDevice[] devices,uint count,uint size);
    [DllImport("user32.dll",SetLastError=true)]public static extern uint GetRawInputData(IntPtr raw,uint command,IntPtr data,ref uint size,uint headerSize);
    [DllImport("user32.dll")]public static extern bool SetProcessDPIAware();
    [DllImport("user32.dll",CharSet=CharSet.Unicode,SetLastError=true)]public static extern IntPtr LoadCursorFromFile(string file);
    [DllImport("user32.dll",SetLastError=true)]public static extern bool SetSystemCursor(IntPtr cursor,uint id);
    [DllImport("user32.dll",SetLastError=true)]public static extern bool SystemParametersInfo(uint action,uint param,IntPtr data,uint flags);
    [DllImport("user32.dll")]public static extern bool DestroyCursor(IntPtr cursor);
    [DllImport("user32.dll")]public static extern bool DestroyIcon(IntPtr icon);
    [DllImport("user32.dll")]public static extern IntPtr GetDC(IntPtr h);
    [DllImport("user32.dll")]public static extern int ReleaseDC(IntPtr h,IntPtr dc);
    [DllImport("gdi32.dll")]public static extern IntPtr CreateCompatibleDC(IntPtr dc);
    [DllImport("gdi32.dll")]public static extern bool DeleteDC(IntPtr dc);
    [DllImport("gdi32.dll")]public static extern IntPtr SelectObject(IntPtr dc,IntPtr obj);
    [DllImport("gdi32.dll")]public static extern bool DeleteObject(IntPtr obj);
    [DllImport("user32.dll",SetLastError=true)]public static extern bool UpdateLayeredWindow(IntPtr hwnd,IntPtr dst,ref Pt pos,ref Sz size,IntPtr src,ref Pt origin,int key,ref Blend blend,int flags);
  }
  sealed class Overlay : Form
  {
    readonly Motion motion=new Motion(); readonly Stopwatch clock=Stopwatch.StartNew(); double lastFrame; readonly System.Windows.Forms.Timer timer=new System.Windows.Forms.Timer(); bool suspended=false,registered=false;
    public int PetSize=84; public bool TaskbarMode=true; public Action<string> Failed; public Action<string> PaletteChanged;
    protected override bool ShowWithoutActivation{get{return true;}}
    protected override CreateParams CreateParams
    {get{var cp=base.CreateParams;cp.ExStyle|=0x80000|0x20|0x80|0x08000000;return cp;}}
    public Overlay(){
      Text="Aion Pepo overlay";FormBorderStyle=FormBorderStyle.None;ShowInTaskbar=false;TopMost=true;
      Size=new Size(100,100);StartPosition=FormStartPosition.Manual;timer.Interval=16;timer.Tick+=Render;
    }
    bool RegisterMouse(){
      var d=new Native.RawDevice{UsagePage=1,Usage=2,Flags=0x100,Target=Handle};
      registered=Native.RegisterRawInputDevices(new[]{d},1,(uint)Marshal.SizeOf(typeof(Native.RawDevice)));
      if(!registered&&Failed!=null)Failed("No se pudo registrar el mouse: "+Marshal.GetLastWin32Error());
      return registered;
    }
    void UnregisterMouse(){
      if(!registered)return;
      var d=new Native.RawDevice{UsagePage=1,Usage=2,Flags=1,Target=IntPtr.Zero};
      Native.RegisterRawInputDevices(new[]{d},1,(uint)Marshal.SizeOf(typeof(Native.RawDevice)));
      registered=false;
    }
    protected override void OnShown(EventArgs e){base.OnShown(e);if(!registered&&RegisterMouse())timer.Start();}
    public void Pause(bool value){suspended=value;if(value){timer.Stop();UnregisterMouse();Hide();}else{Show();if(registered||RegisterMouse())timer.Start();}}
    protected override void OnFormClosed(FormClosedEventArgs e){timer.Stop();UnregisterMouse();timer.Dispose();base.OnFormClosed(e);}
    protected override void WndProc(ref Message m){
      if(m.Msg==0x84){m.Result=new IntPtr(-1);return;}
      if(m.Msg==0xFF&&!suspended&&registered){
        uint bytes=0,header=(uint)Marshal.SizeOf(typeof(Native.RawHeader));
        uint query=Native.GetRawInputData(m.LParam,0x10000003,IntPtr.Zero,ref bytes,header);
        if(query==0&&bytes>=header+8&&bytes<=1024){
          IntPtr data=Marshal.AllocHGlobal((int)bytes);
          try{
            uint read=Native.GetRawInputData(m.LParam,0x10000003,data,ref bytes,header);
            if(read>=header+8&&read!=uint.MaxValue&&Marshal.ReadInt32(data,0)==0){
              ushort flags=(ushort)Marshal.ReadInt16(data,(int)header+4);
              int clicks=((flags&1)!=0?1:0)+((flags&4)!=0?1:0);
              if(clicks>0){motion.Click(clicks);if(PaletteChanged!=null)PaletteChanged(Art.PaletteNames[motion.PaletteIndex]);}
            }
          }finally{Marshal.FreeHGlobal(data);}
        }
      }
      base.WndProc(ref m);
    }
    void Render(object sender,EventArgs args){
      if(suspended)return;
      try{
        Native.Pt mouse;if(!Native.GetCursorPos(out mouse))return;
        // Raw mouse button edges arrive independently; only position is polled here.
        double now=clock.Elapsed.TotalSeconds;double dt=lastFrame==0?.016:now-lastFrame;lastFrame=now;motion.Gap=PetSize*.47; Screen monitor=Screen.FromPoint(new Point(mouse.X,mouse.Y));
        double perch=TaskbarMode?TaskbarGeometry.Perch(monitor.Bounds,monitor.WorkingArea,mouse.Y,PetSize,motion.Perched):Double.NaN;
        motion.Tick(mouse.X,mouse.Y,dt,perch);
        int n=PetSize; Rectangle bounds=SystemInformation.VirtualScreen;
        int x=Math.Max(bounds.Left,Math.Min(bounds.Right-n,(int)motion.X-n/2));
        int y=Math.Max(bounds.Top,Math.Min(bounds.Bottom-n,(int)motion.Y-n/2));
        // Expand only the transparent render surface while swatting; the body retains its anchor.
        int pad=motion.Pose==Pose.Swat?n:0;
        int drawX=x-pad,drawY=y-pad,canvas=n+pad*2;
        using(var bmp=Art.Frame(motion.Pose,motion.Phase,motion.Right,motion.Pose==Pose.Swat?motion.Swat:motion.Jump,n,motion.PaletteIndex,motion.Tilt,pad,mouse.X-drawX,mouse.Y-drawY)){
          IntPtr screen=IntPtr.Zero, mem=IntPtr.Zero, hb=IntPtr.Zero, old=IntPtr.Zero;
          try{
            screen=Native.GetDC(IntPtr.Zero);mem=Native.CreateCompatibleDC(screen);hb=bmp.GetHbitmap(Color.FromArgb(0));old=Native.SelectObject(mem,hb);
            var dst=new Native.Pt(drawX,drawY);var origin=new Native.Pt(0,0);var sz=new Native.Sz(canvas,canvas);
            var blend=new Native.Blend{Op=0,Flags=0,Alpha=255,Format=1};
            if(!Native.UpdateLayeredWindow(Handle,screen,ref dst,ref sz,mem,ref origin,0,ref blend,2))throw new InvalidOperationException("UpdateLayeredWindow: "+Marshal.GetLastWin32Error());
          }finally{
            if(mem!=IntPtr.Zero&&old!=IntPtr.Zero)Native.SelectObject(mem,old);
            if(hb!=IntPtr.Zero)Native.DeleteObject(hb);if(mem!=IntPtr.Zero)Native.DeleteDC(mem);if(screen!=IntPtr.Zero)Native.ReleaseDC(IntPtr.Zero,screen);
          }
        }
      }catch(Exception ex){timer.Stop();UnregisterMouse();Hide();if(Failed!=null)Failed(ex.Message);}
    }
  }
  // The only global change is the temporary normal/link cursor image.
  // No registry edits; the original saved Windows scheme is reloaded on pause/close/crash.
  sealed class CursorLease : IDisposable
  {
    EventWaitHandle armed,ready; Process watcher;
    public bool Active{get;private set;} public int DotDiameter=7; int appliedDiameter=0;
    static string Token(string guid,string part){return @"Local\AionPepo-"+guid+"-"+part;}
    public static bool Restore(){return Native.SystemParametersInfo(0x57,0,IntPtr.Zero,0);}
    public static void WriteCursor(string path,int diameter=7)
    {
      const int n=32;const int pixels=n*n*4;const int mask=n*4;double radius=Math.Max(4,Math.Min(18,diameter))*.5;
      using(var f=File.Create(path))using(var b=new BinaryWriter(f)){
        b.Write((ushort)0);b.Write((ushort)2);b.Write((ushort)1);
        b.Write((byte)n);b.Write((byte)n);b.Write((byte)0);b.Write((byte)0);b.Write((ushort)16);b.Write((ushort)16);b.Write((uint)(40+pixels+mask));b.Write((uint)22);
        b.Write((uint)40);b.Write(n);b.Write(n*2);b.Write((ushort)1);b.Write((ushort)32);b.Write(0);b.Write(pixels);b.Write(0);b.Write(0);b.Write(0);b.Write(0);
        for(int y=n-1;y>=0;y--)for(int x=0;x<n;x++){
          double d=Math.Sqrt((x-16.0)*(x-16.0)+(y-16.0)*(y-16.0));int a=(int)(255*Math.Max(0,Math.Min(1,radius+.30-d)));
          if(d>radius-.85){b.Write((byte)225);b.Write((byte)242);b.Write((byte)255);}else{b.Write((byte)51);b.Write((byte)57);b.Write((byte)241);}b.Write((byte)a);
        }
        for(int y=n-1;y>=0;y--){uint bits=0;for(int x=0;x<n;x++){double d=Math.Sqrt((x-16.0)*(x-16.0)+(y-16.0)*(y-16.0));if(d>=radius+.30)bits|=1u<<(31-x);}b.Write((byte)(bits>>24));b.Write((byte)(bits>>16));b.Write((byte)(bits>>8));b.Write((byte)bits);}
      }
    }
    public static int Watch(string[] args){
      int id;long ticks;Guid token;
      if(args.Length!=4||!int.TryParse(args[1],out id)||!long.TryParse(args[2],out ticks)||!Guid.TryParse(args[3],out token))return 2;
      try{
        using(var p=Process.GetProcessById(id))
        using(var a=EventWaitHandle.OpenExisting(Token(token.ToString("N"),"armed")))
        using(var r=EventWaitHandle.OpenExisting(Token(token.ToString("N"),"ready"))){
          if(p.StartTime.ToUniversalTime().Ticks!=ticks||!String.Equals(p.MainModule.FileName,Application.ExecutablePath,StringComparison.OrdinalIgnoreCase))return 3;
          r.Set();p.WaitForExit();if(a.WaitOne(0))return Restore()?0:4;return 0;
        }
      }catch{return 5;}
    }
    bool StartWatch(){
      if(watcher!=null&&!watcher.HasExited)return true;
      string guid=Guid.NewGuid().ToString("N");
      armed=new EventWaitHandle(false,EventResetMode.ManualReset,Token(guid,"armed"));
      ready=new EventWaitHandle(false,EventResetMode.ManualReset,Token(guid,"ready"));
      using(var parent=Process.GetCurrentProcess()){
        watcher=Process.Start(new ProcessStartInfo(Application.ExecutablePath,"--watch "+parent.Id+" "+parent.StartTime.ToUniversalTime().Ticks+" "+guid){UseShellExecute=false,CreateNoWindow=true,WindowStyle=ProcessWindowStyle.Hidden});
      }
      return watcher!=null&&ready.WaitOne(2200)&&!watcher.HasExited;
    }
    public bool Enable(){
      int size=Math.Max(4,Math.Min(18,DotDiameter));
      if(Active&&appliedDiameter==size)return true;
      string path=Path.Combine(Path.GetTempPath(),"AionPepo-Cursor-"+Guid.NewGuid().ToString("N")+".cur");
      try{
        if(!StartWatch())return false;
        WriteCursor(path,size);
        armed.Set();
        foreach(uint id in new uint[]{32512,32649}){
          IntPtr h=Native.LoadCursorFromFile(path);
          if(h==IntPtr.Zero){Disable();return false;}
          if(!Native.SetSystemCursor(h,id)){Disable();return false;}
        }
        Active=true;appliedDiameter=size;return true;
      }catch{Disable();return false;}
      finally{try{if(File.Exists(path))File.Delete(path);}catch{}}
    }
    public void Disable(){if(armed!=null&&armed.WaitOne(0)){if(Restore())armed.Reset();}Active=false;}
    public void Dispose(){Disable();if(armed!=null)armed.Dispose();if(ready!=null)ready.Dispose();if(watcher!=null)watcher.Dispose();}
  }
  // Opt-in shortcut in the current user's Startup folder only.
  static class StartupPreference
  {
    public static string InstalledApp{get{return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"Programs","AionPepo","AionPepo.exe");}}
    public static string Link{get{return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Startup),"Aion Pepo.lnk");}}
    public static bool CanSet{get{return String.Equals(Application.ExecutablePath,InstalledApp,StringComparison.OrdinalIgnoreCase)&&File.Exists(InstalledApp);}}
    static dynamic Shortcut(string path){dynamic shell=Activator.CreateInstance(Type.GetTypeFromProgID("WScript.Shell",true));return shell.CreateShortcut(path);}
    static bool Owned(string path,string target){
      if(!File.Exists(path)||(File.GetAttributes(path)&FileAttributes.ReparsePoint)!=0)return false;
      dynamic l=Shortcut(path);return String.Equals((string)l.TargetPath,target,StringComparison.OrdinalIgnoreCase)&&String.Equals((string)l.Arguments,"--startup",StringComparison.Ordinal);
    }
    static void Create(string path,string target){
      if(File.Exists(path)&&!Owned(path,target))throw new InvalidOperationException("Ya existe otro acceso directo con ese nombre.");
      dynamic l=Shortcut(path);l.TargetPath=target;l.Arguments="--startup";l.WorkingDirectory=Path.GetDirectoryName(target);l.Description="Aion Pepo - Inicio de Windows";l.Save();
      if(!Owned(path,target))throw new InvalidOperationException("No se pudo verificar el acceso directo.");
    }
    public static bool Enabled(){return Owned(Link,InstalledApp);}
    public static void Set(bool on){
      if(!CanSet)throw new InvalidOperationException("Abri la version instalada desde Inicio.");
      if(on){string dir=Path.GetDirectoryName(Link);if(!Directory.Exists(dir)||(File.GetAttributes(dir)&FileAttributes.ReparsePoint)!=0)throw new InvalidOperationException("Carpeta Inicio no disponible.");Create(Link,InstalledApp);}
      else if(Owned(Link,InstalledApp))File.Delete(Link);
      if(Enabled()!=on)throw new InvalidOperationException("No se pudo confirmar el cambio.");
    }
    // Uses a disposable local test shortcut, never the Startup folder.
    public static bool SelfTest(string directory){
      string path=Path.Combine(directory,"PepoStartupTest-"+Guid.NewGuid().ToString("N")+".lnk");
      try{Create(path,Application.ExecutablePath);return Owned(path,Application.ExecutablePath);}
      finally{if(Owned(path,Application.ExecutablePath))File.Delete(path);}
    }
  }
  static class TrayArt
  {
    public static Icon Create(){
      using(var b=new Bitmap(32,32,PixelFormat.Format32bppPArgb)){
        using(var g=Graphics.FromImage(b)){
          g.Clear(Color.Transparent);g.SmoothingMode=SmoothingMode.AntiAlias;
          using(var dark=new Pen(Color.FromArgb(65,40,49),1.4f))
          using(var orange=new SolidBrush(Color.FromArgb(242,152,66)))
          using(var cream=new SolidBrush(Color.FromArgb(255,228,177)))
          using(var pink=new SolidBrush(Color.FromArgb(240,122,132)))
          using(var eye=new SolidBrush(Color.FromArgb(60,65,70))){
            Point[] ears={new Point(4,14),new Point(4,3),new Point(13,9),new Point(20,9),new Point(28,3),new Point(28,14)};
            g.FillPolygon(orange,ears);g.DrawPolygon(dark,ears);
            g.FillPolygon(pink,new[]{new Point(6,6),new Point(6,12),new Point(11,10)});
            g.FillPolygon(pink,new[]{new Point(26,6),new Point(26,12),new Point(21,10)});
            g.FillEllipse(orange,3,9,26,21);g.DrawEllipse(dark,3,9,26,21);
            g.FillEllipse(cream,9,19,14,9);
            g.FillEllipse(eye,9,15,4,5);g.FillEllipse(eye,19,15,4,5);
            g.FillEllipse(pink,14,21,4,3);
            using(var stripes=new Pen(Color.FromArgb(180,87,47),2)){g.DrawLine(stripes,13,10,14,14);g.DrawLine(stripes,19,10,18,14);}
          }
        }
        IntPtr handle=b.GetHicon();try{return (Icon)Icon.FromHandle(handle).Clone();}finally{Native.DestroyIcon(handle);}
      }
    }
  }
  // Local foreground classification only; nothing is recorded or sent.
  static class GameMode
  {
    [StructLayout(LayoutKind.Sequential)]struct Rect{public int Left,Top,Right,Bottom;}
    [DllImport("user32.dll")]static extern IntPtr GetForegroundWindow();
    [DllImport("user32.dll")]static extern uint GetWindowThreadProcessId(IntPtr hwnd,out uint pid);
    [DllImport("user32.dll")]static extern bool IsWindowVisible(IntPtr hwnd);
    [DllImport("user32.dll")]static extern bool GetWindowRect(IntPtr hwnd,out Rect rect);
    [DllImport("user32.dll",CharSet=CharSet.Unicode)]static extern int GetWindowText(IntPtr hwnd,System.Text.StringBuilder text,int count);
    static readonly int OwnPid=Process.GetCurrentProcess().Id;
    static string PreferencePath{get{return Path.Combine(AppDomain.CurrentDomain.BaseDirectory,".pepo-game-mode");}}
    public static bool LoadPreference(){
      try{if(File.Exists(PreferencePath)&&(File.GetAttributes(PreferencePath)&FileAttributes.ReparsePoint)==0)return File.ReadAllText(PreferencePath)!="off";}catch{}
      return true;
    }
    public static void SavePreference(bool enabled){
      if(File.Exists(PreferencePath)&&(File.GetAttributes(PreferencePath)&FileAttributes.ReparsePoint)!=0)throw new IOException("Preferencia es un enlace; no se modifica.");
      File.WriteAllText(PreferencePath,enabled?"on":"off");
    }
    public static bool KnownGame(string name,string title){
      name=(name??"").ToLowerInvariant();title=title??"";
      if(name.StartsWith("minecraft",StringComparison.Ordinal)||name=="robloxplayerbeta"||name=="wow"||name=="wowclassic"||name=="wowclassic_t"||name=="fortniteclient-win64-shipping"||name=="cs2"||name=="eldenring"||name=="gta5"||name=="valorant-win64-shipping")return true;
      return (name=="javaw"||name=="java"||name=="applicationframehost")&&title.IndexOf("minecraft",StringComparison.OrdinalIgnoreCase)>=0;
    }
    public static bool IsFullscreen(Rectangle window,Rectangle screen){
      const int tolerance=4;
      return window.Width>0&&window.Height>0&&window.Left<=screen.Left+tolerance&&window.Top<=screen.Top+tolerance&&window.Right>=screen.Right-tolerance&&window.Bottom>=screen.Bottom-tolerance;
    }
    public static bool ForegroundIsGame(){
      try{
        IntPtr hwnd=GetForegroundWindow();if(hwnd==IntPtr.Zero||!IsWindowVisible(hwnd))return false;
        uint pid;GetWindowThreadProcessId(hwnd,out pid);if(pid==0||pid==OwnPid)return false;
        string name="";try{using(var process=Process.GetProcessById((int)pid))name=process.ProcessName.ToLowerInvariant();}catch{}
        if(name=="explorer"||name=="startmenuexperiencehost"||name=="shellexperiencehost"||name=="searchhost"||name=="lockapp")return false;
        string title="";
        if(name=="javaw"||name=="java"||name=="applicationframehost"){var text=new System.Text.StringBuilder(256);GetWindowText(hwnd,text,text.Capacity);title=text.ToString();}
        if(KnownGame(name,title))return true;
        Rect rect;if(!GetWindowRect(hwnd,out rect))return false;
        return IsFullscreen(Rectangle.FromLTRB(rect.Left,rect.Top,rect.Right,rect.Bottom),Screen.FromHandle(hwnd).Bounds);
      }catch{return false;}
    }
  }

  sealed class ControlPanel : Form
  {
    Overlay overlay;bool paused=false,gamePaused=false,overlayRunning=false,overlayFailed=false,exitRequested=false,firstShown=false;readonly bool startupMode;
    Label status;Button toggle;CheckBox point,startup,taskbar,game;CursorLease cursor=new CursorLease();
    NotifyIcon tray;Icon trayImage;ContextMenuStrip trayMenu;ToolStripMenuItem pauseMenu,pointMenu,startMenu,barMenu,gameMenu;
    System.Windows.Forms.Timer commands;EventWaitHandle showSignal,quitSignal;
    public ControlPanel(bool startupMode){
      this.startupMode=startupMode;
      Text="Aion Pepo / 0.4.2";Size=new Size(350,400);MinimumSize=Size;MaximizeBox=false;FormBorderStyle=FormBorderStyle.FixedDialog;
      var title=new Label{Text="PEPO  /  MASCOTA DE ESCRITORIO",Font=new Font("Segoe UI",11,FontStyle.Bold),Left=16,Top=12,Width=310,Height=26};
      status=new Label{Text="Modo local - sin red, sin teclado",Left=16,Top=44,Width=310,Height=32};
      var sizeText=new Label{Text="Tamaño",Left=16,Top=83,Width=80};
      var slider=new TrackBar{Minimum=48,Maximum=145,Value=84,TickFrequency=15,Left=90,Top=76,Width=225};
      var dotLabel=new Label{Text="Punto rojo",Left=16,Top=125,Width=82};
      var dotSlider=new TrackBar{Minimum=4,Maximum=18,Value=7,TickFrequency=2,Left=90,Top=118,Width=225};
      point=new CheckBox{Text="Punto rojo (cursor temporal)",Checked=true,Left=16,Top=168,Width=305,Height=25};
      startup=new CheckBox{Text="Iniciar con Windows",Left=16,Top=195,Width=305,Height=26,Enabled=StartupPreference.CanSet};
      try{startup.Checked=StartupPreference.Enabled();}catch{startup.Enabled=false;}
      taskbar=new CheckBox{Text="Jugar sobre barra de tareas",Checked=true,Left=16,Top=222,Width=305,Height=26};
      game=new CheckBox{Text="Pausar en juegos / pantalla completa",Checked=GameMode.LoadPreference(),Left=16,Top=250,Width=310,Height=26}; toggle=new Button{Text="Pausar",Left=16,Top=293,Width=100,Height=34};
      var hide=new Button{Text="Ocultar",Left=125,Top=293,Width=100,Height=34};
      var quit=new Button{Text="Salir",Left=234,Top=293,Width=87,Height=34};
      Controls.AddRange(new Control[]{title,status,sizeText,slider,dotLabel,dotSlider,point,startup,taskbar,game,toggle,hide,quit});
      trayImage=TrayArt.Create();Icon=trayImage;trayMenu=new ContextMenuStrip();
      trayMenu.Items.Add("Abrir panel",null,delegate{ShowPanel();});
      pauseMenu=new ToolStripMenuItem("Pausar",null,delegate{TogglePause();});
      trayMenu.Items.Add(pauseMenu);
      pointMenu=new ToolStripMenuItem("Punto rojo",null,delegate{point.Checked=!point.Checked;}){Checked=true};
      startMenu=new ToolStripMenuItem("Iniciar con Windows",null,delegate{startup.Checked=!startup.Checked;ApplyStartup();}){Checked=startup.Checked,Enabled=startup.Enabled};
      barMenu=new ToolStripMenuItem("Jugar sobre barra",null,delegate{taskbar.Checked=!taskbar.Checked;}){Checked=true};
      gameMenu=new ToolStripMenuItem("Pausar en juegos",null,delegate{game.Checked=!game.Checked;}){Checked=game.Checked}; trayMenu.Items.Add(pointMenu);trayMenu.Items.Add(startMenu);trayMenu.Items.Add(barMenu);trayMenu.Items.Add(gameMenu);
      trayMenu.Items.Add(new ToolStripSeparator());
      trayMenu.Items.Add("Salir de Pepo",null,delegate{ExitPepo();});
      tray=new NotifyIcon{Icon=trayImage,Text="Aion Pepo",ContextMenuStrip=trayMenu,Visible=true};
      tray.DoubleClick+=delegate{ShowPanel();};
      overlay=new Overlay();
      overlay.Failed=delegate(string msg){overlayRunning=false;overlayFailed=true;cursor.Disable();status.Text=msg;toggle.Enabled=false;pauseMenu.Enabled=false;tray.Text="Aion Pepo - error";};
      overlay.PaletteChanged=delegate(string name){status.Text="Pelaje: "+name+" | sin red, sin teclado";};
      slider.ValueChanged+=delegate{overlay.PetSize=slider.Value;};
      dotSlider.ValueChanged+=delegate{cursor.DotDiameter=dotSlider.Value;if(point.Checked&&!paused&&!gamePaused&&!cursor.Enable())point.Checked=false;};
      taskbar.CheckedChanged+=delegate{overlay.TaskbarMode=taskbar.Checked;barMenu.Checked=taskbar.Checked;}; game.CheckedChanged+=delegate{gameMenu.Checked=game.Checked;try{GameMode.SavePreference(game.Checked);}catch{}RefreshGameMode(true);};
      point.CheckedChanged+=delegate{pointMenu.Checked=point.Checked;if(!point.Checked||paused||gamePaused)cursor.Disable();else if(!cursor.Enable()){point.Checked=false;status.Text="Punto no disponible; cursor original conservado.";}};
      startup.Click+=delegate{ApplyStartup();};
      toggle.Click+=delegate{TogglePause();};
      hide.Click+=delegate{HidePanel();};
      quit.Click+=delegate{ExitPepo();};
      showSignal=new EventWaitHandle(false,EventResetMode.AutoReset,@"Local\AionPepo-v032-Show");
      quitSignal=new EventWaitHandle(false,EventResetMode.AutoReset,@"Local\AionPepo-v032-Quit");
      commands=new System.Windows.Forms.Timer{Interval=250};
      commands.Tick+=delegate{if(quitSignal.WaitOne(0)){ExitPepo();return;}if(showSignal.WaitOne(0))ShowPanel();if(firstShown)RefreshGameMode(false);};commands.Start();
    }
    void ApplyStartup(){
      try{StartupPreference.Set(startup.Checked);status.Text=startup.Checked?"Pepo se iniciara con Windows.":"Inicio automatico desactivado.";}
      catch(Exception ex){try{startup.Checked=StartupPreference.Enabled();}catch{}status.Text=ex.Message;}
      startMenu.Checked=startup.Checked;
    }
    void RefreshGameMode(bool force){
      bool detected=game.Checked&&GameMode.ForegroundIsGame();
      if(force||detected!=gamePaused){gamePaused=detected;ApplyPauseState();}
    }
    void TogglePause(){paused=!paused;RefreshGameMode(true);}
    void ApplyPauseState(){
      bool effective=paused||gamePaused||overlayFailed;
      if(effective){
        if(overlayRunning){overlay.Pause(true);overlayRunning=false;}
        cursor.Disable();
      }else{
        if(!overlayRunning){overlayRunning=true;overlay.Pause(false);}
        if(point.Checked&&!cursor.Enable())point.Checked=false;
      }
      toggle.Text=paused?"Reanudar":"Pausar";pauseMenu.Text=toggle.Text;
      status.Text=overlayFailed?"Error de mascota; cursor original.":paused?"Pausado manualmente":gamePaused?"Juego/pantalla completa: pausado":"Modo local - sin red, sin teclado";
      tray.Text=paused?"Aion Pepo - pausado":gamePaused?"Aion Pepo - pausa en juego":"Aion Pepo";
    }
    void HidePanel(){if(!exitRequested)Hide();}
    void ShowPanel(){if(exitRequested)return;Show();WindowState=FormWindowState.Normal;Activate();}
    void ExitPepo(){if(exitRequested)return;exitRequested=true;Close();}
    protected override void OnResize(EventArgs e){base.OnResize(e);if(firstShown&&WindowState==FormWindowState.Minimized)HidePanel();}
    protected override void OnShown(EventArgs e){
      base.OnShown(e);if(firstShown)return;firstShown=true;RefreshGameMode(true);

      if(startupMode)BeginInvoke(new Action(HidePanel));
    }
    protected override void OnFormClosing(FormClosingEventArgs e){
      if(!exitRequested&&e.CloseReason==CloseReason.UserClosing){e.Cancel=true;HidePanel();return;}
      exitRequested=true;base.OnFormClosing(e);
    }
    protected override void OnFormClosed(FormClosedEventArgs e){
      commands.Stop();commands.Dispose();showSignal.Dispose();quitSignal.Dispose();
      cursor.Dispose();overlay.Close();overlay.Dispose();tray.Visible=false;tray.Dispose();trayMenu.Dispose();trayImage.Dispose();base.OnFormClosed(e);
    }
  }
  static class Program
  {
    [STAThread]static int Main(string[] args){
      if(args.Length>0&&args[0]=="--watch")return CursorLease.Watch(args);
      if(args.Length==1&&args[0]=="--restore-cursor")return CursorLease.Restore()?0:6;
      if(args.Length==1&&args[0]=="--quit"){try{using(var signal=EventWaitHandle.OpenExisting(@"Local\AionPepo-v032-Quit"))signal.Set();return 0;}catch{return 23;}}
      if(args.Length==2&&args[0]=="--self-test"){
        try{
          Motion m=new Motion();m.Tick(300,300,.033);m.Tick(600,300,.033);if(m.Pose!=Pose.Walk)return 11;
          m.Click(1);m.Tick(600,300,.033);if(m.Pose!=Pose.Pounce||m.PaletteIndex!=1)return 12;
          for(int i=0;i<450;i++)m.Tick(600,300,.033);if(m.Pose!=Pose.Sleep||m.PaletteIndex!=1)return 13;
          for(int i=0;i<Art.PaletteCount-1;i++)m.Click(1);
          if(m.PaletteIndex!=0)return 14;
          m.Click(2);if(m.PaletteIndex!=2)return 15;
          double before=m.Y; m.Tick(600,50,.033);if(m.Y>=before||Math.Abs(m.Tilt)<.1)return 16;
          m.Tick(150,50,.033);if(m.Right)return 17;
          for(int i=0;i<450;i++)m.Tick(150,50,.033);if(Math.Abs(Math.Sqrt((150-m.X)*(150-m.X)+(50-m.Y)*(50-m.Y))-m.Gap)>2)return 18;
          string cur=Path.Combine(Path.GetDirectoryName(Path.GetFullPath(args[1])),"red-dot.cur");CursorLease.WriteCursor(cur);IntPtr h=Native.LoadCursorFromFile(cur);if(h==IntPtr.Zero)return 19;Native.DestroyCursor(h);using(var icon=TrayArt.Create())using(var f=File.Create(Path.Combine(Path.GetDirectoryName(Path.GetFullPath(args[1])),"pepo.ico")))icon.Save(f);if(!StartupPreference.SelfTest(Path.GetDirectoryName(Path.GetFullPath(args[1]))))return 22;
          double shelf=TaskbarGeometry.Perch(new Rectangle(0,0,1920,1080),new Rectangle(0,0,1920,1040),1052,84,false);if(Double.IsNaN(shelf)||Math.Abs(shelf-1019)>0.01)return 24;
          if(!Double.IsNaN(TaskbarGeometry.Perch(new Rectangle(0,0,1920,1080),new Rectangle(0,0,1920,1040),500,84,false)))return 25;
          m.Tick(500,1060,.033,shelf);for(int i=0;i<180;i++)m.Tick(500,1060,.033,shelf);if(!m.Perched||Math.Abs(m.Y-shelf)>.05)return 26;
          int palette=m.PaletteIndex;m.Click(1);m.Tick(500,1060,.033,shelf);if(m.Pose!=Pose.Swat||m.PaletteIndex!=(palette+1)%Art.PaletteCount)return 27;
          m.Tick(500,500,.033);if(m.Perched||m.Y>=shelf)return 28;
          if(!GameMode.KnownGame("javaw","Minecraft 1.21.4")||!GameMode.KnownGame("Minecraft.Windows","")||!GameMode.KnownGame("applicationframehost","Minecraft")||GameMode.KnownGame("javaw","IDE")||!GameMode.IsFullscreen(new Rectangle(0,0,1920,1080),new Rectangle(0,0,1920,1080))||GameMode.IsFullscreen(new Rectangle(0,0,1920,1040),new Rectangle(0,0,1920,1080)))return 32; PointF shoulder=new PointF(67,61),aim=new PointF(92,80);
          var exact=SwatAim.Tip(shoulder,aim,.17);if(Math.Abs(exact.X-aim.X)>.01||Math.Abs(exact.Y-aim.Y)>.01)return 30;
          var far=SwatAim.Tip(shoulder,new PointF(180,180),.17);if(Math.Sqrt((far.X-67)*(far.X-67)+(far.Y-61)*(far.Y-61))>36.01)return 31;
          using(var board=new Bitmap(840,280))using(var g2=Graphics.FromImage(board)){
            g2.Clear(Color.FromArgb(32,35,44));
            for(int i=0;i<3;i++){
              int ax=i==0?190:i==1?170:86,ay=i==0?181:i==1?112:181;
              using(var bar=new SolidBrush(Color.FromArgb(55,58,68)))g2.FillRectangle(bar,i*280,174,280,106);
              using(var im=Art.Frame(Pose.Swat,1.5,i!=2,.17,145,i+1,0,64,ax,ay))g2.DrawImage(im,i*280,0);
              using(var pb=new SolidBrush(Color.FromArgb(241,57,51)))g2.FillEllipse(pb,i*280+ax-3,ay-3,7,7);
            }
            board.Save(Path.Combine(Path.GetDirectoryName(Path.GetFullPath(args[1])),"preview-zarpazo.png"),ImageFormat.Png);
          }
          string small=Path.Combine(Path.GetDirectoryName(Path.GetFullPath(args[1])),"red-dot-small-test.cur");CursorLease.WriteCursor(small,4);IntPtr sh=Native.LoadCursorFromFile(small);if(sh==IntPtr.Zero)return 29;Native.DestroyCursor(sh);File.Delete(small);
          using(var preview=new Bitmap(440,180))using(var pg=Graphics.FromImage(preview))using(var cat=Art.Frame(Pose.Swat,1.3,true,.17,145,1,0))using(var bar=new SolidBrush(Color.FromArgb(48,50,60)))using(var dot=new SolidBrush(Color.FromArgb(241,57,51))){pg.Clear(Color.FromArgb(30,32,40));pg.FillRectangle(bar,0,130,440,50);pg.DrawImage(cat,140,21);pg.FillEllipse(dot,263,145,7,7);preview.Save(Path.Combine(Path.GetDirectoryName(Path.GetFullPath(args[1])),"preview-taskbar.png"),ImageFormat.Png);}
          using(var sheet=new Bitmap(800,440))using(var g=Graphics.FromImage(sheet)){
            g.Clear(Color.FromArgb(35,38,50));
            var poses=new[]{Pose.Idle,Pose.Walk,Pose.Pounce,Pose.Sleep,Pose.Idle,Pose.Walk,Pose.Pounce,Pose.Sleep};
            for(int i=0;i<Art.PaletteCount;i++)using(var im=Art.Frame(poses[i],1.2,i%2==0,.21,175,i,(i%3-1)*21)){
              int x=i%4*200,y=i/4*220;
              g.DrawImage(im,x+12,y+4);
              using(var f=new Font("Segoe UI",13,FontStyle.Bold))using(var b=new SolidBrush(Color.FromArgb(240,224,212)))g.DrawString(Art.PaletteNames[i],f,b,x+52,y+184);
            }
            sheet.Save(args[1],ImageFormat.Png);
          }
          return 0;
        }catch{return 20;}
      }
      bool startupMode=args.Length==1&&args[0]=="--startup";if(args.Length!=0&&!startupMode)return 2;
      bool created;using(var instance=new Mutex(true,@"Local\AionPepo-V03",out created)){if(!created){if(!startupMode)try{using(var signal=EventWaitHandle.OpenExisting(@"Local\AionPepo-v032-Show"))signal.Set();}catch{}return 21;}Native.SetProcessDPIAware();Application.EnableVisualStyles();Application.SetCompatibleTextRenderingDefault(false);Application.Run(new ControlPanel(startupMode));return 0;}
    }
  }
}