using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Windows.Forms;
using Microsoft.Win32;
namespace LayoutFlow {
 internal sealed class MainForm:Form {
  internal const string Version="1.0.0";
  const string OverviewHint="Управление раскладкой и опечатками";
  internal const string Slogan="Ты печатай. Я разберусь.";
  readonly Engine engine;readonly PersonalLexicon vocabulary;
  readonly Panel sidebar=new Panel(),scroll=new Panel(),canvas=new Panel(),logo=new Panel(),dot=new Panel();
  readonly Label brand=new ReferenceLabel(),tagline=new ReferenceLabel(),counter=new ReferenceLabel(),local=new ReferenceLabel(),heading=new ReferenceLabel(),subtitle=new ReferenceLabel(),state=new ReferenceLabel(),reason=new ReferenceLabel(),layoutTitle=new ReferenceLabel(),layoutHint=new ReferenceLabel(),spellingTitle=new ReferenceLabel(),spellingHint=new ReferenceLabel(),testTitle=new ReferenceLabel(),testHint=new ReferenceLabel(),example=new ReferenceLabel(),settingsTitle=new ReferenceLabel(),learningHint=new ReferenceLabel();
  readonly Label[] topics=new Label[5],notes=new Label[5];
  readonly SurfaceButton pause=new SurfaceButton(),clear=new SurfaceButton();
  readonly SurfaceButton[] navigation=new SurfaceButton[4],caption=new SurfaceButton[3];
  readonly PowerSwitch layout=new PowerSwitch(),spelling=new PowerSwitch(),startup=new PowerSwitch(),learning=new PowerSwitch();
  readonly RoundPanel statusCard=new RoundPanel(),functions=new RoundPanel(),test=new RoundPanel(),keys=new RoundPanel(),settingsCard=new RoundPanel(),about=new RoundPanel();
  readonly EditorFrame input=new EditorFrame();readonly ShortcutGroup[] shortcuts=new ShortcutGroup[3];
  readonly ListEditor applications,exceptions;readonly VocabularyEditor personal;
  readonly System.Windows.Forms.Timer timer=new System.Windows.Forms.Timer();readonly ToolTip tips=new ToolTip();readonly List<Font> fonts=new List<Font>();readonly Dictionary<string,Font> fontCache=new Dictionary<string,Font>();
  FocusGuard guard;Keyboard keyboard;ChoicePopup popup;NotifyIcon tray;TrayMenu trayMenu;Icon appIcon;
  float dpiScale=1,reviewZoom=1;bool built,layingOut,quitting,processing;int page;
  const string StartupKey="Software\\Microsoft\\Windows\\CurrentVersion\\Run";
  internal float ViewScale{get{return dpiScale*reviewZoom;}}
  int U(float n){return (int)Math.Round(n*ViewScale);}
  void B(Control c,float x,float y,float w,float h){c.SetBounds(U(x),U(y),Math.Max(1,U(w)),Math.Max(1,U(h)));}
  Font F(float size,FontStyle style=FontStyle.Regular){string key=size.ToString(System.Globalization.CultureInfo.InvariantCulture)+":"+reviewZoom.ToString(System.Globalization.CultureInfo.InvariantCulture)+":"+(int)style;Font f;if(!fontCache.TryGetValue(key,out f)){f=DesktopTheme.TextFont(size,reviewZoom,style);fontCache[key]=f;fonts.Add(f);}return f;}
  void L(Control host,Label label,string text,Color color){label.Text=text;label.ForeColor=color;label.BackColor=host is RoundPanel?((RoundPanel)host).Surface:host.BackColor;host.Controls.Add(label);}
  internal MainForm(Engine engine){
   this.engine=engine;AutoScaleMode=AutoScaleMode.None;FormBorderStyle=FormBorderStyle.None;Text="GHBDTN "+Version;DoubleBuffered=true;BackColor=DesktopTheme.Paper;StartPosition=FormStartPosition.Manual;
   using(var g=CreateGraphics())dpiScale=g.DpiX/96f;appIcon=CreateIcon();Icon=appIcon;FitInitialSize();
   vocabulary=new PersonalLexicon(Path.Combine(SettingsStore.Root,"vocabulary.tsv"));engine.Vocabulary=vocabulary;vocabulary.Enabled=Read("learning.txt","yes")=="yes";
   Controls.Add(sidebar);sidebar.BackColor=DesktopTheme.Sidebar;sidebar.Controls.Add(logo);logo.Paint+=delegate(object o,PaintEventArgs e){Icons.Logo(e.Graphics,logo.ClientRectangle);};
   L(sidebar,brand,"GHBDTN",DesktopTheme.Ink);L(sidebar,tagline,Slogan,DesktopTheme.Muted);L(sidebar,counter,"Замен за сеанс: 0",DesktopTheme.Muted);L(sidebar,local,"Всё локально",DesktopTheme.Muted);
   string[] names={"Обзор","Исключения","Настройки","О программе"};Glyph[] icons={Glyph.Overview,Glyph.Shield,Glyph.Settings,Glyph.Info};
   for(int i=0;i<4;i++){int index=i;var button=new SurfaceButton{Text=names[i],Icon=icons[i],Navigation=true,BackColor=sidebar.BackColor,AccessibleName=names[i],AccessibleRole=AccessibleRole.PageTab};navigation[i]=button;sidebar.Controls.Add(button);button.TabIndex=index;button.Click+=delegate{SelectPage(index);};button.KeyDown+=delegate(object o,KeyEventArgs e){int next=index;if(e.KeyCode==Keys.Up)next=(index+3)%4;else if(e.KeyCode==Keys.Down)next=(index+1)%4;else if(e.KeyCode==Keys.Home)next=0;else if(e.KeyCode==Keys.End)next=3;else return;SelectPage(next);navigation[next].Focus();e.SuppressKeyPress=true;};}
   scroll.AutoScroll=true;scroll.BackColor=canvas.BackColor=DesktopTheme.Paper;Controls.Add(scroll);scroll.Controls.Add(canvas);L(canvas,heading,"Обзор",DesktopTheme.Ink);L(canvas,subtitle,OverviewHint,DesktopTheme.Muted);
   canvas.Controls.Add(statusCard);statusCard.Surface=Color.FromArgb(244,249,247);L(statusCard,state,"Работает",DesktopTheme.Ink);L(statusCard,reason,"Исправления после пробела",DesktopTheme.Muted);statusCard.Controls.Add(dot);dot.BackColor=statusCard.Surface;
   dot.Paint+=delegate(object o,PaintEventArgs e){e.Graphics.SmoothingMode=System.Drawing.Drawing2D.SmoothingMode.AntiAlias;using(var brush=new SolidBrush(Effective?DesktopTheme.Green:DesktopTheme.Off))e.Graphics.FillEllipse(brush,1,1,dot.Width-2,dot.Height-2);};
   statusCard.Controls.Add(pause);pause.Click+=delegate{processing=!processing;ApplyMode();Save("enabled.txt",processing?"yes":"no");};
   canvas.Controls.Add(functions);L(functions,layoutTitle,"Автопереключение раскладки",DesktopTheme.Ink);L(functions,layoutHint,"Русский ↔ английский",DesktopTheme.Muted);L(functions,spellingTitle,"Исправление опечаток",DesktopTheme.Ink);L(functions,spellingHint,"Пропуски, перестановки и замены букв",DesktopTheme.Muted);functions.Controls.Add(layout);functions.Controls.Add(spelling);
   layout.AccessibleName="Автопереключение раскладки";spelling.AccessibleName="Исправление опечаток";layout.Checked=Read("layout.txt","yes")=="yes";spelling.Checked=Read("spelling.txt","yes")=="yes";
   layout.CheckedChanged+=delegate{Save("layout.txt",layout.Checked?"yes":"no");ApplyMode();};spelling.CheckedChanged+=delegate{Save("spelling.txt",spelling.Checked?"yes":"no");ApplyMode();};
   functions.Paint+=delegate(object o,PaintEventArgs e){using(var pen=new Pen(DesktopTheme.Rule))e.Graphics.DrawLine(pen,U(18),U(72),functions.Width-U(18),U(72));Icons.Draw(e.Graphics,Glyph.Keyboard,new RectangleF(U(20),U(24),U(23),U(23)),DesktopTheme.Accent);using(var f=DesktopTheme.TextFont(14,reviewZoom,FontStyle.Bold))using(var brush=new SolidBrush(DesktopTheme.Accent))e.Graphics.DrawString("Aa",f,brush,U(18),U(94));};
   canvas.Controls.Add(test);L(test,testTitle,"Проверьте на своей фразе",DesktopTheme.Ink);L(test,testHint,"Наберите текст и нажмите пробел",DesktopTheme.Muted);L(test,example,"Пример: ghbdtn → привет",DesktopTheme.Muted);test.Controls.Add(input);input.Editor.AccessibleName="Текст для проверки";test.Controls.Add(clear);clear.Text="Очистить";clear.Icon=Glyph.Erase;clear.AccessibleName="Очистить текст для проверки";clear.Click+=delegate{input.Editor.Clear();input.Editor.Focus();};input.Editor.TextChanged+=delegate{clear.Enabled=input.Editor.TextLength>0;};clear.Enabled=false;
   canvas.Controls.Add(keys);string[] keyText={"Backspace","F8","Ctrl + Alt + F12"},detail={"Отменить замену","Сменить раскладку","Пауза и продолжение"};for(int i=0;i<3;i++){shortcuts[i]=new ShortcutGroup{KeyText=keyText[i],Explanation=detail[i],AccessibleName=keyText[i]+" — "+detail[i]};keys.Controls.Add(shortcuts[i]);}
   applications=new ListEditor("Приложения","Здесь GHBDTN пропускает ввод.",true,Read("excluded.txt",AppDefaults.DefaultExclusions));exceptions=new ListEditor("Слова","Регистр букв не влияет на исключения.",false,Read("ignored.txt",""));canvas.Controls.Add(applications);canvas.Controls.Add(exceptions);
   SetIgnored(exceptions.TextValues);applications.Changed=delegate(string[] values){SettingsStore.Write(SettingsStore.Root,"excluded.txt",string.Join("\n",values));if(guard!=null)guard.SetExclusions(string.Join("\n",values));};exceptions.Changed=delegate(string[] values){SettingsStore.Write(SettingsStore.Root,"ignored.txt",string.Join("\n",values));SetIgnored(string.Join("\n",values));if(keyboard!=null)keyboard.ResetTracking();};
   canvas.Controls.Add(settingsCard);L(settingsCard,settingsTitle,"Запуск и обучение",DesktopTheme.Ink);startup.Square=learning.Square=true;startup.Text="Запускать при входе в Windows";learning.Text="Запоминать частые неизвестные слова";startup.AccessibleName=startup.Text;learning.AccessibleName=learning.Text;settingsCard.Controls.Add(startup);settingsCard.Controls.Add(learning);L(settingsCard,learningHint,"После 3 отдельных употреблений без уверенного исправления.\nОбучение работает при включённом исправлении опечаток.",DesktopTheme.Muted);learning.Checked=vocabulary.Enabled;learning.CheckedChanged+=delegate{vocabulary.Enabled=learning.Checked;Save("learning.txt",learning.Checked?"yes":"no");UpdateStatus();};
   using(var key=Registry.CurrentUser.OpenSubKey(StartupKey))startup.Checked=key!=null&&string.Equals(key.GetValue("GHBDTN") as string,"\""+Application.ExecutablePath+"\" --tray",StringComparison.OrdinalIgnoreCase);startup.CheckedChanged+=StartupChanged;
   personal=new VocabularyEditor(vocabulary);canvas.Controls.Add(personal);
   canvas.Controls.Add(about);
   string[] titles={"Приватность","Горячие клавиши","Что учитывает GHBDTN","Как выйти","Лицензии"};
   string[] descriptions={
    "Текст обрабатывается на компьютере. GHBDTN не сохраняет фразы и историю сообщений. В личном словаре хранятся слова, их источник и счётчики. Обучение пропускает поля паролей, исключённые приложения и поля, которые не удалось проверить.",
    "Backspace сразу после замены отменяет её до конца сеанса.\nF8 меняет раскладку последнего или выделенного слова. Цифры остаются на месте.\nCtrl + Alt + F12 приостанавливает и возобновляет обработку.\nДля выбора варианта используйте ↑ и ↓, затем Enter, или нажмите F1–F3. Esc закроет подсказку.",
    "GHBDTN проверяет раскладку и опечатки, но не грамматику и смысл фраз. В нестандартных полях исправления могут не работать. Личный словарь защищает только запомненную форму слова.",
    "Крестик скрывает окно в трей. Чтобы закрыть GHBDTN, нажмите правой кнопкой на значок в трее и выберите «Завершить работу».",
    "Код распространяется по лицензии MIT, словари FrequencyWords — по CC BY-SA 4.0. Остальные лицензии находятся в папке программы. Исходный код доступен отдельно."};
   for(int i=0;i<topics.Length;i++){
    L(about,topics[i]=new ReferenceLabel(),titles[i],DesktopTheme.Ink);
    L(about,notes[i]=new ReferenceLabel(),descriptions[i],DesktopTheme.Ink2);
   }
   foreach(var panel in new[]{statusCard,functions,test,keys,settingsCard,about})panel.Border=false;
   sidebar.TabIndex=0;scroll.TabIndex=1;statusCard.TabIndex=0;functions.TabIndex=1;test.TabIndex=2;
   layout.TabIndex=0;spelling.TabIndex=1;input.TabIndex=0;clear.TabIndex=1;
   applications.TabIndex=0;exceptions.TabIndex=1;settingsCard.TabIndex=0;personal.TabIndex=1;
   startup.TabIndex=0;learning.TabIndex=1;
   string[] captions={"Свернуть","Развернуть","Скрыть в трей"};Glyph[] glyphs={Glyph.Minimize,Glyph.Maximize,Glyph.Close};for(int i=0;i<3;i++){int index=i;caption[i]=new SurfaceButton{Caption=true,Icon=glyphs[i],AccessibleName=captions[i],BackColor=BackColor};caption[i].TabIndex=i+2;Controls.Add(caption[i]);tips.SetToolTip(caption[i],captions[i]);caption[i].Click+=delegate{if(index==0)WindowState=FormWindowState.Minimized;else if(index==1)ToggleMaximize();else Close();};}
   processing=Read("enabled.txt","no")=="yes";
   {guard=new FocusGuard(applications.TextValues);keyboard=new Keyboard(engine,guard);popup=new ChoicePopup(keyboard);keyboard.ChoiceOffered=delegate(Keyboard.Offer offer){if(IsHandleCreated)BeginInvoke((Action)delegate{if(!IsDisposed)popup.Present(offer);});};keyboard.ChoiceDismissed=delegate{popup.Dismiss();};keyboard.ChoiceSelectionChanged=delegate{popup.Invalidate();};
    trayMenu=new TrayMenu(Reveal,delegate{pause.AccessibilityObject.DoDefaultAction();},ExitForSetup);
    tray=new NotifyIcon{Icon=appIcon,Visible=true,ContextMenuStrip=trayMenu,Text="GHBDTN"};tray.DoubleClick+=delegate{Reveal();};
    Shown+=delegate{if(!Native.RegisterHotKey(Handle,1,0x4003,0x7b))MessageBox.Show(this,"Ctrl+Alt+F12 уже занята. Используйте меню в трее.","GHBDTN");if(Environment.CommandLine.Contains("--tray"))Hide();};
    FormClosing+=delegate(object o,FormClosingEventArgs e){if(!quitting&&e.CloseReason==CloseReason.UserClosing){e.Cancel=true;Hide();if(Read("trayhint.txt","no")!="yes"){tray.ShowBalloonTip(3500,"GHBDTN работает в трее","Открыть — двойной щелчок. Выход — через меню значка.",ToolTipIcon.Info);Save("trayhint.txt","yes");}}};
   }
   timer.Interval=500;timer.Tick+=delegate{UpdateStatus();};timer.Start();MouseDown+=DragWindow;sidebar.MouseDown+=DragWindow;brand.MouseDown+=DragWindow;tagline.MouseDown+=DragWindow;logo.MouseDown+=DragWindow;
   built=true;ApplyTypography();ApplyMode();SelectPage(0);PerformLayout();
  }
  bool Effective{get{return processing&&(layout.Checked||spelling.Checked);}}
  void SetIgnored(string value){engine.Ignored.Clear();foreach(string word in value.Split(new[]{'\r','\n'},StringSplitOptions.RemoveEmptyEntries))engine.Ignored.Add(word.Trim());}
  string Read(string name,string fallback){return SettingsStore.Read(SettingsStore.Root,name,fallback);}
  void Save(string name,string value){try{SettingsStore.Write(SettingsStore.Root,name,value);}catch(Exception e){MessageBox.Show(this,e.Message,"Настройки не сохранены");}}
  void ApplyMode(){engine.LayoutEnabled=layout.Checked;engine.SpellingEnabled=spelling.Checked;if(guard!=null)guard.SetActive(Effective);if(keyboard!=null){keyboard.Enabled=Effective;keyboard.ResetTracking();}UpdateStatus();}
  void UpdateStatus(){if(!built)return;if(keyboard!=null&&keyboard.Error!=null){processing=false;state.Text="Обработка остановлена";reason.Text=keyboard.Error;}else{state.Text=Effective?"Работает":processing?"Функции выключены":"Пауза";string detail=guard==null?"":guard.Current.Reason??"";reason.Text=!Effective?(processing?"Включите одну из функций ниже.":"Исправления приостановлены"):detail.Contains("Защищ")?"Защищённое поле · исправления отключены":detail.Contains("исключен")||detail.Contains("исключён")?"Приложение в исключениях":detail.Contains("недоступно")||detail.Contains("не поддерживает")?"Ожидает доступное поле ввода":"Исправления после пробела";}
   var tint=Effective?Color.FromArgb(237,248,243):DesktopTheme.Well;
   if(statusCard.Surface!=tint){statusCard.Surface=state.BackColor=reason.BackColor=dot.BackColor=tint;statusCard.Invalidate(true);}
   pause.Visible=!processing||layout.Checked||spelling.Checked;pause.Text=processing?"Приостановить":"Продолжить";pause.Icon=Glyph.None;
   counter.Text="Замен за сеанс: "+(keyboard==null?0:keyboard.Corrections);
   testHint.Text=Effective?"Наберите текст и нажмите пробел.":!processing?"Для проверки нажмите «Продолжить».":"Включите одну из функций выше.";
   example.Text=layout.Checked?"Пример: ghbdtn → привет":spelling.Checked?"Пример: превет → привет":"";
   dot.Invalidate();if(tray!=null){
    tray.Text="GHBDTN "+Version+(Effective?" — работает":processing?" — функции выключены":" — пауза");
    trayMenu.UpdateState(processing,!processing||layout.Checked||spelling.Checked);
   }
   learningHint.ForeColor=vocabulary.LastError==null?DesktopTheme.Muted:DesktopTheme.Error;
   learningHint.Text=vocabulary.LastError!=null?"Словарь не сохранён. Проверьте доступ к папке настроек.":
    !learning.Checked?"Обучение выключено. Уже добавленные слова останутся в словаре.":
    !processing?"Обучение возобновится, когда вы снимете паузу.":
    !spelling.Checked?"Для обучения включите исправление опечаток в разделе «Обзор».":
    "После трёх отдельных употреблений GHBDTN запомнит неизвестное слово.";
  }
  void StartupChanged(object o,EventArgs e){startup.CheckedChanged-=StartupChanged;try{using(var key=Registry.CurrentUser.CreateSubKey(StartupKey)){if(startup.Checked)key.SetValue("GHBDTN","\""+Application.ExecutablePath+"\" --tray");else key.DeleteValue("GHBDTN",false);}}catch(Exception ex){startup.Checked=!startup.Checked;MessageBox.Show(this,ex.Message,"Автозапуск не изменён");}finally{startup.CheckedChanged+=StartupChanged;}}
  internal void ExitForSetup(){quitting=true;Close();}
  internal void Reveal(){Show();WindowState=FormWindowState.Normal;Activate();}
  internal void SelectPage(int index){page=Math.Max(0,Math.Min(3,index));for(int i=0;i<4;i++){navigation[i].Selected=i==page;navigation[i].TabStop=i==page;}statusCard.Visible=functions.Visible=test.Visible=keys.Visible=page==0;applications.Visible=exceptions.Visible=page==1;settingsCard.Visible=personal.Visible=page==2;about.Visible=page==3;heading.Text=new[]{"Обзор","Исключения","Настройки","О программе"}[page];subtitle.Text=new[]{OverviewHint,"Приложения и слова без автоматических исправлений","Выберите, как GHBDTN запоминает новые слова","GHBDTN "+Version+"  ·  Русский и английский ввод для Windows"}[page];if(page==2)personal.RefreshList();scroll.AutoScrollPosition=Point.Empty;PerformLayout();}
  void ApplyTypography(){Font=F(11);brand.Font=F(15,FontStyle.Bold);tagline.Font=counter.Font=local.Font=F(9);heading.Font=F(20,FontStyle.Bold);subtitle.Font=F(10.5f);state.Font=F(14,FontStyle.Bold);reason.Font=F(10);layoutTitle.Font=spellingTitle.Font=F(12,FontStyle.Bold);layoutHint.Font=spellingHint.Font=F(10.5f);testTitle.Font=settingsTitle.Font=F(14,FontStyle.Bold);testHint.Font=example.Font=learningHint.Font=F(10.5f);foreach(var l in topics)l.Font=F(13,FontStyle.Bold);foreach(var l in notes)l.Font=F(11);input.Editor.Font=F(15);pause.Font=clear.Font=F(10.5f);startup.Font=learning.Font=F(11);
   foreach(var n in navigation){n.Font=F(11);n.ScaleFactor=ViewScale;}foreach(var c in caption)c.ScaleFactor=ViewScale;foreach(var b in new[]{pause,clear})b.ScaleFactor=ViewScale;foreach(var s in new[]{layout,spelling,startup,learning})s.ScaleFactor=ViewScale;foreach(var s in shortcuts){s.Font=F(10);s.KeyFont=F(10);s.ScaleFactor=ViewScale;}
   if(trayMenu!=null)trayMenu.Style(F(10.5f),ViewScale);
   foreach(var card in new RoundPanel[]{statusCard,functions,test,keys,settingsCard,about,input,applications,exceptions,personal})card.ScaleFactor=ViewScale;
   foreach(var section in new EditorSection[]{applications,exceptions,personal})section.Style(F(14,FontStyle.Bold),F(10.5f),ViewScale);Invalidate(true);
  }
  void FitInitialSize(){var area=Screen.FromControl(this).WorkingArea;MinimumSize=new Size(Math.Min(U(790),area.Width-12),Math.Min(U(580),area.Height-12));Size=new Size(Math.Min(U(1040),area.Width-30),Math.Min(U(760),area.Height-30));Location=new Point(area.Left+(area.Width-Width)/2,area.Top+(area.Height-Height)/2);}
  protected override void OnLayout(LayoutEventArgs e){base.OnLayout(e);if(!built||layingOut)return;layingOut=true;try{
   float w=ClientSize.Width/ViewScale,h=ClientSize.Height/ViewScale;
   bool compact=w<775;float side=compact?68:184;
   B(sidebar,0,0,side,h);B(logo,compact?13:18,compact?28:23,compact?42:36,compact?42:36);B(brand,64,26,108,34);B(tagline,18,65,156,23);
   brand.Visible=tagline.Visible=!compact;counter.Visible=local.Visible=!compact&&h>410;
   for(int i=0;i<4;i++){if((navigation[i].Text.Length==0)!=compact){navigation[i].Text=compact?"":navigation[i].AccessibleName;tips.SetToolTip(navigation[i],compact?navigation[i].AccessibleName:null);}B(navigation[i],compact?6:10,(compact?94:104)+i*52,side-(compact?12:20),44);}
   B(counter,18,h-86,side-24,30);B(local,18,h-50,side-24,24);
   B(scroll,side,32,w-side,h-32);
   float gutter=24,viewport=scroll.Height/ViewScale,bar=SystemInformation.VerticalScrollBarWidth/ViewScale;
   // Decide the breakpoint before updating AutoScroll, independent of the previous page.
   float cw=scroll.Width/ViewScale;
   bool stack=cw-2*gutter-bar<710;
   int total=0,maxCap=0;
   foreach(var shortcut in shortcuts){total+=shortcut.NaturalWidth;maxCap=Math.Max(maxCap,shortcut.CapWidth);}
   bool vertical=U(Math.Min(1060,cw-2*gutter-bar))<total+U(40);
   float keyHeight=vertical?120:36;
   float baseHeight=vertical?544:600;
   float min=page==0?baseHeight+keyHeight+24:page==1?(stack?1046:646):page==2?658:0;
   if(page==3)min=92+ArrangeAbout(Math.Min(890,cw-2*gutter))+26;
   if(min>viewport)cw-=bar;
   float content=Math.Min(1060,cw-2*gutter),x=(cw-content)/2;
   float bodyWidth=Math.Min(content,890);
   if(page==3)min=92+ArrangeAbout(bodyWidth)+26;
   scroll.AutoScrollMinSize=new Size(0,U(min));
   canvas.Bounds=new Rectangle(scroll.AutoScrollPosition,new Size(Math.Max(1,scroll.Width-(min>viewport?SystemInformation.VerticalScrollBarWidth:0)),Math.Max(scroll.Height,U(min))));
   B(heading,x,5,content,38);B(subtitle,x,45,content,40);
   B(statusCard,x,86,content,78);B(dot,21,20,13,13);B(state,46,12,content-234,26);B(reason,46,40,content-234,38);B(pause,content-180,18,162,42);
   B(functions,x,178,content,148);B(layoutTitle,62,12,content-155,27);B(layoutHint,62,41,content-155,24);B(spellingTitle,62,84,content-155,27);B(spellingHint,62,113,content-155,32);B(layout,content-80,19,62,34);B(spelling,content-80,91,62,34);
   float extra=Math.Min(144,Math.Max(vertical?-56:0,viewport-(624+keyHeight)));
   B(test,x,342,content,238+extra);B(testTitle,0,4,content-138,32);B(clear,content-122,0,122,36);
   B(testHint,0,40,content,26);B(example,0,69,content,26);B(input,0,102,content,136+extra);
   B(keys,x,600+extra,content,keyHeight);
   int pos=0,space=keys.Width-total;
   for(int i=0;i<shortcuts.Length;i++){
    var item=shortcuts[i];item.LabelOffset=(vertical?maxCap:item.CapWidth)+U(10);
    if(vertical)item.SetBounds(0,U(i*42),keys.Width,U(36));
    else{
     item.SetBounds(pos,0,item.NaturalWidth,U(36));
     pos+=item.NaturalWidth+(i==0?space/2:space-space/2);
    }
    item.Invalidate();
   }
   float listHeight=stack?452:Math.Max(530,viewport-116);
   B(applications,x,92,stack?content:(content-32)/2,listHeight);B(exceptions,stack?x:x+(content+32)/2,stack?568:92,stack?content:(content-32)/2,listHeight);
   B(settingsCard,x,92,content,158);B(settingsTitle,0,0,content,32);B(startup,0,38,content,30);B(learning,0,74,content,30);B(learningHint,34,109,content-34,48);
   B(personal,x,268,content,Math.Max(366,viewport-292));
   B(about,x,92,bodyWidth,Math.Max(1,min-118));
   for(int i=0;i<3;i++){int left=ClientSize.Width-U((3-i)*46);caption[i].SetBounds(left,0,ClientSize.Width-U((2-i)*46)-left,U(32));caption[i].BringToFront();}
   bool maximized=WindowState==FormWindowState.Maximized;
   caption[1].Icon=maximized?Glyph.Restore:Glyph.Maximize;
   string action=maximized?"Восстановить":"Развернуть";
   if(caption[1].AccessibleName!=action){caption[1].AccessibleName=action;tips.SetToolTip(caption[1],action);caption[1].Invalidate();}
  }finally{layingOut=false;}}
  float ArrangeAbout(float width){
   float y=0;
   for(int i=0;i<topics.Length;i++){
    B(topics[i],0,y,width,30);y+=32;
    var l=notes[i];
    float height=TextRenderer.MeasureText(l.Text,l.Font,new Size(Math.Max(1,U(width)),int.MaxValue),TextFormatFlags.WordBreak|TextFormatFlags.NoPadding).Height/ViewScale+3;
    B(l,0,y,width,height);y+=height+20;
   }
   return y-20;
  }
  protected override bool ProcessCmdKey(ref Message msg,Keys key){
   if(built&&(page==3||sidebar.ContainsFocus)&&(key==Keys.PageDown||key==Keys.PageUp)){
    int delta=Math.Max(1,scroll.ClientSize.Height-U(40));
    scroll.AutoScrollPosition=new Point(0,Math.Max(0,-scroll.AutoScrollPosition.Y+(key==Keys.PageDown?delta:-delta)));
    return true;
   }
   return base.ProcessCmdKey(ref msg,key);
  }
  void ToggleMaximize(){WindowState=WindowState==FormWindowState.Maximized?FormWindowState.Normal:FormWindowState.Maximized;PerformLayout();}
  void DragWindow(object o,MouseEventArgs e){if(e.Button==MouseButtons.Left&&e.Y<U(90)){if(e.Clicks==2)ToggleMaximize();else WindowFrame.Drag(Handle);}}
  protected override CreateParams CreateParams{get{var cp=base.CreateParams;cp.Style=(cp.Style|0x00040000|0x00020000|0x00010000|0x00080000)&~0x00c00000;return cp;}}
  protected override void OnHandleCreated(EventArgs e){base.OnHandleCreated(e);WindowFrame.StyleWindow(Handle);}
  protected override void WndProc(ref Message m){if(m.Msg==0x7c&&m.WParam.ToInt64()==-16)WindowFrame.StripCaption(m.LParam);if(m.Msg==0x83||m.Msg==0x85){m.Result=IntPtr.Zero;return;}if(m.Msg==0x86){m.Result=new IntPtr(1);return;}if(m.Msg==0x312&&m.WParam.ToInt32()==1){pause.AccessibilityObject.DoDefaultAction();return;}if(m.Msg==0x84&&built){Point p=PointToClient(new Point((short)(m.LParam.ToInt64()&0xffff),(short)((m.LParam.ToInt64()>>16)&0xffff)));int hit=WindowFrame.HitTest(p,ClientSize,U(7),WindowState==FormWindowState.Maximized);if(hit!=1){m.Result=new IntPtr(hit);return;}if(p.Y<U(32)&&p.X<ClientSize.Width-U(138)){m.Result=new IntPtr(2);return;}}if(m.Msg==0x2e0&&built){dpiScale=(m.WParam.ToInt32()&0xffff)/96f;ApplyTypography();WindowFrame.ApplySuggestedBounds(this,m.LParam);PerformLayout();m.Result=IntPtr.Zero;return;}if(m.Msg==0x24){base.WndProc(ref m);WindowFrame.ConstrainMaximize(Handle,m.LParam);return;}base.WndProc(ref m);}
  protected override void Dispose(bool disposing){if(disposing){built=false;timer.Dispose();tips.Dispose();if(IsHandleCreated)Native.UnregisterHotKey(Handle,1);if(keyboard!=null)keyboard.Dispose();if(popup!=null)popup.Dispose();if(guard!=null)guard.Dispose();if(tray!=null){tray.Visible=false;tray.Dispose();}if(trayMenu!=null)trayMenu.Dispose();if(vocabulary!=null)vocabulary.Dispose();engine.Vocabulary=null;}base.Dispose(disposing);if(disposing){if(appIcon!=null)appIcon.Dispose();foreach(var f in fonts)f.Dispose();fonts.Clear();}}
  static Icon CreateIcon(){using(var stream=typeof(MainForm).Assembly.GetManifestResourceStream("app.ico"))using(var icon=new Icon(stream))return (Icon)icon.Clone();}
 }
}

