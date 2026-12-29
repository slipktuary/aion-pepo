using System;
using System.Drawing;
using System.Runtime.InteropServices;
namespace AionPepo {
enum Edge { None, Top, Right, Bottom, Left }
struct Grip {
    public Edge Side;
    public Point Anchor;
    public int Id;
    public bool Valid {get{return Side!=Edge.None;}}
    public bool Horizontal {get{return Side==Edge.Top||Side==Edge.Bottom;}}
    public int NX {get{return Side==Edge.Right?1:Side==Edge.Left?-1:0;}}
    public int NY {get{return Side==Edge.Bottom?1:Side==Edge.Top?-1:0;}}
    public double Heading {get{return Math.Atan2(NY,NX);}}
    public double Offset {get{return Side==Edge.Top?45:Side==Edge.Bottom?34:49;}}
    public PointF Paw(int sign,int size){
        double span=(Side==Edge.Top?22:Side==Edge.Bottom?12:10)*size/120.0;
        return new PointF(Anchor.X+(Horizontal?(float)(span*sign):0),Anchor.Y+(Horizontal?0:(float)(span*sign)));
    }
}
// Read-only sampling. Keep one HWND and one tangent coordinate until release.
// No messages are sent to the window under the cursor.
sealed class Context {
    [StructLayout(LayoutKind.Sequential)] struct Box {public int l,t,r,b;}
    [StructLayout(LayoutKind.Sequential)] struct Gui {
        public int cbSize, flags;
        public IntPtr active,focus,capture,menu,move,caret;
        public Box unused;
    }
    [DllImport("user32.dll")] static extern IntPtr GetForegroundWindow();
    [DllImport("user32.dll")] static extern bool GetGUIThreadInfo(uint id,ref Gui info);
    [DllImport("user32.dll")] static extern bool GetWindowRect(IntPtr h,out Box b);
    [DllImport("dwmapi.dll")] static extern int DwmGetWindowAttribute(IntPtr h,int key,out Box b,int size);
    [DllImport("user32.dll")] static extern bool IsWindowVisible(IntPtr h);
    [DllImport("user32.dll")] static extern bool IsIconic(IntPtr h);
    [DllImport("user32.dll")] static extern short GetAsyncKeyState(int key);
    IntPtr handle;
    Point start;
    Rectangle prev;
    bool held,drag,fromEnd,confirmed;
    Mode kind;
    Edge side;
    int distance,serial;
    public PointF? Pet;
    public Grip Current {get;private set;}
    public void Reset(){
        held=drag=confirmed=false;handle=IntPtr.Zero;side=Edge.None;kind=Mode.Follow;
        prev=Rectangle.Empty;Current=new Grip();
    }
    public static Rectangle Frame(IntPtr h){
        if(h==IntPtr.Zero||!IsWindowVisible(h)||IsIconic(h))return Rectangle.Empty;
        Box b;
        if(DwmGetWindowAttribute(h,9,out b,16)!=0||b.r<=b.l||b.b<=b.t){
            if(!GetWindowRect(h,out b))return Rectangle.Empty;
        }
        return Rectangle.FromLTRB(b.l,b.t,b.r,b.b);
    }
    public Mode Read(Point p,int size,Rectangle screen,bool resizeCursor){
        if(GetAsyncKeyState(1)>=0){Reset();return Mode.Follow;}
        Gui gui=new Gui{cbSize=Marshal.SizeOf(typeof(Gui))};
        bool moving=GetGUIThreadInfo(0,ref gui)&&(gui.flags&2)!=0&&gui.move!=IntPtr.Zero;
        if(moving&&handle!=gui.move){Reset();handle=gui.move;}
        if(handle==IntPtr.Zero)handle=GetForegroundWindow();
        return Observe(p,true,Frame(handle),size,screen,moving,resizeCursor);
    }
    static Edge Nearest(Point p,Rectangle r){
        int a=Math.Abs(p.X-r.Left),b=Math.Abs(p.X-r.Right),c=Math.Abs(p.Y-r.Top),d=Math.Abs(p.Y-r.Bottom);
        return Math.Min(a,b)<Math.Min(c,d)?(a<b?Edge.Left:Edge.Right):(c<d?Edge.Top:Edge.Bottom);
    }
    static Edge Changed(Rectangle r,Rectangle before,Point p){
        int l=Math.Abs(r.Left-before.Left),rt=Math.Abs(r.Right-before.Right);
        int t=Math.Abs(r.Top-before.Top),b=Math.Abs(r.Bottom-before.Bottom);
        bool w=r.Width!=before.Width,h=r.Height!=before.Height;
        if(w&&h){
            // The visible part of the longer edge usually leaves more room at a corner.
            w=r.Height>r.Width;h=!w;
        }
        if(w)return l>rt?Edge.Left:Edge.Right;
        if(h)return t>b?Edge.Top:Edge.Bottom;
        return Nearest(p,r);
    }
    static int Clamp(int x,int a,int b){return b<a?(a+b)/2:Math.Max(a,Math.Min(b,x));}
    void Bind(Edge which,Point p,Rectangle r,Rectangle screen,int size){
        side=which;serial++;
        bool horizontal=which==Edge.Top||which==Edge.Bottom;
        int lo=horizontal?r.Left:r.Top,hi=horizontal?r.Right:r.Bottom;
        int min=Math.Max(lo,horizontal?screen.Left:screen.Top);
        int max=Math.Min(hi,horizontal?screen.Right:screen.Bottom);
        int along=horizontal?p.X:p.Y;
        int margin=(int)Math.Ceiling(.43*size);
        int spacing=(int)Math.Ceiling(.82*size+18);
        int direction=along-min>max-along?-1:1;
        if(Pet.HasValue){
            float at=horizontal?Pet.Value.X:Pet.Value.Y;
            int prefer=at<along?-1:1;
            int free=prefer<0?along-min:max-along;
            if(free>=size*.70+16+margin)direction=prefer;
        }
        int target=Clamp(along+spacing*direction,min+margin,max-margin);
        fromEnd=along>(hi+lo)/2;
        distance=fromEnd?hi-target:target-lo;
    }
    public Mode Observe(Point p,bool down,Rectangle r,int size,Rectangle screen,bool moving,bool resize){
        if(!down){Reset();return Mode.Follow;}
        if(!held){start=p;held=true;prev=r;kind=Mode.Drag;}
        bool valid=r.Width>0&&r.Height>0;
        bool changed=valid&&prev.Width>0&&prev.Height>0&&r!=prev;
        bool resized=changed&&r.Size!=prev.Size;
        bool near=valid&&p.X>=r.Left-18&&p.X<=r.Right+18&&p.Y>=r.Top-18&&p.Y<=r.Bottom+18
              &&Math.Min(Math.Min(Math.Abs(p.X-r.Left),Math.Abs(p.X-r.Right)),Math.Min(Math.Abs(p.Y-r.Top),Math.Abs(p.Y-r.Bottom)))<=18;
        drag|=moving||changed||(resize&&near)||Math.Abs(start.X-p.X)+Math.Abs(start.Y-p.Y)>6;
        if(!valid){side=Edge.None;kind=Mode.Drag;Current=new Grip();}
        else if(resized&&!confirmed){
            Edge actual=Changed(r,prev,p);
            kind=Mode.Push;confirmed=true;
            if(actual!=side)Bind(actual,p,r,screen,size);
        }else if(side==Edge.None&&drag){
            if(near&&resize){kind=Mode.Push;Bind(Nearest(p,r),p,r,screen,size);}
            else if(changed||moving){kind=Mode.Ride;Bind(Edge.Top,p,r,screen,size);}
        }
        prev=r;
        if(side!=Edge.None){
            bool hor=side==Edge.Top||side==Edge.Bottom;
            int lo=hor?r.Left:r.Top,hi=hor?r.Right:r.Bottom;
            int span=(int)Math.Ceiling(size*.24);
            int coord=Clamp(fromEnd?hi-distance:lo+distance,lo+span,hi-span);
            Point contact=hor?new Point(coord,side==Edge.Top?r.Top:r.Bottom):new Point(side==Edge.Left?r.Left:r.Right,coord);
            Current=new Grip{Anchor=contact,Side=side,Id=serial};
        }
        return drag?kind:Mode.Follow;
    }
}
}
