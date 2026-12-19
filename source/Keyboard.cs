using System;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Windows.Automation;
using System.Windows.Automation.Text;

namespace LayoutFlow {
    // Field protection uses metadata. For caret boundaries only, inspect one preceding
    // character and an empty-field placeholder/value check. No clipboard or typed-text logs.
    internal sealed class FocusGuard : IDisposable {
        internal sealed class Snapshot {
            internal IntPtr Window, Focus;
            internal int Stamp, Epoch, Request;
            internal bool Safe, Beginning;
            internal bool NativeEdit, Multiline;
            internal string Reason,EditorId;
        }
        volatile Snapshot current = new Snapshot {Reason="Проверка поля ввода…"};
        volatile bool stopping;
        volatile string exclusions;
        int epoch;
        int focusVersion;
        int refreshRequest;
        int inspectAfter;
        volatile bool active=true;
        internal int InspectionCount;
        int activityStamp=Environment.TickCount,requestedStamp,activityRefresh;
        internal void SetActive(bool value){active=value;Invalidate(0);}
        internal void Activity(bool deleting=false){int now=Environment.TickCount;Interlocked.Exchange(ref activityStamp,now);if(deleting){Interlocked.Exchange(ref inspectAfter,unchecked(now+180));try{refresh.Set();}catch(ObjectDisposedException){}}else if(unchecked(now-activityRefresh)>=200){activityRefresh=now;try{refresh.Set();}catch(ObjectDisposedException){}}}
        internal sealed class WordRequest {
            internal IntPtr Window,Focus;internal string EditorId,Word,Expected;internal int Epoch,Stamp;
            internal bool Exact,Tail,Context;internal int Budget,Observed;
            internal volatile bool Done,Cancelled;
            internal bool Manual,Selected,AllowDigits;internal int Spaces,ObservedContext;internal string CertifiedEditor,ContextText;
        }
        volatile WordRequest wordRequest;
        internal volatile string InspectionStage="initial";
        internal int RefreshRequest {get{return Interlocked.CompareExchange(ref refreshRequest,0,0);}}
        readonly AutoResetEvent refresh=new AutoResetEvent(false),published=new AutoResetEvent(false);
        readonly Thread worker,events;
        readonly AutomationFocusChangedEventHandler focusChanged;
        readonly object focusEventLock=new object();
        string lastFocusEventId;
        bool lastFocusEventSecret;
        sealed class ProcessEntry {internal IntPtr Window;internal uint Id;internal int Stamp;internal string Name;}
        volatile ProcessEntry processCache;
        internal Snapshot Current { get { return current; } }
        internal int Epoch { get { return Interlocked.CompareExchange(ref epoch,0,0); } }
        internal int FocusVersion { get { return Interlocked.CompareExchange(ref focusVersion,0,0); } }
        internal FocusGuard(string excluded) {
            exclusions=excluded;
            focusChanged=delegate(object sender,AutomationFocusChangedEventArgs e) {
                if(stopping||!active)return;
                // Chromium can announce the same editable element again while updating suggestions.
                // Keep its word buffer, but invalidate immediately for a different/secret field.
                try {
                    var element=sender as AutomationElement;var previous=current;
                    if(element!=null){
                        var info=element.Current;
                        // Chromium queues focus events for a toolbar/button/old paragraph
                        // after the actual caret has already moved. Those stale events
                        // must not cancel an inspection of the currently focused editor.
                        if(!info.HasKeyboardFocus)return;
                        string id=Identity(element);bool secret=info.IsPassword;
                        lock(focusEventLock){if(id==lastFocusEventId&&secret==lastFocusEventSecret)return;if(lastFocusEventId!=null&&(id!=lastFocusEventId||secret!=lastFocusEventSecret)&&(id!=previous.EditorId||secret))Interlocked.Increment(ref focusVersion);lastFocusEventId=id;lastFocusEventSecret=secret;}
                        if(previous.Safe&&!secret&&id==previous.EditorId)return;
                    }
                }catch{}
                Invalidate(0);
            };
            worker=new Thread(Run) {IsBackground=true,Name="LayoutFlow field protection"};
            worker.SetApartmentState(ApartmentState.MTA); worker.Start();
            // UIA event registration can take seconds. It must never hold up the first field check.
            events=new Thread(delegate(){try{Automation.AddAutomationFocusChangedEventHandler(focusChanged);while(!stopping)Thread.Sleep(100);}catch{}finally{try{Automation.RemoveAutomationFocusChangedEventHandler(focusChanged);}catch{}}}) {IsBackground=true,Name="LayoutFlow focus events"};
            events.SetApartmentState(ApartmentState.MTA);events.Start();
        }
        static string Identity(AutomationElement element){return string.Join(".",Array.ConvertAll(element.GetRuntimeId(),delegate(int n){return n.ToString();}));}
        static bool StartsAtWordBoundary(AutomationElement element){
            object value;if(!element.TryGetCurrentPattern(TextPattern.Pattern,out value))return false;
            var text=(TextPattern)value;var selection=text.GetSelection();
            if(selection.Length!=1)return false;
            if(selection[0].CompareEndpoints(TextPatternRangeEndpoint.Start,text.DocumentRange,TextPatternRangeEndpoint.Start)==0)return true;
            var left=selection[0].Clone();left.MoveEndpointByRange(TextPatternRangeEndpoint.End,selection[0],TextPatternRangeEndpoint.Start);
            if(left.MoveEndpointByUnit(TextPatternRangeEndpoint.Start,TextUnit.Character,-1)==-1){string previous=left.GetText(1);if(previous.Length==1&&char.IsWhiteSpace(previous[0]))return true;}
            // Chromium exposes the accessible label as the text range of an empty
            // contenteditable paragraph. Its caret then appears *inside* that label.
            // Confirm emptiness through ValuePattern instead of treating it as a partial word.
            string label=element.Current.Name??"";
            if(label.Length<=256 && text.DocumentRange.GetText(label.Length+1)==label && element.TryGetCurrentPattern(ValuePattern.Pattern,out value))return string.IsNullOrEmpty(((ValuePattern)value).Current.Value);
            return false;
        }
        internal void SetExclusions(string value) {exclusions=value;Invalidate(0);}
        internal void Invalidate(int delay=15) {if(stopping)return;Interlocked.Exchange(ref inspectAfter,unchecked(Environment.TickCount+delay));Interlocked.Increment(ref epoch);try{refresh.Set();}catch(ObjectDisposedException){}}
        internal bool Safe(IntPtr window,IntPtr focus) {
            Snapshot s=Check(window,focus,false,0);
            return s.Safe && s.Window==window && s.Focus==focus && s.Epoch==Epoch && unchecked(Environment.TickCount-s.Stamp)<800;
        }
        bool Excluded(IntPtr window) {
            uint pid;Native.GetWindowThreadProcessId(window,out pid);ProcessEntry cache=processCache;
            if(cache==null || cache.Window!=window || cache.Id!=pid || unchecked(Environment.TickCount-cache.Stamp)>1000) {
                string name;using(var p=Process.GetProcessById((int)pid))name=p.ProcessName;
                cache=new ProcessEntry {Window=window,Id=pid,Name=name,Stamp=Environment.TickCount};processCache=cache;
            }
            foreach(string entry in exclusions.Split(new[]{'\r','\n',',',';'},StringSplitOptions.RemoveEmptyEntries)) {
                string name=entry.Trim();if(name.EndsWith(".exe",StringComparison.OrdinalIgnoreCase))name=name.Substring(0,name.Length-4);
                if(string.Equals(name,cache.Name,StringComparison.OrdinalIgnoreCase))return true;
            }
            return false;
        }
        internal Snapshot Check(IntPtr window,IntPtr focus,bool forceFresh=false,int budget=80) {
            if(budget<=0){var ready=current;if(ready.Safe&&Matches(ready,window,focus))return ready;
                int now=Environment.TickCount;if(unchecked(now-requestedStamp)>=75){requestedStamp=now;Interlocked.Increment(ref refreshRequest);try{refresh.Set();}catch(ObjectDisposedException){}}
                return new Snapshot{Window=window,Focus=focus,Epoch=Epoch,Stamp=now,Reason="Проверка поля ввода…"};}
            // Standard EDIT HWNDs expose password/selection metadata directly. No UIA polling delay,
            // no document text, and no cached "safe" answer if this fresh check times out.
            if(focus!=IntPtr.Zero && Native.StandardEdit(focus)) {
                var s=new Snapshot {Window=window,Focus=focus,Epoch=Epoch,Stamp=Environment.TickCount,NativeEdit=true,Reason="Поле недоступно: исправление отключено"};
                try {
                    int style=Native.GetWindowLong(focus,-16);s.Multiline=(style&4)!=0;
                    UIntPtr password;
                    bool inspected=Native.SendMessageTimeout(focus,0xd2,UIntPtr.Zero,IntPtr.Zero,3,4,out password)!=IntPtr.Zero;
                    bool secret=(style&0x20)!=0 || inspected && password!=UIntPtr.Zero;
                    bool excluded=Excluded(window);
                    s.Safe=inspected && !secret && !excluded && Native.StandardActive(window);
                    if(s.Safe){bool beginning;if(Native.SelectionBeginsAtStart(focus,out beginning))s.Beginning=beginning;}
                    s.Reason=secret ? "Защищённое поле: исправление отключено" : excluded ? "Приложение в исключениях" : s.Safe ? "Готов к вводу" : s.Reason;
                }catch {s.Safe=false;}
                current=s;return s;
            }
            Snapshot cached=current;
            if(!forceFresh&&cached.Safe&&Matches(cached,window,focus))return cached;
            // After a click/shortcut, waiting for the 140 ms poll drops a short first
            // word. Ask the background inspector now. UIA never runs on the hook thread;
            // request a wait of at most 80 ms, then fail closed without retaining input.
            int request=Interlocked.Increment(ref refreshRequest),started=Environment.TickCount;
            try {
                refresh.Set();
                while(!stopping){
                    var next=current;if(next.Request>=request&&Matches(next,window,focus))return next;
                    int remaining=Math.Min(250,budget)-unchecked(Environment.TickCount-started);if(remaining<=0)break;
                    published.WaitOne(remaining);
                }
            }catch(ObjectDisposedException){}
            return new Snapshot{Window=window,Focus=focus,Epoch=Epoch,Stamp=Environment.TickCount,Reason="Проверка поля ввода…"};
        }
        bool Matches(Snapshot value,IntPtr window,IntPtr focus){return value.Window==window&&value.Focus==focus&&value.Epoch==Epoch&&unchecked(Environment.TickCount-value.Stamp)<800;}
        internal string RecoverWord(IntPtr window,IntPtr focus,string editorId,string expected,bool exact,bool tail=false,int budget=4,int observed=0){
            budget=Math.Min(4,budget);
            var request=new WordRequest{Window=window,Focus=focus,EditorId=editorId,Expected=expected,Exact=exact,Tail=tail,Epoch=Epoch,Stamp=Environment.TickCount,Budget=Math.Max(1,Math.Min(250,budget)),Observed=observed,Context=observed>0};wordRequest=request;
            try{
                refresh.Set();while(!stopping&&!request.Done){int remaining=request.Budget-unchecked(Environment.TickCount-request.Stamp);if(remaining<=0)break;published.WaitOne(remaining);}
                if(request.Done&&request.Epoch==Epoch&&Native.GetForegroundWindow()==window&&Native.FocusWindow(window)==focus)return request.Word;
                return null;
            }finally{request.Cancelled=true;request.Word=null;if(wordRequest==request)wordRequest=null;}
        }
        internal WordRequest BeginManual(IntPtr window,IntPtr focus,string preferred,int observed=0,bool allowDigits=false){
            var request=new WordRequest{Window=window,Focus=focus,Epoch=Epoch,Stamp=Environment.TickCount,Budget=1000,Manual=true,Expected=preferred,ObservedContext=observed,AllowDigits=allowDigits};
            var old=wordRequest;if(old!=null)old.Cancelled=true;wordRequest=request;Activity();refresh.Set();return request;
        }
        static string ReadManual(AutomationElement element,WordRequest request){
            if(!element.Current.HasKeyboardFocus||element.Current.IsPassword)return null;object value;if(!element.TryGetCurrentPattern(TextPattern.Pattern,out value))return null;
            var text=(TextPattern)value;var ranges=text.GetSelection();if(ranges.Length!=1)return null;var caret=ranges[0];
            if(caret.CompareEndpoints(TextPatternRangeEndpoint.Start,caret,TextPatternRangeEndpoint.End)!=0){string selected=caret.GetText(65);if(selected.Length==0||selected.Length>64)return null;foreach(char c in selected)if(!CaretWord.TokenCharacter(c,request.AllowDigits))return null;request.Selected=true;return selected;}
            var before=caret.Clone();before.MoveEndpointByUnit(TextPatternRangeEndpoint.Start,TextUnit.Character,-65);bool start=before.CompareEndpoints(TextPatternRangeEndpoint.Start,text.DocumentRange,TextPatternRangeEndpoint.Start)==0;
            var after=caret.Clone();after.MoveEndpointByUnit(TextPatternRangeEndpoint.End,TextUnit.Character,1);string left=before.GetText(65),right=after.GetText(1);
            if(!string.IsNullOrEmpty(request.Expected)&&left.EndsWith(request.Expected,StringComparison.Ordinal)&&(left.Length==request.Expected.Length?start:char.IsWhiteSpace(left[left.Length-request.Expected.Length-1]))&&(right.Length==0||char.IsWhiteSpace(right[0]))){int end=request.Expected.Length;while(end>0&&request.Expected[end-1]==' ')end--;request.Spaces=request.Expected.Length-end;return request.Expected.Substring(0,end);}
            int tail=left.Length;while(tail>0&&left[tail-1]==' ')tail--;request.Spaces=left.Length-tail;string word=CaretWord.Parse(left.Substring(0,tail),start,right,request.AllowDigits);if(word!=null&&request.ObservedContext>0)request.ContextText=CaretWord.Context(left.Substring(0,tail),start,right,word,Math.Max(0,request.ObservedContext-request.Spaces));return word;
        }
        static string ReadCaretWord(AutomationElement element,bool tail,string expected,int observed=0){
            if(!element.Current.HasKeyboardFocus||element.Current.IsPassword)return null;
            object pattern;if(!element.TryGetCurrentPattern(TextPattern.Pattern,out pattern))return null;
            var text=(TextPattern)pattern;var ranges=text.GetSelection();if(ranges.Length!=1)return null;
            var caret=ranges[0];if(caret.CompareEndpoints(TextPatternRangeEndpoint.Start,caret,TextPatternRangeEndpoint.End)!=0)return null;
            var before=caret.Clone();before.MoveEndpointByUnit(TextPatternRangeEndpoint.Start,TextUnit.Character,-65);
            bool start=before.CompareEndpoints(TextPatternRangeEndpoint.Start,text.DocumentRange,TextPatternRangeEndpoint.Start)==0;
            var after=caret.Clone();after.MoveEndpointByUnit(TextPatternRangeEndpoint.End,TextUnit.Character,1);
            string left=before.GetText(65),right=after.GetText(1);
            string result=observed>0?CaretWord.ResolveContext(left,start,right,expected,observed):tail?(left.EndsWith(expected,StringComparison.Ordinal)&&(left.Length==expected.Length?start:char.IsWhiteSpace(left[left.Length-expected.Length-1]))&&(right.Length==0||char.IsWhiteSpace(right[0]))?expected:null):CaretWord.Parse(left,start,right);
            return element.Current.HasKeyboardFocus&&!element.Current.IsPassword?result:null;
        }
        void Run() {
            try {
            while(!stopping) {
                if(!active){refresh.WaitOne();continue;}
                // A mouse/modifier hook runs before the target receives the event.
                // Let it settle before certifying the newly focused editor.
                int delay=unchecked(Interlocked.CompareExchange(ref inspectAfter,0,0)-Environment.TickCount);
                if(delay>0&&delay<=1000){refresh.WaitOne(delay);continue;}
                Interlocked.Increment(ref InspectionCount);int version=Epoch;
                WordRequest recovery=wordRequest;string recovered=null;bool recoveryFinished=false;
                InspectionStage="foreground";
                var next=new Snapshot {Epoch=version,Request=Interlocked.CompareExchange(ref refreshRequest,0,0),Reason="Поле не поддерживает безопасное исправление"};
                try {
                    next.Window=Native.GetForegroundWindow(); next.Focus=Native.FocusWindow(next.Window);
                    uint pid; Native.GetWindowThreadProcessId(next.Window,out pid);
                    string process;
                    using(var p=Process.GetProcessById((int)pid)) process=p.ProcessName.ToLowerInvariant();
                    bool excluded=false;
                    foreach(string item in exclusions.Split(new[]{'\r','\n',',',';'},StringSplitOptions.RemoveEmptyEntries)) {
                        string name=item.Trim().ToLowerInvariant(); if(name.EndsWith(".exe")) name=name.Substring(0,name.Length-4);
                        if(name==process) {excluded=true;break;}
                    }
                    if(excluded) next.Reason="Приложение в исключениях: "+process;
                    else if(!Native.StandardActive(next.Window)) next.Reason="Нужна стандартная раскладка ENG US или РУС";
                    else {
                        InspectionStage="focused-element";AutomationElement element=AutomationElement.FocusedElement;
                        if(element!=null) {
                            InspectionStage="properties";var info=element.Current;
                            bool editable=info.ControlType==ControlType.Edit || info.ControlType==ControlType.Document;
                            bool password=info.IsPassword;
                            string cls=Native.ClassName(next.Focus);
                            bool nativeEdit=cls.IndexOf("edit",StringComparison.OrdinalIgnoreCase)>=0;
                            next.NativeEdit=Native.StandardEdit(next.Focus);next.Multiline=(Native.GetWindowLong(next.Focus,-16)&4)!=0;
                            if(nativeEdit) {
                                if((Native.GetWindowLong(next.Focus,-16)&0x20)!=0) password=true;
                                UIntPtr answer;
                                if(Native.SendMessageTimeout(next.Focus,0xd2,UIntPtr.Zero,IntPtr.Zero,2,25,out answer)!=IntPtr.Zero && answer!=UIntPtr.Zero) password=true;
                                UIntPtr selection;
                                if(Native.SendMessageTimeout(next.Focus,0xb0,UIntPtr.Zero,IntPtr.Zero,2,25,out selection)!=IntPtr.Zero && selection==UIntPtr.Zero) next.Beginning=true;
                            }
                            next.Safe=editable && !password && info.IsEnabled && !info.IsOffscreen && info.ProcessId==(int)pid;
                            if(next.Safe){InspectionStage="boundary";next.EditorId=Identity(element);if(!nativeEdit)next.Beginning=(current.Epoch==version&&current.EditorId==next.EditorId?current.Beginning:StartsAtWordBoundary(element));
                                if(recovery!=null&&!recovery.Cancelled&&recovery.Epoch==version&&recovery.Window==next.Window&&recovery.Focus==next.Focus&&(recovery.Manual||recovery.EditorId==next.EditorId||recovery.Tail&&recovery.EditorId==null&&Native.StandardEdit(next.Focus))&&unchecked(Environment.TickCount-recovery.Stamp)<recovery.Budget){
                                    recovered=recovery.Manual?ReadManual(element,recovery):ReadCaretWord(element,recovery.Tail,recovery.Expected,recovery.Observed);recovery.CertifiedEditor=next.EditorId;
                                    bool match=!recovery.Manual&&recovered!=null&&(recovery.Context||!recovery.Exact?recovered.EndsWith(recovery.Expected,StringComparison.Ordinal):recovered==recovery.Expected);
                                    bool prefix=!recovery.Manual&&recovery.Exact&&recovered!=null&&recovered.Length>recovery.Expected.Length&&recovered.EndsWith(recovery.Expected,StringComparison.Ordinal);
                                    recoveryFinished=recovery.Manual||match||prefix;
                                }
                            }
                            next.Reason=password ? "Защищённое поле: исправление отключено" : next.Safe ? "Готов к вводу" : next.Reason;
                        }
                    }
                } catch {next.Safe=false;next.Reason="Поле недоступно: исправление отключено";}
                if(next.Safe && (Native.GetForegroundWindow()!=next.Window || Native.FocusWindow(next.Window)!=next.Focus)){next.Safe=false;next.Reason="Проверка поля ввода…";}
                next.Stamp=Environment.TickCount;
                bool retryRecovery=false;
                if(version==Epoch){current=next;if(recovery!=null&&!recovery.Cancelled){
                    bool same=recovery.Epoch==version&&recovery.Window==next.Window&&recovery.Focus==next.Focus&&(recovery.Manual||recovery.EditorId==next.EditorId||recovery.Tail&&recovery.EditorId==null&&Native.StandardEdit(next.Focus));
                    if(recoveryFinished||!next.Safe||!same||unchecked(Environment.TickCount-recovery.Stamp)>=recovery.Budget){recovery.Word=next.Safe?recovered:null;recovery.Done=true;}
                    else retryRecovery=true;
                }published.Set();InspectionStage="published";}
                // UIA can answer before Chromium has applied the preceding physical
                // keys. Recheck the same editor until it reflects the observed suffix,
                // keeping the original 80 ms deadline and never accepting a mismatch.
                if(retryRecovery){refresh.WaitOne(5);refresh.Set();}
                refresh.WaitOne(unchecked(Environment.TickCount-activityStamp)<700?350:Timeout.Infinite);
            }
            }finally{try{published.Set();}catch{}refresh.Dispose();published.Dispose();}
        }
        public void Dispose() {stopping=true;Interlocked.Increment(ref epoch);try{refresh.Set();published.Set();}catch(ObjectDisposedException){}}
    }

    internal sealed class Keyboard : IDisposable {
        readonly Engine engine;
        readonly FocusGuard guard;
        readonly Native.HookProc keyCallback,mouseCallback;
        IntPtr keyHook,mouseHook,window,focus,layout;
        string buffer="";
        bool boundary, blocked, enabled;
        readonly bool[] down=new bool[256];
        int guardEpoch=-1,lastTick;
        string lastWord="";
        int lastLanguage,lastSpaces;
        Decision undo;
        int undoSource;
        bool suppressF8;
        readonly LayoutTransition transition=new LayoutTransition();
        readonly ManualLayoutChange manual=new ManualLayoutChange();
        string rolledText="",rolledEditorId;
        string editorId;
        bool missedInput;
        IntPtr missedWindow,missedFocus;
        readonly PhraseHistory history=new PhraseHistory();
        readonly ObservedInput observed=new ObservedInput();
        int outputPending;
        int inputSerial;
        readonly System.Windows.Forms.Timer manualTimer=new System.Windows.Forms.Timer{Interval=10};
        FocusGuard.WordRequest manualRequest;Action<FocusGuard.WordRequest> manualAction;int manualSerial;
        void CancelManual(){manualTimer.Stop();if(manualRequest!=null)manualRequest.Cancelled=true;manualRequest=null;manualAction=null;}
        void StartManual(IntPtr target,IntPtr edit,string preferred,Action<FocusGuard.WordRequest> action,bool allowDigits=false){CancelManual();manualSerial=inputSerial;manualRequest=new FocusGuard.WordRequest{Window=target,Focus=edit,Expected=preferred,Epoch=guard.Epoch,Stamp=Environment.TickCount,AllowDigits=allowDigits};manualAction=action;manualTimer.Start();}
        void PollManual(object sender,EventArgs args){var request=manualRequest;if(request==null)return;
            if(!enabled||manualSerial!=inputSerial||request.Epoch!=guard.Epoch||Native.GetForegroundWindow()!=request.Window||Native.FocusWindow(request.Window)!=request.Focus||unchecked(Environment.TickCount-request.Stamp)>1100){CancelManual();return;}
            if(!request.Manual){if(outputPending>0)return;manualRequest=guard.BeginManual(request.Window,request.Focus,request.Expected,request.ObservedContext,request.AllowDigits);return;}
            if(!request.Done)return;var action=manualAction;CancelManual();if(request.Word==null||!guard.Safe(request.Window,request.Focus)||guard.Current.EditorId!=request.CertifiedEditor)return;
            window=request.Window;focus=request.Focus;editorId=request.CertifiedEditor;guardEpoch=guard.Epoch;layout=Native.GetKeyboardLayout(Native.GetWindowThreadProcessId(window,out ignoredPid));try{action(request);}finally{request.Word=null;request.ContextText=null;}
        }
        uint ignoredPid;
        void ManualF8(IntPtr target,IntPtr edit){if(undo!=null&&outputPending>0&&target==window&&edit==focus&&guard.Safe(window,focus)){Undo();return;}var previous=undo;int source=undoSource,spaces=lastSpaces;
            StartManual(target,edit,previous==null?null:previous.Replacement+new string(' ',spaces),delegate(FocusGuard.WordRequest request){
                if(previous!=null&&!request.Selected&&request.Word==previous.Replacement&&request.Spaces==spaces){undo=previous;undoSource=source;lastSpaces=spaces;Undo();return;}
                string word=request.Word;int language=0x409;foreach(char c in word)if(c>='а'&&c<='я'||c>='А'&&c<='Я'||c=='ё'||c=='Ё'){language=0x419;break;}
                string replacement=Engine.Map(word,language);if(replacement==word)return;
                bool replaced=request.Selected?Replace(0,replacement):ReplaceWord(word,replacement,request.Spaces,request.Spaces);if(!replaced)return;
                RequestLanguage(language==0x419?0x409:0x419);undo=new Decision(word,replacement,language==0x419?0x409:0x419);undoSource=language;lastWord=replacement;lastLanguage=undo.Language;lastSpaces=request.Spaces;buffer="";blocked=false;boundary=true;
            },true);
        }
        void DeferredSpace(IntPtr target,IntPtr edit,int language,string suffix="",string expectedEditor=null){
            int version=guard.FocusVersion,length=observed.CompletedLength;
            int available=observed.Available(target,edit,version,Environment.TickCount);
            if(length<1||length+1>available||length<suffix.Length)return;
            StartManual(target,edit,null,delegate(FocusGuard.WordRequest request){
                if(request.Selected||request.Spaces!=1||version!=guard.FocusVersion||
                   expectedEditor!=null&&expectedEditor!=request.CertifiedEditor||
                   !ObservedInput.Verified(request.Word,suffix,length))return;
                bool spellingOnly;Decision[] choices;var decision=engine.CompleteWord(request.Word,language,out spellingOnly,out choices);
                if(decision!=null){int previous=0;if(!spellingOnly)decision=PhraseHistory.ExpandVerified(engine,decision,language,request.ContextText,out previous);
                    if(ReplaceWord(decision.Original,decision.Replacement,1,1)){if(!spellingOnly)RequestLanguage(decision.Language);undo=decision;undoSource=language;lastWord=decision.Replacement;lastLanguage=decision.Language;lastSpaces=1;buffer="";boundary=true;blocked=false;Corrections+=previous+1;observed.Clear();}return;}
                if(choices!=null&&ChoiceOffered!=null){offer=new Offer{Id=++offerSequence,Stamp=Environment.TickCount,Epoch=guard.Epoch,Window=target,Focus=edit,EditorId=request.CertifiedEditor,Word=request.Word,Choices=choices};ChoiceOffered(offer);}
                engine.ObserveWord(request.Word,language,choices==null);
            });manualRequest.ObservedContext=available;
        }
        internal sealed class Offer {internal int Id,Stamp,Epoch,Selected;internal IntPtr Window,Focus;internal string EditorId,Word;internal Decision[] Choices;}
        Offer offer;int offerSequence;
        readonly bool[] suppressedChoices=new bool[256];
        internal Action<Offer> ChoiceOffered;
        internal Action ChoiceDismissed;
        internal Action ChoiceSelectionChanged;
        internal IntPtr ChoiceWindow;
        internal Offer CurrentOffer {get{return offer;}}
        internal void DismissChoice(){if(offer==null)return;offer=null;if(ChoiceDismissed!=null)ChoiceDismissed();}
        internal bool OfferCurrent(int id){return offer!=null&&offer.Id==id&&unchecked(Environment.TickCount-offer.Stamp)<8000&&offer.Epoch==guard.Epoch&&Native.GetForegroundWindow()==offer.Window&&Native.FocusWindow(offer.Window)==offer.Focus;}
        internal bool ApplyChoice(int id,int index){
            var pending=offer;if(!OfferCurrent(id)||index<0||index>=pending.Choices.Length){DismissChoice();return false;}
            var selected=pending.Choices[index];DismissChoice();
            StartManual(pending.Window,pending.Focus,pending.Word+" ",delegate(FocusGuard.WordRequest request){
                if(request.Selected||request.Word!=pending.Word||request.Spaces!=1||request.CertifiedEditor!=pending.EditorId)return;
                if(!ReplaceWord(pending.Word,selected.Replacement,1,1))return;
                undo=selected;undoSource=selected.Language;lastWord=selected.Replacement;lastLanguage=selected.Language;lastSpaces=1;boundary=true;history.Clear();Corrections++;
            });return true;
        }
        internal int Corrections {get;private set;}
        internal string Error {get;private set;}
        internal bool Enabled {get{return enabled;}set{enabled=value;CancelManual();Clear();}}
        internal string Status {get{return !enabled ? "Автопереключение выключено" : guard.Current.Reason;}}

        internal Keyboard(Engine engine,FocusGuard guard) {
            this.engine=engine;this.guard=guard;
            manualTimer.Tick+=PollManual;
            keyCallback=KeyHook;mouseCallback=MouseHook;
            keyHook=Native.SetWindowsHookEx(13,keyCallback,Native.GetModuleHandle(null),0);
            mouseHook=Native.SetWindowsHookEx(14,mouseCallback,Native.GetModuleHandle(null),0);
            if(keyHook==IntPtr.Zero || mouseHook==IntPtr.Zero) {Dispose();throw new System.ComponentModel.Win32Exception(Marshal.GetLastWin32Error(),"Не удалось подключить клавиатуру");}
        }
        void ClearWord() {DismissChoice();buffer="";lastWord="";undo=null;blocked=false;history.Clear();}
        void ClearInput() {ClearWord();boundary=false;guardEpoch=-1;transition.Clear();missedInput=false;}
        void Clear(bool keepObservation=false) {ClearInput();manual.Clear();rolledText="";rolledEditorId=null;missedInput=false;if(!keepObservation)observed.Clear();}
        IntPtr MouseHook(int code,IntPtr message,IntPtr data) {
            if(code>=0 && (message.ToInt32()==0x201 || message.ToInt32()==0x204 || message.ToInt32()==0x207 || message.ToInt32()==0x20a || message.ToInt32()==0x20e)) {
                var mouse=(Native.MouseData)Marshal.PtrToStructure(data,typeof(Native.MouseData));
                inputSerial++;CancelManual();
                if(ChoiceWindow==IntPtr.Zero||Native.GetAncestor(Native.WindowFromPoint(mouse.point),2)!=ChoiceWindow){Clear();guard.Invalidate();}
            }
            return Native.CallNextHookEx(mouseHook,code,message,data);
        }
        IntPtr KeyHook(int code,IntPtr message,IntPtr data) {
            if(code<0) return Native.CallNextHookEx(keyHook,code,message,data);
            var key=(Native.KeyData)Marshal.PtrToStructure(data,typeof(Native.KeyData));
            if((key.flags&0x10)!=0) {
                if(key.extra.ToUInt64()==Native.OutputEnd)outputPending=Math.Max(0,outputPending-1);
                else if(key.extra.ToUInt64()!=0x4c46574c) {Clear();guard.Invalidate();}
                return Native.CallNextHookEx(keyHook,code,message,data);
            }
            bool up=message.ToInt32()==0x101 || message.ToInt32()==0x105;
            int vk=(int)key.vk;
            if(vk>=256) return Native.CallNextHookEx(keyHook,code,message,data);
            down[vk]=!up;
            if(!up){inputSerial++;CancelManual();}
            if(!up&&suppressedChoices[vk]&&!(offer!=null&&(vk==0x26||vk==0x28)))return new IntPtr(1);
            bool modifier=vk==0x10||vk==0x11||vk==0x12||(vk>=0xa0&&vk<=0xa5)||vk==0x5b||vk==0x5c;
            if(enabled&&modifier){
                if(Control||down[0x5b]||down[0x5c])rolledText="";
                IntPtr target=Native.GetForegroundWindow();
                manual.Modifier(vk,up,Alt,Shift,Control,down[0x5b]||down[0x5c],target,Native.Language(target),Native.OnlyStandardPair(),Environment.TickCount);
            }
            if(up) {
                if(suppressedChoices[vk]){suppressedChoices[vk]=false;return new IntPtr(1);}
                if(rolledText.Length>0&&!Alt&&!Shift)FlushRolled();
                if(vk==0x77 && suppressF8) {suppressF8=false;return new IntPtr(1);}
                return Native.CallNextHookEx(keyHook,code,message,data);
            }
            try {if(Handle(key)) return new IntPtr(1);}
            catch {Clear();Error="Ошибка обработки. Автопереключение выключено.";enabled=false;}
            return Native.CallNextHookEx(keyHook,code,message,data);
        }
        bool Control {get{return down[0x11]||down[0xa2]||down[0xa3];}}
        bool Alt {get{return down[0x12]||down[0xa4]||down[0xa5];}}
        bool Shift {get{return down[0x10]||down[0xa0]||down[0xa1];}}
        void FlushRolled(){
            string text=rolledText,id=rolledEditorId;rolledText="";rolledEditorId=null;
            try{var field=guard.Check(window,focus,true,0);if(!field.Safe||field.EditorId!=id||!Replace(0,text))Clear();}catch{Clear();}
        }
        bool Handle(Native.KeyData key) {
            int vk=(int)key.vk;
            if(!enabled) return false;
            if(vk==8||vk==0x2e){
                guard.Activity(true);DismissChoice();
                if(vk==8&&!Control&&!Alt&&!Shift&&undo!=null&&Native.GetForegroundWindow()==window&&Native.FocusWindow(window)==focus&&guard.Safe(window,focus)){Undo();return true;}
                if(vk==8&&!Control&&!Alt&&!Shift&&Native.GetForegroundWindow()==window&&Native.FocusWindow(window)==focus){undo=null;history.Clear();observed.Clear();lastWord="";if(buffer.Length>0)buffer=buffer.Substring(0,buffer.Length-1);else{boundary=false;blocked=true;}return outputPending>0&&Replace(1,"");}
                Clear();return false;
            }
            guard.Activity();
            if(vk==0x77&&!Control&&!Alt&&!Shift){DismissChoice();suppressF8=true;ManualF8(Native.GetForegroundWindow(),Native.FocusWindow(Native.GetForegroundWindow()));return true;}
            if(offer!=null){
                if(!Control&&!Alt&&!Shift&&(vk>=0x70&&vk<=0x72||vk==27||vk==0x26||vk==0x28||vk==13)){
                    int id=offer.Id;suppressedChoices[vk]=true;
                    if(vk==27||!OfferCurrent(id))DismissChoice();
                    else if(vk==0x26||vk==0x28){offer.Selected=(offer.Selected+(vk==0x28?1:offer.Choices.Length-1))%offer.Choices.Length;if(ChoiceSelectionChanged!=null)ChoiceSelectionChanged();}
                    else ApplyChoice(id,vk==13?offer.Selected:vk-0x70);
                    return true;
                }
                DismissChoice();
            }
            if(rolledText.Length>0&&!Alt&&!Shift)FlushRolled();
            if(vk==0x10 || vk==0x11 || vk==0x12 || (vk>=0xa0 && vk<=0xa5) || vk==0x5b || vk==0x5c) {
                if(vk!=0x10 && vk!=0xa0 && vk!=0xa1) {ClearInput();observed.Clear();guard.Invalidate();}
                return false;
            }
            bool roll=vk>=0x41&&vk<=0x5a&&manual.CanRoll(Native.GetForegroundWindow(),Alt,Shift,Control,down[0x5b]||down[0x5c],Environment.TickCount);
            manual.OtherKey(Alt,Shift,Control,down[0x5b]||down[0x5c],Native.GetForegroundWindow(),Environment.TickCount);
            if(Control || (Alt&&!roll) || down[0x5b] || down[0x5c]) {Clear();return false;}
            IntPtr target=Native.GetForegroundWindow(), edit=Native.FocusWindow(target);
            bool counted=vk==0x20||vk>=0x30&&vk<=0x5a||vk>=0xba&&vk<=0xe2;
            if(counted)observed.Record(target,edit,guard.FocusVersion,Environment.TickCount,vk==0x20);else observed.Clear();
            uint pid; IntPtr activeLayout=Native.GetKeyboardLayout(Native.GetWindowThreadProcessId(target,out pid));
            int inspectStart=Environment.TickCount;FocusGuard.Snapshot field=guard.Check(target,edit,guardEpoch<0||target!=window||edit!=focus,0);
            // The native render HWND and language may settle during the bounded field
            // check. Validate its result against the current handles, not the old ones.
            if(Native.GetForegroundWindow()!=target){Clear();return false;}
            edit=Native.FocusWindow(target);activeLayout=Native.GetKeyboardLayout(Native.GetWindowThreadProcessId(target,out pid));
            if(!field.Safe || field.Window!=target || field.Focus!=edit || field.Epoch!=guard.Epoch || unchecked(Environment.TickCount-field.Stamp)>=800) {
                bool replay=outputPending>0&&SendVirtual((ushort)vk);Clear(true);if(vk>=0x30&&vk<=0x5a||vk>=0xba&&vk<=0xe2){missedInput=true;missedWindow=target;missedFocus=edit;}if(vk==0x20)DeferredSpace(target,edit,(int)(activeLayout.ToInt64()&0xffff));return replay;
            }
            observed.Bind(field.EditorId);
            bool same=target==window && edit==focus;
            if(!same)transition.Clear();
            int requested;if(manual.Take(target,Environment.TickCount,out requested))transition.Request(requested,Environment.TickCount);
            bool internalChange;int actual=(int)(activeLayout.ToInt64()&0xffff);
            int lang=transition.Resolve(actual,Environment.TickCount,out internalChange);
            if(same && internalChange)layout=activeLayout;
            if(!same || guardEpoch<0 || (!field.NativeEdit && field.EditorId!=editorId) || activeLayout!=layout || unchecked(Environment.TickCount-lastTick)>10000) {
                // A cached start-of-field flag does not certify a new word after
                // an idle timeout or a layout change in the middle of typing.
                bool interrupted=same&&(buffer.Length!=0||blocked);
                ClearWord();window=target;focus=edit;layout=activeLayout;boundary=field.Beginning&&!interrupted;
            }
            editorId=field.EditorId;
            guardEpoch=guard.Epoch;
            lastTick=Environment.TickCount;
            if(vk==0x20) {
                if(Shift) {Clear();return false;}
                undo=null;
                int length=observed.CompletedLength;
                bool recoverMissing=missedInput&&missedWindow==target&&missedFocus==edit||length>buffer.Length;
                bool verifyBoundary=!boundary&&buffer.Length>0;
                missedInput=false;
                if(!blocked&&(recoverMissing||verifyBoundary)){
                    // Never feed an unverified suffix to spelling, layout, suggestions
                    // or learning. A delayed read and a direct edit are mutually exclusive.
                    string recovered=null;
                    if(!field.NativeEdit&&outputPending==0&&length>0&&length<=64&&length>=buffer.Length)
                        recovered=guard.RecoverWord(target,edit,field.EditorId,buffer,!recoverMissing);
                    if(!ObservedInput.Verified(recovered,buffer,length)){
                        DeferredSpace(target,edit,lang,buffer,field.EditorId);
                        ClearWord();boundary=true;
                        return outputPending>0&&Replace(0," ");
                    }
                    buffer=recovered;boundary=true;history.Clear();
                }
                bool spellingOnly=false;
                Decision[] choices=null;
                Decision decision=boundary && !blocked ? engine.CompleteWord(buffer,lang,out spellingOnly,out choices) : null;
                if(decision!=null && Native.StandardLayout(decision.Language)!=IntPtr.Zero) {
                    int previousWords=0;
                    if(spellingOnly)history.Clear();else {
                        int available=observed.Available(target,edit,guard.FocusVersion,Environment.TickCount)-1;
                        if(available>decision.Original.Length){
                            string context=guard.RecoverWord(target,edit,field.EditorId,decision.Original,true,true,Math.Max(1,250-unchecked(Environment.TickCount-inspectStart)),available);
                            decision=PhraseHistory.ExpandVerified(engine,decision,lang,context,out previousWords);
                        }
                        history.Clear();
                    }
                    if(ReplaceWord(decision.Original,decision.Replacement,0,1)) {
                        if(engine.Vocabulary!=null)engine.Vocabulary.Separate();
                        observed.Clear();
                        if(!spellingOnly)RequestLanguage(decision.Language);
                        undo=decision;undoSource=lang;lastWord=decision.Replacement;lastLanguage=decision.Language;lastSpaces=1;
                        buffer="";blocked=false;boundary=true;Corrections+=previousWords+1;return true;
                    }
                    Clear();return false;
                }
                if(choices!=null&&ChoiceOffered!=null){offer=new Offer{Id=++offerSequence,Stamp=Environment.TickCount,Epoch=guard.Epoch,Window=target,Focus=edit,EditorId=field.EditorId,Word=buffer,Choices=choices};ChoiceOffered(offer);}
                if(boundary&&!blocked)engine.ObserveWord(buffer,lang,choices==null);
                history.Remember(engine,buffer,lang,boundary&&!blocked);
                lastWord=blocked ? "" : buffer;lastLanguage=lang;lastSpaces=1;
                buffer="";blocked=false;boundary=true;return outputPending>0 && Replace(0," ");
            }
            if(vk==13 && field.NativeEdit && field.Multiline) {ClearWord();boundary=true;return outputPending>0 && SendVirtual(13);}
            if(vk==9 || vk==13 || vk==27 || (vk>=0x21 && vk<=0x2e) || (vk>=0x70 && vk<=0x87) || vk==0x14 || vk==0x90 || vk==0x91) {
                bool queued=outputPending>0;Clear();guard.Invalidate();return queued && SendVirtual((ushort)vk);
            }
            undo=null;lastWord="";
            var state=new byte[256]; if(Shift) state[0x10]=0x80; state[0x14]=(byte)(Native.GetKeyState(0x14)&1);
            var text=new StringBuilder(8);
            IntPtr intended=lang==actual ? activeLayout : Native.StandardLayout(lang);
            int count=Native.ToUnicodeEx(key.vk,key.scan,state,text,8,4,intended);
            if(count==1 && Engine.IsTokenCharacter(text[0]) && !blocked) {
                buffer+=text[0]; if(buffer.Length>64) {blocked=true;buffer="";}
            } else if(count!=0) {blocked=true;buffer="";}
            if(count!=1||!Engine.IsTokenCharacter(text[0])||text[0]=='_'||char.IsDigit(text[0]))observed.Clear();
            // While the OS applies a layout request, or a replacement is still queued,
            // emit the next character in order instead of letting a stale physical key overtake it.
            if(count==1&&roll&&rolledText.Length<64){if(rolledText.Length==0)rolledEditorId=field.EditorId;rolledText+=text.ToString();return true;}
            if(count==1 && (outputPending>0 || lang!=actual))return Replace(0,text.ToString());
            return false;
        }
        void RequestLanguage(int language) {transition.Request(language,Environment.TickCount);Native.Switch(window,language);}
        bool SendVirtual(ushort key) {
            if(Native.GetForegroundWindow()!=window || Native.FocusWindow(window)!=focus)return false;
            outputPending++;if(Native.SendVirtual(key))return true;outputPending=Math.Max(0,outputPending-1);return false;
        }
        bool Replace(int count,string value) {
            if(count==0&&value.Length==0)return true;
            bool sameWindow=Native.GetForegroundWindow()==window,sameFocus=Native.FocusWindow(window)==focus;
            bool safe=sameWindow&&sameFocus&&guard.Safe(window,focus);
            if(!safe) {Clear();return false;}
            var current=guard.Current;if(!current.NativeEdit&&current.EditorId!=editorId){Clear();return false;}
            outputPending++;
            if(Native.Replace(count,value)){if(count>0)observed.Clear();return true;}
            outputPending=Math.Max(0,outputPending-1);
            Error="Windows заблокировала исправление. Проверьте права приложения.";enabled=false;Clear();return false;
        }
        bool ReplaceWord(string original,string replacement,int originalSpaces,int replacementSpaces){
            string before=original+new string(' ',originalSpaces),after=replacement+new string(' ',replacementSpaces);
            int erase;string tail;Native.ChangedTail(before,after,out erase,out tail);
            return Replace(erase,tail);
        }
        void Undo() {
            Decision previous=undo; int source=undoSource,spaces=lastSpaces;
            if(previous!=null && ReplaceWord(previous.Replacement,previous.Original,spaces,spaces)) {
                engine.RejectCorrection(previous,source);
                RequestLanguage(source);
            }
            ClearWord();boundary=true;
        }
        internal void ResetTracking() {Clear();guard.Invalidate();}
        public void Dispose() {
            enabled=false;CancelManual();manualTimer.Dispose();DismissChoice();
            if(keyHook!=IntPtr.Zero) {Native.UnhookWindowsHookEx(keyHook);keyHook=IntPtr.Zero;}
            if(mouseHook!=IntPtr.Zero) {Native.UnhookWindowsHookEx(mouseHook);mouseHook=IntPtr.Zero;}
        }
    }
}
