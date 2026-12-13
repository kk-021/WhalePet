using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.ComponentModel;
using System.Runtime.InteropServices;

namespace Tide
{
    internal static class Win
    {
        public const int Layered=0x80000, NoActivate=0x8000000, Tool=0x80, Through=0x20;
        public const int EXSTYLE=-20;
        [StructLayout(LayoutKind.Sequential)]
        internal struct Header
        {
            public uint size;
            public int w,h;
            public ushort planes,bits;
            public uint format,bytes;
            public int x,y;
            public uint used,important;
        }
        [StructLayout(LayoutKind.Sequential,Pack=1)]
        internal struct Blend {public byte op, flags, alpha, mode;}
        [DllImport("gdi32.dll",SetLastError=true)]internal static extern IntPtr CreateCompatibleDC(IntPtr source);
        [DllImport("gdi32.dll",SetLastError=true)]internal static extern IntPtr CreateDIBSection(IntPtr dc,ref Header info,uint usage,out IntPtr address,IntPtr section,uint offset);
        [DllImport("gdi32.dll")]internal static extern IntPtr SelectObject(IntPtr dc,IntPtr obj);
        [DllImport("gdi32.dll")]internal static extern bool DeleteObject(IntPtr obj);
        [DllImport("gdi32.dll")]internal static extern bool DeleteDC(IntPtr dc);
        [DllImport("user32.dll",SetLastError=true)]internal static extern bool UpdateLayeredWindow(IntPtr hwnd,IntPtr destination,ref Point pos,ref Size size,IntPtr dc,ref Point origin,uint key,ref Blend alpha,uint mode);
        [DllImport("user32.dll",EntryPoint="GetWindowLongW")]internal static extern int Style(IntPtr hwnd,int index);
        [DllImport("user32.dll",EntryPoint="SetWindowLongW",SetLastError=true)]internal static extern int SetStyle(IntPtr hwnd,int index,int value);
        [DllImport("user32.dll")]internal static extern bool SetProcessDPIAware();
        [DllImport("user32.dll")]internal static extern bool SetProcessDpiAwarenessContext(IntPtr mode);
        [DllImport("user32.dll")]internal static extern IntPtr MonitorFromPoint(Point p,int flags);
        [DllImport("shcore.dll")]internal static extern int GetDpiForMonitor(IntPtr monitor,int type,out uint x,out uint y);
        [DllImport("user32.dll")]internal static extern bool IsWindowVisible(IntPtr handle);
        [DllImport("user32.dll")]internal static extern bool GetWindowRect(IntPtr handle,out Rect r);
        [DllImport("user32.dll")]internal static extern int GetGuiResources(IntPtr process,int kind);
        [StructLayout(LayoutKind.Sequential)]
        internal struct Rect{ public int L,T,R,B; }
        public static void DPI()
        {
            try{if(SetProcessDpiAwarenessContext(new IntPtr(-4)))return;}catch(EntryPointNotFoundException){}
            SetProcessDPIAware();
        }
        public static double Density(Point location)
        {
            try
            {
                uint x,y;
                if(GetDpiForMonitor(MonitorFromPoint(location,2),0,out x,out y)==0 && x>0)return x/96.0;
            }
            catch(EntryPointNotFoundException){}catch(DllNotFoundException){}
            using(Graphics g=Graphics.FromHwnd(IntPtr.Zero))return g.DpiX/96.0;
        }
    }
    // One premultiplied top-down DIB shared by GDI+ and the Win32 compositor.
    internal sealed class Layer : IDisposable
    {
        IntPtr dc,bitmap,old,pixels;
        public Bitmap Surface;
        public void SizeFor(Life p)
        {
            int w=Life.Round(p.Scale*Life.Width),h=Life.Round(p.Scale*Life.Panel);
            if(Surface!=null && Surface.Width==w && Surface.Height==h)return;
            Dispose();
            dc=Win.CreateCompatibleDC(IntPtr.Zero);
            Win.Header header=new Win.Header{size=(uint)Marshal.SizeOf(typeof(Win.Header)),w=w,h=-h,planes=1,bits=32};
            bitmap=Win.CreateDIBSection(dc,ref header,0,out pixels,IntPtr.Zero,0);
            if(bitmap==IntPtr.Zero)throw new Win32Exception(Marshal.GetLastWin32Error());
            old=Win.SelectObject(dc,bitmap);
            Surface=new Bitmap(w,h,w*4,PixelFormat.Format32bppPArgb,pixels);
        }
        public bool Solid(int x,int y)
        {
            return Surface!=null && x>=0 && y>=0 && x<Surface.Width && y<Surface.Height &&
                Marshal.ReadByte(pixels,(y*Surface.Width+x)*4+3)>=49;
        }
        public void Present(IntPtr hwnd, Life p)
        {
            Point dst=new Point(p.Left,p.Top),src=Point.Empty;
            Size size=Surface.Size;
            Win.Blend alpha=new Win.Blend{alpha=255,mode=1};
            if(!Win.UpdateLayeredWindow(hwnd,IntPtr.Zero,ref dst,ref size,dc,ref src,0,ref alpha,2))
                throw new Win32Exception(Marshal.GetLastWin32Error());
        }
        public void Dispose()
        {
            if(Surface!=null){Surface.Dispose();Surface=null;}
            if(dc!=IntPtr.Zero)
            {
                if(old!=IntPtr.Zero)Win.SelectObject(dc,old);
                if(bitmap!=IntPtr.Zero)Win.DeleteObject(bitmap);
                Win.DeleteDC(dc);
                old=bitmap=dc=pixels=IntPtr.Zero;
            }
        }
    }
}
