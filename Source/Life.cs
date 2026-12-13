using System;
using System.Drawing;
using System.Globalization;

namespace Tide
{
    // Coordinates are the ground contact of the feet in physical screen pixels.
    // The animations themselves share a 536 x 448 camera with contact at (268,432).
    internal sealed class Life
    {
        public const int Width=536, Height=448, Headroom=62, FootX=268, FootY=432;
        public const int Panel=Height+Headroom;
        public double X,Y,Scale=1;
        public Rectangle Area;
        public double Time;
        public string State="idle";
        public bool Roam=true, Playful=true;
        public string Note="";
        public double NoteEnd, BubbleStart=-100, PopStart=-100;
        public float PopX, PopY;
        public int BubbleSide=-1;
        public bool Sleeping {get{return State=="sleep" || State=="doze";}}
        public bool Walking {get{return State=="walk" || State=="turn" || State=="return";}}
        public double Elapsed {get{return Time-start;}}
        public double Air {get{return State=="hop" ? Math.Max(0,1-Math.Pow((Elapsed-.472)/.288,2)) : 0;}}
        public bool HasBubble {get{return Time-BubbleStart<9;}}
        public bool Sparkling {get{return Time-PopStart<1.0;}}
        public int Left {get{return Round(X-FootX*Scale);}}
        public int Top {get{return Round(Y-(FootY+Headroom)*Scale);}}
        public static int Round(double v){return (int)Math.Round(v);}
        public static double Clamp(double v,double lo,double hi){return lo>hi?(lo+hi)*.5:Math.Max(lo,Math.Min(v,hi));}
        public static double Smooth(double v){v=Clamp(v,0,1);return v*v*(3-2*v);}
        public PointF Local(Point p){return new PointF((float)((p.X-Left)/Scale),(float)((p.Y-Top)/Scale-Headroom));}
        public Point ScreenPoint(PointF p){return new Point(Left+Round(p.X*Scale),Top+Round((p.Y+Headroom)*Scale));}
        const double Stride=65.3, Period=16.0/19, TurnTime=10.0/21;
        readonly Random dice;
        double start, next, wake=double.MaxValue, napAt, glanceEnd, targetX, targetY;
        double walkOrigin, walkLength, faceX, faceY;
        int dir=1;
        Point prev=new Point(int.MinValue,int.MinValue);
        public Life(int seed)
        {
            dice=new Random(seed);
            napAt=155; next=12;
        }
        public void Place(Rectangle area, double scale, double x, double y)
        {
            Area=area;
            Scale=Math.Max(.12,Math.Min(Math.Min(area.Width/540.0,area.Height/518.0),scale));
            X=x;Y=y;Contain();
        }
        public double MinX {get{return Area.Left+253*Scale;}}
        public double MaxX {get{return Area.Right-268*Scale;}}
        public void Contain()
        {
            X=Clamp(X,MinX,MaxX);
            Y=Clamp(Y,Area.Top+(FootY+Headroom)*Scale,Area.Bottom-16*Scale);
        }
        public void Home(Rectangle area,double scale)
        {
            Place(area,scale,area.Right-283*scale,area.Bottom-28*scale);
        }
        public void Say(string message,double duration)
        {
            Note=message; NoteEnd=Time+duration;
        }
        public void Touch()
        {
            next=Time+10+dice.NextDouble()*11; napAt=Time+155+dice.NextDouble()*55;
        }
        void Set(string name)
        {
            State=name; start=Time;
            if (name=="idle"){next=Time+10+dice.NextDouble()*13; faceX=faceY=0;}
        }
        public void Action(string name)
        {
            Touch();
            NoteEnd=Time; BubbleStart=-100; PopStart=-100; glanceEnd=Time;
            wake=double.MaxValue;
            Set(name);
        }
        public void Nap()
        {
            if (Sleeping) { Action("wake");return; }
            Action("doze");
        }
        public void PresentStar()
        {
            Action("idle");
            BubbleSide=dice.Next(2)==0?-1:1;
            BubbleStart=Time;next=Time+16;
        }
        public PointF Bubble
        {
            get
            {
                double t=Time-BubbleStart;
                return new PointF((float)(FootX+BubbleSide*(184+10*Math.Sin(t*1.85))),
                    (float)(172-54*Smooth(t/1.17)+17*Math.Cos(t*2.1)+8*Math.Sin(t*3.2)));
            }
        }
        public float Radius
        {
            get
            {
                double t=Time-BubbleStart;
                return (float)(48*(.92+.08*Math.Cos(t*3.2))*Smooth(t/.38)*Smooth((9-t)/.38));
            }
        }
        public bool HitStar(PointF q)
        {
            if(!HasBubble)return false;
            var a=Bubble; float dx=q.X-a.X, dy=q.Y-a.Y;
            return dx*dx+dy*dy<=Radius*Radius;
        }
        public void Click(PointF p,bool twice)
        {
            if (Sleeping) {Action("wake");return;}
            if (HitStar(p))
            {
                var b=Bubble;
                Action("hop");PopX=b.X;PopY=b.Y;PopStart=Time;
                return;
            }
            if (twice || (p.X>403 && p.Y>238)) Action("hop");
            else if (p.Y<263) Action("pat");
            else Action("wave");
        }
        public bool Walk(int direction,int cycles)
        {
            double step=Stride*Scale;
            int count=(int)Math.Floor((direction<0?X-MinX:MaxX-X)/step);
            if(count<1)return false;
            dir=direction; walkOrigin=X;walkLength=Math.Min(cycles,count)*Period;
            BubbleStart=-100;NoteEnd=Time;
            Set("turn");return true;
        }
        public void Stroll()
        {
            int side=dice.Next(2)==0?-1:1,n=dice.Next(2,6);
            if(!Walk(side,n) && !Walk(-side,n))Set("wave");
        }
        void Gaze(PointF p)
        {
            targetX=Clamp((p.X-FootX)/202,-1,1)*3;
            targetY=Clamp((p.Y-220)/167,-1,1)*2;
        }
        public void Step(double dt, Point cursor)
        {
            Time+=dt;
            double t=Elapsed;
            if(cursor!=prev)
            {
                prev=cursor;
                PointF q=Local(cursor);
                if (q.X>-244 && q.X<Width+244 && q.Y>-210 && q.Y<Height+220)
                {
                    Gaze(q);glanceEnd=Time+1.17;
                }
                else glanceEnd=Time;
            }
            switch(State)
            {
                case "turn": if(t>=TurnTime)Set("walk");break;
                case "walk":
                    X=walkOrigin+dir*Math.Min(t,walkLength)*Scale*Stride/Period;
                    Contain();
                    if(t>=walkLength)Set("return");break;
                case "return": if(t>=TurnTime)Set("idle");break;
                case "wave": if(t>=32.0/17)Set("idle");break;
                case "hop": if(t>=22.0/21)Set("idle");break;
                case "pat": if(t>=26.0/17)Set("idle");break;
                case "twirl": if(t>=38.0/20)Set("idle");break;
                case "held": break;
                case "doze": if(t>=17.0/13)Set("sleep");break;
                case "sleep": if(Time>wake){Touch();Set("wake");} break;
                case "wake": if(t>=17.0/15)Set("idle");break;
                case "idle":
                    bool look=HasBubble || (Time<glanceEnd && t>.18);
                    if(HasBubble) Gaze(Bubble);
                    double k=1-Math.Exp(-dt*13);
                    faceX+=((look?targetX:0)-faceX)*k;
                    faceY+=((look?targetY:0)-faceY)*k;
                    if(Playful && Time>napAt && !look)
                    {
                        Set("doze");wake=Time+25+dice.Next(9,31);
                    }
                    else if(Time>next && !look)
                    {
                        int n=dice.Next(100);
                        if(Roam && n<54)Stroll();
                        else if(Playful && n<68 && n>=54){double due=napAt;PresentStar();napAt=due;}
                        else if(Playful && n>=68)Set(n<82?"wave":(n<93?"twirl":"hop"));
                        else next=Time+6.0;
                    }
                    break;
            }
        }
        static string Key(string name,int number){return name+"_"+number.ToString("00",CultureInfo.InvariantCulture);}
        public string Frame
        {
            get
            {
                double t=Elapsed;
                switch(State)
                {
                    case "walk":return Key(dir<0?"walkL":"walkR",(int)(t*19)%16);
                    case "turn":case "return":
                        int n=Math.Min(9,(int)(t*21));
                        return Key(dir<0?"turnL":"turnR",State=="return"?9-n:n);
                    case "wave":return Key(State,Math.Min(31,(int)(t*17)));
                    case "twirl":return Key(State,Math.Min(37,(int)(t*20)));
                    case "hop":return Key(State,Math.Min(21,(int)(t*21)));
                    case "pat":return Key(State,Math.Min(25,(int)(t*17)));
                    case "held":return Key(State,(int)(t*16)%18);
                    case "doze":return Key(State,Math.Min(16,(int)(t*13)));
                    case "wake":return Key("doze",16-Math.Min(16,(int)(t*15)));
                    case "sleep":return Key("sleep",(int)(t*7)%28);
                    default:
                        int ix=Round(faceX), iy=Round(faceY);
                        if(ix!=0 || iy!=0 || HasBubble || (Time<glanceEnd && t>.18))
                            return Key("look",17+ix+7*iy);
                        return Key("idle",(int)(t*12)%48);
                }
            }
        }
        public bool Effects {get{return HasBubble || Sparkling || Time<NoteEnd || State=="pat" || State=="twirl" || State=="sleep";}}
    }
}
