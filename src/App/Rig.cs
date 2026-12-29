using System;

namespace AionPepo {
// All channels are sampled by the same clock. A new goal moves the existing
// channels, including their velocities, rather than restarting a pose.
sealed class Rig {
    struct Channel {
        public double Value;
        double rate;
        public void Follow(double target, double k, double dt) {
            double d = Value-target, c = rate+k*d, decay = Math.Exp(-k*dt);
            Value = target+(d+c*dt)*decay;
            rate = (rate-k*c*dt)*decay;
        }
    }
    enum Support { Floor, Shelf, Rear, Held }
    enum Habit { Watch, Nap, Stretch, Wash, Twitch }
    readonly Random random;
    double nextHabit = 2.6;
    Habit habit;
    Support support;
    bool ready;
    double changeAge = 1, lastJump;
    Channel lift, hands, grip, held, crouch, landing, plant, spring;
    Channel sit, delight, sleep, stretch, wash, ear, run, pivot, paw, climb, push, look, lean;
    public double spine, hips, head;
    public double TailBend { get { return tailCurve.Value; } }
    Channel tailCurve;
    public Rig() : this(new Random()) {}
    internal Rig(Random source){random=source;}
    public double Sleep { get { return sleep.Value; } }
    public double Raised { get { return lift.Value; } }
    public double Hands { get { return hands.Value; } }
    public double Turn { get { return pivot.Value; } }
    public bool Active { get { return changeAge<.65 || Turn>.04 || run.Value>.06 || landing.Value>.03 ||
                (sit.Value>.02&&sit.Value<.98) || (sleep.Value>.02&&sleep.Value<.98); } }
    static Support Contact(Mode state) {
        switch(state) {
            case Mode.Text: case Mode.Climb: case Mode.Push: case Mode.Ride:return Support.Rear;
            case Mode.Shelf:return Support.Shelf;
            case Mode.Carry:return Support.Held;
            default:return Support.Floor;
        }
    }
    public static double Ease(double x) {
        x=Math.Max(0,Math.Min(1,x));
        return x*x*(3-2*x);
    }
    public void Update(Motion m,double dt) {
        Support goal=Contact(m.State);
        if((m.Anchor.Target.Valid&&m.Anchor.Target.Side!=Edge.Top)||(m.State==Mode.Text&&(!m.Entry.Ready||m.Entry.Beside||m.Entry.Play.Raise<.02)))goal=Support.Floor;
        if(!ready) { spine=hips=head=m.Angle; ready=true; }
        if(goal!=support) { support=goal;changeAge=0; }
        changeAge+=dt;
        // Head leads only a few degrees. The chest rotates with the feet and
        // the hips are constrained so the spine cannot fold back on itself.
        spine=m.Angle;
        hips+=Motion.Wrap(spine-hips)*(1-Math.Exp(-23*dt));
        head=spine+Math.Max(-.29,Math.Min(.29,m.YawRate*.036));
        pivot.Follow(Ease(Math.Abs(m.YawRate)/6.8),26,dt);
        // Keep the tail on the trailing side through the turn. At rest it
        // curls around the silhouette instead of pointing out of the head.
        double lateral=-Math.Cos(m.Tail);
        double curl=Ease((.73-Math.Abs(lateral))/.73);
        double tailTarget=lateral+(1-lateral)*curl;
        // A seated tail is resting on the floor. Uncoil it over several frames.
        tailCurve.Follow(tailTarget+(1-tailTarget)*sit.Value,16,dt);
        bool rear=goal==Support.Rear;
        bool rising=rear||goal==Support.Held;
        // 1. Plant and shift weight on turns, braking and entering the shelf.
        plant.Follow(Math.Max(Turn, !rising&&changeAge<.095?1:m.Brake),26,dt);
        // 2. Compress first, raise the chest, then unweight the forepaws.
        crouch.Follow(rising&&changeAge<.078?1:0,33,dt);
        double aligned=Ease((-Math.Sin(spine)+.05)/.85);
        double height=m.State==Mode.Text?m.Entry.Play.Raise:1;
        lift.Follow(rear&&changeAge>.055?aligned*height:0,19,dt);
        hands.Follow(rear?Ease((Raised-.14)/.71):0,26,dt);
        grip.Follow(m.Anchor.Target.Valid?1:0,17,dt);

        climb.Follow(m.State==Mode.Climb?1:0,15,dt);
        push.Follow(m.State==Mode.Push?1:0,15,dt);
        held.Follow(goal==Support.Held&&changeAge>.05?1:0,17,dt);
        // 3. Tuck in flight, absorb contact and ease back to standing height.
        if(lastJump>.03 && m.Jump<=.03 && m.Jump>0)touchTime=.084;
        lastJump=m.Jump;
        touchTime=Math.Max(0,touchTime-dt);
        landing.Follow(touchTime>0?1:0,35,dt);
        double air=m.Jump>.03&&m.Jump<.42?Math.Sin(Math.PI*(.42-m.Jump)/.39):0;
        spring.Follow(air,46,dt);
        if(m.Idle==0) { nextHabit=2.6;habit=Habit.Watch; }
        if(m.Idle>nextHabit) {
            habit=(Habit)(((int)habit+random.Next(1,5))%5);
            nextHabit=m.Idle+(habit==Habit.Nap?6.8:1.8)+random.NextDouble()*1.8;
        }
        bool sitting=m.Idle>.76 && m.State==Mode.Follow && habit!=Habit.Stretch && habit!=Habit.Nap;
        sit.Follow(sitting?1:0,sitting?8.5:13,dt);
        delight.Follow(sitting&&m.Idle>1.24&&m.Idle<2.36?1:0,15,dt);
        sleep.Follow(habit==Habit.Nap?1:0,habit==Habit.Nap?5:13,dt);
        stretch.Follow(habit==Habit.Stretch?1:0,8,dt);
        wash.Follow(habit==Habit.Wash?1:0,10,dt);
        ear.Follow(habit==Habit.Twitch?1:0,12,dt);
        look.Follow(habit==Habit.Watch&&m.Idle>.8?1:0,12,dt);
        lean.Follow(Math.Max(-1,Math.Min(1,m.VX/m.Size/4)),14,dt);
        run.Follow(Math.Min(1,m.Speed/m.Size/2.6)*(1-Raised)*(1-held.Value),22,dt);
        paw.Follow(m.Reach>0?Math.Max(0,Math.Sin(Math.PI*m.Reach/.36)):0,31,dt);
    }
    double touchTime;
    public struct Pose {
        public float sit, smile, stride,walk,turn,shift,roll,raise,hands,grip,carry,air,squash;
        public float nap,stretch,lick,twitch,look,swat,climb,push,breath,step,hunt,wiggle,tap,focus;
    }
    public Pose Sample(Motion m) {
        Pose p=new Pose();
        p.sit=(float)sit.Value; p.smile=(float)delight.Value;
        p.turn=(float)Turn;
        p.raise=(float)Raised;
        p.hands=(float)Hands;
        TextPlay play=m.Entry.Play;
        p.hunt=(float)play.Hunt;
        p.wiggle=(float)play.Wiggle;
        p.tap=(float)play.Tap;
        p.focus=(float)play.Look;
        p.grip=(float)grip.Value;
        p.carry=(float)held.Value;
        p.nap=(float)Sleep;
        p.stretch=(float)stretch.Value;
        p.lick=(float)wash.Value;
        p.twitch=(float)(ear.Value*Math.Sin(m.Time*13)+play.Ear);
        p.look=(float)Math.Max(look.Value,Math.Max(play.Hunt,play.Look));
        p.climb=(float)(climb.Value*Math.Sin(m.Time*11));
        p.push=(float)(push.Value*m.Anchor.Force);
        p.swat=(float)(paw.Value*(1-Hands)*(1-p.turn));
        p.air=(float)Math.Max(Math.Max(spring.Value,m.Entry.Hop*.67),play.Leap);
        p.walk=(float)Math.Max(run.Value,p.turn*.77)*(1-p.air)*(1-p.nap)*(1-p.sit);
        p.step=(float)Math.Sin(m.Phase);
        p.stride=p.walk*p.step;
        p.shift=(float)(plant.Value*.65+crouch.Value+landing.Value+play.Land);
        p.roll=(float)(-lean.Value*3.5+1.5*p.stride+2.6*p.turn*Math.Sin(m.Phase)+play.Look*9*Math.Cos(spine));

        p.breath=(float)Math.Sin(m.Time*3)*(1-p.walk);
        double anticipate=m.Jump>.42?Math.Sin(Math.PI*(m.Jump-.42)/.06):0;
        p.squash=(float)Math.Max(-.1,Math.Min(.27,.076*p.shift+.075*p.hunt+.034*p.stretch+.13*p.nap+.06*anticipate-.045*p.air-.07*p.carry));
        return p;
    }
}
}
