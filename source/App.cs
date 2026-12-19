using System;
using System.IO;
using System.Threading;
using System.Windows.Forms;

namespace LayoutFlow {
    internal static class Program {
        [STAThread] static int Main(string[] args) {
            try {
                if(args.Length>0&&args[0]!="--tray")Application.SetUnhandledExceptionMode(UnhandledExceptionMode.ThrowException);
                WindowFrame.EnableDpi();
                Application.EnableVisualStyles(); Application.SetCompatibleTextRenderingDefault(false);
                if(args.Length>0&&args[0]=="--exit"){InstanceControl.Signal(true);return 0;}
                bool production=args.Length==0||args[0]=="--tray";
                Mutex instance=null;
                if(production){bool first;instance=new Mutex(true,"Local\\LayoutFlow.RuEn.Personal.v1",out first);if(!first){instance.Dispose();if(args.Length==0)InstanceControl.Signal(false);return 0;}}
                try {
                if(args.Length==2&&args[0]=="--import-settings"){SettingsStore.Import(args[1]);return 0;}
                if (!production) return 2;
                var engine = new Engine();
                SettingsStore.Import(Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"settings"));
                using(var form=new MainForm(engine))using(var control=new InstanceControl(form,form.Reveal,form.ExitForSetup))Application.Run(form);
                return 0;
                }finally{if(instance!=null)instance.Dispose();}
            } catch(Exception ex) {if(args.Length>0&&args[0]!="--tray"){return 1;}MessageBox.Show(ex.Message,"GHBDTN — ошибка",MessageBoxButtons.OK,MessageBoxIcon.Error);return 1;}
        }
    }
    internal static class AppDefaults {
        internal const string DefaultExclusions="WindowsTerminal\r\npowershell\r\npwsh\r\ncmd\r\nconhost\r\nOpenConsole\r\nmintty\r\nbash\r\nwsl\r\nputty\r\nCode\r\nCursor\r\ndevenv\r\nidea64\r\npycharm64\r\n1Password\r\nBitwarden\r\nKeePass\r\nKeePassXC\r\nmstsc\r\nvmware\r\nVirtualBoxVM\r\nAnyDesk\r\nTeamViewer";
    }
}
