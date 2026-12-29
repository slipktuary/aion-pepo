using System;
using System.IO;
using System.Reflection;
using System.Diagnostics;
using System.Security.Cryptography;
using System.Threading;
using System.Windows.Forms;
using Microsoft.Win32;

[assembly: AssemblyProduct("Aion Pepo Chibi · Instalador")]
[assembly: AssemblyVersion("0.5.0.0")]
[assembly: AssemblyFileVersion("0.5.0.0")]
[assembly: AssemblyInformationalVersion("0.5.0")]

namespace AionPepoInstaller {
    enum Operation { Install=10, Update=11, Repair=12 }

    sealed partial class Setup {
        const string VersionName="0.5.0";
        const string Mark="AionPepo-Installer-0.3";
        const string PayloadHash="__APP_SHA256__";
        const string Public042="B3089D9B01F6222CE2B60A63C17521EB0D5B233BBC67BC4BFD167A74153F70E3";
        const string PreviousHash="160337EB9352F4BDDBF04F48DC5503F01A6F4FBEEF3768643CD1A338A70F5E1A";
        static readonly string Source=Assembly.GetExecutingAssembly().Location;
        readonly string Target,Menu,Login,Key,Marker,App,Installer;
        readonly bool testing;
        string installedVersion;

        // The real location is never supplied by the command line or the registry.
        Setup(string testRoot=null) {
            testing=testRoot!=null;
            string local=testing?testRoot:Folder(Environment.SpecialFolder.LocalApplicationData);
            Target=Path.Combine(local,"Programs","AionPepo");
            Menu=Path.Combine(testing?Path.Combine(testRoot,"Menu"):Folder(Environment.SpecialFolder.Programs),"Aion Pepo.lnk");
            Login=Path.Combine(testing?Path.Combine(testRoot,"Startup"):Folder(Environment.SpecialFolder.Startup),"Aion Pepo.lnk");
            Key=testing?@"Software\AionPepoTests-"+Guid.NewGuid().ToString("N"):
                @"Software\Microsoft\Windows\CurrentVersion\Uninstall\AionPepo";
            Marker=Path.Combine(Target,".aion-pepo-install");
            App=Path.Combine(Target,"AionPepo.exe");
            Installer=Path.Combine(Target,"AionPepo-Setup.exe");
        }
        static string Folder(Environment.SpecialFolder special) {
            string value=Environment.GetFolderPath(special);
            if(String.IsNullOrEmpty(value)||!Path.IsPathRooted(value))throw new IOException("No se encontró la carpeta de usuario "+special+".");
            return value;
        }
        static bool Same(string a,string b){return String.Equals(a,b,StringComparison.OrdinalIgnoreCase);}
        static void CheckPath(string path,bool directory=false) {
            FileAttributes attr;
            try { attr=File.GetAttributes(path); }
            catch(FileNotFoundException){return;}
            catch(DirectoryNotFoundException){return;}
            if((attr&FileAttributes.ReparsePoint)!=0||((attr&FileAttributes.Directory)!=0)!=directory)
                throw new IOException("Ruta no compatible. Se conservó "+path);
        }
        static string Hash(byte[] bytes) {
            using(var sha=SHA256.Create())return BitConverter.ToString(sha.ComputeHash(bytes)).Replace("-","");
        }
        static byte[] Payload() {
            using(var src=Assembly.GetExecutingAssembly().GetManifestResourceStream("AionPepo.exe"))
            using(var buffer=new MemoryStream()) {
                if(src==null)throw new IOException("Falta el programa en el instalador.");
                src.CopyTo(buffer);byte[] bytes=buffer.ToArray();
                if(Hash(bytes)!=PayloadHash)throw new IOException("No se pudo verificar el programa incluido.");
                return bytes;
            }
        }
        static void Shortcut(string path, Action<dynamic> action) {
            object shell=null,link=null;
            try {
                shell=Activator.CreateInstance(Type.GetTypeFromProgID("WScript.Shell",true));
                link=((dynamic)shell).CreateShortcut(path);
                action(link);
            } finally {
                if(link!=null)System.Runtime.InteropServices.Marshal.FinalReleaseComObject(link);
                if(shell!=null)System.Runtime.InteropServices.Marshal.FinalReleaseComObject(shell);
            }
        }
        bool OwnShortcut(string path,string args) {
            if(!File.Exists(path))return false;
            CheckPath(path);
            bool owns=false;
            Shortcut(path,delegate(dynamic link){owns=Same((string)link.TargetPath,App)&&(string)link.Arguments==args;});
            return owns;
        }
        void WriteShortcut(string path,string args) {
            Shortcut(path,delegate(dynamic link){
                link.TargetPath=App;link.WorkingDirectory=Target;link.Arguments=args;
                link.Description="Aion Pepo Chibi";link.Save();
            });
            if(!OwnShortcut(path,args))throw new IOException("No se pudo comprobar el acceso directo.");
        }

        static Version ParseRelease(string value) {
            // 0.5-preview5 and 0.5.0-preview5 are the same build. A final release
            // is newer than any preview of that same major/minor/patch.
            var match=System.Text.RegularExpressions.Regex.Match(value,@"^(\d+)\.(\d+)(?:\.(\d+))?(?:-preview(\d*))?$");
            if(!match.Success)throw new IOException("Versión instalada desconocida. Se conservó la instalación.");
            int patch=match.Groups[3].Success?Int32.Parse(match.Groups[3].Value):0;
            int preview=!match.Groups[4].Success?Int32.MaxValue:
                match.Groups[4].Length==0?0:Int32.Parse(match.Groups[4].Value);
            var v=new Version(Int32.Parse(match.Groups[1].Value),Int32.Parse(match.Groups[2].Value),patch,preview);
            return v;
        }
        Operation Detect() {
            CheckPath(Path.GetDirectoryName(Target),true);CheckPath(Target,true);
            CheckPath(Marker);CheckPath(App);CheckPath(Installer);
            CheckPath(Path.GetDirectoryName(Menu),true);CheckPath(Menu);
            bool existing=Directory.Exists(Target);
            if(existing&&(!File.Exists(Marker)||File.ReadAllText(Marker)!=Mark))
                throw new IOException("La carpeta existente no pertenece al instalador de Aion Pepo. No se modificó.");
            if(File.Exists(Menu)&&!OwnShortcut(Menu,""))
                throw new IOException("Hay otro acceso llamado Aion Pepo en el menú Inicio. Se conservó.");
            installedVersion=null;
            using(var key=Registry.CurrentUser.OpenSubKey(Key)){
                if(key!=null){
                    if(!Same(key.GetValue("InstallLocation") as string,Target))
                        throw new IOException("La ubicación registrada es distinta. No se modificó.");
                    installedVersion=key.GetValue("DisplayVersion") as string;
                }
            }
            if(!existing&&installedVersion==null)return Operation.Install;
            if(File.Exists(App)){
                // Older builds have no useful file version. Prefer the registry
                // for those builds and the higher of the two for newer builds.
                var info=FileVersionInfo.GetVersionInfo(App);
                if(info.FileMajorPart>0||info.FileMinorPart>=5){
                    // Preview build 0.5.0.5 predates final 0.5.0.0. Use the product
                    // version so the fourth file-version component cannot invert the order.
                    var disk=ParseRelease(info.ProductVersion);
                    if(String.IsNullOrEmpty(installedVersion)||disk>ParseRelease(installedVersion))
                        installedVersion=info.ProductVersion;
                }else if(String.IsNullOrEmpty(installedVersion)){
                    string hash=Hash(File.ReadAllBytes(App));
                    if(hash==PreviousHash)installedVersion="0.4.2-preview";
                    if(hash==Public042)installedVersion="0.4.2";
                }
            }
            if(String.IsNullOrEmpty(installedVersion)){installedVersion="anterior";return Operation.Update;}
            int result=ParseRelease(installedVersion).CompareTo(ParseRelease(VersionName));
            if(result>0)throw new IOException("Ya tenés una versión más nueva ("+installedVersion+"). Se conserva.");
            return result==0?Operation.Repair:Operation.Update;
        }

        bool IsRunning() {
            foreach(var process in Process.GetProcessesByName("AionPepo")){
                using(process)try{if(Same(process.MainModule.FileName,App))return true;}
                catch(System.ComponentModel.Win32Exception){}catch(InvalidOperationException){}
            }
            return false;
        }
        void CloseInstalled() {
            if(!IsRunning())return;
            if(testing)throw new IOException("La copia de prueba está abierta.");
            RequestExit();
        }
        void RequestExit() {
            if(!IsRunning())return;
            string signalName=FileVersionInfo.GetVersionInfo(App).FileMinorPart>=5?
                @"Local\AionPepo-v05e-Quit":@"Local\AionPepo-v032-Quit";
            try{using(var signal=EventWaitHandle.OpenExisting(signalName))signal.Set();}
            catch(WaitHandleCannotBeOpenedException){}
            for(int i=0;i<50&&IsRunning();i++)Thread.Sleep(100);
            if(IsRunning())throw new IOException("Cerrá Pepo desde la bandeja con «Salir de Pepo» y volvé a intentar.");
        }
        void Run() {
            byte[] bytes=Payload();
            Operation op=Detect();
            using(var dialog=Confirmation(op)){
                if(dialog.ShowDialog()!=DialogResult.OK)return;
            }
            CloseInstalled();
            Install(op,bytes,false);
            string done=op==Operation.Install?"instalado":op==Operation.Update?"actualizado":"reparado";
            bool portable=false;
            try {using(var instance=Mutex.OpenExisting(@"Local\AionPepo-V05e"))portable=true;}
            catch(WaitHandleCannotBeOpenedException){}
            if(portable){
                MessageBox.Show("Pepo se ha "+done+". Cerrá la copia portable desde la bandeja y abrí Aion Pepo desde Inicio.","Aion Pepo");
            }else if(MessageBox.Show("Pepo se ha "+done+". ¿Querés abrirlo ahora?","Aion Pepo",MessageBoxButtons.YesNo,MessageBoxIcon.Information)==DialogResult.Yes){
                Process.Start(new ProcessStartInfo(App){WorkingDirectory=Target,UseShellExecute=true});
            }
        }
        [STAThread] static int Main(string[] args) {
            try {
                if(args.Length==1&&args[0]=="--verify"){Payload();return 0;}
                if(args.Length==1&&args[0]=="--detect"){Payload();return (int)new Setup().Detect();}
                if(args.Length>=1&&args[0]=="--self-test")return SelfTest(args);
                Application.EnableVisualStyles();
                var setup=new Setup();
                if(args.Length==3&&args[0]=="--remove")WaitForParent(args);
                bool acquired;
                using(var mutex=new Mutex(true,@"Local\AionPepo-Setup-v05",out acquired)){
                    if(!acquired)throw new IOException("Ya hay un instalador de Pepo abierto.");
                    if(args.Length==0)setup.Run();
                    else if(args.Length==1&&args[0]=="--uninstall")setup.Uninstall();
                    else if(args.Length==3&&args[0]=="--remove")setup.FinishRemoval();
                    else return 2;
                }
                return 0;
            }catch(Exception ex){
                if(args.Length==0||args[0]=="--uninstall"||args[0]=="--remove")
                    MessageBox.Show(ex.Message,"Aion Pepo",MessageBoxButtons.OK,MessageBoxIcon.Warning);
                return 1;
            }
        }
    }
}
