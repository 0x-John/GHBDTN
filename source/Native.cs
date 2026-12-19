using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Text;

namespace LayoutFlow {
    internal static class Native {
        internal const ulong OutputEnd=0x4c46454e;
        internal delegate IntPtr HookProc(int code, IntPtr message, IntPtr data);
        [StructLayout(LayoutKind.Sequential)] internal struct KeyData { public uint vk, scan, flags, time; public UIntPtr extra; }
        [StructLayout(LayoutKind.Sequential)] internal struct POINT { public int x, y; }
        [StructLayout(LayoutKind.Sequential)] internal struct MouseData {internal POINT point;internal uint data,flags,time;internal UIntPtr extra;}
        [DllImport("user32.dll")] internal static extern IntPtr WindowFromPoint(POINT point);
        [DllImport("user32.dll")] internal static extern IntPtr GetAncestor(IntPtr window,uint flags);
        [StructLayout(LayoutKind.Sequential)] internal struct RECT { public int l, t, r, b; }
        [StructLayout(LayoutKind.Sequential)] internal struct GuiInfo {
            public uint size, flags; public IntPtr active, focus, capture, menuOwner, moveSize, caret; public RECT caretRect;
        }
        [StructLayout(LayoutKind.Sequential)] internal struct KEYBDINPUT { public ushort vk, scan; public uint flags, time; public UIntPtr extra; }
        [StructLayout(LayoutKind.Sequential)] internal struct MOUSEINPUT { public int dx,dy; public uint data,flags,time; public UIntPtr extra; }
        [StructLayout(LayoutKind.Explicit)] internal struct INPUTUNION { [FieldOffset(0)] public KEYBDINPUT key; [FieldOffset(0)] public MOUSEINPUT mouse; }
        [StructLayout(LayoutKind.Sequential)] internal struct INPUT { public uint type; public INPUTUNION data; }
        [DllImport("user32.dll", SetLastError=true)] internal static extern IntPtr SetWindowsHookEx(int id, HookProc callback, IntPtr module, uint thread);
        [DllImport("user32.dll")] internal static extern bool UnhookWindowsHookEx(IntPtr hook);
        [DllImport("user32.dll")] internal static extern IntPtr CallNextHookEx(IntPtr hook, int code, IntPtr message, IntPtr data);
        [DllImport("kernel32.dll", CharSet=CharSet.Unicode)] internal static extern IntPtr GetModuleHandle(string name);
        [DllImport("user32.dll")] internal static extern IntPtr GetForegroundWindow();
        [DllImport("user32.dll")] internal static extern bool SetForegroundWindow(IntPtr window);
        [DllImport("user32.dll")] static extern bool BringWindowToTop(IntPtr window);
        [DllImport("user32.dll")] static extern bool ShowWindow(IntPtr window,int command);
        [DllImport("user32.dll")] static extern bool AttachThreadInput(uint first,uint second,bool attach);
        [DllImport("kernel32.dll")] static extern uint GetCurrentThreadId();
        [DllImport("user32.dll")] internal static extern uint GetWindowThreadProcessId(IntPtr window, out uint process);
        [DllImport("user32.dll")] internal static extern IntPtr GetKeyboardLayout(uint thread);
        [DllImport("user32.dll")] internal static extern int GetKeyboardLayoutList(int count, [Out] IntPtr[] list);
        [DllImport("user32.dll")] internal static extern bool GetGUIThreadInfo(uint thread, ref GuiInfo info);
        [DllImport("user32.dll", CharSet=CharSet.Unicode)] internal static extern int GetClassName(IntPtr window, StringBuilder name, int size);
        [DllImport("user32.dll", EntryPoint="GetWindowLongW")] internal static extern int GetWindowLong(IntPtr window, int index);
        [DllImport("user32.dll", CharSet=CharSet.Unicode)] internal static extern int ToUnicodeEx(uint vk,uint scan,byte[] keys,StringBuilder text,int size,uint flags,IntPtr layout);
        [DllImport("user32.dll")] internal static extern short GetKeyState(int key);
        [DllImport("user32.dll")] static extern int GetSystemMetrics(int metric);
        [DllImport("user32.dll", SetLastError=true)] internal static extern uint SendInput(uint count, INPUT[] inputs, int size);
        [DllImport("user32.dll")] internal static extern bool PostMessage(IntPtr window,uint message,IntPtr w,IntPtr l);
        [DllImport("user32.dll")] internal static extern IntPtr SendMessageTimeout(IntPtr window,uint message,UIntPtr w,IntPtr l,uint flags,uint timeout,out UIntPtr result);
        [DllImport("user32.dll",EntryPoint="SendMessageTimeoutW")] static extern IntPtr SelectionTimeout(IntPtr window,uint message,ref uint start,ref uint end,uint flags,uint timeout,out UIntPtr result);
        internal static bool SelectionBeginsAtStart(IntPtr window,out bool beginning){uint start=0,end=0;UIntPtr result;bool ok=SelectionTimeout(window,0xb0,ref start,ref end,3,4,out result)!=IntPtr.Zero;beginning=ok&&start==0;return ok;}
        [DllImport("user32.dll", SetLastError=true)] internal static extern bool RegisterHotKey(IntPtr window,int id,uint modifiers,uint key);
        [DllImport("user32.dll")] internal static extern bool UnregisterHotKey(IntPtr window,int id);
        [DllImport("user32.dll")] internal static extern bool SetProcessDPIAware();
        [DllImport("user32.dll")] internal static extern bool DestroyIcon(IntPtr icon);
        [DllImport("user32.dll",CharSet=CharSet.Unicode)] static extern short VkKeyScanEx(char c,IntPtr layout);

        internal static IntPtr FocusWindow(IntPtr window) {
            uint pid; uint thread = GetWindowThreadProcessId(window, out pid);
            var info = new GuiInfo {size=(uint)Marshal.SizeOf(typeof(GuiInfo))};
            return GetGUIThreadInfo(thread, ref info) ? info.focus : IntPtr.Zero;
        }
        internal static string ClassName(IntPtr window) {
            var name = new StringBuilder(128); GetClassName(window,name,name.Capacity); return name.ToString();
        }
        internal static bool StandardEdit(IntPtr window) {
            string name=ClassName(window);
            return string.Equals(name,"Edit",StringComparison.OrdinalIgnoreCase) || name.StartsWith("WindowsForms10.EDIT.",StringComparison.OrdinalIgnoreCase)
                || name.StartsWith("RichEdit",StringComparison.OrdinalIgnoreCase) || name.StartsWith("RICHEDIT",StringComparison.OrdinalIgnoreCase);
        }
        internal static int Language(IntPtr window) {
            uint pid; return (int)(GetKeyboardLayout(GetWindowThreadProcessId(window,out pid)).ToInt64() & 0xffff);
        }
        internal static IntPtr StandardLayout(int lang) {
            int count=GetKeyboardLayoutList(0,null); var list=new IntPtr[count]; GetKeyboardLayoutList(count,list);
            foreach (IntPtr hkl in list) if ((hkl.ToInt64() & 0xffffffffL) == (lang == 0x419 ? 0x04190419L : 0x04090409L)) return hkl;
            return IntPtr.Zero;
        }
        internal static bool OnlyStandardPair(){
            int count=GetKeyboardLayoutList(0,null);if(count!=2)return false;
            var list=new IntPtr[count];if(GetKeyboardLayoutList(count,list)!=2)return false;
            bool ru=false,en=false;foreach(var hkl in list){long id=hkl.ToInt64()&0xffffffffL;if(id==0x04190419L)ru=true;else if(id==0x04090409L)en=true;}
            return ru&&en;
        }
        internal static bool StandardActive(IntPtr window) {
            uint pid; long layout=GetKeyboardLayout(GetWindowThreadProcessId(window,out pid)).ToInt64() & 0xffffffffL;
            return layout == 0x04090409L || layout == 0x04190419L;
        }
        internal static void Switch(IntPtr window, int lang) {
            IntPtr layout=StandardLayout(lang);
            if (layout!=IntPtr.Zero) { PostMessage(window,0x50,IntPtr.Zero,layout); IntPtr focus=FocusWindow(window); if(focus!=IntPtr.Zero) PostMessage(focus,0x50,IntPtr.Zero,layout); }
        }
        static INPUT Key(ushort vk, ushort scan, uint flags) {
            return new INPUT {type=1,data=new INPUTUNION {key=new KEYBDINPUT {vk=vk,scan=scan,flags=flags,extra=new UIntPtr(0x4c46574c)}}};
        }
        internal static INPUT[] Replacement(int erase, string text) {
            var events=new List<INPUT>();
            for(int i=0;i<erase;i++) {events.Add(Key(8,0,0));events.Add(Key(8,0,2));}
            foreach(char c in text) {events.Add(Key(0,c,4));events.Add(Key(0,c,6));}
            if(events.Count>0) {INPUT last=events[events.Count-1];last.data.key.extra=new UIntPtr(OutputEnd);events[events.Count-1]=last;}
            return events.ToArray();
        }
        internal static void ChangedTail(string original,string replacement,out int erase,out string tail){
            int common=0;while(common<original.Length&&common<replacement.Length&&original[common]==replacement[common])common++;
            if(common>0&&char.IsHighSurrogate(original[common-1]))common--;
            erase=original.Length-common;tail=replacement.Substring(common);
        }
        internal static bool Replace(int erase,string text) {
            INPUT[] events=Replacement(erase,text);
            return SendInput((uint)events.Length,events,Marshal.SizeOf(typeof(INPUT)))==events.Length;
        }
        internal static bool SendVirtual(ushort vk) {
            INPUT last=Key(vk,0,2);last.data.key.extra=new UIntPtr(OutputEnd);
            return SendInput(2,new[]{Key(vk,0,0),last},Marshal.SizeOf(typeof(INPUT)))==2;
        }
    }
}
