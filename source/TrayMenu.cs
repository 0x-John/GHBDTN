using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace LayoutFlow {
    // Keep native menu navigation, dismissal and NotifyIcon screen positioning.
    internal sealed class TrayMenu : ContextMenuStrip {
        sealed class Command : ToolStripMenuItem {
            internal Glyph Symbol;
            internal Command(string text,Glyph symbol,Action action):base(text){
                Symbol=symbol;AutoSize=false;Margin=Padding.Empty;Padding=Padding.Empty;
                Click+=delegate{action();};
            }
            protected override void OnPaint(PaintEventArgs e){
                var menu=(TrayMenu)Owner;
                var g=e.Graphics;g.SmoothingMode=SmoothingMode.AntiAlias;
                // Native menu layout includes a system gutter. Centre the painted content in
                // the menu itself while keeping the entire command row clickable.
                int offset=menu.U(6)-Bounds.Left, rowWidth=menu.ClientSize.Width-2*menu.U(6);
                bool hot=Enabled&&(Selected||Pressed);
                Color ink=!Enabled?DesktopTheme.Muted:hot?DesktopTheme.Accent:DesktopTheme.Ink;
                if(hot){
                    using(var row=DesktopTheme.Round(new RectangleF(offset,0,rowWidth,Height),menu.U(8)))
                    using(var brush=new SolidBrush(DesktopTheme.Selected))g.FillPath(brush,row);
                }
                int icon=menu.U(20),x=menu.U(44);
                Icons.Draw(g,Symbol,new RectangleF(offset+menu.U(12),(Height-icon)/2f,icon,icon),hot||!Enabled?ink:DesktopTheme.Ink2);
                DesktopTheme.Text(g,Text,Font,new Rectangle(offset+x,0,rowWidth-x-menu.U(12),Height),ink,
                    TextFormatFlags.VerticalCenter|TextFormatFlags.SingleLine);
            }
        }
        sealed class FlatMenuRenderer : ToolStripRenderer {
            protected override void OnRenderToolStripBackground(ToolStripRenderEventArgs e){
                e.Graphics.Clear(DesktopTheme.Paper);
            }
            protected override void OnRenderToolStripBorder(ToolStripRenderEventArgs e){
                var menu=(TrayMenu)e.ToolStrip;
                if(menu.surface.Fallback)using(var edge=new Pen(DesktopTheme.Edge))
                    e.Graphics.DrawRectangle(edge,0,0,menu.Width-1,menu.Height-1);
            }
            protected override void OnRenderSeparator(ToolStripSeparatorRenderEventArgs e){
                var menu=(TrayMenu)e.ToolStrip;int pad=menu.U(10),y=e.Item.Height/2;
                using(var line=new Pen(DesktopTheme.Rule,menu.scale))e.Graphics.DrawLine(line,pad,y,e.Item.Width-pad,y);
            }
        }
        readonly Command open,toggle,exit;
        readonly ToolStripSeparator separator=new ToolStripSeparator{AutoSize=false,Margin=Padding.Empty};
        float scale=1;
        int U(float n){return (int)Math.Round(n*scale);}
        public override Rectangle DisplayRectangle{
            get{
                int pad=U(6);
                return new Rectangle(pad,pad,Math.Max(1,Width-pad*2),Math.Max(1,Height-pad*2));
            }
        }
        internal TrayMenu(Action reveal,Action change,Action quit){
            ShowImageMargin=ShowCheckMargin=ShowItemToolTips=false;
            BackColor=DesktopTheme.Paper;Renderer=new FlatMenuRenderer();
            open=new Command("Открыть GHBDTN",Glyph.Window,reveal);
            toggle=new Command("Приостановить",Glyph.Pause,change);
            exit=new Command("Завершить работу",Glyph.Power,quit);
            Items.AddRange(new ToolStripItem[]{open,toggle,separator,exit});
        }
        internal void Style(Font font,float factor){
            SuspendLayout();scale=factor;Font=font;
            int w=U(216),h=Math.Max(U(40),font.Height+U(14));
            foreach(Command c in new[]{open,toggle,exit}){
                int text=TextRenderer.MeasureText(c.Text,font,Size.Empty,TextFormatFlags.NoPadding|TextFormatFlags.SingleLine).Width;
                w=Math.Max(w,text+U(64));
            }
            Padding=new Padding(U(6));
            foreach(var c in new[]{open,toggle,exit})c.Size=new Size(w+Padding.Horizontal-U(2),h);
            separator.Size=new Size(w,U(11));
            AutoSize=false;Size=new Size(w+Padding.Horizontal,h*3+separator.Height+Padding.Vertical);
            ResumeLayout(true);
        }
        internal readonly PopupSurface surface=new PopupSurface();
        protected override CreateParams CreateParams{get{return PopupSurface.Configure(base.CreateParams);}}
        protected override void OnHandleCreated(EventArgs e){
            surface.Reset();base.OnHandleCreated(e);
        }
        protected override void OnOpened(EventArgs e){
            base.OnOpened(e);surface.Present(this,U(12),scale,true);
        }
        protected override void WndProc(ref Message m){
            base.WndProc(ref m);
            if(m.Msg==0x000f)surface.Present(this,U(12),scale);
        }
        internal Bitmap RenderFrame(){return surface.Snapshot(this);}
        internal void UpdateState(bool running,bool available){
            var symbol=running?Glyph.Pause:Glyph.Resume;
            if(toggle.Symbol!=symbol){
                toggle.Symbol=symbol;toggle.Text=running?"Приостановить":"Продолжить";
                toggle.Invalidate();
            }
            toggle.Enabled=available;
        }
    }
}
