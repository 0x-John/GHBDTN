using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Windows.Forms;
namespace LayoutFlow {
    internal sealed class ListEditor : EditorSection {
        readonly SurfaceButton choose=new SurfaceButton{Text="Выбрать приложение",TabIndex=5};
        readonly List<string> values=new List<string>();
        internal Action<string[]> Changed;
        readonly bool apps;
        internal ListEditor(string heading,string detail,bool apps,string initial)
            :base(heading,detail,apps?"Имя приложения или путь к EXE":"Новое слово",apps?"Нет исключённых приложений":"Нет слов-исключений"){
            this.apps=apps;list.Columns.Add(apps?"Приложение":"Слово",200);
            if(apps)Controls.Add(choose);
            foreach(string line in initial.Split(new[]{'\r','\n'},StringSplitOptions.RemoveEmptyEntries)){
                string value=line.Trim();
                if(value.Length>0&&!values.Exists(v=>string.Equals(v,value,StringComparison.OrdinalIgnoreCase)))values.Add(value);
            }
            add.Click+=delegate{Add();};
            remove.Click+=delegate{
                var next=new List<string>(values);
                foreach(ListViewItem item in list.SelectedItems)next.Remove(item.Text);
                if(Save(next))RefreshList();
            };
            choose.Click+=delegate{ChooseProcess();};
            InitializeEditor();
        }
        void Add(){
            string value=entry.Text.Trim();
            if(apps){
                try{value=Path.GetFileName(value.Trim('"'));if(value.EndsWith(".exe",StringComparison.OrdinalIgnoreCase))value=value.Substring(0,value.Length-4);}
                catch(ArgumentException){Error("Проверьте путь к приложению.");return;}
            }
            if(value.Length==0||value.Length>64||value.IndexOfAny(new[]{'\t','\r','\n'})>=0||
                (apps?value.IndexOfAny(Path.GetInvalidFileNameChars())>=0||value.Contains(",")||value.Contains(";"):value.Contains(" "))){
                Error(apps?"Укажите имя до 64 знаков без запятых и точек с запятой.":"Введите одно слово до 64 знаков.");return;
            }
            if(values.Exists(v=>string.Equals(v,value,StringComparison.OrdinalIgnoreCase))){Error("Уже есть в исключениях.");return;}
            var next=new List<string>(values){value};
            if(Save(next))Added(value);
        }
        bool Save(List<string> next){
            try{if(Changed!=null)Changed(next.ToArray());}
            catch(Exception){Error("Не удалось сохранить список. Проверьте доступ к папке настроек.");return false;}
            values.Clear();values.AddRange(next);Error("");return true;
        }
        protected override int Fill(){
            foreach(string value in values)if(Matches(value))list.Items.Add(value);
            return values.Count;
        }
        protected override void Actions(float w,float y){if(apps)Place(choose,106,y,w-106,36);}
        internal string TextValues {get{return string.Join("\n",values.ToArray());}}
        void ChooseProcess(){
            var names=new SortedSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach(var p in Process.GetProcesses())using(p){try{names.Add(p.ProcessName);}catch(InvalidOperationException){}catch(System.ComponentModel.Win32Exception){}}
            using(var dialog=new ProcessPicker(names,Font,ScaleFactor)){
                if(dialog.ShowDialog(FindForm())==DialogResult.OK){entry.Text=dialog.Result;Add();}
            }
        }
    }
    internal class ActionDialog:Form {
        readonly Font titleFont;
        protected ActionDialog(string caption,Font font,float scale,int w,int h){
            AutoScaleMode=AutoScaleMode.None;Text=caption;BackColor=DesktopTheme.Paper;
            FormBorderStyle=FormBorderStyle.None;MaximizeBox=MinimizeBox=ShowInTaskbar=false;
            StartPosition=FormStartPosition.CenterParent;Font=font;KeyPreview=true;
            Func<int,int> u=n=>(int)Math.Round(n*scale);
            ClientSize=new Size(u(w),Math.Min(u(h),Screen.PrimaryScreen.WorkingArea.Height-u(60)));
            titleFont=new Font(font.FontFamily,font.Size*1.35f,FontStyle.Bold);
            var heading=new ReferenceLabel{Text=caption,Font=titleFont,ForeColor=DesktopTheme.Ink,BackColor=BackColor};
            heading.SetBounds(u(18),u(14),Width-u(78),u(34));
            heading.MouseDown+=delegate(object o,MouseEventArgs e){if(e.Button==MouseButtons.Left)WindowFrame.Drag(Handle);};
            var close=new SurfaceButton{Caption=true,Icon=Glyph.Close,AccessibleName="Отмена",BackColor=BackColor,ScaleFactor=scale,TabIndex=10};
            close.SetBounds(Width-u(48),u(2),u(46),u(36));
            close.Click+=delegate{DialogResult=DialogResult.Cancel;};
            Controls.AddRange(new Control[]{heading,close});
            KeyDown+=delegate(object o,KeyEventArgs e){if(e.KeyCode==Keys.Escape){DialogResult=DialogResult.Cancel;e.SuppressKeyPress=true;}};
        }
        protected override void OnPaint(PaintEventArgs e){
            base.OnPaint(e);using(var p=new Pen(DesktopTheme.Edge))e.Graphics.DrawRectangle(p,0,0,Width-1,Height-1);
        }
        protected override void Dispose(bool disposing){base.Dispose(disposing);if(disposing&&titleFont!=null)titleFont.Dispose();}
    }
    internal sealed class ProcessPicker:ActionDialog {
        internal string Result;
        readonly ListBox names=new ListBox{BorderStyle=BorderStyle.None,IntegralHeight=false,HorizontalScrollbar=true,AccessibleName="Запущенные приложения"};
        internal ProcessPicker(IEnumerable<string> items,Font font,float scale):base("Добавить приложение",font,scale,462,495){
            Func<int,int> u=n=>(int)Math.Round(n*scale);
            var frame=new FieldFrame{ScaleFactor=scale,TabIndex=0};
            frame.Bind(names);Controls.Add(frame);
            frame.SetBounds(u(16),u(56),u(430),ClientSize.Height-u(126));
            names.Bounds=Rectangle.Inflate(frame.ClientRectangle,-u(7),-u(7));
            foreach(string name in items)names.Items.Add(name);
            var browse=new SurfaceButton{Text="Выбрать EXE…",ScaleFactor=scale};
            var cancel=new SurfaceButton{Text="Отмена",ScaleFactor=scale};
            var ok=new SurfaceButton{Text="Добавить",Primary=true,ScaleFactor=scale,Enabled=false};
            browse.TabIndex=1;cancel.TabIndex=2;ok.TabIndex=3;Controls.AddRange(new Control[]{browse,cancel,ok});
            int bottom=ClientSize.Height-u(54);
            browse.SetBounds(u(16),bottom,u(146),u(38));cancel.SetBounds(u(202),bottom,u(112),u(38));ok.SetBounds(u(324),bottom,u(122),u(38));
            names.SelectedIndexChanged+=delegate{ok.Enabled=names.SelectedIndex>=0;};
            ok.Click+=delegate{if(names.SelectedItem!=null){Result=names.SelectedItem.ToString();DialogResult=DialogResult.OK;}};
            names.MouseDoubleClick+=delegate(object o,MouseEventArgs e){if(names.IndexFromPoint(e.Location)>=0)ok.AccessibilityObject.DoDefaultAction();};
            cancel.Click+=delegate{DialogResult=DialogResult.Cancel;};
            KeyDown+=delegate(object o,KeyEventArgs e){
                if(e.KeyCode==Keys.Enter&&names.Focused){ok.AccessibilityObject.DoDefaultAction();e.SuppressKeyPress=true;}
            };
            browse.Click+=delegate{using(var file=new OpenFileDialog{Filter="Приложения (*.exe)|*.exe"})
                if(file.ShowDialog(this)==DialogResult.OK){Result=file.FileName;DialogResult=DialogResult.OK;}};
        }
    }
}
