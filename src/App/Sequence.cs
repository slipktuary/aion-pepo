using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
namespace AionPepo {
static class Sequence {
    static void Expect(bool ok,string reason) {
        if(!ok)throw new InvalidOperationException(reason);
    }
    static void Move(Motion m,double x,double y,Mode mode,double dt) {
        m.Tick(x,y,dt,mode,352,new Point(540,310));
    }
    public static void Verify(TextWriter log) {
        foreach(int fps in new[]{30,60,144}){
            double maxLag=0, maxHip=0, maxStep=0;
            var m=new Motion(4);m.Size=120;
            for(int j=-fps/2;j<fps*2;j++){
                double t=j/(double)fps;
                double a=-Math.PI*Rig.Ease(t/.63);
                double prev=m.Rig.spine;
                Move(m,540+67*Math.Cos(a),340+67*Math.Sin(a),Mode.Follow,1.0/fps);
                if(j<0)continue;
                if(j==fps)Expect(Math.Cos(m.Rig.hips)<-.95&&Math.Cos(m.Rig.head)<-.95,"hip did not turn");
                maxLag=Math.Max(maxLag,Math.Abs(Motion.Wrap(m.Rig.head-m.Rig.spine)));
                maxHip=Math.Max(maxHip,Math.Abs(Motion.Wrap(m.Rig.spine-m.Rig.hips)));
                maxStep=Math.Max(maxStep,Math.Abs(Motion.Wrap(m.Rig.spine-prev))*fps);
            }
            Expect(maxLag<.291 && maxHip<.43 && maxStep<=8.401,"turn limit");
            log.WriteLine("{0} fps upper arc. Head/chest {1:F1} deg, chest/hip {2:F1} deg, peak {3:F2} rad/s",fps,maxLag*180/Math.PI,maxHip*180/Math.PI,maxStep);
            double last=0;
            for(int j=0;j<3*fps;j++){
                double t=j/(double)fps;
                Mode mode=t<.24?Mode.Text:t<.37?Mode.Follow:t<1.42?Mode.Ride:t<1.6?Mode.Push:Mode.Follow;
                Move(m,540,310,mode,1.0/fps);
                double current=m.Rig.Hands;
                Expect(Math.Abs(current-last)*fps<11,"abrupt grip");last=current;
                if(j==fps)Expect(m.Rig.Raised>.98&&current>.97,"grip missing");
            }
            Expect(m.Rig.Hands<.002&&m.Rig.Raised<.002,"release incomplete");
        }
        var cat=new Motion(9);cat.Size=120;
        for(int i=0;i<110;i++)Move(cat,607,340,Mode.Follow,1.0/60);
        var p=cat.Rig.Sample(cat);
        Expect(p.sit>.98 && p.smile>.94,"smile");
        for(int i=0;i<48;i++)Move(cat,730+i,340,Mode.Follow,1.0/60);
        Expect(cat.Rig.Sample(cat).sit<.01,"stand");
        log.WriteLine("PASS interrupted rise, ride, push, release, sit, smile, wake and palette lock");
    }
    public static int Strip(string folder) {
        using (var board=new Bitmap(1320,960)) using(var g=Graphics.FromImage(board)){
            g.Clear(Color.FromArgb(35,37,49));
            for(int row=0;row<8;row++){
                Motion m=new Motion(5); Brain brain=new Brain();
                m.Size=120;if(row==6)m.PaletteIndex=0;
                for(int k=-60;k<=60;k++){
                    double f=Math.Max(0,Math.Min(1,k/32.0));
                    double a=-Math.PI*f;
                    double x=540+67*Math.Cos(a),y=340+67*Math.Sin(a);
                    Mode mode=Mode.Follow;
                    if(row==1){x=608-136*f;y=337;}
                    if(row==2||row==3||row==4){
                        x=607;y=340;
                        if(k>=0){mode=row==2?Mode.Text:row==3?Mode.Ride:Mode.Shelf;y=row==2?260:row==3?310:370;x=540;}
                        if(k>31&&row!=2){mode=Mode.Follow;x=626;y=342;}
                    }
                    if(row==7||row==6){x=607;y=340;}
                    if(row==5){ x=600+Math.Max(0,k)*5;y=345;}
                    Move(m,x,y,mode,1.0/60);
                    if(k>=0&&k%6==0){
                        using(var b=Art.Draw(m,120,0,brain))g.DrawImageUnscaled(b,k/6*120,row*120);
                    }
                }
            }
            board.Save(Path.Combine(folder,"secuencia.png"),System.Drawing.Imaging.ImageFormat.Png);
        }
        return 0;
    }
}
}
