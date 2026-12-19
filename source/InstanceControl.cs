using System;
using System.Threading;
using System.Windows.Forms;
namespace LayoutFlow {
    internal sealed class InstanceControl : IDisposable {
        readonly EventWaitHandle show=new EventWaitHandle(false,EventResetMode.AutoReset,"Local\\LayoutFlow.Show.v1");
        readonly EventWaitHandle stop=new EventWaitHandle(false,EventResetMode.AutoReset,"Local\\LayoutFlow.Stop.v1");
        readonly System.Windows.Forms.Timer timer=new System.Windows.Forms.Timer{Interval=100};
        internal InstanceControl(Form form,Action reveal,Action exit){timer.Tick+=delegate{if(stop.WaitOne(0)){exit();return;}if(show.WaitOne(0))reveal();};timer.Start();}
        internal static void Signal(bool quit){try{using(var handle=EventWaitHandle.OpenExisting(quit?"Local\\LayoutFlow.Stop.v1":"Local\\LayoutFlow.Show.v1"))handle.Set();}catch(WaitHandleCannotBeOpenedException){}}
        public void Dispose(){timer.Dispose();show.Dispose();stop.Dispose();}
    }
}
