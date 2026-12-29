using System;
using System.IO;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace AionPepo {
    enum StartTarget { None, Portable, Installed, OtherPortable }

    // One user-scoped shortcut shared with the installer. Reading it must never
    // change it. Only an explicit toggle can create or remove it.
    sealed class StartupPreference {
        const string FileName="Aion Pepo.lnk";
        const string Arguments="--startup";
        const string PortableTag="Aion Pepo - Inicio de copia portable";
        const string PreviewTag="Aion Pepo Chibi - Inicio de preview";
        readonly string folder, installed, current;
        public bool IsInstalled { get { return Same(current,installed); } }
        public bool InstalledAvailable { get { return File.Exists(installed); } }
        public StartupPreference() : this(
            Environment.GetFolderPath(Environment.SpecialFolder.Startup),
            Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                         "Programs","AionPepo","AionPepo.exe"), Application.ExecutablePath) {}

        StartupPreference(string directory,string stable,string portable) {
            folder=directory;installed=stable;current=portable;
        }
        static bool Same(string a,string b) {
            return String.Equals(a,b,StringComparison.OrdinalIgnoreCase);
        }
        string Link {
            get {
                if(String.IsNullOrEmpty(folder)||!Path.IsPathRooted(folder)||!Directory.Exists(folder)||
                   (File.GetAttributes(folder)&FileAttributes.ReparsePoint)!=0)
                    throw new IOException("No se pudo acceder a la carpeta Inicio.");
                return Path.Combine(folder,FileName);
            }
        }
        static void Release(object obj) {
            if(obj!=null&&Marshal.IsComObject(obj))Marshal.FinalReleaseComObject(obj);
        }
        static void WithShortcut(string path,Action<dynamic> action) {
            object shell=null,link=null;
            try {
                shell=Activator.CreateInstance(Type.GetTypeFromProgID("WScript.Shell",true));
                link=((dynamic)shell).CreateShortcut(path);
                action(link);
            } finally { Release(link);Release(shell); }
        }
        StartTarget Inspect(string path) {
            FileAttributes attrs;
            try {attrs=File.GetAttributes(path);}
            catch(FileNotFoundException){return StartTarget.None;}
            if((attrs&(FileAttributes.ReparsePoint|FileAttributes.Directory))!=0)
                throw new IOException("El archivo de Inicio no es un acceso directo normal.");
            StartTarget result=StartTarget.None;
            WithShortcut(path,delegate(dynamic link){
                string target=(string)link.TargetPath;
                if((string)link.Arguments!=Arguments)return;
                if(Same(target,installed))result=StartTarget.Installed;
                else if(Same(target,current))result=StartTarget.Portable;
                else if(((string)link.Description==PreviewTag&&Same(Path.GetFileName(target),"AionPepo05.exe"))||
                        ((string)link.Description==PortableTag&&Same(Path.GetFileName(target),"AionPepo.exe")))
                    result=StartTarget.OtherPortable;
            });
            if(result==StartTarget.None)
                throw new IOException("Ya existe otro acceso con ese nombre. Se conservó.");
            return result;
        }
        public StartTarget Read(){return Inspect(Link);}
        public void Set(StartTarget expected,StartTarget next) {
            string path=Link;
            StartTarget before=Inspect(path);
            if(before!=expected)throw new IOException("El inicio cambió. Revisá la opción actualizada.");
            if(before==next)return;
            if(next==StartTarget.None){
                // The user is disabling the verified link, never its target.
                File.Delete(path);
            }else{
                if(before!=StartTarget.None)throw new IOException("Destildá la opción antes de cambiar de versión.");
                if(next!=StartTarget.Installed&&next!=StartTarget.Portable)throw new InvalidOperationException();
                string target=next==StartTarget.Installed?installed:current;
                if(!File.Exists(target))throw new IOException("No se encontró el ejecutable elegido.");
                // Avoid overwriting an unrelated shortcut created after the read.
                string temp=Path.Combine(folder,"Pepo-"+Guid.NewGuid().ToString("N")+".lnk");
                try {
                    WithShortcut(temp,delegate(dynamic link){
                        link.TargetPath=target;
                        link.Arguments=Arguments;
                        link.WorkingDirectory=Path.GetDirectoryName(target);
                        link.Description=next==StartTarget.Installed?"Aion Pepo - Inicio de Windows":PortableTag;
                        link.Save();
                    });
                    if(Inspect(temp)!=next)throw new IOException("No se pudo verificar el destino.");
                    File.Move(temp,path);
                }finally{if(File.Exists(temp))File.Delete(temp);}
            }
            if(Read()!=next)throw new IOException("No se pudo confirmar la preferencia.");
        }

        // Test in a unique, disposable folder. No hooks into the user's Startup.
        public static bool IsolatedTest(Func<StartupPreference,bool> panelCheck=null) {
            string root=Path.Combine(Path.GetTempPath(),"Pepo Inicio "+Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(root);
            string mock=Path.Combine(root,"AionPepo.exe");
            string path=Path.Combine(root,FileName);
            var pref=new StartupPreference(root,mock,Application.ExecutablePath);
            try {
                File.WriteAllBytes(mock,new byte[0]);
                pref.Set(StartTarget.None,StartTarget.Installed);
                if(panelCheck!=null){
                    if(!panelCheck(pref)||pref.Read()!=StartTarget.None)return false;
                    var installedPref=new StartupPreference(root,mock,mock);
                    installedPref.Set(StartTarget.None,StartTarget.Installed);
                    return panelCheck(installedPref)&&installedPref.Read()==StartTarget.None;
                }
                if(pref.Read()!=StartTarget.Installed)return false;
                pref.Set(StartTarget.Installed,StartTarget.None);
                if(File.Exists(path)||!File.Exists(mock))return false;
                pref.Set(StartTarget.None,StartTarget.Portable);
                var reopened=new StartupPreference(root,mock,Application.ExecutablePath);
                if(reopened.Read()!=StartTarget.Portable)return false;
                bool valid=false;
                WithShortcut(path,delegate(dynamic link){
                    valid=Same((string)link.WorkingDirectory,Path.GetDirectoryName(Application.ExecutablePath))
                        &&Same((string)link.TargetPath,Application.ExecutablePath)
                        &&(string)link.Arguments==Arguments;
                });
                if(!valid)return false;
                var secondCopy=new StartupPreference(root,mock,Path.Combine(root,"AionPepo05.exe"));
                if(secondCopy.Read()!=StartTarget.OtherPortable)return false;
                secondCopy.Set(StartTarget.OtherPortable,StartTarget.None);
                if(pref.Read()!=StartTarget.None)return false;
                WithShortcut(path,delegate(dynamic link){
                    link.TargetPath=Path.Combine(root,"AionPepo05.exe");link.Arguments=Arguments;link.Description=PreviewTag;link.Save();
                });
                if(pref.Read()!=StartTarget.OtherPortable)return false;
                pref.Set(StartTarget.OtherPortable,StartTarget.None);
                WithShortcut(path,delegate(dynamic link){
                    link.TargetPath=mock;link.Arguments="--unrelated";link.Save();
                });
                try { pref.Set(StartTarget.Installed,StartTarget.None);return false; }
                catch(IOException){}
                try { pref.Set(StartTarget.None,StartTarget.Portable);return false; }
                catch(IOException){}
                bool kept=false;
                WithShortcut(path,delegate(dynamic link){kept=(string)link.Arguments=="--unrelated";});
                return kept;
            }finally{
                if(File.Exists(path))File.Delete(path);
                if(File.Exists(mock))File.Delete(mock);
                Directory.Delete(root);
            }
        }
    }
}
