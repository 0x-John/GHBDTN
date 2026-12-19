using System;
using System.Windows.Forms;
namespace LayoutFlow {
    internal sealed class ClearDialog:ActionDialog {
        internal ClearDialog(System.Drawing.Font font,float scale):base("Очистить словарь?",font,scale,440,212){
            Func<int,int> u=n=>(int)Math.Round(n*scale);
            var warning=new ReferenceLabel{Text="Будут удалены все личные слова и счётчики обучения, включая скрытые поиском. Отменить удаление нельзя.",ForeColor=DesktopTheme.Ink2,BackColor=BackColor};
            warning.SetBounds(u(18),u(59),u(404),u(84));
            var cancel=new SurfaceButton{Text="Отмена",TabIndex=0,ScaleFactor=scale};
            var confirm=new SurfaceButton{Text="Удалить всё",TabIndex=1,ScaleFactor=scale,Destructive=true};
            cancel.SetBounds(u(176),u(156),u(110),u(38));confirm.SetBounds(u(296),u(156),u(126),u(38));
            Controls.AddRange(new Control[]{warning,cancel,confirm});ActiveControl=cancel;
            cancel.Click+=delegate{DialogResult=DialogResult.Cancel;};
            confirm.Click+=delegate{DialogResult=DialogResult.Yes;};
        }
    }
    internal sealed class VocabularyEditor : EditorSection {
        readonly PersonalLexicon lexicon;
        readonly SurfaceButton import=new SurfaceButton{Text="Импорт",TabIndex=5},export=new SurfaceButton{Text="Экспорт",TabIndex=6},clear=new SurfaceButton{Text="Очистить словарь",TabIndex=7};
        internal VocabularyEditor(PersonalLexicon lexicon):base("Личный словарь","","Слово для запоминания","Здесь появятся добавленные и выученные слова.",true){
            this.lexicon=lexicon;add.Text="Запомнить";
            list.Columns.Add("Слово",200);list.Columns.Add("Источник",180);
            Controls.AddRange(new Control[]{import,export,clear});
            list.SelectedIndexChanged+=delegate{UpdateAction();};
            entry.TextChanged+=delegate{UpdateAction();};
            list.KeyDown+=delegate(object sender,KeyEventArgs e){
                if(e.KeyData==Keys.Enter&&string.IsNullOrWhiteSpace(entry.Text)){
                    ConfirmSelection();e.SuppressKeyPress=true;
                }
            };
            add.Click+=delegate{
                string value=entry.Text.Trim();
                if(value.Length==0){ConfirmSelection();return;}
                if(lexicon.Contains(value)){Error("Уже есть в словаре.");return;}
                if(lexicon.Add(value))Added(value.TrimEnd(",.!?;:»\"”’)]}".ToCharArray()));
                else Error(lexicon.Snapshot().Count>=2000?"Словарь заполнен. Удалите ненужные слова.":"Введите одно слово до 64 знаков.");
            };
            remove.Click+=delegate{foreach(ListViewItem item in list.SelectedItems)lexicon.Remove(item.Text);Error("");RefreshList();};
            clear.Click+=delegate{
                using(var confirm=new ClearDialog(Font,ScaleFactor))if(confirm.ShowDialog(FindForm())==DialogResult.Yes){
                    lexicon.Clear();Error("");search.Clear();RefreshList();
                }
            };
            import.Click+=delegate{using(var d=new OpenFileDialog{Filter="Списки слов (*.txt;*.tsv)|*.txt;*.tsv|Все файлы|*.*"})
                if(d.ShowDialog(this)==DialogResult.OK)try{lexicon.Import(d.FileName);Error("");search.Clear();RefreshList();}catch(Exception e){MessageBox.Show(this,e.Message,"Импорт не выполнен");}};
            export.Click+=delegate{using(var d=new SaveFileDialog{FileName="GHBDTN-words.tsv",Filter="Словарь (*.tsv)|*.tsv"})
                if(d.ShowDialog(this)==DialogResult.OK)try{lexicon.Export(d.FileName);}catch(Exception e){MessageBox.Show(this,e.Message,"Экспорт не выполнен");}};
            InitializeEditor();UpdateAction();
        }
        void UpdateAction(){
            bool typing=!string.IsNullOrWhiteSpace(entry.Text);
            bool pending=false;
            if(!typing){
                foreach(ListViewItem item in list.SelectedItems){
                    if((string)item.Tag=="P"){pending=true;break;}
                }
            }
            add.Enabled=typing||pending;
            add.AccessibleName=pending?"Запомнить выбранные слова":"Запомнить введённое слово";
            SetEntryCue(pending?(list.SelectedItems.Count==1?"Выбрано «"+list.SelectedItems[0].Text+"»":"Выбрано несколько слов"):"Слово для запоминания");
        }
        void ConfirmSelection(){
            bool stale=false;
            foreach(ListViewItem item in list.SelectedItems){
                if((string)item.Tag!="P")continue;
                if(!lexicon.ConfirmPending(item.Text)){stale=true;continue;}
                item.Tag="M";item.SubItems[1].Text="Добавлено вами";
            }
            if(stale)RefreshList();
            Error("");UpdateAction();
        }
        protected override int Fill(){
            var all=lexicon.Snapshot();
            foreach(var e in all)if(Matches(e.Word)){
                var item=new ListViewItem(e.Word){Tag=e.Kind};
                item.SubItems.Add(e.Kind=="M"?"Добавлено вами":e.Kind=="A"?"Выучено автоматически":"Обучение "+e.Count+" из 3");
                list.Items.Add(item);
            }
            clear.Enabled=export.Enabled=all.Count>0;
            return all.Count;
        }
        protected override void Actions(float w,float y){
            Place(import,106,y,90,36);Place(export,206,y,90,36);Place(clear,w-164,y,164,36);
        }
    }
}
