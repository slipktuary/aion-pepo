using System;
using System.IO;
using System.Reflection;
using System.Diagnostics;
using System.Security.Cryptography;
using System.Windows.Forms;
using Microsoft.Win32;

namespace AionPepoInstaller
{
 static class Setup
 {
   static readonly string[] Files={"AionPepo.exe","red-dot.cur","README.md","Program.cs"};
   static string Target{get{return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"Programs","AionPepo");}}
   static string Link{get{return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Programs),"Aion Pepo.lnk");}}
   static string Marker{get{return Path.Combine(Target,".aion-pepo-install");}}
   static string UninstallKey=@"Software\Microsoft\Windows\CurrentVersion\Uninstall\AionPepo";
   static string Source{get{return Assembly.GetExecutingAssembly().Location;}}
   static string App{get{return Path.Combine(Target,"AionPepo.exe");}}
   static string SetupFile{get{return Path.Combine(Target,"AionPepo-Setup.exe");}}
   static string Mark="AionPepo-Installer-0.3";
   static bool Owned(){return Directory.Exists(Target)&&!IsLink(Target)&&File.Exists(Marker)&&!IsLink(Marker)&&File.ReadAllText(Marker)==Mark;}
   static bool IsLink(string p){return (File.GetAttributes(p)&FileAttributes.ReparsePoint)!=0;}
   static byte[] Bytes(string f){using(var stream=Assembly.GetExecutingAssembly().GetManifestResourceStream(f)){if(stream==null)throw new Exception("Falta recurso: "+f);using(var ms=new MemoryStream()){stream.CopyTo(ms);return ms.ToArray();}}}
   static string Hash(byte[] b){using(var h=SHA256.Create())return BitConverter.ToString(h.ComputeHash(b)).Replace("-","");}
   static void CheckPayload(){
     if(Hash(Bytes("AionPepo.exe"))!="__APP_SHA256__")throw new Exception("Aplicacion alterada");
     if(Hash(Bytes("red-dot.cur"))!="__CURSOR_SHA256__")throw new Exception("Cursor alterado");
     foreach(string f in Files)if(Bytes(f).Length==0)throw new Exception("Recurso vacio: "+f);
   }
   static dynamic Shortcut(string file){
     dynamic shell=Activator.CreateInstance(Type.GetTypeFromProgID("WScript.Shell",true));
     return shell.CreateShortcut(file);
   }
   static bool FitsLink(){return !File.Exists(Link)||String.Equals((string)Shortcut(Link).TargetPath,App,StringComparison.OrdinalIgnoreCase);}
   static void CheckTarget(){
     string local=Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
     string expected=Path.Combine(local,"Programs","AionPepo");
     if(!String.Equals(Path.GetFullPath(Target),expected,StringComparison.OrdinalIgnoreCase))throw new Exception("Ruta inesperada");
     string parent=Path.GetDirectoryName(Target);
     if(Directory.Exists(parent)&&IsLink(parent))throw new Exception("Carpeta Programs es un enlace");
     if(Directory.Exists(Target)&&!Owned())throw new Exception("Ya existe una carpeta ajena con ese nombre; no se modifica.");
     if(!FitsLink())throw new Exception("Ya existe un acceso directo ajeno con el nombre Aion Pepo.");
     using(var key=Registry.CurrentUser.OpenSubKey(UninstallKey)){if(key!=null&&!String.Equals(key.GetValue("InstallLocation") as string,Target,StringComparison.OrdinalIgnoreCase))throw new Exception("Ya existe una referencia de desinstalacion distinta.");}
   }
   static bool AppRunning(){
     foreach(var p in Process.GetProcessesByName("AionPepo")){
       using(p){try{if(String.Equals(p.MainModule.FileName,App,StringComparison.OrdinalIgnoreCase))return true;}catch{}}
     }return false;
   }
   static void Install(){
     CheckPayload();CheckTarget();
     if(AppRunning())throw new Exception("Cerra la copia instalada de Pepo antes de actualizarla.");
     bool fresh=!Directory.Exists(Target);Directory.CreateDirectory(Target);
     if(fresh)File.WriteAllText(Marker,Mark);
     foreach(string f in Files){
       string dest=Path.Combine(Target,f);
       if(File.Exists(dest)&&IsLink(dest))throw new Exception("Archivo instalado es un enlace: "+f);
       File.WriteAllBytes(dest,Bytes(f));if(Hash(File.ReadAllBytes(dest))!=Hash(Bytes(f)))throw new Exception("Verificacion fallida: "+f);
     }
     if(!String.Equals(Source,SetupFile,StringComparison.OrdinalIgnoreCase)){
       if(File.Exists(SetupFile)&&IsLink(SetupFile))throw new Exception("Instalador existente es un enlace");
       File.Copy(Source,SetupFile,true);
     }
     dynamic link=Shortcut(Link);link.TargetPath=App;link.WorkingDirectory=Target;link.Description="Pepo, gatito de escritorio";link.Save();
     if(!FitsLink()||!File.Exists(Link))throw new Exception("No se pudo verificar acceso directo");
     using(var key=Registry.CurrentUser.CreateSubKey(UninstallKey)){
       key.SetValue("DisplayName","Aion Pepo");
       key.SetValue("DisplayVersion","0.4.2");
       key.SetValue("Publisher","Aion Pepo");
       key.SetValue("InstallLocation",Target);
       key.SetValue("DisplayIcon",App);
       key.SetValue("UninstallString","\""+SetupFile+"\" --uninstall");
       key.SetValue("NoModify",1,RegistryValueKind.DWord);
       key.SetValue("NoRepair",1,RegistryValueKind.DWord);
       key.SetValue("EstimatedSize",64,RegistryValueKind.DWord);
     }
   }
   static void StartUninstall(){
     CheckTarget();if(!Owned())throw new Exception("No hay una instalacion reconocida.");
     if(AppRunning())throw new Exception("Cerra primero Pepo desde su panel; asi se restaura el cursor.");
     // Do not delete a running executable; a temporary copy handles only these exact installed files.
     string temp=Path.Combine(Path.GetTempPath(),"AionPepo-Uninstall-"+Guid.NewGuid().ToString("N")+".exe");
     File.Copy(Source,temp,false);
     using(var current=Process.GetCurrentProcess()){
       Process.Start(new ProcessStartInfo(temp,"--remove "+current.Id+" "+current.StartTime.ToUniversalTime().Ticks){UseShellExecute=false});
     }
   }
   static void Remove(string[] args){
     int pid;long ticks;if(args.Length!=3||!int.TryParse(args[1],out pid)||!long.TryParse(args[2],out ticks))throw new Exception("Parametros invalidos.");
     try{using(var parent=Process.GetProcessById(pid)){if(parent.StartTime.ToUniversalTime().Ticks==ticks&&!parent.WaitForExit(15000))throw new Exception("El instalador no cerro.");}}catch(ArgumentException){}
     CheckTarget();if(!Owned())throw new Exception("La instalacion no coincide.");if(AppRunning())throw new Exception("Pepo esta activo. Cerralo antes de desinstalar.");
     string start=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Startup),"Aion Pepo.lnk");
     if(File.Exists(start)&&!IsLink(start)){
       dynamic shortcut=Shortcut(start);
       if(String.Equals((string)shortcut.TargetPath,App,StringComparison.OrdinalIgnoreCase)&&String.Equals((string)shortcut.Arguments,"--startup",StringComparison.Ordinal))File.Delete(start);
     }
     if(File.Exists(Link)&&FitsLink())File.Delete(Link);
     foreach(string f in Files){string path=Path.Combine(Target,f);if(File.Exists(path)){if(IsLink(path))throw new Exception("Enlace encontrado");File.Delete(path);}}
     string preference=Path.Combine(Target,".pepo-game-mode");if(File.Exists(preference)&&!IsLink(preference)){string value=File.ReadAllText(preference);if(value=="on"||value=="off")File.Delete(preference);}
     if(File.Exists(SetupFile)){if(IsLink(SetupFile))throw new Exception("Enlace encontrado");File.Delete(SetupFile);}
     using(var key=Registry.CurrentUser.OpenSubKey(UninstallKey)){if(key!=null&&!String.Equals(key.GetValue("InstallLocation") as string,Target,StringComparison.OrdinalIgnoreCase))throw new Exception("Referencia distinta.");}
     Registry.CurrentUser.DeleteSubKey(UninstallKey,false);File.Delete(Marker);
     if(Directory.GetFileSystemEntries(Target).Length==0)Directory.Delete(Target,false);
     MessageBox.Show("Pepo desinstalado. Si dejaste otros archivos en su carpeta, quedaron intactos.","Aion Pepo",MessageBoxButtons.OK,MessageBoxIcon.Information);
   }
   [STAThread]static int Main(string[] args)
   {
     try{
       if(args.Length==1&&args[0]=="--verify"){CheckPayload();return 0;}
       if(args.Length==1&&args[0]=="--install"){Install();return 0;}
       if(args.Length>0&&args[0]=="--remove"){Remove(args);return 0;}
       if(args.Length==1&&args[0]=="--uninstall"){
         if(MessageBox.Show("Desinstalar Aion Pepo de este usuario?","Aion Pepo",MessageBoxButtons.YesNo,MessageBoxIcon.Question)==DialogResult.Yes)StartUninstall();return 0;
       }
       if(args.Length!=0)return 2;
       Application.EnableVisualStyles();
       if(MessageBox.Show("Instalar Aion Pepo 0.4.2 para tu usuario?\n\nGatito de escritorio, ocho colores y punto rojo opcional.\nSin red, sin administrador, inicio automatico opcional y desactivado por defecto.\n\nSe agrega un acceso directo al menu Inicio y se puede desinstalar desde Configuracion > Aplicaciones.","Aion Pepo - Instalador",MessageBoxButtons.YesNo,MessageBoxIcon.Question)!=DialogResult.Yes)return 0;
       Install();
       if(MessageBox.Show("Aion Pepo ya esta instalado. Queres abrirlo ahora?","Aion Pepo",MessageBoxButtons.YesNo,MessageBoxIcon.Information)==DialogResult.Yes)Process.Start(new ProcessStartInfo(App){WorkingDirectory=Target,UseShellExecute=true});
       return 0;
     }catch(Exception ex){
       if(args.Length==0||args[0]=="--uninstall"||args[0]=="--remove")MessageBox.Show(ex.Message,"Aion Pepo - Error",MessageBoxButtons.OK,MessageBoxIcon.Warning);
       return 1;
     }
   }
 }
}