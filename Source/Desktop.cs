using System;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Text;
using System.Windows.Forms;
using System.Threading;
using System.Reflection;

[assembly: AssemblyTitle("大肥鱼")]
[assembly: AssemblyProduct("大肥鱼桌宠")]
[assembly: AssemblyDescription("会散步、打盹和追星星的桌面小鲸鱼")]
[assembly: AssemblyVersion("1.0.0.0")]

namespace Tide
{
    internal static class Program
    {
        public static readonly string Folder=AppDomain.CurrentDomain.BaseDirectory;
        public static void Report(string name,string text)
        {
            try{string d=Path.Combine(Folder,"Build");Directory.CreateDirectory(d);File.WriteAllText(Path.Combine(d,name),text,Encoding.UTF8);}
            catch(IOException){}catch(UnauthorizedAccessException){}
        }
        [STAThread]
        public static int Main(string[] args)
        {
            bool test=Array.IndexOf(args,"--self-test")>=0, live=Array.IndexOf(args,"--verify-and-run")>=0;
            try
            {
                Win.DPI();
                if(test){Checks.Run();return 0;}
                bool first;
                using(var show=new EventWaitHandle(false,EventResetMode.AutoReset,@"Local\Tide.WanderingWhale.Wake.F2891C7B",out first))
                {
                    if(!first){show.Set();return 0;}
                    Application.EnableVisualStyles();
                    Application.SetCompatibleTextRenderingDefault(false);
                    Application.SetUnhandledExceptionMode(UnhandledExceptionMode.ThrowException);
                    using(var window=new Companion(show,live))Application.Run(window);
                }
                return 0;
            }
            catch(Exception problem)
            {
                Report(test?"test-result.txt":"error.txt",problem.ToString());
                if(!test)MessageBox.Show("大肥鱼遇到了问题。\n"+problem.Message,"大肥鱼",MessageBoxButtons.OK,MessageBoxIcon.Information);
                return 1;
            }
        }
    }

    internal sealed class Companion : Form
    {
        readonly Frames atlas=new Frames();
        readonly Layer layer=new Layer();
        readonly Life pet=new Life(Environment.TickCount);
        readonly Art art;
        readonly EventWaitHandle awaken;
        readonly NotifyIcon tray=new NotifyIcon();
        readonly ContextMenuStrip menu=new ContextMenuStrip();
        readonly System.Windows.Forms.Timer timer=new System.Windows.Forms.Timer();
        readonly Stopwatch clock=Stopwatch.StartNew();
        readonly string settings=Path.Combine(Program.Folder,"大肥鱼.ini");
        ToolStripMenuItem roam,play,pass,nap,visible,top,size,stroll;
        int logicalHeight=184;
        double last, checkAt,lastPaint=-1;
        string lastFrame="";
        Point down, lastClick, origin;
        double clickTime=-1, grabX,grabY;
        bool dragging, pressed, twice, passthrough, started, closed;
        readonly bool verify;
        protected override bool ShowWithoutActivation {get{return true;}}
        protected override CreateParams CreateParams
        {
            get
            {
                var c=base.CreateParams;
                c.ExStyle|=Win.NoActivate|Win.Layered|Win.Tool;
                if(passthrough)c.ExStyle|=Win.Through;
                return c;
            }
        }
        public Companion(EventWaitHandle show,bool live)
        {
            verify=live;awaken=show;
            Text="大肥鱼";Name="TideDesktopPet";
            AutoScaleMode=AutoScaleMode.None;
            StartPosition=FormStartPosition.Manual;
            FormBorderStyle=FormBorderStyle.None;
            ShowInTaskbar=false;TopMost=true;
            MaximizeBox=MinimizeBox=false;
            SetStyle(ControlStyles.UserPaint|ControlStyles.AllPaintingInWmPaint|ControlStyles.Opaque,true);
            art=new Art(atlas);
            LoadSettings();
            Bounds=new Rectangle(pet.Left,pet.Top,Life.Round(pet.Scale*Life.Width),Life.Round(pet.Scale*Life.Panel));
            Icon=System.Drawing.Icon.ExtractAssociatedIcon(Application.ExecutablePath);
            tray.Icon=Icon;tray.Text="大肥鱼  ·  右键打开菜单";
            MakeMenu();
            tray.ContextMenuStrip=menu;
            tray.MouseClick+=delegate(object sender,MouseEventArgs e){if(e.Button==MouseButtons.Left)ReturnHome();};
            timer.Interval=20; timer.Tick+=OnTick;
        }
        protected override void OnPaint(PaintEventArgs e){}
        protected override void OnPaintBackground(PaintEventArgs e){}
        protected override void OnShown(EventArgs e)
        {
            base.OnShown(e);
            if(started)return;
            started=true;tray.Visible=true;
            if(verify)VerifyVisible();
            pet.Action("wave");pet.Say("摸摸头，右键找我玩",4.8);
            DrawNow(true);
            last=clock.Elapsed.TotalSeconds;timer.Start();
        }
        double ScaleAt(Point p){return logicalHeight*Win.Density(p)/350.0;}
        Point Ground {get{return new Point(Life.Round(pet.X),Life.Round(pet.Y));}}
        void LoadSettings()
        {
            Screen screen=Screen.PrimaryScreen;
            bool placed=false;
            try
            {
                if(File.Exists(settings))
                {
                    int x,y,sizeValue;
                    string[] a=File.ReadAllLines(settings);
                    if(a.Length==7 && a[0]=="Tide1" && int.TryParse(a[1],out x) && int.TryParse(a[2],out y) && int.TryParse(a[3],out sizeValue))
                    {
                        logicalHeight=(int)Life.Clamp(sizeValue,112,352);
                        pet.Roam=a[4]=="1";pet.Playful=a[5]=="1";TopMost=a[6]=="1";
                        Point pos=new Point(x,y);
                        screen=Screen.FromPoint(pos);
                        if(screen.Bounds.Contains(pos))
                        {
                            pet.Place(screen.WorkingArea,ScaleAt(pos),x,y);placed=true;
                        }
                    }
                }
            }
            catch(IOException){}catch(UnauthorizedAccessException){}
            if(!placed)pet.Home(screen.WorkingArea,ScaleAt(screen.Bounds.Location));
        }
        void Remember()
        {
            try
            {
                File.WriteAllLines(settings,new string[]{"Tide1",Ground.X.ToString(),Ground.Y.ToString(),logicalHeight.ToString(),
                    pet.Roam?"1":"0",pet.Playful?"1":"0",TopMost?"1":"0"},Encoding.UTF8);
            }
            catch(IOException){}catch(UnauthorizedAccessException){}
        }
        void ResizeTo(int target)
        {
            logicalHeight=(int)Life.Clamp(target,112,352);
            if(pet.Walking)pet.Action("idle");
            var p=Ground;
            pet.Place(Screen.FromPoint(p).WorkingArea,ScaleAt(p),p.X,p.Y);
            DrawNow(true);Remember();
        }
        void Through(bool value)
        {
            passthrough=value;
            int style=Win.Style(Handle,Win.EXSTYLE);
            Win.SetStyle(Handle,Win.EXSTYLE,value?(style|Win.Through):(style&~Win.Through));
            tray.Text=value?"大肥鱼  ·  单击恢复互动":"大肥鱼  ·  右键打开菜单";
            pet.Say(value?"点托盘图标就能叫我":"我回来啦",2.6);
            DrawNow(true);
        }
        void ReturnHome()
        {
            CancelPress();timer.Interval=20;Through(false);
            var screen=Screen.PrimaryScreen;
            pet.Home(screen.WorkingArea,ScaleAt(screen.Bounds.Location));
            pet.Action("wave");Show();DrawNow(true);Remember();
        }
        void HideOrShow()
        {
            CancelPress();
            if(Visible){Hide();timer.Interval=300;atlas.Clear();}
            else
            {
                timer.Interval=20;
                Show();Through(false);pet.Action("wave");DrawNow(true);
            }
        }
        ToolStripMenuItem Item(string label,Action action)
        {
            var it=new ToolStripMenuItem(label);
            it.Click+=delegate{action();if(!closed){pet.Touch();DrawNow(true);}};
            menu.Items.Add(it);return it;
        }
        void MakeMenu()
        {
            menu.Font=new Font("Microsoft YaHei UI",10f,FontStyle.Regular,GraphicsUnit.Point);
            menu.ShowImageMargin=false;menu.ShowCheckMargin=true;
            menu.ForeColor=Color.FromArgb(34,52,98);menu.BackColor=Color.FromArgb(248,252,255);
            menu.RenderMode=ToolStripRenderMode.System;
            menu.Items.Add(new ToolStripLabel("大肥鱼  ·  鲸鱼女仆"){ForeColor=Color.FromArgb(44,108,184),Margin=new Padding(8,5,12,5)});
            menu.Items.Add(new ToolStripSeparator());
            Item("吹个星星泡泡",delegate{pet.PresentStar();pet.Say("戳一下小星星",2.6);});
            Item("转个圈",delegate{pet.Action("twirl");});
            Item("打招呼",delegate{pet.Action("wave");});
            stroll=Item("去散步",delegate{pet.Action("idle");pet.Stroll();});
            nap=Item("睡一会儿",delegate{pet.Nap();});
            menu.Items.Add(new ToolStripSeparator());
            roam=Item("自由走动",delegate{pet.Roam=!pet.Roam;if(!pet.Roam && pet.Walking)pet.Action("idle");Remember();});
            play=Item("自主玩耍和打盹",delegate{pet.Playful=!pet.Playful;Remember();});
            size=new ToolStripMenuItem("大小");
            foreach(int value in new int[]{112,144,184,224,280,352})
            {
                int v=value;
                string label=v==184?"标准":v==112?"迷你":v==144?"小巧":v==224?"中号":v==280?"大号":"超大";
                var option=new ToolStripMenuItem(label+"    "+v);
                option.Tag=v;option.Click+=delegate{ResizeTo(v);};size.DropDownItems.Add(option);
            }
            menu.Items.Add(size);
            top=Item("总在最前",delegate{TopMost=!TopMost;Remember();});
            pass=Item("鼠标穿透",delegate{Through(!passthrough);});
            menu.Items.Add(new ToolStripSeparator());
            Item("回到右下角",ReturnHome);
            visible=Item("暂时隐藏",HideOrShow);
            var quit=new ToolStripMenuItem("退出大肥鱼");quit.Click+=delegate{Close();};menu.Items.Add(quit);
            menu.Opening+=delegate
            {
                roam.Checked=pet.Roam;play.Checked=pet.Playful;pass.Checked=passthrough;top.Checked=TopMost;
                size.Text="大小    "+logicalHeight;
                foreach(ToolStripMenuItem v in size.DropDownItems)v.Checked=((int)v.Tag==logicalHeight);
                nap.Text=pet.Sleeping?"叫醒她":"睡一会儿";visible.Text=Visible?"暂时隐藏":"显示大肥鱼";
                stroll.Enabled=!pet.Walking;
            };
            menu.Closed+=delegate{pet.Touch();};
        }
        void DrawNow(bool force)
        {
            if(!started || closed || !Visible || !IsHandleCreated)return;
            string key=pet.Frame;
            Point position=new Point(pet.Left,pet.Top);
            bool change=force || key!=lastFrame || pet.Effects || hadEffects;
            if(!change && position==origin)return;
            layer.SizeFor(pet);
            if(change)art.Paint(layer.Surface,pet);
            layer.Present(Handle,pet);
            hadEffects=pet.Effects;lastFrame=key;origin=position;lastPaint=pet.Time;
        }
        bool hadEffects;
        void OnTick(object sender,EventArgs e)
        {
            double now=clock.Elapsed.TotalSeconds;
            double dt=Life.Clamp(now-last,0,.15);last=now;
            if(awaken.WaitOne(0)){if(menu.Visible)menu.Close();ReturnHome();return;}
            if(!Visible || menu.Visible)return;
            if(pressed && (Control.MouseButtons & MouseButtons.Left)==0)CancelPress();
            if(pressed && !dragging)return;
            Point pointer=Cursor.Position;
            if(dragging)Follow(pointer);
            if(now>checkAt && !dragging)
            {
                checkAt=now+2;
                Point p=Ground;var screen=Screen.FromPoint(p);
                double s=ScaleAt(p);
                double expected=Math.Max(.12,Math.Min(Math.Min(screen.WorkingArea.Width/540.0,screen.WorkingArea.Height/518.0),s));
                if(screen.WorkingArea!=pet.Area || Math.Abs(expected-pet.Scale)>.001)
                {
                    if(pet.Walking)pet.Action("idle");
                    pet.Place(screen.WorkingArea,s,p.X,p.Y);
                    DrawNow(true);
                }
            }
            pet.Step(dt,pointer);
            if(pet.State=="sleep")timer.Interval=65;
            else if(pet.State=="idle" && !pet.Effects)timer.Interval=33;
            else timer.Interval=20;
            if(pet.State!="idle" || !pet.Effects || pet.Time-lastPaint>.032 || hadEffects!=pet.Effects)
                DrawNow(false);
        }
        protected override void WndProc(ref Message m)
        {
            if(m.Msg==0x21){m.Result=new IntPtr(3);return;} // MA_NOACTIVATE
            if(m.Msg==0x84 && started && !pressed)
            {
                long xy=m.LParam.ToInt64();
                int x=(short)(xy&65535),y=(short)((xy>>16)&65535);
                if(passthrough || !layer.Solid(x-pet.Left,y-pet.Top))
                {m.Result=new IntPtr(-1);return;}
                m.Result=new IntPtr(1);return;
            }
            if(m.Msg==0x20a && started && !passthrough && !pressed)
            {
                int d=(short)((m.WParam.ToInt64()>>16)&65535);
                if(d!=0)ResizeTo(logicalHeight+(d>0?16:-16));
                m.Result=IntPtr.Zero;return;
            }
            base.WndProc(ref m);
        }
        void BeginPress(Point pointer)
        {
            double seconds=clock.Elapsed.TotalSeconds;
            twice=clickTime>=0 && seconds-clickTime<SystemInformation.DoubleClickTime/1000.0 &&
                Math.Abs(pointer.X-lastClick.X)<=SystemInformation.DoubleClickSize.Width &&
                Math.Abs(pointer.Y-lastClick.Y)<=SystemInformation.DoubleClickSize.Height;
            pressed=true;dragging=false;down=pointer;
            grabX=(pet.X-down.X)/pet.Scale;grabY=(pet.Y-down.Y)/pet.Scale;
            Capture=true;
        }
        void Follow(Point pointer)
        {
            if(!pressed)return;
            if(!dragging)
            {
                int delta=Math.Abs(pointer.X-down.X)+Math.Abs(pointer.Y-down.Y);
                if(delta<Math.Max(5,5*pet.Scale))return;
                dragging=true;pet.Action("held");clickTime=-1;
            }
            var screen=Screen.FromPoint(pointer);
            double s=pet.Scale;
            if(screen.WorkingArea!=pet.Area)s=ScaleAt(pointer);
            pet.Place(screen.WorkingArea,s,pointer.X+grabX*s,pointer.Y+grabY*s);
        }
        void Release(Point pointer)
        {
            if(!pressed)return;
            Follow(pointer);
            bool moved=dragging;
            pressed=dragging=false;Capture=false;
            if(moved){pet.Action("idle");Remember();}
            else
            {
                lastClick=pointer;clickTime=twice?-1:clock.Elapsed.TotalSeconds;
                pet.Click(pet.Local(down),twice);
            }
            DrawNow(true);
        }
        void CancelPress()
        {
            if(!pressed)return;
            if(dragging)pet.Action("idle");
            pressed=dragging=false;Capture=false;
        }
        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            if(e.Button==MouseButtons.Left && !passthrough && !menu.Visible)BeginPress(Cursor.Position);
        }
        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            if(pressed){Follow(Cursor.Position);if(dragging)DrawNow(false);}
        }
        protected override void OnMouseUp(MouseEventArgs e)
        {
            base.OnMouseUp(e);
            if(e.Button==MouseButtons.Left)Release(Cursor.Position);
            if(e.Button==MouseButtons.Right && !passthrough)
            {
                CancelPress();menu.Show(Cursor.Position);
            }
        }
        void VerifyVisible()
        {
            var report=new StringBuilder();
            try
            {
                pet.Action("idle");DrawNow(true);
                Win.Rect bounds;
                bool visibleNow=Win.IsWindowVisible(Handle) && Win.GetWindowRect(Handle,out bounds);
                if(!visibleNow)throw new Exception("Window not visible");
                Win.GetWindowRect(Handle,out bounds);
                int flags=Win.Style(Handle,Win.EXSTYLE),required=Win.Layered|Win.NoActivate|Win.Tool;
                Checks.Ensure((flags&required)==required,"overlay flags");
                Checks.Ensure(Math.Abs(bounds.L-pet.Left)<=1 && Math.Abs(bounds.T-pet.Top)<=1 &&
                    bounds.R-bounds.L==layer.Surface.Width && bounds.B-bounds.T==layer.Surface.Height,"layer coordinates");
                Checks.Ensure(!layer.Solid(0,0) && layer.Solid(Life.Round(268*pet.Scale),Life.Round(262*pet.Scale)),"alpha hit test");
                report.AppendLine("Window, alpha, bounds and no-activation flags OK");
                report.AppendLine("Size "+layer.Surface.Size+"  area "+pet.Area+"  height "+logicalHeight);
                Through(true);Checks.Ensure((Win.Style(Handle,Win.EXSTYLE)&Win.Through)!=0,"pass on");
                Through(false);Checks.Ensure((Win.Style(Handle,Win.EXSTYLE)&Win.Through)==0,"pass off");
                Checks.Ensure(tray.Visible && menu.Items.Count>10,"tray");
                pet.PresentStar();pet.Step(1.5,Point.Empty);DrawNow(true);
                pet.Click(pet.Bubble,false);pet.Step(.4,Point.Empty);DrawNow(true);
                Checks.Ensure(pet.State=="hop" && pet.Sparkling,"star game");
                report.AppendLine("Pass-through toggle, tray setup, menu and star event OK");
                report.AppendLine("PASS");
            }
            catch(Exception ex){report.AppendLine(ex.ToString());}
            Program.Report("live-check.txt",report.ToString());
        }
        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            base.OnFormClosing(e);
            if(!e.Cancel)Remember();
        }
        protected override void Dispose(bool disposing)
        {
            if(disposing && !closed)
            {
                closed=true;timer.Stop();timer.Dispose();
                tray.Visible=false;tray.Dispose();menu.Dispose();layer.Dispose();atlas.Dispose();
            }
            base.Dispose(disposing);
        }
    }
}
