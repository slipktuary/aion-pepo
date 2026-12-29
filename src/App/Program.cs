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
  enum CursorKind { Hidden, Text, Other, Resize }
  sealed class TextCursorLatch
  {
    bool active; double anchorX,anchorY,otherTime;
    public bool Update(CursorKind kind,double x,double y,double dt){
      dt=Math.Max(0,Math.Min(.10,dt));
      if(kind==CursorKind.Text){active=true;anchorX=x;anchorY=y;otherTime=0;return true;}
      if(!active)return false;
      // Windows and editors hide or briefly replace the I-beam during typing.
      // No keyboard input is necessary: keep the same animation until the
      // visible pointer has actually moved to a non-text surface.
      if(kind==CursorKind.Hidden){otherTime=0;return true;}
      double dx=x-anchorX,dy=y-anchorY;
      if(dx*dx+dy*dy<=4){otherTime=0;return true;}
      otherTime+=dt;
      if(otherTime>=.09){active=false;otherTime=0;}
      return active;
    }
    public void Reset(){active=false;otherTime=0;}
  }
  static class TextGeometry
  {
    public const int Clearance=8;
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
  static partial class Art
  {
    static Color Ink=Color.FromArgb(55,39,52),Pink=Color.FromArgb(240,122,132);
    public static readonly string[] PaletteNames={"Pepo","Lavanda","Laguna","Menta","Frutilla","Noche","Sol","Perla","Crema"};
    static readonly int[,] Palettes={
      {0xf29842,0xb4572f,0xffe4b1,0x72dd9b},
      {0xa98bf5,0x634ab5,0xe7dbff,0xb4f8be},
      {0x57aae7,0x2a63ad,0xcaf1ff,0xffd580},
      {0x61caa4,0x248171,0xd5fae1,0xffe8a2},
      {0xee779b,0xac376c,0xffdae6,0x91ecd3},
      {0x696f99,0x3a3f62,0xcdd7eb,0xffdb79},
      {0xfbcb5a,0xc38020,0xfff2c0,0x7ce5c1},
      {0xe0e1eb,0x999ebb,0xfffaf4,0x74b8f7},
      {0xffe4c4,0xd09c7d,0xfff2dc,0x78c8a0}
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
  }
  static class Native
  {
    [StructLayout(LayoutKind.Sequential)]public struct Pt{public int X,Y;public Pt(int x,int y){X=x;Y=y;}}
    [StructLayout(LayoutKind.Sequential)]public struct Sz{public int X,Y;public Sz(int x,int y){X=x;Y=y;}}
    [StructLayout(LayoutKind.Sequential,Pack=1)]public struct Blend{public byte Op,Flags,Alpha,Format;}
    [DllImport("user32.dll")]public static extern bool GetCursorPos(out Pt p);
    [StructLayout(LayoutKind.Sequential)]public struct CursorInfo{public int Size,Flags;public IntPtr Handle;public Pt Position;}
    [DllImport("user32.dll")]public static extern bool GetCursorInfo(ref CursorInfo info);
    [DllImport("user32.dll",EntryPoint="LoadCursorW")]public static extern IntPtr LoadCursor(IntPtr module,IntPtr resource);
    public static CursorKind ReadCursor(){
      var info=new CursorInfo{Size=Marshal.SizeOf(typeof(CursorInfo))};
      if(!GetCursorInfo(ref info)||(info.Flags&1)==0||info.Handle==IntPtr.Zero)return CursorKind.Hidden;
      if(MatchesText(info.Handle,LoadCursor(IntPtr.Zero,new IntPtr(32513))))return CursorKind.Text;
      for(int id=32642;id<=32645;id++)
        if(info.Handle==LoadCursor(IntPtr.Zero,new IntPtr(id)))return CursorKind.Resize;
      return CursorKind.Other;
    }
    public static bool MatchesText(IntPtr current,IntPtr text){return current!=IntPtr.Zero&&current==text;}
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
    public readonly Brain brain=new Brain(); readonly Context context=new Context(); readonly Motion motion=new Motion(); readonly TextCursorLatch textLatch=new TextCursorLatch(); readonly Stopwatch clock=Stopwatch.StartNew(); double lastFrame; readonly System.Windows.Forms.Timer timer=new System.Windows.Forms.Timer(); bool suspended=false,registered=false;
    public void SetCoat(int index){
      motion.FixedCoat=index>=0;
      if(index>=0)motion.PaletteIndex=index;
      if(PaletteChanged!=null)PaletteChanged(Art.PaletteNames[motion.PaletteIndex]);
    }
    public int Frames; public int PetSize=84; public bool TaskbarMode=true; public Action<string> Failed; public Action<string> PaletteChanged;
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
    public void Pause(bool value){suspended=value;if(value){brain.Carry=false;textLatch.Reset();context.Reset();lastFrame=0;timer.Stop();UnregisterMouse();Hide();}else{Show();if(registered||RegisterMouse())timer.Start();}}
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
              if(clicks>0){brain.Carry=false;motion.Click(clicks);if(PaletteChanged!=null)PaletteChanged(Art.PaletteNames[motion.PaletteIndex]);}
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
        double now=clock.Elapsed.TotalSeconds;double dt=lastFrame==0?.016:now-lastFrame;lastFrame=now;motion.Size=PetSize;dt=Math.Max(.001,Math.Min(.1,dt)); Screen monitor=Screen.FromPoint(new Point(mouse.X,mouse.Y));
        CursorKind shape=Native.ReadCursor();
        Point pointer=new Point(mouse.X,mouse.Y);
        context.Pet=new PointF((float)motion.X,(float)motion.Y);
        Mode gesture=context.Read(pointer,PetSize,monitor.Bounds,shape==CursorKind.Resize);
        if(Motion.IsHolding(gesture)||shape==CursorKind.Resize)textLatch.Reset();
        bool textMode=!Motion.IsHolding(gesture)&&textLatch.Update(shape,mouse.X,mouse.Y,dt);
        double perch=TaskbarMode&&!textMode?TaskbarGeometry.Perch(monitor.Bounds,monitor.WorkingArea,mouse.Y,PetSize,motion.State==Mode.Shelf):Double.NaN;

        double mx=mouse.X,my=mouse.Y;
        Mode mode=brain.Choose(textMode,gesture,perch,monitor.WorkingArea,motion,dt,ref mx,ref my);

        motion.Area=textMode||mode==Mode.Yarn||mode==Mode.Search?monitor.WorkingArea:monitor.Bounds;
        motion.Advance(mx,my,dt,mode,perch,context.Current);
        int period=!motion.Rig.Active&&motion.Idle>2.7&&motion.Reach<=0?(motion.Rig.Sleep>.95?65:40):15;
        if(timer.Interval!=period)timer.Interval=period;
        int n=PetSize; Rectangle bounds=SystemInformation.VirtualScreen;
        int x=Math.Max(bounds.Left,Math.Min(bounds.Right-n,(int)motion.X-n/2));
        int y=Math.Max(bounds.Top,Math.Min(bounds.Bottom-n,(int)motion.Y-n/2));
        if(motion.Anchor.Target.Valid||textMode||mode==Mode.Shelf){
          x=(int)Math.Round(motion.X-n*.5);y=(int)Math.Round(motion.Y-n*.5);
        }
        int pad=textMode?0:n/8;
        Rectangle region=Art.PlayBounds(motion,brain,n,pad);
        int drawX=x-pad+region.X,drawY=y-pad+region.Y;
        using(var bmp=Art.Surface(motion,n,pad,brain,region)){

          IntPtr screen=IntPtr.Zero, mem=IntPtr.Zero, hb=IntPtr.Zero, old=IntPtr.Zero;
          try{
            screen=Native.GetDC(IntPtr.Zero);mem=Native.CreateCompatibleDC(screen);hb=bmp.GetHbitmap(Color.FromArgb(0));old=Native.SelectObject(mem,hb);
            var dst=new Native.Pt(drawX,drawY);var origin=new Native.Pt(0,0);var sz=new Native.Sz(bmp.Width,bmp.Height);

            var blend=new Native.Blend{Op=0,Flags=0,Alpha=255,Format=1};
            if(!Native.UpdateLayeredWindow(Handle,screen,ref dst,ref sz,mem,ref origin,0,ref blend,2))throw new InvalidOperationException("UpdateLayeredWindow: "+Marshal.GetLastWin32Error());
            Frames++;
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

    [DllImport("user32.dll")]static extern IntPtr GetForegroundWindow();
    [DllImport("user32.dll")]static extern uint GetWindowThreadProcessId(IntPtr hwnd,out uint pid);
    [DllImport("user32.dll")]static extern bool IsWindowVisible(IntPtr hwnd);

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
    static readonly string[] Games={
        "robloxplayerbeta","windows10universal","wow","wowclassic","wowclassic_t","cs2","csgo","eldenring","gta5","gta5_enhanced",
        "rdr2","dota2","league of legends","valorant","overwatch","destiny2","rocketleague","r5apex","r5apex_dx12",
        "rainbowsix","rainbowsix_vulkan","helldivers2","cyberpunk2077","witcher3","bg3","bg3_dx11","terraria",
        "stardew valley","hollow_knight","silksong","rimworldwin64","factorio","eurotrucks2","rustclient","among us",
        "genshinimpact","starrail","zenlesszonezero","pathofexile","pathofexile_x64","pathofexile2","diablo iv",
        "arma3_x64","warframe.x64","theforest","valheim","darksoulsiii","sekiro","forzahorizon5","fc25","fc26","ts4_x64"
    };
    public static bool KnownGame(string name,string title){
      name=(name??"").ToLowerInvariant();title=title??"";
      if(Array.IndexOf(Games,name)>=0||name=="minecraft"||name=="minecraft.windows"||
         name.EndsWith("-win64-shipping",StringComparison.Ordinal))return true;
      return (name=="javaw"||name=="java"||name=="applicationframehost")&&title.IndexOf("minecraft",StringComparison.OrdinalIgnoreCase)>=0;
    }
    [DllImport("shell32.dll")]static extern int SHQueryUserNotificationState(out int state);
    [DllImport("user32.dll")]static extern bool IsZoomed(IntPtr h);
    [DllImport("user32.dll",EntryPoint="GetWindowLongW")]static extern int Style(IntPtr h,int property);
    public static bool ShouldPause(int shell,string process,string title,Rectangle visible,Rectangle screen,bool maximizedCaption){
      if(shell==3||KnownGame(process,title))return true;
      if(maximizedCaption||screen.Width<=0||screen.Height<=0)return false;
      return IsFullscreen(visible,screen);
    }
    public static bool IsFullscreen(Rectangle window,Rectangle screen){
      const int tolerance=4;
      return window.Width>0&&window.Height>0&&window.Left<=screen.Left+tolerance&&window.Top<=screen.Top+tolerance&&window.Right>=screen.Right-tolerance&&window.Bottom>=screen.Bottom-tolerance;
    }
    public static bool ForegroundIsGame(){
      try{
        int shell;
        if(SHQueryUserNotificationState(out shell)==0&&shell==3)return true;
        IntPtr hwnd=GetForegroundWindow();if(hwnd==IntPtr.Zero||!IsWindowVisible(hwnd))return false;
        uint pid;GetWindowThreadProcessId(hwnd,out pid);if(pid==0||pid==OwnPid)return false;
        string name="";try{using(var process=Process.GetProcessById((int)pid))name=process.ProcessName.ToLowerInvariant();}catch{}
        if(name=="explorer"||name=="startmenuexperiencehost"||name=="shellexperiencehost"||name=="searchhost"||name=="lockapp")return false;
        string title="";
        if(name=="javaw"||name=="java"||name=="applicationframehost"){var text=new System.Text.StringBuilder(256);GetWindowText(hwnd,text,text.Capacity);title=text.ToString();}
        bool ordinary=IsZoomed(hwnd)&&(Style(hwnd,-16)&0x00C00000)==0x00C00000;
        return ShouldPause(0,name,title,Context.Frame(hwnd),Screen.FromHandle(hwnd).Bounds,ordinary);
      }catch{return false;}
    }
  }

  sealed class ControlPanel : Form
  {
    Overlay overlay;bool paused=false,gamePaused=false,overlayRunning=false,overlayFailed=false,exitRequested=false,firstShown=false;readonly bool startupMode;
    CheckBox playBox; ComboBox coatBox;
    ToolStripMenuItem yarn,coats;
    string coatName="Crema";
    string ActiveStatus(){return coatName+(playBox.Checked?"  ·  Ovillo activado":"  ·  Modo local");}
    Label status;Button toggle;CheckBox point,startup,taskbar,game;CursorLease cursor=new CursorLease();
    NotifyIcon tray;Icon trayImage;ContextMenuStrip trayMenu;ToolStripMenuItem pauseMenu,pointMenu,startMenu,barMenu,gameMenu;
    System.Windows.Forms.Timer commands;EventWaitHandle showSignal,quitSignal;
    readonly StartupPreference login;
    StartTarget displayedStart;
    ComboBox startChoice;Label startHint;bool syncingStart;
    public ControlPanel(bool startupMode,StartupPreference preference=null){
      login=preference??new StartupPreference();
      this.startupMode=startupMode;
      Text="Aion Pepo / 0.5.0";MaximizeBox=false;FormBorderStyle=FormBorderStyle.FixedDialog;
      AutoScaleDimensions=new SizeF(96,96);AutoScaleMode=AutoScaleMode.Dpi;
      ClientSize=new Size(414,531);BackColor=Color.FromArgb(250,249,247);
      ForeColor=Color.FromArgb(46,40,55);Font=new Font("Segoe UI",9.5f);
      var title=new Label{Text="Pepo Chibi",Font=new Font("Segoe UI",15,FontStyle.Bold),Left=21,Top=13,Width=260,Height=34};
      status=new Label{Left=23,Top=48,Width=291,Height=33,ForeColor=Color.FromArgb(90,82,104)};
      var badge=new PictureBox{Left=324,Top=1,Width=82,Height=80,SizeMode=PictureBoxSizeMode.Zoom};
      var mascot=new Motion(3);
      for(int j=0;j<110;j++)mascot.Tick(640,360,1.0/60,Mode.Follow,0,Point.Empty);
      badge.Image=Art.Draw(mascot,108,0,new Brain());
      badge.Disposed+=delegate{if(badge.Image!=null)badge.Image.Dispose();};
      playBox=new CheckBox{Text="  Modo juego   ·   Perseguir el ovillo",Left=22,Top=85,Width=370,Height=44,
        Font=new Font("Segoe UI",10,FontStyle.Bold),Padding=new Padding(11,0,0,0),BackColor=Color.FromArgb(249,228,208)};
      var coatText=new Label{Text="Pelaje",Left=23,Top=148,Width=78,Height=25};
      coatBox=new ComboBox{DropDownStyle=ComboBoxStyle.DropDownList,Left=119,Top=144,Width=271};
      coatBox.Items.Add("Cambiar con cada clic");coatBox.Items.AddRange(Art.PaletteNames);coatBox.SelectedIndex=0;
      var sizeText=new Label{Text="Tamaño",Left=23,Top=192,Width=90,Height=26};
      var slider=new TrackBar{Minimum=48,Maximum=145,Value=84,TickFrequency=15,Left=114,Top=183,Width=280};
      var dotLabel=new Label{Text="Punto rojo",Left=23,Top=239,Width=90,Height=26};
      var dotSlider=new TrackBar{Minimum=4,Maximum=18,Value=7,TickFrequency=2,Left=114,Top=230,Width=280};
      point=new CheckBox{Text="Usar punto rojo como cursor temporal",Checked=false,Left=23,Top=279,Width=370,Height=28};
      taskbar=new CheckBox{Text="Jugar sobre la barra de tareas",Checked=true,Left=23,Top=313,Width=370,Height=28};
      game=new CheckBox{Text="Pausa automática en juegos y pantalla completa",Checked=GameMode.LoadPreference(),Left=23,Top=347,Width=370,Height=28};
      startup=new CheckBox{Text="Iniciar con Windows",Left=23,Top=382,Width=185,Height=28};
      startChoice=new ComboBox{Left=211,Top=382,Width=179,DropDownStyle=ComboBoxStyle.DropDownList,AccessibleName="Versión para el inicio de sesión"};
      if(!login.IsInstalled)startChoice.Items.Add("Esta copia portable");
      if(login.IsInstalled||login.InstalledAvailable)startChoice.Items.Add("Versión instalada");
      startChoice.SelectedIndex=0;
      startHint=new Label{Left=23,Top=415,Width=368,Height=43,ForeColor=Color.FromArgb(90,82,104),Font=new Font("Segoe UI",8.7f)};
      toggle=new Button{Text="Pausar",Left=22,Top=467,Width=115,Height=39};
      var hide=new Button{Text="Ocultar",Left=149,Top=467,Width=115,Height=39};
      var quit=new Button{Text="Salir",Left=276,Top=467,Width=115,Height=39};
      Controls.AddRange(new Control[]{title,status,badge,playBox,coatText,coatBox,sizeText,slider,dotLabel,dotSlider,point,startup,startChoice,startHint,taskbar,game,toggle,hide,quit});
      trayImage=TrayArt.Create();Icon=trayImage;trayMenu=new ContextMenuStrip();
      trayMenu.Items.Add("Abrir panel",null,delegate{ShowPanel();});
      pauseMenu=new ToolStripMenuItem("Pausar",null,delegate{TogglePause();});
      trayMenu.Items.Add(pauseMenu);
      pointMenu=new ToolStripMenuItem("Punto rojo",null,delegate{point.Checked=!point.Checked;}){Checked=false};
      startMenu=new ToolStripMenuItem("Iniciar con Windows",null,delegate{startup.Checked=!startup.Checked;});
      barMenu=new ToolStripMenuItem("Jugar sobre barra",null,delegate{taskbar.Checked=!taskbar.Checked;}){Checked=true};
      gameMenu=new ToolStripMenuItem("Pausa automática en juegos",null,delegate{game.Checked=!game.Checked;}){Checked=game.Checked}; trayMenu.Items.Add(pointMenu);trayMenu.Items.Add(startMenu);trayMenu.Items.Add(barMenu);trayMenu.Items.Add(gameMenu);
      trayMenu.Items.Add(new ToolStripSeparator());
      trayMenu.Items.Add("Salir de Pepo",null,delegate{ExitPepo();});
      tray=new NotifyIcon{Icon=trayImage,Text="Aion Pepo",ContextMenuStrip=trayMenu,Visible=true};
      tray.DoubleClick+=delegate{ShowPanel();};
      overlay=new Overlay();
      yarn=new ToolStripMenuItem("Modo juego · Ovillo");
      yarn.Click+=delegate{playBox.Checked=!playBox.Checked;};
      playBox.CheckedChanged+=delegate{
        yarn.Checked=playBox.Checked;overlay.brain.Play=playBox.Checked;
        playBox.BackColor=playBox.Checked?Color.FromArgb(197,237,217):Color.FromArgb(249,228,208);
        if(!paused&&!gamePaused&&!overlayFailed)status.Text=ActiveStatus();
      };
      trayMenu.Items.Insert(1,yarn);
      var carry=new ToolStripMenuItem("Levantar (clic para soltar)");
      carry.Click+=delegate{overlay.brain.Carry=!overlay.brain.Carry;};
      trayMenu.Items.Insert(2,carry);
      coats=new ToolStripMenuItem("Pelaje");
      for(int i=-1;i<Art.PaletteCount;i++){
        int index=i;
        var choice=new ToolStripMenuItem(i<0?"Cambiar con cada clic":Art.PaletteNames[i]);
        choice.Checked=i<0;
        choice.Click+=delegate{coatBox.SelectedIndex=index+1;};
        coats.DropDownItems.Add(choice);
      }
      trayMenu.Items.Insert(3,coats);
      coatBox.SelectedIndexChanged+=delegate{
        for(int i=0;i<coats.DropDownItems.Count;i++)((ToolStripMenuItem)coats.DropDownItems[i]).Checked=i==coatBox.SelectedIndex;
        overlay.SetCoat(coatBox.SelectedIndex-1);
      };
      trayMenu.Opening+=delegate{RefreshStartup();carry.Text=overlay.brain.Carry?"Soltar a Pepo":"Levantar (clic para soltar)";};
      overlay.Failed=delegate(string msg){overlayRunning=false;overlayFailed=true;cursor.Disable();status.Text=msg;toggle.Enabled=false;pauseMenu.Enabled=false;tray.Text="Aion Pepo - error";};
      overlay.PaletteChanged=delegate(string name){
        coatName=name;
        if(!paused&&!gamePaused&&!overlayFailed)status.Text=ActiveStatus();
        if(Visible){
          mascot.PaletteIndex=Array.IndexOf(Art.PaletteNames,name);
          var old=badge.Image;badge.Image=Art.Draw(mascot,108,0,new Brain());old.Dispose();
        }
      };
      slider.ValueChanged+=delegate{overlay.PetSize=slider.Value;};
      dotSlider.ValueChanged+=delegate{cursor.DotDiameter=dotSlider.Value;if(point.Checked&&!paused&&!gamePaused&&!cursor.Enable())point.Checked=false;};
      taskbar.CheckedChanged+=delegate{overlay.TaskbarMode=taskbar.Checked;barMenu.Checked=taskbar.Checked;}; game.CheckedChanged+=delegate{gameMenu.Checked=game.Checked;try{GameMode.SavePreference(game.Checked);}catch{}RefreshGameMode(true);};
      point.CheckedChanged+=delegate{pointMenu.Checked=point.Checked;if(!point.Checked||paused||gamePaused)cursor.Disable();else if(!cursor.Enable()){point.Checked=false;status.Text="Punto no disponible; cursor original conservado.";}};
      startup.CheckedChanged+=delegate{ApplyStartup();};
      startChoice.SelectedIndexChanged+=delegate{if(!syncingStart)startMenu.Text="Iniciar con Windows · "+startChoice.Text;};
      Activated+=delegate{RefreshStartup();};
      RefreshStartup();
      toggle.Click+=delegate{TogglePause();};
      hide.Click+=delegate{HidePanel();};
      quit.Click+=delegate{ExitPepo();};
      showSignal=new EventWaitHandle(false,EventResetMode.AutoReset,@"Local\AionPepo-v05e-Show");
      quitSignal=new EventWaitHandle(false,EventResetMode.AutoReset,@"Local\AionPepo-v05e-Quit");
      commands=new System.Windows.Forms.Timer{Interval=180};
      commands.Tick+=delegate{if(quitSignal.WaitOne(0)){ExitPepo();return;}if(showSignal.WaitOne(0))ShowPanel();if(firstShown)RefreshGameMode(false);};commands.Start();
    }
    public bool VerifyPanel(){
      bool loginOK=CheckLoginControls();
      bool pause=game.Checked;
      bool ok=loginOK&&playBox.Visible&&game.Visible&&ClientRectangle.Contains(playBox.Bounds)&&ClientRectangle.Contains(game.Bounds)
         &&ClientRectangle.Contains(toggle.Bounds)&&!playBox.Bounds.IntersectsWith(coatBox.Bounds);
      playBox.Checked=true;
      ok &= overlay.brain.Play&&yarn.Checked&&game.Checked==pause;
      yarn.PerformClick();ok &= !playBox.Checked&&!overlay.brain.Play&&game.Checked==pause;
      coatBox.SelectedIndex=9;ok &= ((ToolStripMenuItem)coats.DropDownItems[9]).Checked;
      coats.DropDownItems[0].PerformClick();ok &= coatBox.SelectedIndex==0;
      ObserveGame(true,true,10,true);
      ok &= gamePaused&&!overlayRunning&&!overlay.Visible&&!cursor.Active;
      ObserveGame(true,false,10.3,false);ok &= gamePaused&&!overlayRunning;
      ObserveGame(true,false,10.8,false);ok &= !gamePaused&&overlayRunning&&overlay.Visible;
      paused=true;ObserveGame(true,true,12,true);ObserveGame(true,false,13,false);
      ok &= paused&&!gamePaused&&!overlayRunning&&!overlay.Visible;
      ExitPepo();return ok;
    }
    void RefreshStartup(){
      syncingStart=true;
      try{
        displayedStart=login.Read();
        bool active=displayedStart!=StartTarget.None;
        startup.Checked=startMenu.Checked=active;
        if(displayedStart==StartTarget.Installed){
          if(!startChoice.Items.Contains("Versión instalada"))startChoice.Items.Add("Versión instalada");
          startChoice.SelectedItem="Versión instalada";
        }
        if(displayedStart==StartTarget.Portable)startChoice.SelectedIndex=0;
        if(displayedStart==StartTarget.OtherPortable){
          if(startChoice.Items.Count==0||!startChoice.Items.Contains("Otra copia portable"))
            startChoice.Items.Add("Otra copia portable");
          startChoice.SelectedItem="Otra copia portable";
        }else startChoice.Items.Remove("Otra copia portable");
        if(!active){
          if(!login.IsInstalled&&!login.InstalledAvailable)startChoice.Items.Remove("Versión instalada");
          if(startChoice.SelectedIndex<0)startChoice.SelectedIndex=0;
        }
        startChoice.Enabled=!active&&startChoice.Items.Count>1;
        startChoice.Visible=startChoice.Items.Count>1;
        startHint.Text=startChoice.Items.Count>1
          ?(active?"Destildá para desactivar el inicio o cambiar de versión.":"Elegí la versión y tildá para iniciar con tu sesión.")
          :(active?"Pepo se abrirá en la bandeja al iniciar sesión.":"Pepo no se abrirá al iniciar sesión.");
        startMenu.Text="Iniciar con Windows · "+startChoice.Text;
        startup.Enabled=startMenu.Enabled=true;
      }catch(Exception ex){
        startup.Enabled=startMenu.Enabled=startChoice.Enabled=false;
        startHint.Text=ex.Message;
      }finally{syncingStart=false;}
    }
    void ApplyStartup(){
      if(syncingStart)return;
      bool on=startup.Checked;
      var next=on?(login.IsInstalled||startChoice.SelectedIndex==1?StartTarget.Installed:StartTarget.Portable):StartTarget.None;
      string error=null;
      try{login.Set(displayedStart,next);}
      catch(Exception ex){error=ex.Message;}
      RefreshStartup();
      if(error!=null){
        if(!Visible)ShowPanel();
        startHint.Text=error;
      }else startHint.Text=on?"Inicio activado · "+startChoice.Text:"Inicio desactivado. Pepo no se abrirá al iniciar sesión.";
    }
    bool CheckLoginControls(){
      if(!startup.Enabled||!startup.Checked||!startMenu.Checked||startChoice.SelectedIndex!=(login.IsInstalled?0:1))return false;
      startup.Checked=false;
      if(startMenu.Checked||login.Read()!=StartTarget.None||startChoice.Enabled==login.IsInstalled)return false;
      var wanted=login.IsInstalled?StartTarget.Installed:StartTarget.Portable;
      startChoice.SelectedIndex=0;
      startup.Checked=true;
      if(!startMenu.Checked||login.Read()!=wanted)return false;
      startMenu.PerformClick();
      if(startup.Checked||login.Read()!=StartTarget.None)return false;
      startMenu.PerformClick();
      if(!startup.Checked||login.Read()!=wanted)return false;
      startup.Checked=false;
      return login.Read()==StartTarget.None&&!startMenu.Checked&&ClientRectangle.Contains(startHint.Bounds)&&
        !startHint.Bounds.IntersectsWith(toggle.Bounds)&&!startChoice.Bounds.IntersectsWith(startup.Bounds);
    }
    readonly Stopwatch pauseClock=Stopwatch.StartNew();
    double resumeAt;
    void RefreshGameMode(bool force){
      ObserveGame(game.Checked,game.Checked&&GameMode.ForegroundIsGame(),pauseClock.Elapsed.TotalSeconds,force);
    }
    void ObserveGame(bool enabled,bool detected,double now,bool force){
      if(detected)resumeAt=now+.65;
      if(!enabled)resumeAt=0;
      bool active=enabled&&(detected||now<resumeAt);
      if(force||active!=gamePaused){gamePaused=active;ApplyPauseState();}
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
      status.Text=overlayFailed?"Error de mascota; cursor original.":paused?"Pausado manualmente":gamePaused?"Juego/pantalla completa: pausado":ActiveStatus();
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
      if(args.Length==1&&args[0]=="--quit"){try{using(var signal=EventWaitHandle.OpenExisting(@"Local\AionPepo-v05e-Quit"))signal.Set();return 0;}catch{return 23;}}
      if(args.Length==1&&args[0]=="--check-panel"){
        Native.SetProcessDPIAware();Application.EnableVisualStyles();
        return StartupPreference.IsolatedTest(delegate(StartupPreference temp){
          using(var panel=new ControlPanel(false,temp)){
            panel.Show();Application.DoEvents();return panel.VerifyPanel();
          }
        })?0:1;
      }
      if(args.Length==2&&args[0]=="--smoke")return Tests.Smoke(args[1]);
      if(args.Length==2&&args[0]=="--strip")return Sequence.Strip(args[1]);
      if(args.Length==2&&args[0]=="--demo")return TextDemo.Demo(args[1]);
      if(args.Length==2&&args[0]=="--windows-demo")return Preview.Demo(args[1]);
      if(args.Length==2&&args[0]=="--test")return Tests.Run(args[1]);
      bool startupMode=args.Length==1&&args[0]=="--startup";if(args.Length!=0&&!startupMode)return 2;
      bool created;using(var instance=new Mutex(true,@"Local\AionPepo-V05e",out created)){if(!created){if(!startupMode)try{using(var signal=EventWaitHandle.OpenExisting(@"Local\AionPepo-v05e-Show"))signal.Set();}catch{}return 21;}Native.SetProcessDPIAware();Application.EnableVisualStyles();Application.SetCompatibleTextRenderingDefault(false);Application.Run(new ControlPanel(startupMode));return 0;}
    }
  }
}
