using System;
using System.Drawing;
using System.Windows.Forms;
using System.Runtime.InteropServices;
namespace LayoutFlow {
    // All list editors share field borders, focus, validation, filtering and tab order.
    internal class EditorSection : RoundPanel {
        [DllImport("user32.dll",CharSet=CharSet.Unicode)]
        static extern IntPtr SendMessage(IntPtr h,uint m,IntPtr w,string text);
        protected readonly Label title=new ReferenceLabel(), hint=new ReferenceLabel(), status=new ReferenceLabel();
        readonly Label feedback=new ReferenceLabel(), empty=new ReferenceLabel{TextAlign=ContentAlignment.MiddleCenter};
        readonly FieldFrame searchFrame=new FieldFrame(), entryFrame=new FieldFrame(), listFrame=new FieldFrame();
        protected readonly TextBox search=new TextBox(),entry=new TextBox();
        protected readonly ListView list=new ListView();
        protected readonly SurfaceButton add=new SurfaceButton{Text="Добавить",Primary=true},remove=new SurfaceButton{Text="Удалить"};
        readonly bool dictionary;
        readonly string emptyMessage;
        bool ready;
        protected int U(float n){return (int)Math.Round(n*ScaleFactor);}
        protected void Place(Control c,float x,float y,float w,float h){
            c.SetBounds(U(x),U(y),Math.Max(1,U(w)),Math.Max(1,U(h)));
        }
        protected EditorSection(string heading,string detail,string cue,string emptyText,bool personal=false){
            dictionary=personal;emptyMessage=emptyText;Border=false;
            title.Text=heading;title.ForeColor=DesktopTheme.Ink;hint.Text=detail;hint.Visible=!personal;
            hint.ForeColor=status.ForeColor=empty.ForeColor=DesktopTheme.Muted;feedback.ForeColor=DesktopTheme.Error;
            search.AccessibleName="Поиск в разделе «"+heading+"»";entry.AccessibleName=cue;
            list.AccessibleName=heading;list.View=View.Details;list.HeaderStyle=personal?ColumnHeaderStyle.Nonclickable:ColumnHeaderStyle.None;
            list.FullRowSelect=true;list.HideSelection=false;list.ShowItemToolTips=true;
            list.BorderStyle=search.BorderStyle=entry.BorderStyle=BorderStyle.None;
            search.ForeColor=entry.ForeColor=list.ForeColor=DesktopTheme.Ink;
            search.HandleCreated+=delegate{SendMessage(search.Handle,0x1501,new IntPtr(1),"Поиск");};
            entry.HandleCreated+=delegate{SendMessage(entry.Handle,0x1501,new IntPtr(1),cue);};
            searchFrame.Bind(search);entryFrame.Bind(entry);listFrame.Bind(list);
            listFrame.Controls.Add(empty);empty.BackColor=Color.White;
            Controls.AddRange(new Control[]{title,hint,searchFrame,entryFrame,add,feedback,listFrame,remove,status});
            searchFrame.TabIndex=0;entryFrame.TabIndex=1;add.TabIndex=2;listFrame.TabIndex=3;remove.TabIndex=4;
            search.TextChanged+=delegate{RefreshList();};
            search.KeyDown+=delegate(object o,KeyEventArgs e){if(e.KeyCode==Keys.Escape&&search.TextLength!=0){search.Clear();e.SuppressKeyPress=true;}};
            entry.TextChanged+=delegate{Error("");};
            entry.KeyDown+=delegate(object o,KeyEventArgs e){if(e.KeyCode==Keys.Enter){add.AccessibilityObject.DoDefaultAction();e.SuppressKeyPress=true;}};
            list.SelectedIndexChanged+=delegate{remove.Enabled=list.SelectedItems.Count>0;};

        }
        protected void SetEntryCue(string cue){
            if(entry.IsHandleCreated)SendMessage(entry.Handle,0x1501,new IntPtr(1),cue);
        }
        protected void InitializeEditor(){ready=true;RefreshList();PerformLayout();}
        internal void Style(Font heading,Font body,float scale){
            ScaleFactor=scale;Font=body;title.Font=heading;
            foreach(Control c in Controls){var b=c as SurfaceButton;if(b!=null)b.ScaleFactor=scale;}
            searchFrame.ScaleFactor=entryFrame.ScaleFactor=listFrame.ScaleFactor=scale;
            PerformLayout();Invalidate(true);
        }
        protected void Error(string message){
            if(feedback.Text==message)return;
            feedback.Text=message;entryFrame.Invalid=message!="";entryFrame.Invalidate();PerformLayout();
        }
        protected bool Matches(string value){return value.IndexOf(search.Text.Trim(),StringComparison.OrdinalIgnoreCase)>=0;}
        protected virtual int Fill(){return 0;}
        internal void RefreshList(){
            if(!ready)return;
            list.BeginUpdate();int total;
            try{list.Items.Clear();total=Fill();}finally{list.EndUpdate();}
            bool filtered=search.Text.Trim().Length!=0;
            empty.Text=filtered?"Ничего не найдено. Измените запрос.":emptyMessage;
            list.Visible=list.Items.Count!=0;empty.Visible=list.Items.Count==0;
            remove.Enabled=list.SelectedItems.Count>0;
            status.Text=filtered?"Найдено "+list.Items.Count+" из "+total:dictionary?"В словаре "+total+" из 2000":"Записей в списке "+total;
            PerformLayout();
        }
        protected void Added(string value){
            Error("");entry.Clear();
            if(search.TextLength>0)search.Clear();else RefreshList();
            var item=list.Items.Count>0?list.FindItemWithText(value,false,0,false):null;
            if(item!=null){item.Selected=true;item.Focused=true;item.EnsureVisible();}
        }
        void ResizeColumns(){
            if(!ready)return;
            int width=list.ClientSize.Width;
            if(dictionary){int source=Math.Min(U(202),width/2);list.Columns[1].Width=source;width-=source;}
            list.Columns[0].Width=Math.Max(1,width);
        }
        protected virtual void Actions(float width,float y){}
        protected override void OnLayout(LayoutEventArgs e){
            base.OnLayout(e);if(!ready||Disposing||IsDisposed)return;
            float w=ClientSize.Width/ScaleFactor,h=ClientSize.Height/ScaleFactor;
            if(dictionary){
                float sw=Math.Min(320,w*.46f);Place(title,0,4,w-sw-12,32);Place(searchFrame,w-sw,0,sw,36);
            }else{
                Place(title,0,0,w,32);Place(hint,0,36,w,42);Place(searchFrame,0,84,w,36);
            }
            float y=dictionary?48:132;
            Place(entryFrame,0,y,w-124,36);Place(add,w-114,y,114,36);
            y+=48;feedback.Visible=feedback.Text.Length>0;
            if(feedback.Text.Length>0){
                float fh=TextRenderer.MeasureText(feedback.Text,Font,new Size(Math.Max(1,U(w)),int.MaxValue),TextFormatFlags.NoPadding|TextFormatFlags.WordBreak).Height/ScaleFactor+3;
                Place(feedback,0,y-6,w,fh);y+=fh+3;
            }
            float bottom=h-68;
            Place(listFrame,0,y,w,bottom-y-12);Place(remove,0,bottom,96,36);
            Place(status,0,bottom+44,w,24);Actions(w,bottom);
            var area=Rectangle.Inflate(listFrame.ClientRectangle,-U(6),-U(6));list.Bounds=empty.Bounds=area;
            ResizeColumns();
            if(list.IsHandleCreated&&list.Items.Count>0&&list.Visible&&list.TopItem!=null){
                var row=list.TopItem.Bounds;
                if(row.Height>0&&list.ClientSize.Height>row.Top+row.Height){
                    int extra=(list.ClientSize.Height-row.Top)%row.Height;
                    list.Height-=extra;
                    list.Top+=extra/2;
                }
            }
        }
    }
}
