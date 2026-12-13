using System;
using System.IO;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Drawing.Text;
using System.Reflection;
using System.Collections.Generic;
using System.Text;

namespace Tide
{
    internal sealed class Frames : IDisposable
    {
        struct Span {public long Offset; public int Size;}
        readonly Stream input;
        readonly Dictionary<string,Span> index = new Dictionary<string,Span>();
        readonly Dictionary<string,Bitmap> images = new Dictionary<string,Bitmap>();
        readonly Queue<string> order = new Queue<string>();
        readonly byte[] buffer;
        int width, height, limit;
        public readonly Bitmap Star;
        public IEnumerable<string> Keys {get{return index.Keys;}}
        public Frames()
        {
            input=Assembly.GetExecutingAssembly().GetManifestResourceStream("TideFrames");
            var r=new BinaryReader(input,Encoding.ASCII,true);
            if(new string(r.ReadChars(4))!="TIDE")throw new InvalidDataException();
            int count=r.ReadInt32(), longest=0;
            for(int i=0;i<count;i++)
            {
                string id=Encoding.ASCII.GetString(r.ReadBytes(r.ReadByte()));
                int size=r.ReadInt32();
                if(size<1 || size>1000000 || input.Position+size>input.Length)throw new InvalidDataException(id);
                index.Add(id,new Span{Offset=input.Position,Size=size});
                input.Seek(size,SeekOrigin.Current); longest=Math.Max(longest,size);
            }
            r.Dispose();
            buffer=new byte[longest];Star=Decode("star",160,160);
        }
        public bool Has(string key){return index.ContainsKey(key);}
        Bitmap Decode(string id,int w,int h)
        {
            Span chunk=index[id]; input.Position=chunk.Offset;
            int n=0;
            while(n<chunk.Size)
            {
                int read=input.Read(buffer,n,chunk.Size-n);
                if(read<=0)throw new EndOfStreamException();
                n+=read;
            }
            Bitmap result=new Bitmap(w,h,PixelFormat.Format32bppPArgb);
            using(var ms=new MemoryStream(buffer,0,n,false,true))
            using(var src=new Bitmap(ms))
            using(var g=Graphics.FromImage(result))
            using(var grid=new ImageAttributes())
            {
                g.CompositingMode=CompositingMode.SourceCopy;
                g.InterpolationMode=InterpolationMode.HighQualityBicubic;
                g.PixelOffsetMode=PixelOffsetMode.Half;
                grid.SetWrapMode(WrapMode.TileFlipXY);
                g.DrawImage(src,new Rectangle(0,0,w,h),0,0,src.Width,src.Height,GraphicsUnit.Pixel,grid);
            }
            return result;
        }
        public Bitmap Get(string key,int w,int h)
        {
            if(width!=w || height!=h)
            {
                Clear(); width=w;height=h;
                limit=Math.Max(4,Math.Min(92,32*1024*1024/(w*h*4)));
            }
            Bitmap image;
            if(!images.TryGetValue(key,out image))
            {
                if(images.Count>=limit)
                {
                    string k=order.Dequeue();
                    images[k].Dispose();images.Remove(k);
                }
                image=Decode(key,w,h); images.Add(key,image);order.Enqueue(key);
            }
            return image;
        }
        public void Clear(){foreach(var b in images.Values)b.Dispose();images.Clear();order.Clear();}
        public void Dispose(){Clear();Star.Dispose();input.Dispose();}
    }

    // Game overlay. All drawing uses the same camera space as the animation.
    internal sealed class Art
    {
        readonly Frames frames;
        static readonly Color Ink=Color.FromArgb(33,55,101);
        static readonly Color Cyan=Color.FromArgb(118,221,255);
        static readonly Color Gold=Color.FromArgb(255,209,94);
        static readonly Color Pink=Color.FromArgb(255,128,157);
        public Art(Frames f){frames=f;}
        static float Sin(double x){return (float)Math.Sin(x);}
        static float Cos(double x){return (float)Math.Cos(x);}
        static Color Alpha(Color c,double alpha){return Color.FromArgb((int)Life.Clamp(alpha*255,0,255),c);}
        static GraphicsPath Pill(float x,float y,float w,float h)
        {
            var p=new GraphicsPath();p.AddArc(x,y,h,h,90,180);p.AddArc(x+w-h,y,h,h,270,180);p.CloseFigure();return p;
        }
        static void Dot(Graphics g,Color shade,float x,float y,float r)
        {
            using(var b=new SolidBrush(shade))g.FillEllipse(b,x-r,y-r,2*r,2*r);
        }
        static void Spark(Graphics g,float x,float y,float r,Color color,float a)
        {
            if(r<.9 || a<.03)return;
            using(var p=new GraphicsPath())
            using(var fill=new SolidBrush(Alpha(color,a)))
            using(var line=new Pen(Alpha(Color.White,a),2.15f))
            {
                p.AddBezier(x,y-r,x+.18f*r,y-.27f*r,x+.22f*r,y-.16f*r,x+.83f*r,y);
                p.AddBezier(x+.83f*r,y,x+.24f*r,y+.12f*r,x+.15f*r,y+.34f*r,x,y+r);
                p.AddBezier(x,y+r,x-.15f*r,y+.34f*r,x-.24f*r,y+.12f*r,x-.83f*r,y);
                p.AddBezier(x-.83f*r,y,x-.22f*r,y-.16f*r,x-.18f*r,y-.27f*r,x,y-r);
                p.CloseFigure();g.FillPath(fill,p);g.DrawPath(line,p);
            }
        }
        static void Heart(Graphics g,float x,float y,float r,float a,float angle)
        {
            if(r<.8 || a<.02)return;
            var state=g.Save();g.TranslateTransform(x,y);g.RotateTransform(angle);
            using(var p=new GraphicsPath())
            using(var fill=new LinearGradientBrush(new PointF(0,-r),new PointF(0,r),Alpha(Color.FromArgb(255,179,198),a),Alpha(Color.FromArgb(252,82,126),a)))
            using(var edge=new Pen(Alpha(Color.White,a),3))
            {
                p.AddBezier(0,-r*.42f,-r*.50f,-r*1.3f,-1.56f*r,-.18f*r,0,.86f*r);
                p.AddBezier(0,.86f*r,1.56f*r,-.18f*r,.50f*r,-r*1.3f,0,-r*.42f);
                p.CloseFigure();g.FillPath(fill,p);g.DrawPath(edge,p);
                Dot(g,Alpha(Color.White,a*.85),-.36f*r,-.32f*r,r*.10f);
            }
            g.Restore(state);
        }
        static void Shadow(Graphics g,float x,float w,float h,double opacity)
        {
            using(var p=new GraphicsPath())
            {
                p.AddEllipse(x-w,431-h,w*2,h*2);
                using(var b=new PathGradientBrush(p))
                {
                    b.CenterPoint=new PointF(x,431);b.CenterColor=Alpha(Color.FromArgb(22,23,63),opacity);
                    b.SurroundColors=new Color[]{Color.FromArgb(0,32,31,83)};
                    b.FocusScales=new PointF(.31f,.16f);g.FillPath(b,p);
                }
            }
        }
        static void Caption(Graphics g,Life pet)
        {
            float a=(float)Life.Smooth((pet.NoteEnd-pet.Time)/.27);
            if(a<.04)return;
            using(var f=new Font("Microsoft YaHei UI",26f,FontStyle.Bold,GraphicsUnit.Pixel))
            using(var format=new StringFormat{Alignment=StringAlignment.Center,LineAlignment=StringAlignment.Center})
            {
                float w=Math.Min(517,g.MeasureString(pet.Note,f).Width+48);
                float x=268-w*.5f,y=-18+6*(1-a);
                using(var shape=Pill(x,y,w,61))
                using(var bg=new SolidBrush(Alpha(Color.FromArgb(248,253,255),a*.975)))
                using(var stroke=new Pen(Alpha(Color.FromArgb(115,166,225),a),2.6f))
                using(var ink=new SolidBrush(Alpha(Ink,a)))
                {
                    g.FillPath(bg,shape);g.DrawPath(stroke,shape);
                    g.FillPolygon(bg,new[]{new PointF(251,y+59),new PointF(270,y+75),new PointF(283,y+59)});
                    g.DrawLines(stroke,new[]{new PointF(251,y+60),new PointF(270,y+75),new PointF(283,y+60)});
                    g.DrawString(pet.Note,f,ink,new RectangleF(x,y-1,w,61),format);
                }
            }
        }
        void StarBubble(Graphics g,Life p)
        {
            PointF b=p.Bubble;float r=p.Radius;
            if(r<2)return;
            var state=g.Save();
            g.TranslateTransform(b.X,b.Y);
            using(var ring=new LinearGradientBrush(new PointF(-r,-r),new PointF(r,r),Color.White,Cyan))
            using(var glow=new LinearGradientBrush(new PointF(0,-r),new PointF(0,r),Color.FromArgb(110,132,211,255),Color.FromArgb(211,206,217,255)))
            using(var stroke=new Pen(ring,3.3f))
            using(var arc=new Pen(Color.White,4.3f){StartCap=LineCap.Round,EndCap=LineCap.Round})
            {
                g.FillEllipse(glow,-r,-r,2*r,2*r);
                g.DrawEllipse(stroke,-r,-r,2*r,2*r);
                g.DrawArc(arc,-.82f*r,-.82f*r,1.64f*r,1.64f*r,207,33);
                g.DrawArc(arc,-.87f*r,-.87f*r,1.74f*r,1.74f*r,45,16);
            }
            Dot(g,Color.White,-.16f*r,-.78f*r,r*.07f);
            g.RotateTransform(18*Sin((p.Time-p.BubbleStart)*2.84));
            g.InterpolationMode=InterpolationMode.HighQualityBicubic;
            g.DrawImage(frames.Star,-r*.77f,-r*.77f,r*1.54f,r*1.54f);
            g.Restore(state);
            Spark(g,b.X-r*.92f,b.Y+r*.94f,7+2*Sin(p.Time*6),Gold,1);
        }
        static void Zzz(Graphics g, double time)
        {
            for(int i=0;i<3;i++)
            {
                float u=(float)((time/3+i/3.0)%1), r=10+14*u;
                float x=393+61*u+9*Sin(time*2.2+i), y=162-135*u;
                float a=(float)(Life.Smooth(u/.18)*Life.Smooth((1-u)/.23));
                var state=g.Save();g.TranslateTransform(x,y);g.RotateTransform(-10+8*Sin(time*2+i));
                var pts=new[]{new PointF(-r*.7f,-r*.72f),new PointF(r*.65f,-r*.72f),new PointF(-r*.65f,r*.72f),new PointF(r*.7f,r*.72f)};
                for(int k=0;k<2;k++)
                    using(var pen=new Pen(Alpha(k==0?Color.White:Color.FromArgb(83,136,215),a),r*.32f+(k==0?4f:0)))
                    {
                        pen.StartCap=pen.EndCap=LineCap.Round;pen.LineJoin=LineJoin.Round;
                        g.DrawLines(pen,pts);
                    }
                g.Restore(state);
            }
        }
        static void Fx(Graphics g,Life p)
        {
            double t=p.Elapsed;
            if(p.State=="sleep")Zzz(g,t);
            if(p.State=="pat")
            {
                for(int i=0;i<3;i++)
                {
                    double u=(t-.07-i*.16)/1.06;
                    if(u<0 || u>=1)continue;
                    float a=(float)(Life.Smooth(u/.19)*Life.Smooth((1-u)/.26));
                    float x=i==0?370:i==1?135:407;
                    Heart(g,x+10*Sin(5*u+i),(float)(148-107*u+(i==2?43:0)),(i==0?28:18)*a,a,i==1?-14:14);
                }
            }
            if(p.State=="twirl")
            {
                for(int i=0;i<11;i++)
                {
                    double u=(t-i*.093)/.77;
                    if(u<0 || u>1)continue;
                    float a=Sin(Math.PI*u);
                    Spark(g,268+(180+16*Sin(i))*Cos(i*2.32+.37*u),217+136*Sin(i*2.32)-(float)(32*u),
                          (i%3==0?17:11)*a,i%2==0?Gold:Cyan,a);
                }
            }
            if(p.Sparkling)
            {
                double u=p.Time-p.PopStart;
                float a=(float)Life.Smooth((1-u)/.55);
                for(int i=0;i<12;i++)
                {
                    double th=Math.PI*2*i/12+.17;
                    float r=(float)(24+(i%2==0?76:47)*(1-Math.Pow(1-u,3)));
                    float x=p.PopX+r*Cos(th),y=p.PopY+r*Sin(th)+(float)(62*u*u);
                    if(x<15||x>521)continue;
                    if(i%3==1)Dot(g,Alpha(Color.White,a),x,y,5*a);
                    else Spark(g,x,y,(i%2==0?13:9)*a,(i%3==0?Cyan:Gold),a);
                }
            }
        }
        public void Paint(Bitmap surface,Life p)
        {
            int h=Life.Round(p.Scale*Life.Height);
            Bitmap sprite=frames.Get(p.Frame,surface.Width,h);
            using(var g=Graphics.FromImage(surface))
            {
                g.Clear(Color.Transparent);
                g.SmoothingMode=SmoothingMode.AntiAlias;
                g.TextRenderingHint=TextRenderingHint.AntiAliasGridFit;
                g.TranslateTransform(0,surface.Height-h);
                g.ScaleTransform(surface.Width/(float)Life.Width,h/(float)Life.Height);
                if(p.State!="held")Shadow(g,268,118-(float)p.Air*26,13,.38-.26*p.Air);
                var s=g.Save();
                g.ResetTransform();g.DrawImageUnscaled(sprite,0,surface.Height-h);g.Restore(s);
                if(p.HasBubble)StarBubble(g,p);
                Fx(g,p);
                if(p.NoteEnd>p.Time)Caption(g,p);
            }
        }
    }
}
