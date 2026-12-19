using System;
namespace LayoutFlow {
    // Recognize a pure Alt+Shift chord only for the installed RU/US pair. A very
    // short roll from released Shift onto a letter may precede the final Alt-up.
    // No keyboard text is kept here, only the chord's target window and language.
    internal sealed class ManualLayoutChange {
        IntPtr window;
        int source,started,released;
        bool candidate,armed,pending,consumed,shiftReleased,finished;
        internal void Clear(){candidate=armed=pending=consumed=shiftReleased=finished=false;window=IntPtr.Zero;}
        internal void Modifier(int vk,bool up,bool alt,bool shift,bool control,bool win,IntPtr target,int language,bool pair,int now){
            if(control||win){Clear();return;}
            bool a=vk==0x12||vk==0xa4||vk==0xa5,s=vk==0x10||vk==0xa0||vk==0xa1;
            if(!a&&!s){if(!up)Clear();return;}
            if(!up&&finished)Clear();
            if(candidate&&(target!=window||unchecked(now-started)<0||unchecked(now-started)>1000))Clear();
            if(!up&&!candidate){if(!pair||(language!=0x419&&language!=0x409))return;candidate=true;window=target;source=language;started=now;}
            if(!candidate)return;
            if(!up&&alt&&shift)armed=true;
            if(up&&armed){if(!pending){pending=true;released=now;}if(s&&!shift&&alt)shiftReleased=true;}
            if(!alt&&!shift&&!armed)Clear();
            else if(!alt&&!shift)finished=true;
        }
        internal void OtherKey(bool alt,bool shift,bool control,bool win,IntPtr target,int now){
            if(control||win||target!=window||!armed||unchecked(now-started)>1000){Clear();return;}
            if((alt||shift)&&!CanRoll(target,alt,shift,control,win,now))Clear();
        }
        internal bool CanRoll(IntPtr target,bool alt,bool shift,bool control,bool win,int now){
            int age=unchecked(now-released);
            return candidate&&armed&&pending&&shiftReleased&&target==window&&alt&&!shift&&!control&&!win&&age>=0&&age<=120;
        }
        internal bool Take(IntPtr target,int now,out int language){
            language=0;int age=unchecked(now-released);
            if(!candidate||!pending||consumed)return false;
            if(target!=window||age<0||age>1000){Clear();return false;}
            consumed=true;language=source==0x419?0x409:0x419;return true;
        }
    }
}
