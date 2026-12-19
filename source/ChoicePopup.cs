using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows.Automation;
using System.Windows.Automation.Text;

namespace LayoutFlow {
    // No activation: the editor retains its caret and receives normal typing.
    internal sealed class ChoicePopup : Form {
        internal readonly PopupSurface surface=new PopupSurface();
        readonly Keyboard keyboard;
        readonly System.Windows.Forms.Timer placement=new System.Windows.Forms.Timer{Interval=90};
        int locating;
        readonly System.Windows.Forms.Timer expiry=new System.Windows.Forms.Timer {Interval=200};
        readonly Font title,body,small;
        Keyboard.Offer current;
        float scale=1;
        int hover=-1;
        internal bool Presented {get{return current!=null&&IsHandleCreated&&IsWindowVisible(Handle);}}
        [DllImport("user32.dll")] static extern bool IsWindowVisible(IntPtr window);
        [DllImport("user32.dll")] static extern bool SetWindowPos(IntPtr window,IntPtr after,int x,int y,int width,int height,uint flags);
        [DllImport("user32.dll")] static extern bool ShowWindow(IntPtr window,int command);
        internal ChoicePopup(Keyboard keyboard){
            this.keyboard=keyboard;FormBorderStyle=FormBorderStyle.None;ShowInTaskbar=false;TopMost=true;StartPosition=FormStartPosition.Manual;AutoScaleMode=AutoScaleMode.None;DoubleBuffered=true;BackColor=DesktopTheme.Paper;
            using(var g=CreateGraphics())scale=g.DpiX/96f;
            title=DesktopTheme.TextFont(10,1,FontStyle.Bold);body=DesktopTheme.TextFont(12,1,FontStyle.Regular);small=DesktopTheme.TextFont(9,1,FontStyle.Regular);
            AccessibleName="Варианты исправления";
            placement.Tick+=delegate{placement.Stop();if(current!=null&&!Presented)ShowOffer(current,null);};
            expiry.Tick+=delegate{if(current!=null&&!keyboard.OfferCurrent(current.Id))keyboard.DismissChoice();};
        }
        int U(float x){return (int)Math.Round(x*scale);}
        Rectangle Row(int i){return new Rectangle(U(12),U(44+i*47),Width-U(24),U(41));}
        protected override bool ShowWithoutActivation {get{return true;}}
        protected override CreateParams CreateParams {get{var cp=base.CreateParams;cp.ExStyle|=0x08000000|0x80;return PopupSurface.Configure(cp);}}
        protected override void OnHandleCreated(EventArgs e){surface.Reset();base.OnHandleCreated(e);}
        protected override void WndProc(ref Message m){
            if(m.Msg==0x21){m.Result=new IntPtr(3);return;}
            base.WndProc(ref m);
            if(m.Msg==0x000f)surface.Present(this,U(14),scale);
        }
        internal void Present(Keyboard.Offer offer){
            if(!keyboard.OfferCurrent(offer.Id))return;
            current=offer;placement.Start();
            if(Interlocked.CompareExchange(ref locating,1,0)!=0){ShowOffer(offer,null);return;}
            ThreadPool.QueueUserWorkItem(delegate{
                Rectangle? anchor=null;
                try{
                    var element=AutomationElement.FocusedElement;
                    string id=string.Join(".",Array.ConvertAll(element.GetRuntimeId(),n=>n.ToString()));
                    object pattern;
                    if(element.Current.HasKeyboardFocus&&!element.Current.IsPassword&&id==offer.EditorId&&element.TryGetCurrentPattern(TextPattern.Pattern,out pattern)){
                        var selections=((TextPattern)pattern).GetSelection();
                        if(selections.Length==1&&selections[0].CompareEndpoints(TextPatternRangeEndpoint.Start,selections[0],TextPatternRangeEndpoint.End)==0){var range=selections[0].Clone();range.MoveEndpointByUnit(TextPatternRangeEndpoint.Start,TextUnit.Character,-1);var bounds=range.GetBoundingRectangles();if(bounds.Length>0&&!bounds[0].IsEmpty&&bounds[0].Height>0)anchor=new Rectangle((int)bounds[0].Right,(int)bounds[0].Top,1,(int)bounds[0].Height);}
                    }
                }catch{}
                Interlocked.Exchange(ref locating,0);
                try{BeginInvoke((Action)delegate{if(current!=null&&current.Id==offer.Id&&!Presented&&keyboard.OfferCurrent(offer.Id))ShowOffer(offer,anchor);});}catch(InvalidOperationException){}
            });
        }
        void ShowOffer(Keyboard.Offer offer,Rectangle? anchor){
            if(!keyboard.OfferCurrent(offer.Id))return;
            placement.Stop();current=offer;hover=-1;Size=new Size(U(360),U(104+47*offer.Choices.Length));
            var area=Screen.FromHandle(offer.Window).WorkingArea;Location=new Point(area.Right-Width-U(20),area.Bottom-Height-U(20));
            if(anchor.HasValue&&area.Contains(anchor.Value.Location)){var a=anchor.Value;int y=a.Bottom+U(8);if(y+Height>area.Bottom)y=a.Top-Height-U(8);Location=new Point(Math.Max(area.Left,Math.Min(a.Left,area.Right-Width)),Math.Max(area.Top,Math.Min(y,area.Bottom-Height)));}
            // Form.Show can activate another form in the same WinForms message
            // loop despite ShowWithoutActivation. Present the already-created HWND
            // with SWP_NOACTIVATE so both external editors and the built-in input field keep focus.
            keyboard.ChoiceWindow=Handle;surface.Present(this,U(14),scale,true);SetWindowPos(Handle,new IntPtr(-1),Left,Top,Width,Height,0x50);expiry.Start();Invalidate();
        }
        internal void Dismiss(){placement.Stop();expiry.Stop();current=null;keyboard.ChoiceWindow=IntPtr.Zero;if(IsHandleCreated)ShowWindow(Handle,0);}
        protected override void OnPaint(PaintEventArgs e){
            base.OnPaint(e);var g=e.Graphics;g.SmoothingMode=SmoothingMode.AntiAlias;
            if(surface.Fallback)using(var pen=new Pen(DesktopTheme.Edge))g.DrawRectangle(pen,0,0,Width-1,Height-1);
            DesktopTheme.Text(g,current==null?"Выберите исправление":"«"+current.Word+"» — выберите вариант",title,new Rectangle(U(16),U(12),Width-U(32),U(26)),DesktopTheme.Ink,TextFormatFlags.VerticalCenter|TextFormatFlags.EndEllipsis);
            if(current==null)return;
            for(int i=0;i<current.Choices.Length;i++){
                var row=Row(i);using(var path=DesktopTheme.Round(row,U(9)))using(var brush=new SolidBrush(i==current.Selected?DesktopTheme.Selected:i==hover?DesktopTheme.Hover:DesktopTheme.Well))g.FillPath(brush,path);
                DesktopTheme.Text(g,"F"+(i+1),small,new Rectangle(row.X+U(10),row.Y,U(32),row.Height),DesktopTheme.Accent,TextFormatFlags.VerticalCenter);
                DesktopTheme.Text(g,current.Choices[i].Replacement,body,new Rectangle(row.X+U(48),row.Y,row.Width-U(60),row.Height),DesktopTheme.Ink,TextFormatFlags.VerticalCenter|TextFormatFlags.EndEllipsis);
            }
            DesktopTheme.Text(g,"↑ ↓ — выбрать · Enter — применить",small,new Rectangle(U(16),Height-U(52),Width-U(32),U(22)),DesktopTheme.Muted,TextFormatFlags.VerticalCenter);
            DesktopTheme.Text(g,"Esc — оставить · F1–F3 или мышь",small,new Rectangle(U(16),Height-U(30),Width-U(32),U(22)),DesktopTheme.Muted,TextFormatFlags.VerticalCenter);
        }
        protected override void OnMouseMove(MouseEventArgs e){base.OnMouseMove(e);int next=-1;if(current!=null)for(int i=0;i<current.Choices.Length;i++)if(Row(i).Contains(e.Location))next=i;if(next!=hover){hover=next;Invalidate();}}
        protected override void OnMouseLeave(EventArgs e){base.OnMouseLeave(e);hover=-1;Invalidate();}
        protected override void OnMouseDown(MouseEventArgs e){base.OnMouseDown(e);if(e.Button==MouseButtons.Left&&current!=null){var pending=current;for(int i=0;i<pending.Choices.Length;i++)if(Row(i).Contains(e.Location)){keyboard.ApplyChoice(pending.Id,i);return;}}}
        protected override void Dispose(bool disposing){if(disposing){placement.Dispose();expiry.Dispose();title.Dispose();body.Dispose();small.Dispose();}base.Dispose(disposing);}
    }
}
