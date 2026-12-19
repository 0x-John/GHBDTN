using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace LayoutFlow {
    // A window region can only keep or discard a whole pixel. Use a premultiplied
    // 32-bit surface so Windows can composite partial edge coverage over any app.
    internal sealed class PopupSurface {
        const int Layered=0x80000;
        [StructLayout(LayoutKind.Sequential)]
        struct Header {
            public int Size,Width,Height;
            public ushort Planes,Bits;
            public int Compression,Bytes,X,Y,Used,Important;
        }
        [StructLayout(LayoutKind.Sequential,Pack=1)]
        struct Blend {public byte Operation,Flags,Opacity,Format;}
        [DllImport("gdi32.dll")] static extern IntPtr CreateCompatibleDC(IntPtr dc);
        [DllImport("gdi32.dll")] static extern bool DeleteDC(IntPtr dc);
        [DllImport("gdi32.dll")] static extern IntPtr SelectObject(IntPtr dc,IntPtr obj);
        [DllImport("gdi32.dll")] static extern bool DeleteObject(IntPtr obj);
        [DllImport("gdi32.dll")] static extern IntPtr CreateDIBSection(IntPtr dc,ref Header info,uint usage,out IntPtr bits,IntPtr section,uint offset);
        [DllImport("user32.dll",SetLastError=true)] static extern bool UpdateLayeredWindow(IntPtr hwnd,IntPtr screen,IntPtr position,ref Size size,IntPtr source,ref Point origin,uint key,ref Blend blend,uint flags);
        [DllImport("user32.dll")] static extern bool SetLayeredWindowAttributes(IntPtr hwnd,uint color,byte alpha,uint flags);
        [DllImport("user32.dll")] static extern bool IsWindowVisible(IntPtr hwnd);

        internal static CreateParams Configure(CreateParams cp){
            cp.ExStyle|=Layered;
            cp.ClassStyle&=~0x20000; // Rectangular CS_DROPSHADOW does not follow the alpha contour.
            return cp;
        }
        bool painting,fallback;
        int[] pixels,corner;
        int extent,stroke;
        internal bool Fallback{get{return fallback;}}
        internal int Frames{get;private set;}
        internal int LastError{get;private set;}
        internal void Reset(){fallback=false;LastError=0;Frames=0;}

        // Cache one quadrant. Supersample only the corner band, never the text or icons.
        void PrepareCorner(int r,int thickness){
            if(extent==r&&stroke==thickness&&corner!=null)return;
            extent=r;stroke=thickness;corner=new int[r*r];
            const int n=12,area=n*n;
            var edge=DesktopTheme.Edge;var face=DesktopTheme.Paper;
            for(int y=0;y<r;y++)for(int x=0;x<r;x++){
                int outside=0,inside=0;
                for(int v=0;v<n;v++)for(int u=0;u<n;u++){
                    double dx=r-x-(u+.5)/n,dy=r-y-(v+.5)/n,d=dx*dx+dy*dy;
                    if(d>=r*r)outside++;
                    else if(d<(r-stroke)*(r-stroke))inside++;
                }
                int line=area-outside-inside;
                int a=(255*(area-outside)+area/2)/area;
                int red=(edge.R*line+face.R*inside+area/2)/area;
                int green=(edge.G*line+face.G*inside+area/2)/area;
                int blue=(edge.B*line+face.B*inside+area/2)/area;
                corner[y*r+x]=(a<<24)|(red<<16)|(green<<8)|blue;
            }
        }
        void Prepare(Control owner,int radius,float scale){
            int w=owner.Width,h=owner.Height;
            int r=Math.Min(radius,Math.Min(w,h)/2);
            PrepareCorner(r,Math.Max(1,(int)Math.Round(scale)));
            if(pixels==null||pixels.Length!=w*h)pixels=new int[w*h];
            // WinForms and GDI text drawing do not preserve alpha. Keep the interior
            // fully opaque, including every glyph, before setting the four edges.
            using(var rgb=new Bitmap(w,h,PixelFormat.Format32bppRgb)){
                owner.DrawToBitmap(rgb,new Rectangle(0,0,w,h));
                var src=rgb.LockBits(new Rectangle(0,0,w,h),ImageLockMode.ReadOnly,rgb.PixelFormat);
                try{Marshal.Copy(src.Scan0,pixels,0,pixels.Length);}finally{rgb.UnlockBits(src);}
            }
            int border=DesktopTheme.Edge.ToArgb();
            for(int i=0;i<pixels.Length;i++)pixels[i]|=unchecked((int)0xff000000);
            for(int i=0;i<stroke;i++){
                for(int x=r;x<w-r;x++)pixels[i*w+x]=pixels[(h-i-1)*w+x]=border;
                for(int y=r;y<h-r;y++)pixels[y*w+i]=pixels[y*w+w-i-1]=border;
            }
            for(int y=0;y<r;y++)for(int x=0;x<r;x++){
                int top=y*w,bottom=(h-y-1)*w,right=w-x-1;
                pixels[top+x]=pixels[top+right]=pixels[bottom+x]=pixels[bottom+right]=corner[y*r+x];
            }
        }
        internal Bitmap Snapshot(Control owner){
            int w=owner.Width,h=owner.Height;
            if(pixels==null||pixels.Length!=w*h)throw new InvalidOperationException("No matching composited frame");
            var frame=new Bitmap(w,h,PixelFormat.Format32bppPArgb);
            var dst=frame.LockBits(new Rectangle(0,0,w,h),ImageLockMode.WriteOnly,frame.PixelFormat);
            try{Marshal.Copy(pixels,0,dst.Scan0,pixels.Length);}finally{frame.UnlockBits(dst);}
            return frame;
        }
        internal void Present(Control owner,int radius,float scale,bool force=false){
            if(painting||fallback||owner.IsDisposed||!owner.IsHandleCreated||owner.Width<4||owner.Height<4)return;
            var hwnd=owner.Handle;
            if(!force&&!IsWindowVisible(hwnd))return;
            painting=true;
            try{
                Prepare(owner,radius,scale);
                if(Upload(hwnd,owner.Size)){Frames++;return;}
                // If the compositor rejects a layered surface keep native input and
                // the standard opaque paint path available, with square corners.
                fallback=true;
                SetLayeredWindowAttributes(hwnd,0,255,2);
                owner.Invalidate();
            }finally{painting=false;}
        }
        bool Upload(IntPtr hwnd,Size size){
            var header=new Header{Size=40,Width=size.Width,Height=-size.Height,Planes=1,Bits=32};
            IntPtr dc=CreateCompatibleDC(IntPtr.Zero),dib=IntPtr.Zero,old=IntPtr.Zero,bits;
            if(dc==IntPtr.Zero)return false;
            try{
                dib=CreateDIBSection(dc,ref header,0,out bits,IntPtr.Zero,0);
                if(dib==IntPtr.Zero||bits==IntPtr.Zero)return false;
                old=SelectObject(dc,dib);
                if(old==IntPtr.Zero||old==new IntPtr(-1))return false;
                Marshal.Copy(pixels,0,bits,pixels.Length);
                var blend=new Blend{Opacity=255,Format=1};
                var origin=Point.Empty;
                bool ok=UpdateLayeredWindow(hwnd,IntPtr.Zero,IntPtr.Zero,ref size,dc,ref origin,0,ref blend,2);
                if(!ok)LastError=Marshal.GetLastWin32Error();
                return ok;
            }finally{
                if(old!=IntPtr.Zero&&old!=new IntPtr(-1))SelectObject(dc,old);
                if(dib!=IntPtr.Zero)DeleteObject(dib);
                DeleteDC(dc);
            }
        }
    }
}
