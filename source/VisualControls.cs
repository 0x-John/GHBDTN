using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace LayoutFlow {
    internal sealed class ReferenceLabel : Label {
        protected override void OnPaintBackground(PaintEventArgs e){e.Graphics.Clear(BackColor);}
        protected override void OnPaint(PaintEventArgs e){
            var flags=TextFormatFlags.WordBreak;
            if(TextAlign==ContentAlignment.MiddleCenter)flags|=TextFormatFlags.HorizontalCenter;
            if(TextAlign==ContentAlignment.MiddleLeft||TextAlign==ContentAlignment.MiddleCenter)flags|=TextFormatFlags.VerticalCenter;
            DesktopTheme.Text(e.Graphics,Text,Font,ClientRectangle,ForeColor,flags);
        }
    }
    internal enum Glyph {None,Overview,Window,Pause,Resume,Power,Erase,Keyboard,Settings,Info,Bolt,Shield,Bars,Refresh,Tray,Minimize,Maximize,Restore,Close}
    internal static class Icons {
        internal static void Draw(Graphics g,Glyph kind,RectangleF box,Color ink) {
            var saved=g.Save();g.TranslateTransform(box.X,box.Y);g.ScaleTransform(box.Width/24f,box.Height/24f);
            g.SmoothingMode=SmoothingMode.AntiAlias;
            using(var p=new Pen(ink,kind==Glyph.Minimize||kind==Glyph.Maximize||kind==Glyph.Close||kind==Glyph.Restore?1.65f:2f))using(var b=new SolidBrush(ink)) {
                p.StartCap=p.EndCap=LineCap.Round;p.LineJoin=LineJoin.Round;
                switch(kind) {
                    case Glyph.Keyboard:
                        using(var r=DesktopTheme.Round(new RectangleF(2,4,20,16),2))g.DrawPath(p,r);
                        for(int row=0;row<2;row++)for(int col=0;col<5;col++)g.FillRectangle(b,5+col*3,7+row*4,1.3f,1.3f);
                        g.DrawLine(p,7,16,17,16);break;
                    case Glyph.Overview:
                        for(int i=0;i<4;i++){
                            float x=2.5f+(i%2)*11,y=2.5f+(i/2)*11;
                            using(var tile=DesktopTheme.Round(new RectangleF(x,y,8,8),2.1f))g.DrawPath(p,tile);
                        }break;
                    case Glyph.Settings:
                        g.DrawLine(p,2.5f,7,5,7);g.DrawLine(p,11,7,21.5f,7);
                        g.DrawEllipse(p,5,4,6,6);
                        g.DrawLine(p,2.5f,17,13,17);g.DrawLine(p,19,17,21.5f,17);
                        g.DrawEllipse(p,13,14,6,6);break;
                    case Glyph.Info:
                        g.DrawEllipse(p,2,2,20,20);
                        g.FillEllipse(b,10.6f,6.1f,2.8f,2.8f);
                        g.DrawLine(p,12,11.5f,12,17);break;
                    case Glyph.Shield:
                        using(var path=new GraphicsPath()){
                            path.AddBezier(3.5f,6,3.5f,4.5f,7,5,12,2);
                            path.AddBezier(12,2,17,5,20.5f,4.5f,20.5f,6);
                            path.AddBezier(20.5f,6,21,15,19,19,12,22);
                            path.AddBezier(12,22,5,19,3,15,3.5f,6);
                            path.CloseFigure();g.DrawPath(p,path);
                        }
                        g.DrawLine(p,9,11.5f,15,11.5f);break;
                    case Glyph.Window:
                        using(var frame=DesktopTheme.Round(new RectangleF(2,3.5f,20,17),3))g.DrawPath(p,frame);
                        g.DrawLine(p,2,9,22,9);break;
                    case Glyph.Pause:
                    case Glyph.Resume:
                        g.DrawEllipse(p,2,2,20,20);
                        if(kind==Glyph.Pause){g.DrawLine(p,9.5f,8.5f,9.5f,15.5f);g.DrawLine(p,14.5f,8.5f,14.5f,15.5f);}
                        else g.FillPolygon(b,new[]{new PointF(10,7),new PointF(17.5f,12),new PointF(10,17)});
                        break;
                    case Glyph.Power:
                        g.DrawArc(p,3,3.5f,18,18,-54,288);g.DrawLine(p,12,2,12,11);break;
                    case Glyph.Bolt:g.DrawPolygon(p,new[]{new PointF(14,1),new PointF(4,14),new PointF(11,14),new PointF(10,23),new PointF(21,9),new PointF(14,9)});break;
                    case Glyph.Bars:for(int i=0;i<3;i++){using(var path=DesktopTheme.Round(new RectangleF(3+i*7,13-i*5,3,9+i*5),.5f))g.DrawPath(p,path);}break;
                    case Glyph.Erase:g.DrawPolygon(p,new[]{new PointF(3,14),new PointF(14,3),new PointF(22,11),new PointF(12,21),new PointF(10,21)});g.DrawLine(p,8,9,16,17);g.DrawLine(p,12,21,22,21);break;
                    case Glyph.Refresh:g.DrawArc(p,3,3,18,18,36,292);g.DrawLines(p,new[]{new PointF(21,4),new PointF(21,10),new PointF(15,10)});break;
                    case Glyph.Tray:g.DrawLine(p,3,16,21,16);g.DrawLine(p,12,5,12,20);g.DrawLines(p,new[]{new PointF(8,16),new PointF(12,20),new PointF(16,16)});break;
                    case Glyph.Minimize:g.DrawLine(p,6,12,18,12);break;
                    case Glyph.Maximize:g.DrawRectangle(p,6,6,12,12);break;
                    case Glyph.Restore:g.DrawRectangle(p,5,8,11,11);g.DrawLines(p,new[]{new PointF(8,5),new PointF(19,5),new PointF(19,16)});break;
                    case Glyph.Close:g.DrawLine(p,6,6,18,18);g.DrawLine(p,18,6,6,18);break;
                }
            }g.Restore(saved);
        }
        internal static void Logo(Graphics g,Rectangle bounds) {
            var state=g.Save();g.SmoothingMode=SmoothingMode.AntiAlias;
            g.TranslateTransform(bounds.X,bounds.Y);g.ScaleTransform(bounds.Width/64f,bounds.Height/64f);
            using(var shape=DesktopTheme.Round(new RectangleF(0,0,64,64),15))using(var blue=new SolidBrush(Color.FromArgb(0,111,255)))g.FillPath(blue,shape);
            using(var pen=new Pen(Color.White,5)){pen.StartCap=pen.EndCap=LineCap.Round;pen.LineJoin=LineJoin.Round;
                g.DrawLine(pen,18,23,46,23);g.DrawLines(pen,new[]{new PointF(40,17),new PointF(46,23),new PointF(40,29)});
                g.DrawLine(pen,46,41,18,41);g.DrawLines(pen,new[]{new PointF(24,35),new PointF(18,41),new PointF(24,47)});
            }g.Restore(state);
        }
    }
    // Full, opaque painting on a plain Control. There is no native Button/CheckBox layer underneath.
    internal class SurfaceButton : Control {
        internal Glyph Icon;
        internal bool Navigation,Primary,Caption,Destructive;
        internal bool Selected {get{return selected;}set{selected=value;Invalidate();}}
        bool selected,hover,pressed;
        internal float ScaleFactor=1;
        internal SurfaceButton(){SetStyle(ControlStyles.UserPaint|ControlStyles.AllPaintingInWmPaint|ControlStyles.OptimizedDoubleBuffer|ControlStyles.ResizeRedraw|ControlStyles.Selectable,true);TabStop=true;Cursor=Cursors.Hand;AccessibleRole=AccessibleRole.PushButton;}
        protected override void OnPaintBackground(PaintEventArgs e){e.Graphics.Clear(RoundPanel.Background(Parent));}
        protected override void OnMouseEnter(EventArgs e){hover=true;Invalidate();base.OnMouseEnter(e);}
        protected override void OnMouseLeave(EventArgs e){hover=pressed=false;Invalidate();base.OnMouseLeave(e);}
        protected override void OnMouseDown(MouseEventArgs e){if(e.Button==MouseButtons.Left){Focus();pressed=true;Invalidate();}base.OnMouseDown(e);}
        protected override void OnMouseUp(MouseEventArgs e){pressed=false;Invalidate();base.OnMouseUp(e);}
        protected override void OnGotFocus(EventArgs e){Invalidate();base.OnGotFocus(e);}
        protected override void OnLostFocus(EventArgs e){pressed=false;Invalidate();base.OnLostFocus(e);}
        protected override bool IsInputKey(Keys key){return key==Keys.Space || key==Keys.Enter || (Navigation && (key==Keys.Up||key==Keys.Down||key==Keys.Home||key==Keys.End)) || base.IsInputKey(key);}
        protected override void OnKeyDown(KeyEventArgs e){if(e.KeyCode==Keys.Space||e.KeyCode==Keys.Enter){pressed=true;Invalidate();e.Handled=true;}base.OnKeyDown(e);}
        protected override void OnKeyUp(KeyEventArgs e){if(pressed && (e.KeyCode==Keys.Space||e.KeyCode==Keys.Enter)){pressed=false;Invalidate();OnClick(EventArgs.Empty);e.Handled=true;}base.OnKeyUp(e);}
        protected override void OnEnabledChanged(EventArgs e){Invalidate();base.OnEnabledChanged(e);}
        protected override AccessibleObject CreateAccessibilityInstance(){return new ButtonAccessibility(this);}
        sealed class ButtonAccessibility : ControlAccessibleObject {
            readonly SurfaceButton owner;
            internal ButtonAccessibility(SurfaceButton owner):base(owner){this.owner=owner;}
            public override string DefaultAction {get{return "Нажать";}}
            public override void DoDefaultAction(){if(owner.Enabled)owner.OnClick(EventArgs.Empty);}
        }
        protected override void OnPaint(PaintEventArgs e){
            float s=ScaleFactor;var g=e.Graphics;g.SmoothingMode=SmoothingMode.AntiAlias;
            Color fill=Navigation?(Selected?DesktopTheme.Selected:hover?DesktopTheme.Hover:BackColor):Primary?(hover?DesktopTheme.AccentHover:DesktopTheme.Accent):hover?DesktopTheme.Hover:DesktopTheme.KeyFace;
            Color ink=Primary?DesktopTheme.AccentInk:Navigation&&Selected?DesktopTheme.Accent:DesktopTheme.Ink;
            if(pressed)fill=Primary?DesktopTheme.AccentHover:DesktopTheme.Selected;
            if(Destructive)ink=DesktopTheme.Error;
            if(!Enabled){fill=DesktopTheme.Well;ink=DesktopTheme.Muted;}
            if(Caption){fill=hover?(Icon==Glyph.Close?Color.FromArgb(225,55,64):DesktopTheme.Hover):BackColor;if(hover&&Icon==Glyph.Close)ink=Color.White;g.Clear(fill);}
            else using(var path=DesktopTheme.Round(new RectangleF(.6f*s,.6f*s,Width-1.2f*s,Height-1.2f*s),(Navigation?9:12)*s)){
                using(var b=new SolidBrush(fill))g.FillPath(b,path);
                if(!Navigation)using(var p=new Pen(Primary&&Enabled?DesktopTheme.Accent:DesktopTheme.Edge,s*.8f))g.DrawPath(p,path);
            }
            if(Caption)Icons.Draw(g,Icon,new RectangleF((Width-16*s)/2,(Height-16*s)/2,16*s,16*s),ink);
            else {
                float iconSize=(Navigation?22:18)*s;
                int x=(int)(10*s),gap=(int)(8*s);
                if(Icon!=Glyph.None){
                    int tw=TextRenderer.MeasureText(Text,Font,Size.Empty,TextFormatFlags.SingleLine|TextFormatFlags.NoPadding).Width;
                    int ix=Navigation?(Text.Length==0?(int)((Width-iconSize)/2):(int)(14*s)):Math.Max(x,(Width-(int)iconSize-gap-tw)/2);
                    Icons.Draw(g,Icon,new RectangleF(ix,(Height-iconSize)/2,iconSize,iconSize),ink);
                    x=Navigation?(int)(48*s):ix+(int)iconSize+gap;
                }
                var textRect=new Rectangle(x,0,Math.Max(1,Width-x-(int)(10*s)),Height);
                DesktopTheme.Text(g,Text,Font,textRect,ink,TextFormatFlags.VerticalCenter|TextFormatFlags.SingleLine|TextFormatFlags.EndEllipsis|(Icon!=Glyph.None?TextFormatFlags.Left:TextFormatFlags.HorizontalCenter));
            }
            if(Focused && ShowFocusCues)using(var p=new Pen(Primary||Caption&&hover&&Icon==Glyph.Close?Color.White:DesktopTheme.Focus,1.5f*s)){using(var path=DesktopTheme.Round(new RectangleF(4*s,4*s,Width-8*s,Height-8*s),7*s))g.DrawPath(p,path);}
        }
    }
    internal sealed class PowerSwitch : Control {
        bool value,hover,down;
        internal bool Square;
        internal float ScaleFactor=1;
        internal bool Checked {get{return value;}set{if(this.value==value)return;this.value=value;Invalidate();if(CheckedChanged!=null)CheckedChanged(this,EventArgs.Empty);AccessibilityNotifyClients(AccessibleEvents.StateChange,-1);}}
        internal event EventHandler CheckedChanged;
        internal PowerSwitch(){SetStyle(ControlStyles.UserPaint|ControlStyles.AllPaintingInWmPaint|ControlStyles.OptimizedDoubleBuffer|ControlStyles.ResizeRedraw|ControlStyles.Selectable,true);TabStop=true;Cursor=Cursors.Hand;AccessibleName="Автопереключение раскладки";AccessibleRole=AccessibleRole.CheckButton;}
        protected override void OnPaintBackground(PaintEventArgs e){e.Graphics.Clear(RoundPanel.Background(Parent));}
        protected override void OnMouseEnter(EventArgs e){hover=true;Invalidate();base.OnMouseEnter(e);}
        protected override void OnMouseLeave(EventArgs e){hover=false;Invalidate();base.OnMouseLeave(e);}
        protected override void OnClick(EventArgs e){Focus();if(Enabled)Checked=!Checked;base.OnClick(e);}
        protected override bool IsInputKey(Keys key){return key==Keys.Space||key==Keys.Enter||base.IsInputKey(key);}
        protected override void OnKeyDown(KeyEventArgs e){if(e.KeyCode==Keys.Space||e.KeyCode==Keys.Enter){down=true;e.Handled=true;}base.OnKeyDown(e);}
        protected override void OnKeyUp(KeyEventArgs e){if(down && (e.KeyCode==Keys.Space||e.KeyCode==Keys.Enter)){down=false;OnClick(EventArgs.Empty);e.Handled=true;}base.OnKeyUp(e);}
        protected override void OnGotFocus(EventArgs e){Invalidate();base.OnGotFocus(e);}
        protected override void OnLostFocus(EventArgs e){down=false;Invalidate();base.OnLostFocus(e);}
        protected override AccessibleObject CreateAccessibilityInstance(){return new SwitchAccessibility(this);}
        sealed class SwitchAccessibility : ControlAccessibleObject {
            readonly PowerSwitch owner;internal SwitchAccessibility(PowerSwitch owner):base(owner){this.owner=owner;}
            public override AccessibleStates State {get{return base.State|(owner.Checked?AccessibleStates.Checked:AccessibleStates.None);}}
            public override string DefaultAction {get{return "Переключить";}}
            public override void DoDefaultAction(){if(owner.Enabled)owner.OnClick(EventArgs.Empty);}
        }
        protected override void OnPaint(PaintEventArgs e){
            float s=ScaleFactor;var g=e.Graphics;g.SmoothingMode=SmoothingMode.AntiAlias;
            if(Square){
                int textWidth=Math.Max(1,Width-(int)(34*s));
                int textHeight=TextRenderer.MeasureText(Text,Font,new Size(textWidth,int.MaxValue),TextFormatFlags.WordBreak|TextFormatFlags.NoPadding).Height;
                var box=new RectangleF(s,Math.Max(s,(Height-textHeight)/2f+(Font.Height-19*s)/2f),19*s,19*s);
                using(var path=DesktopTheme.Round(box,3*s)){
                    using(var brush=new SolidBrush(Checked?DesktopTheme.Accent:DesktopTheme.KeyFace))g.FillPath(brush,path);
                    using(var pen=new Pen(Checked?DesktopTheme.Accent:DesktopTheme.Muted,s))g.DrawPath(pen,path);
                }
                if(Checked)using(var pen=new Pen(Color.White,1.8f*s)){pen.StartCap=pen.EndCap=LineCap.Round;g.DrawLines(pen,new[]{new PointF(box.X+4*s,box.Y+10*s),new PointF(box.X+8*s,box.Y+14*s),new PointF(box.X+15*s,box.Y+5*s)});}
                DesktopTheme.Text(g,Text,Font,new Rectangle((int)(34*s),0,Math.Max(1,Width-(int)(34*s)),Height),DesktopTheme.Ink2,TextFormatFlags.VerticalCenter|TextFormatFlags.WordBreak);
                if(Focused&&ShowFocusCues)ControlPaint.DrawFocusRectangle(g,new Rectangle(0,0,Width-1,Height-1),DesktopTheme.Accent,BackColor);
                return;
            }
            var r=new RectangleF(3*s,3*s,Width-6*s,Height-6*s);
            using(var shape=DesktopTheme.Round(r,r.Height/2)) {
                using(var b=new SolidBrush(Checked?(hover?DesktopTheme.AccentHover:DesktopTheme.Accent):(hover?DesktopTheme.Muted:DesktopTheme.Off)))g.FillPath(b,shape);
                using(var p=new Pen(Checked?DesktopTheme.Accent:DesktopTheme.Off,.8f*s))g.DrawPath(p,shape);
            }
            float d=r.Height-7*s,x=Checked?r.Right-d-3.5f*s:r.Left+3.5f*s;
            using(var b=new SolidBrush(Color.FromArgb(45,47,83,126)))g.FillEllipse(b,x,r.Top+4.5f*s,d,d);
            using(var b=new SolidBrush(Color.White))g.FillEllipse(b,x,r.Top+3.5f*s,d,d);
            if(Focused&&ShowFocusCues)using(var p=new Pen(DesktopTheme.Accent,s)){using(var outline=DesktopTheme.Round(new RectangleF(s,s,Width-2*s,Height-2*s),Height/2f))g.DrawPath(p,outline);}
        }
    }
    internal class RoundPanel : Panel {
        internal float ScaleFactor=1,Radius=14;
        internal bool Border=true;
        internal Color Surface=DesktopTheme.Paper;
        internal static Color Background(Control parent){
            var panel=parent as RoundPanel;
            return panel!=null?panel.Surface:parent!=null?parent.BackColor:DesktopTheme.Paper;
        }
        internal RoundPanel(){SetStyle(ControlStyles.UserPaint|ControlStyles.AllPaintingInWmPaint|ControlStyles.OptimizedDoubleBuffer|ControlStyles.ResizeRedraw,true);BackColor=DesktopTheme.Paper;}
        protected override void OnPaintBackground(PaintEventArgs e){e.Graphics.Clear(Background(Parent));}
        protected override void OnPaint(PaintEventArgs e){var g=e.Graphics;g.SmoothingMode=SmoothingMode.AntiAlias;using(var path=DesktopTheme.Round(new RectangleF(.5f,.5f,Width-1,Height-1),Radius*ScaleFactor)){using(var b=new SolidBrush(Surface))g.FillPath(b,path);if(Border)using(var p=new Pen(DesktopTheme.Rule,ScaleFactor*.8f))g.DrawPath(p,path);}base.OnPaint(e);}
    }
    internal class FieldFrame : RoundPanel {
        internal bool Invalid;
        internal FieldFrame(){Border=false;Radius=9;Surface=Color.White;}
        internal void Bind(Control child){
            Controls.Add(child);child.BackColor=Surface;
            child.GotFocus+=delegate{Invalidate();};child.LostFocus+=delegate{Invalidate();};
            Click+=delegate{if(child.CanFocus)child.Focus();};
        }
        protected override void OnLayout(LayoutEventArgs e){
            base.OnLayout(e);
            foreach(Control c in Controls)if(c is TextBox && !((TextBox)c).Multiline){
                int x=(int)(12*ScaleFactor);
                c.SetBounds(x,Math.Max(1,(Height-c.Height)/2),Math.Max(1,Width-2*x),c.Height);
            }
        }
        protected override void OnPaint(PaintEventArgs e){
            base.OnPaint(e);float s=ScaleFactor;
            using(var path=DesktopTheme.Round(new RectangleF(s,s,Width-2*s,Height-2*s),Radius*s))
            using(var p=new Pen(Invalid?DesktopTheme.Error:ContainsFocus?DesktopTheme.Focus:DesktopTheme.Edge,(ContainsFocus?1.8f:1)*s))
                e.Graphics.DrawPath(p,path);
        }
    }
    internal sealed class EditorFrame : FieldFrame {
        internal readonly TextBox Editor;
        bool updatingScroll;
        internal EditorFrame(){Radius=12;Editor=new TextBox {Multiline=true,BorderStyle=BorderStyle.None,BackColor=DesktopTheme.Paper,ForeColor=DesktopTheme.Ink,AcceptsReturn=true,MaxLength=int.MaxValue,ScrollBars=ScrollBars.Vertical};Bind(Editor);Editor.TextChanged+=delegate{UpdateScroll();};Editor.SizeChanged+=delegate{UpdateScroll();};Editor.FontChanged+=delegate{UpdateScroll();};Editor.HandleCreated+=delegate{UpdateScroll();};}
        void UpdateScroll(){if(updatingScroll||!Editor.IsHandleCreated)return;updatingScroll=true;try{int lines=Editor.GetLineFromCharIndex(Editor.TextLength)+1;WindowFrame.ShowVerticalScroll(Editor.Handle,lines*Editor.Font.Height>Editor.ClientSize.Height);}finally{updatingScroll=false;}}
        protected override void OnLayout(LayoutEventArgs e){base.OnLayout(e);int x=(int)(18*ScaleFactor),y=(int)(12*ScaleFactor);Editor.SetBounds(x,y,Math.Max(1,Width-2*x),Math.Max(1,Height-2*y));}
    }
    internal sealed class ShortcutGroup : Control {
        internal string KeyText,Explanation;
        internal float ScaleFactor=1;
        internal Font KeyFont;
        internal int LabelOffset;
        internal ShortcutGroup(){
            TabStop=false;AccessibleRole=AccessibleRole.StaticText;
            SetStyle(ControlStyles.UserPaint|ControlStyles.AllPaintingInWmPaint|ControlStyles.OptimizedDoubleBuffer|ControlStyles.ResizeRedraw,true);
            BackColor=DesktopTheme.Paper;
        }
        int U(float n){return (int)Math.Round(n*ScaleFactor);}
        int Measure(string value,Font font){
            return TextRenderer.MeasureText(value,font,Size.Empty,TextFormatFlags.NoPadding|TextFormatFlags.SingleLine).Width;
        }
        internal int CapWidth{get{return Math.Max(U(38),Measure(KeyText,KeyFont)+U(22));}}
        internal int NaturalWidth{get{return CapWidth+U(10)+Measure(Explanation,Font)+U(4);}}
        internal int RequiredWidth{get{return LabelOffset+Measure(Explanation,Font);}}
        protected override void OnPaint(PaintEventArgs e){
            var g=e.Graphics;g.Clear(BackColor);g.SmoothingMode=SmoothingMode.AntiAlias;
            int h=Math.Max(U(29),KeyFont.Height+U(8));
            var rect=new Rectangle(0,(Height-h)/2,CapWidth,h);
            float s=ScaleFactor;
            using(var path=DesktopTheme.Round(new RectangleF(s*.5f,rect.Y+s*.5f,rect.Width-s,h-s),7*s))
            using(var face=new SolidBrush(DesktopTheme.Well))
            using(var edge=new Pen(DesktopTheme.Edge,s)){
                g.FillPath(face,path);g.DrawPath(edge,path);
            }
            var flags=TextFormatFlags.VerticalCenter|TextFormatFlags.SingleLine;
            DesktopTheme.Text(g,KeyText,KeyFont,rect,DesktopTheme.Ink2,flags|TextFormatFlags.HorizontalCenter);
            DesktopTheme.Text(g,Explanation,Font,new Rectangle(LabelOffset,0,Math.Max(1,Width-LabelOffset),Height),DesktopTheme.Muted,flags);
        }
    }
}
