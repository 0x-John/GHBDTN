using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
namespace LayoutFlow {
    // Visual tokens sampled from the user's reference. No external themes or UI libraries.
    internal static class DesktopTheme {
        internal static readonly Color Paper=Color.FromArgb(252,253,255),Sidebar=Color.FromArgb(246,248,252),Well=Color.FromArgb(242,246,251);
        internal static readonly Color Ink=Color.FromArgb(12,20,39),Ink2=Color.FromArgb(43,54,76),Muted=Color.FromArgb(82,98,124);
        internal static readonly Color Rule=Color.FromArgb(231,237,246),Edge=Color.FromArgb(197,210,229),Accent=Color.FromArgb(0,97,225);
        internal static readonly Color AccentHover=Color.FromArgb(0,79,192),Selected=Color.FromArgb(228,238,255),Hover=Color.FromArgb(237,243,252);
        internal static readonly Color AccentInk=Color.White,Focus=Accent,KeyFace=Color.FromArgb(251,253,255),KeyEdge=Edge;
        internal static readonly Color Green=Color.FromArgb(45,168,83),GreenWell=Color.FromArgb(226,245,235),GreenInk=Color.FromArgb(26,128,65);
        internal static readonly Color Error=Color.FromArgb(185,52,52),Off=Color.FromArgb(169,181,200);
        internal static readonly string Family=ChooseFamily();
        static string ChooseFamily(){foreach(var f in FontFamily.Families)if(f.Name=="Segoe UI Variable Text")return f.Name;return "Segoe UI";}
        internal static Font TextFont(float points,float zoom,FontStyle style){return new Font(Family,points*zoom,style,GraphicsUnit.Point);}
        internal static Font Body {get{return TextFont(11,1,FontStyle.Regular);}}
        internal static Font Small {get{return TextFont(10,1,FontStyle.Regular);}}
        internal static Font Heading {get{return TextFont(17.5f,1,FontStyle.Bold);}}
        internal static Font Section {get{return TextFont(16,1,FontStyle.Bold);}}
        internal static GraphicsPath Round(RectangleF r,float radius){
            var p=new GraphicsPath();float d=Math.Min(Math.Max(radius*2,1),Math.Min(r.Width,r.Height));
            if(r.Width<=0 || r.Height<=0)return p;
            p.AddArc(r.X,r.Y,d,d,180,90);p.AddArc(r.Right-d,r.Y,d,d,270,90);p.AddArc(r.Right-d,r.Bottom-d,d,d,0,90);p.AddArc(r.X,r.Bottom-d,d,d,90,90);p.CloseFigure();return p;
        }
        internal static void Text(Graphics g,string text,Font font,Rectangle r,Color color,TextFormatFlags flags){TextRenderer.DrawText(g,text,font,r,color,flags|TextFormatFlags.NoPrefix|TextFormatFlags.NoPadding|TextFormatFlags.PreserveGraphicsClipping);}
    }
}
