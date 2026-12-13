using System;
using System.IO;
using System.Text;
using System.Drawing;
using System.Drawing.Imaging;
using System.Drawing.Drawing2D;
using System.Diagnostics;
using System.Collections.Generic;

namespace Tide
{
    internal static class Checks
    {
        public static void Ensure(bool ok,string what)
        {
            if(!ok)throw new InvalidDataException("failed: "+what);
        }
        static readonly Point Far=new Point(-50000,-50000);
        static string Output=Path.Combine(Program.Folder,"Previews");
        static void TestLogic(Frames atlas,StringBuilder log)
        {
            var p=new Life(114);
            Rectangle work=new Rectangle(-1920,-350,1920,1024);
            p.Home(work,.82);
            p.Click(new PointF(268,193),false);Ensure(p.State=="pat","pet");
            p.Click(new PointF(249,333),false);Ensure(p.State=="wave","wave");
            p.Click(new PointF(430,290),false);Ensure(p.State=="hop","tail");
            p.Click(new PointF(268,193),true);Ensure(p.State=="hop","double");
            p.PresentStar();p.Step(1,Far);
            Ensure(p.HitStar(p.Bubble),"bubble hit");
            p.Click(p.Bubble,false);Ensure(p.Sparkling && !p.HasBubble && p.State=="hop","pop");
            p.Nap();p.Step(2,Far);p.Step(300,Far);Ensure(p.State=="sleep","manual sleep");
            p.Click(PointF.Empty,false);p.Step(2,Far);Ensure(p.State=="idle","wake");
            p.Action("idle");p.Step(.5,p.ScreenPoint(new PointF(0,40)));Ensure(p.Frame=="look_00","gaze left / up");
            p.Step(.5,p.ScreenPoint(new PointF(527,407)));Ensure(p.Frame=="look_34","gaze right / down");
            double before=p.X;
            Ensure(p.Walk(-1,2),"walk start");
            for(int j=0;j<120;j++)p.Step(.03,Far);
            Ensure(Math.Abs(before-p.X-2*65.3*p.Scale)<.01 && p.State=="idle","travel");
            p.Place(work,.89,-6000,7000);Ensure(p.X==p.MinX && !p.Walk(-1,3),"monitor boundary");
            p.Place(work,.89,4000,-4000);Ensure(p.X==p.MaxX && !p.Walk(1,3),"monitor boundary");
            var seen=new HashSet<string>();
            for(int j=0;j<72000;j++)
            {
                p.Step(1.0/24.0,Far);seen.Add(p.State);
                Ensure(atlas.Has(p.Frame),"key "+p.Frame);
                Ensure(p.X>=p.MinX-1 && p.X<=p.MaxX+1,"bounds");
            }
            Ensure(seen.Contains("walk") && seen.Contains("wake") && seen.Contains("sleep"),"autonomy");
            p.Action("idle");p.Roam=false;p.Playful=false;
            before=p.X;
            for(int j=0;j<2000;j++)p.Step(.5,Far);
            Ensure(p.X==before && p.State=="idle","quiet");
            log.AppendLine("Interaction and simulated 50 min of autonomous actions OK. Seen: "+string.Join(", ",seen));
        }
        static void Still(Art art,Layer layer,Life p,string name,double time)
        {
            p.Action(name=="bubble"||name=="hello"?"idle":name);
            if(name=="bubble")p.PresentStar();
            if(name=="hello"){p.Action("wave");p.Say("摸摸头，右键找我玩",5);}
            p.Step(time,Far);layer.SizeFor(p);art.Paint(layer.Surface,p);
            layer.Surface.Save(Path.Combine(Output,name+".png"),ImageFormat.Png);
        }
        public static void Run()
        {
            Directory.CreateDirectory(Output);
            var log=new StringBuilder();
            var watch=Stopwatch.StartNew();
            using(var atlas=new Frames())
            using(var layer=new Layer())
            {
                var art=new Art(atlas);
                int n=0;
                foreach(string key in atlas.Keys)
                {
                    if(key=="star")continue;
                    var b=atlas.Get(key,371,310);
                    Ensure(b.GetPixel(0,0).A==0 && b.GetPixel(185,158).A>192,key);n++;
                }
                Ensure(n==316,"total");
                log.AppendLine("Embedded assets: "+n+" RGBA frames + star decoded in "+watch.ElapsedMilliseconds+" ms");
                TestLogic(atlas,log);
                var pet=new Life(50);
                pet.Home(new Rectangle(0,0,1920,1080),1);
                Still(art,layer,pet,"bubble",1.71);
                Still(art,layer,pet,"pat",.67);
                Still(art,layer,pet,"sleep",1.3);
                Still(art,layer,pet,"twirl",.96);
                Still(art,layer,pet,"wave",.87);
                Still(art,layer,pet,"hop",.49);
                for(int k=0;k<10;k++)
                {
                    pet.Home(pet.Area,.32+k*.13);
                    pet.Action("held");pet.Step(.44,Far);
                    layer.SizeFor(pet);art.Paint(layer.Surface,pet);
                    Ensure(!layer.Solid(1,1) && layer.Solid((int)(268*pet.Scale),(int)(280*pet.Scale)),"interaction mask");
                }
                pet.Home(pet.Area,184*1.5/350.0);
                Still(art,layer,pet,"hello",.85);
                pet.Action("idle");int h=Win.GetGuiResources(Process.GetCurrentProcess().Handle,0);
                watch.Restart();
                for(int k=0;k<480;k++){pet.Step(1.0/12,Far);art.Paint(layer.Surface,pet);}
                int delta=Win.GetGuiResources(Process.GetCurrentProcess().Handle,0)-h;
                log.AppendLine("480 idle draws at 150% DPI in "+watch.ElapsedMilliseconds+" ms; GDI handle delta "+delta);
                Ensure(delta<20,"GDI");
                if(Array.IndexOf(Environment.GetCommandLineArgs(),"--reel")>=0)Demo.Write(art,layer,Far);
            }
            Program.Report("test-result.txt",log+"PASS\n");
        }
    }
}
