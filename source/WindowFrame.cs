using System;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Windows.Forms;
namespace LayoutFlow {
    internal static class WindowFrame {
        [StructLayout(LayoutKind.Sequential)] struct Point {internal int X,Y;}
        [StructLayout(LayoutKind.Sequential)] struct Rect {internal int Left,Top,Right,Bottom;}
        [StructLayout(LayoutKind.Sequential)] struct MinMax {internal Point Reserved,MaxSize,MaxPosition,MinTrack,MaxTrack;}
        [StructLayout(LayoutKind.Sequential)] struct Monitor {internal int Size;internal Rect Area,Work;internal uint Flags;}
        [StructLayout(LayoutKind.Sequential)] struct Margins {internal int Left,Right,Top,Bottom;}
        [StructLayout(LayoutKind.Sequential)] struct Styles {internal uint Old,New;}
        [DllImport("user32.dll",EntryPoint="SetWindowLongW")] static extern int SetWindowLong(IntPtr window,int index,int value);
        [DllImport("user32.dll")] static extern bool SetWindowPos(IntPtr window,IntPtr after,int x,int y,int width,int height,uint flags);
        [DllImport("user32.dll")] static extern bool GetClientRect(IntPtr window,out Rect rect);
        [DllImport("user32.dll")] static extern bool GetWindowRect(IntPtr window,out Rect rect);
        [DllImport("user32.dll")] static extern bool ReleaseCapture();
        [DllImport("user32.dll")] static extern IntPtr SendMessage(IntPtr window,int message,IntPtr w,IntPtr l);
        [DllImport("user32.dll")] static extern IntPtr MonitorFromWindow(IntPtr window,uint flags);
        [DllImport("user32.dll",CharSet=CharSet.Unicode)] static extern bool GetMonitorInfo(IntPtr monitor,ref Monitor info);
        [DllImport("dwmapi.dll")] static extern int DwmSetWindowAttribute(IntPtr window,int attribute,ref int value,int size);
        [DllImport("dwmapi.dll")] static extern int DwmExtendFrameIntoClientArea(IntPtr window,ref Margins margins);
        [DllImport("user32.dll")] static extern bool SetProcessDpiAwarenessContext(IntPtr context);
        [DllImport("user32.dll")] static extern bool ShowScrollBar(IntPtr window,int bar,bool show);
        [DllImport("user32.dll")] static extern bool PrintWindow(IntPtr window,IntPtr dc,uint flags);
        internal static void CaptureOwnWindow(IntPtr window,Bitmap bitmap){using(var graphics=Graphics.FromImage(bitmap)){IntPtr dc=graphics.GetHdc();try{if(!PrintWindow(window,dc,3))throw new InvalidOperationException("PrintWindow failed");}finally{graphics.ReleaseHdc(dc);}}}
        internal static void ShowVerticalScroll(IntPtr window,bool show){ShowScrollBar(window,1,show);}
        internal static void EnableDpi(){try{if(SetProcessDpiAwarenessContext(new IntPtr(-4)))return;}catch(EntryPointNotFoundException){}Native.SetProcessDPIAware();}
        internal static void StripCaption(IntPtr pointer){var styles=(Styles)Marshal.PtrToStructure(pointer,typeof(Styles));styles.New&=~0x00c00000u;Marshal.StructureToPtr(styles,pointer,false);}
        internal static bool HasCustomFrame(IntPtr window){Rect client,outer;return (Native.GetWindowLong(window,-16)&0x00c00000)==0&&GetClientRect(window,out client)&&GetWindowRect(window,out outer)&&client.Right-client.Left==outer.Right-outer.Left&&client.Bottom-client.Top==outer.Bottom-outer.Top;}
        internal static void StyleWindow(IntPtr window){SetWindowLong(window,-16,Native.GetWindowLong(window,-16)&~0x00c00000);SetWindowPos(window,IntPtr.Zero,0,0,0,0,0x37);try{int round=2;DwmSetWindowAttribute(window,33,ref round,4);int border=-2;DwmSetWindowAttribute(window,34,ref border,4);var margins=new Margins();DwmExtendFrameIntoClientArea(window,ref margins);}catch(DllNotFoundException){}catch(EntryPointNotFoundException){}}
        internal static void Drag(IntPtr window){ReleaseCapture();SendMessage(window,0xa1,new IntPtr(2),IntPtr.Zero);}
        internal static int HitTest(System.Drawing.Point point,Size size,int edge,bool maximized){if(maximized)return 1;bool left=point.X<edge,right=point.X>=size.Width-edge,top=point.Y<edge,bottom=point.Y>=size.Height-edge;if(top)return left?13:right?14:12;if(bottom)return left?16:right?17:15;return left?10:right?11:1;}
        internal static void ApplySuggestedBounds(Form form,IntPtr pointer){var r=(Rect)Marshal.PtrToStructure(pointer,typeof(Rect));form.Bounds=new Rectangle(r.Left,r.Top,r.Right-r.Left,r.Bottom-r.Top);}
        internal static void ConstrainMaximize(IntPtr window,IntPtr pointer){var info=new Monitor {Size=Marshal.SizeOf(typeof(Monitor))};if(!GetMonitorInfo(MonitorFromWindow(window,2),ref info))return;var value=(MinMax)Marshal.PtrToStructure(pointer,typeof(MinMax));value.MaxPosition.X=info.Work.Left-info.Area.Left;value.MaxPosition.Y=info.Work.Top-info.Area.Top;value.MaxSize.X=info.Work.Right-info.Work.Left;value.MaxSize.Y=info.Work.Bottom-info.Work.Top;Marshal.StructureToPtr(value,pointer,false);}
    }
}
