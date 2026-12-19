using System;
namespace LayoutFlow {
    // Tracks our own asynchronous layout changes independently of the undo buffer.
    // The short settle interval tolerates intermediate acknowledgements from earlier words.
    internal sealed class LayoutTransition {
        int expected,stamp;
        internal void Request(int language,int now) {expected=language;stamp=now;}
        internal void Clear() {expected=0;}
        internal int Resolve(int observed,int now,out bool internalChange) {
            internalChange=false;
            if(expected==0)return observed;
            int elapsed=unchecked(now-stamp);
            if(elapsed<0 || elapsed>1000) {Clear();return observed;}
            internalChange=true;int intended=expected;
            if(observed==expected && elapsed>=250)Clear();
            return intended;
        }
    }
}
