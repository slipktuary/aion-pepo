using System;
using System.IO;
using System.Text;
using System.Collections.Generic;
using System.Diagnostics;
using System.Windows.Forms;
using Microsoft.Win32;

namespace AionPepoInstaller {
    sealed partial class Setup {
        // Replace on the destination volume. Keep each old file until the registry,
        // application and uninstaller have all been verified.
        sealed class Changes : IDisposable {
            readonly Stack<Action> undo=new Stack<Action>();
            readonly List<string> scratch=new List<string>();
            bool complete;
            public void Remember(Action action){undo.Push(action);}
            public string Temp(string parent,string ext) {
                string path=Path.Combine(parent,".aionpepo-"+Guid.NewGuid().ToString("N")+ext);
                scratch.Add(path);return path;
            }
            public void Put(string dest,byte[] data) {
                CheckPath(dest);
                string parent=Path.GetDirectoryName(dest);
                string temp=Temp(parent,".tmp");
                using(var fs=new FileStream(temp,FileMode.CreateNew,FileAccess.Write,FileShare.None)){
                    fs.Write(data,0,data.Length);fs.Flush(true);
                }
                if(File.Exists(dest)){
                    string backup=Temp(parent,".bak");
                    File.Replace(temp,dest,backup);
                    Remember(delegate{if(File.Exists(dest))File.Replace(backup,dest,null);else File.Move(backup,dest);});
                }else{
                    File.Move(temp,dest);Remember(delegate{File.Delete(dest);});
                }
                if(Hash(File.ReadAllBytes(dest))!=Hash(data))throw new IOException("Falló la comprobación de "+dest);
            }
            public void Commit(){complete=true;}
            public void Dispose() {
                Exception problem=null;
                if(!complete){
                    while(undo.Count>0)try{undo.Pop()();}catch(Exception ex){problem=ex;}
                }
                if(problem!=null)throw new IOException("No se pudo completar la reversión. Se conservaron las copias de respaldo. "+problem.Message,problem);
                foreach(string path in scratch)try{File.Delete(path);}catch(IOException){}catch(UnauthorizedAccessException){}
            }
        }

        void Register(Changes tx) {
            var values=new Dictionary<string,object>{
                {"DisplayName","Aion Pepo"},{"DisplayVersion",VersionName},{"Publisher","Aion Pepo"},
                {"InstallLocation",Target},{"DisplayIcon",App},{"UninstallString","\""+Installer+"\" --uninstall"},
                {"NoModify",1},{"NoRepair",1},{"EstimatedSize",(int)((new FileInfo(App).Length+new FileInfo(Installer).Length+1023)/1024)}
            };
            var old=new Dictionary<string,object>();
            var kinds=new Dictionary<string,RegistryValueKind>();
            bool exists;
            using(var key=Registry.CurrentUser.OpenSubKey(Key)){
                exists=key!=null;
                if(exists)foreach(string name in values.Keys){
                    object previous=key.GetValue(name,null,RegistryValueOptions.DoNotExpandEnvironmentNames);
                    if(previous!=null){old.Add(name,previous);kinds.Add(name,key.GetValueKind(name));}
                }
            }
            using(var key=Registry.CurrentUser.CreateSubKey(Key)){
                tx.Remember(delegate{
                    if(!exists)Registry.CurrentUser.DeleteSubKey(Key,false);
                    else using(var restore=Registry.CurrentUser.OpenSubKey(Key,true)){
                        foreach(string name in values.Keys){
                            if(old.ContainsKey(name))restore.SetValue(name,old[name],kinds[name]);
                            else restore.DeleteValue(name,false);
                        }
                    }
                });
                foreach(var item in values)key.SetValue(item.Key,item.Value);
                foreach(var item in values)if(!Object.Equals(key.GetValue(item.Key),item.Value))
                    throw new IOException("Error al registrar Aion Pepo en Aplicaciones.");
            }
        }

        void Install(Operation expected,byte[] bytes,bool simulateFailure) {
            if(Detect()!=expected||IsRunning())throw new IOException("El estado de Pepo cambió. Volvé a abrir el instalador.");
            bool fresh=!Directory.Exists(Target);
            if(fresh)Directory.CreateDirectory(Target);
            try {
                using(var tx=new Changes()){
                    if(fresh)tx.Put(Marker,Encoding.UTF8.GetBytes(Mark));
                    tx.Put(App,bytes);
                    if(!Same(Source,Installer))tx.Put(Installer,File.ReadAllBytes(Source));
                    if(!File.Exists(Menu)){
                        string temp=tx.Temp(Path.GetDirectoryName(Menu),".lnk");
                        WriteShortcut(temp,"");
                        File.Move(temp,Menu);tx.Remember(delegate{File.Delete(Menu);});
                    }
                    // Neither the Startup shortcut nor .pepo-game-mode is rewritten.
                    Register(tx);
                    if(testing&&simulateFailure)throw new InvalidOperationException("rollback-test");
                    if(Detect()!=Operation.Repair||!OwnShortcut(Menu,"")||Hash(File.ReadAllBytes(App))!=PayloadHash)
                        throw new IOException("Falló la verificación final de la instalación.");
                    tx.Commit();
                }
            }catch{
                if(fresh&&Directory.Exists(Target)&&Directory.GetFileSystemEntries(Target).Length==0)
                    Directory.Delete(Target,false);
                throw;
            }
        }

        void Uninstall() {
            if(Detect()!=Operation.Repair||!Same(Source,Installer)||!File.Exists(Marker))
                throw new IOException("Usá el desinstalador registrado en Configuración de Windows.");
            if(MessageBox.Show("¿Desinstalar Aion Pepo y quitar su acceso de inicio? Si está abierto, se cerrará.","Aion Pepo",
                MessageBoxButtons.YesNo,MessageBoxIcon.Question,MessageBoxDefaultButton.Button2)!=DialogResult.Yes)return;
            CloseInstalled();
            string temp=Path.Combine(Path.GetTempPath(),"AionPepo-Uninstall-"+Guid.NewGuid().ToString("N")+".exe");
            File.Copy(Source,temp,false);
            using(var current=Process.GetCurrentProcess()){
                Process.Start(new ProcessStartInfo(temp,"--remove "+current.Id+" "+current.StartTime.ToUniversalTime().Ticks){
                    UseShellExecute=false,WindowStyle=ProcessWindowStyle.Hidden});
            }
        }
        static void WaitForParent(string[] args) {
            int pid;long ticks;
            if(!Same(Path.GetDirectoryName(Source),Path.GetTempPath().TrimEnd(Path.DirectorySeparatorChar))||
               !Path.GetFileName(Source).StartsWith("AionPepo-Uninstall-",StringComparison.OrdinalIgnoreCase)||
               !int.TryParse(args[1],out pid)||!long.TryParse(args[2],out ticks))throw new IOException("Parámetros inválidos.");
            try{
                using(var parent=Process.GetProcessById(pid)){
                    if(parent.StartTime.ToUniversalTime().Ticks==ticks&&!parent.WaitForExit(15000))
                        throw new IOException("El instalador sigue abierto.");
                }
            }catch(ArgumentException){}
        }
        void FinishRemoval() {
            if(Detect()!=Operation.Repair||!File.Exists(Marker)||Hash(File.ReadAllBytes(Source))!=Hash(File.ReadAllBytes(Installer)))
                throw new IOException("El desinstalador no corresponde a esta versión.");
            Remove();
            MessageBox.Show("Aion Pepo se desinstaló. Los archivos adicionales quedaron intactos.","Aion Pepo");
        }
        void RemoveKnown(string name,string knownHash) {
            string path=Path.Combine(Target,name);
            if(File.Exists(path)&&(File.GetAttributes(path)&FileAttributes.ReparsePoint)==0&&
               Hash(File.ReadAllBytes(path))==knownHash)File.Delete(path);
        }
        void Remove() {
            if(Detect()!=Operation.Repair||!File.Exists(Marker)||IsRunning())
                throw new IOException("No se puede desinstalar esta copia en este momento.");
            CheckPath(Path.GetDirectoryName(Login),true);
            if(OwnShortcut(Login,"--startup"))File.Delete(Login);
            if(OwnShortcut(Menu,""))File.Delete(Menu);
            File.Delete(App);
            File.Delete(Installer);
            RemoveKnown(".pepo-game-mode",Hash(Encoding.UTF8.GetBytes("on")));
            RemoveKnown(".pepo-game-mode",Hash(Encoding.UTF8.GetBytes("off")));
            // Only delete unchanged, known legacy payloads from 0.4.2.
            RemoveKnown("Program.cs","553E99BC0005A172A9EBAB6E09611234022F3C2860C8F33B1B63F7FF75ECC1E5");
            RemoveKnown("README.md","33EFA66510C184B968EDBE7422FE24BB71FF0B05D5775E4A5CE8259CB90C3792");
            RemoveKnown("Program.cs","6E742AE39FAD2C79DDC7D4F6F280CC5E61EF0AC2383E85D57ABEDBC2A891981E");
            RemoveKnown("README.md","B308AE74585CE767A732E43D39CA4A000E51A659D5B6BA12498BFB1C34066CBC");
            RemoveKnown("red-dot.cur","570767A6986E15520C87681930350197D43DF2FEDC810E63E0EE850DFCD29BE8");
            Registry.CurrentUser.DeleteSubKey(Key,false);
            File.Delete(Marker);
            if(Directory.GetFileSystemEntries(Target).Length==0)Directory.Delete(Target,false);
        }
    }
}
