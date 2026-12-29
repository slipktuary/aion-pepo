using System;
using System.IO;
using System.Drawing;
using System.Diagnostics;
using System.Windows.Forms;
namespace AionPepo {
static class Tests {
 static void Check(bool ok,string name){if(!ok)throw new Exception(name);}
 public static int Smoke(string path){
 Native.SetProcessDPIAware();
 using(var log=new StreamWriter(Path.Combine(path,"smoke.txt")))
 using(var overlay=new Overlay())
 using(var timer=new System.Windows.Forms.Timer()){
   log.AutoFlush=true;
   var proc=Process.GetCurrentProcess();
   var cpu=proc.TotalProcessorTime;
   var clock=Stopwatch.StartNew();
   int stage=0,frames=0;
   bool ok=Preview.NativeCheck(log);cpu=proc.TotalProcessorTime;clock.Restart();
   overlay.Failed=delegate(string msg){ok=false;log.WriteLine(msg);};
   timer.Interval=2200;
   timer.Tick+=delegate{
     var now=proc.TotalProcessorTime;
     log.WriteLine("stage {0} size {1} frames {2} CPU ms {3:F1} elapsed ms {4}",stage,overlay.PetSize,overlay.Frames-frames,(now-cpu).TotalMilliseconds,clock.ElapsedMilliseconds);
     ok&=stage==4?overlay.Frames==frames:overlay.Frames>frames;
     frames=overlay.Frames;cpu=now;clock.Restart();
     switch(++stage){
      case 1:overlay.PetSize=48;break;
      case 2:overlay.PetSize=145;break;
      case 3:break;
      case 4:overlay.Pause(true);break;
      case 5:overlay.PetSize=84;overlay.Pause(false);overlay.brain.Play=true;break;
      default:timer.Stop();overlay.Close();break;
     }
   };
   timer.Start();Application.Run(overlay);log.WriteLine(ok?"PASS close":"FAIL");return ok?0:1;
 }}
 public static int Run(string path){
 using(var log=new StreamWriter(Path.Combine(path,"tests.txt"))){
 try{
 var brain=new Brain();Point e=Point.Empty;
 Rectangle r=new Rectangle(-1600,50,800,600);
 Check(StartupPreference.IsolatedTest(),"Windows startup shortcut");
 log.WriteLine("PASS isolated .lnk: installed off, portable on, reread, second copy off, previous preview recognized, foreign shortcut protected");
 TextTests.Check(log,path);ContactTests.Run(log,path);Preview.Coats(path);
 Check(GameMode.KnownGame("cs2","")&&GameMode.IsFullscreen(r,r)&&!GameMode.IsFullscreen(new Rectangle(1,2,3,4),r),"game");
 Check(GameMode.ShouldPause(3,"unknown","",Rectangle.Empty,r,false),"exclusive D3D");
 Check(GameMode.ShouldPause(0,"game-win64-shipping","",Rectangle.Empty,r,false),"windowed game");
 Check(GameMode.ShouldPause(0,"javaw","Minecraft 1.21",Rectangle.Empty,r,false),"Minecraft");
 Check(!GameMode.ShouldPause(0,"editor","",r,r,true),"maximized caption");
 Check(GameMode.ShouldPause(0,"unknown","",r,r,false),"fullscreen");
 Check(!GameMode.ShouldPause(0,"editor","",new Rectangle(-1400,180,478,390),r,false),"normal window");
 log.WriteLine("PASS drag ride resize release game fullscreen D3D maximized app. Screens: "+Screen.AllScreens.Length);
 var latch=new TextCursorLatch();var m=new Motion();
 for(int j=0;j<600;j++){
 Check(latch.Update(j%120==0?CursorKind.Text:j%3==0?CursorKind.Other:CursorKind.Hidden,50,80,.016),"latch");
 if(j%10==0)m.Click(1);
 m.Tick(50,80,.016,Mode.Text,0,e);
 }
 Check(m.TextClock>9.59&&m.Jump==0&&m.Entry.Ready,"text");
 log.WriteLine("PASS text 9.6s");
 m=new Motion();
 for(int j=0;j<120;j++)m.Tick(600,300,1.0/60,Mode.Follow,0,e);
 for(int j=0;j<120;j++)m.Tick(600-j*.5,300,1.0/60,Mode.Follow,0,e);
 for(int j=0;j<150;j++)m.Tick(540,300,1.0/60,Mode.Follow,0,e);
 Check(Motion.Len(540-m.X,300-m.Y)>55,"recover gap");
 for(int j=0;j<140;j++)m.Tick(1000-j*4,1060,1.0/60,Mode.Shelf,1019,e);
 Check(Math.Cos(m.Angle)<-.95,"left shelf");
 for(int j=0;j<140;j++)m.Tick(444+j*4,1060,1.0/60,Mode.Shelf,1019,e);
 Check(Math.Cos(m.Angle)>.95,"right shelf");
 log.WriteLine("PASS pointer crossing, recovery and shelf direction (both ways)");
 int original=m.PaletteIndex;
 m.FixedCoat=true;m.Click(1);Check(m.PaletteIndex==original,"coat lock");
 m.FixedCoat=false;m.Click(1);Check(m.PaletteIndex!=original,"coat cycle");
 Sequence.Verify(log);
 foreach(int fps in new[]{30,60,144})foreach(int n in new[]{48,84,145}){
 m=new Motion();m.Size=n;
 double peak=0;
 for(int j=0;j<fps*6;j++){
 double x=m.X,y=m.Y,a=m.Angle;
 m.Tick(j<fps?850:-900,j<fps?600:250,1.0/fps,Mode.Follow,0,e);
 if(j>0)peak=Math.Max(peak,Motion.Len(x-m.X,y-m.Y)*fps);
 Check(Math.Abs(m.Angle-a)<=11.001/fps,"turn");
 }
 double err=Math.Abs(Motion.Len(-900-m.X,250-m.Y)-(.56*n+13));
 log.WriteLine("{0} fps {1}px error {2:F2}px peak {3:F1}px/s final {4:F3}px/s",fps,n,err,peak,m.Speed);
 Check(err<4&&peak<2150&&m.Speed<.01,"stability");
 }
 using(var sheet=new Bitmap(640,320))using(var g=Graphics.FromImage(sheet)){
 g.Clear(Color.FromArgb(35,37,49));
 for(int j=0;j<8;j++){
 m=new Motion();m.Turntable(j*Math.PI/4);m.PaletteIndex=j;
 using(var im=Art.Draw(m,150,5,brain))g.DrawImageUnscaled(im,j%4*160,j/4*160);
 }
 sheet.Save(Path.Combine(path,"vistas.png"),System.Drawing.Imaging.ImageFormat.Png);
 }
 foreach(int n in new[]{48,84,145}){
 var p=Process.GetCurrentProcess();var cpu=p.TotalProcessorTime;
 for(int j=0;j<900;j++){
 m.Size=n;m.Tick(500*Math.Cos(j*.02),300*Math.Sin(j*.03),.016,Mode.Follow,0,e);
 using(var im=Art.Draw(m,n,n/4,brain)){}
 }
 log.WriteLine("CPU {0}px {1:F3} ms/frame (simulation + raster)",n,(p.TotalProcessorTime-cpu).TotalMilliseconds/900);
 }
 return 0;
 }catch(Exception ex){log.WriteLine(ex);return 1;}
 }}
}
}
