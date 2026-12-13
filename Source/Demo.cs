using System;
using System.IO;
using System.Drawing;
using System.Drawing.Imaging;
using System.Drawing.Drawing2D;

namespace Tide
{
    // A separate, offline capture of the live pet renderer. No desktop screenshots.
    internal static class Demo
    {
        static void Sea(Graphics g,int frame)
        {
            g.SmoothingMode=SmoothingMode.AntiAlias;
            using(var sky=new LinearGradientBrush(new Point(0,0),new Point(0,512),Color.FromArgb(167,215,250),Color.FromArgb(255,250,229)))
                g.FillRectangle(sky,0,0,800,512);
            using(var b=new SolidBrush(Color.FromArgb(108,255,255,245)))
                g.FillEllipse(b,56,64,94,94);
            for(int j=0;j<3;j++)
            {
                using(var path=new GraphicsPath())
                using(var tint=new SolidBrush(new Color[]{Color.FromArgb(175,255,255,255),Color.FromArgb(118,205,242,247),Color.FromArgb(120,128,209,228)}[j]))
                {
                    path.StartFigure();float y=364+j*27;
                    float w=13*(float)Math.Cos(j*2+frame*.033);
                    path.AddBezier(0,y+w,240,y-118+w,518,y+60-w,800,y-w-32);
                    path.AddLine(800,515,0,515);path.CloseFigure();
                    g.FillPath(tint,path);
                }
            }
            using(var p=new Pen(Color.FromArgb(173,255,255,255),2))
            using(var fill=new SolidBrush(Color.FromArgb(46,255,255,255)))
            using(var shine=new SolidBrush(Color.FromArgb(204,255,255,255)))
            for(int j=0;j<14;j++)
            {
                float x=(j%2==0?91:693)+73*(float)Math.Cos(j*9.1+frame*.008);
                float y=520-((j*113+frame*(.24f+j%3*.12f))%590);
                int s=12+j*13%39;
                g.FillEllipse(fill,x,y,s,s);g.DrawEllipse(p,x,y,s,s);
                g.FillEllipse(shine,x+s*.17f,y+s*.15f,s*.18f,s*.18f);
            }
        }
        public static void Write(Art art,Layer layer,Point far)
        {
            string dst=Path.Combine(Program.Folder,"Build","Reel");
            Directory.CreateDirectory(dst);
            var p=new Life(57);
            p.Place(new Rectangle(0,0,800,512),1,454,477);p.Roam=false;p.Playful=false;
            p.Action("wave");
            using(var frame=new Bitmap(800,512,PixelFormat.Format24bppRgb))
            for(int i=0;i<360;i++)
            {
                if(i==48)p.Walk(-1,2);
                if(i==118)p.Click(new PointF(260,164),false);
                if(i==160)p.PresentStar();
                if(i==204)p.Click(p.Bubble,false);
                if(i==232)p.Action("twirl");
                if(i==284)p.Nap();
                layer.SizeFor(p);art.Paint(layer.Surface,p);
                using(var g=Graphics.FromImage(frame))
                {
                    Sea(g,i);
                    g.DrawImageUnscaled(layer.Surface,p.Left,p.Top);
                }
                frame.Save(Path.Combine(dst,"Pet_"+i.ToString("000")+".png"),ImageFormat.Png);
                p.Step(1.0/24,far);
            }
        }
    }
}
