using System;
using System.IO;
using Microsoft.Win32;

namespace AionPepoInstaller {
    sealed partial class Setup {
        static void Assert(bool good,string condition) {
            if(!good)throw new InvalidOperationException(condition);
        }
        void ExpectBlocked() {
            try{Detect();}catch(IOException){return;}
            throw new InvalidOperationException("Protection failed");
        }
        static int SelfTest(string[] args) {
            if(args.Length>2)return 2;
            string root=Path.Combine(Path.GetTempPath(),"Pepo Setup "+Guid.NewGuid().ToString("N"));
            var test=new Setup(root);
            // Log only to a new file; run in a dedicated, empty results directory.
            using(var log=new StreamWriter(new FileStream("installer-tests.txt",FileMode.CreateNew,FileAccess.Write,FileShare.Read))){
                log.AutoFlush=true;
                try{
                    Directory.CreateDirectory(Path.GetDirectoryName(test.Menu));
                    Directory.CreateDirectory(Path.GetDirectoryName(test.Login));
                    byte[] previous=null;
                    string oldVersion="0.4.2";
                    if(args.Length==2){
                        previous=File.ReadAllBytes(args[1]);
                        string hash=Hash(previous);
                        if(hash==PreviousHash)oldVersion="0.4.2-preview";
                        else if(hash=="61F97B2C9C5D6208E2074D5C435A20B542748FBECC796DEABC2AA3B41507D44B")oldVersion="0.5.0-preview5";
                        else Assert(hash==Public042,"Unrecognized test executable");
                    }
                    test.Exercise(log,previous,oldVersion);
                    log.WriteLine("PASS all installer tests");
                    return 0;
                }catch(Exception ex){log.WriteLine(ex);return 1;}
                finally{
                    Registry.CurrentUser.DeleteSubKey(test.Key,false);
                    if(Directory.Exists(root))Directory.Delete(root,true);
                }
            }
        }
        void Exercise(StreamWriter log,byte[] previous,string oldVersion) {
            if(!testing)throw new InvalidOperationException();
            var bytes=Payload();
            Directory.CreateDirectory(Target);
            ExpectBlocked();
            Directory.Delete(Target);
            Assert(Detect()==Operation.Install,"Fresh detection");
            Install(Operation.Install,bytes,false);
            Assert(!File.Exists(Login)&&OwnShortcut(Menu,"")&&Detect()==Operation.Repair,"Clean install");
            log.WriteLine("PASS unknown folder protected, fresh install, no autostart, correct Start menu");
            string custom=Path.Combine(Target,"extra.txt"),game=Path.Combine(Target,".pepo-game-mode");
            File.WriteAllText(custom,"kept");File.WriteAllText(game,"off");
            string menuHash=Hash(File.ReadAllBytes(Menu));
            for(int i=0;i<=1;i++){
                bool on=i==1;
                if(on)WriteShortcut(Login,"--startup");
                string initial=on?Hash(File.ReadAllBytes(Login)):"";
                if(previous!=null)File.WriteAllBytes(App,previous);else File.Delete(App);
                File.WriteAllText(Installer,"old setup");
                string original=previous!=null?Hash(previous):null;
                using(var key=Registry.CurrentUser.OpenSubKey(Key,true)){
                    key.SetValue("DisplayVersion",oldVersion);
                    key.SetValue("EstimatedSize",64);
                }
                Assert(Detect()==Operation.Update,"Update detection");
                bool failed=false;
                try{Install(Operation.Update,bytes,true);}
                catch(InvalidOperationException ex){if(ex.Message!="rollback-test")throw;failed=true;}
                Assert(failed&&Detect()==Operation.Update&&(original==null?!File.Exists(App):Hash(File.ReadAllBytes(App))==original)&&
                    File.ReadAllText(Installer)=="old setup","File rollback");
                using(var key=Registry.CurrentUser.OpenSubKey(Key))
                    Assert((int)key.GetValue("EstimatedSize")==64&&(string)key.GetValue("DisplayVersion")==oldVersion,"Registry rollback");
                Assert(on?Hash(File.ReadAllBytes(Login))==initial:!File.Exists(Login),"Autostart rollback");
                log.WriteLine("PASS late failure restores app, installer, registry and login state (startup="+on+")");
                Install(Operation.Update,bytes,false);
                Assert(Detect()==Operation.Repair&&Hash(File.ReadAllBytes(App))==PayloadHash&&
                    Hash(File.ReadAllBytes(Installer))==Hash(File.ReadAllBytes(Source)),"Update files");
                Assert(on?OwnShortcut(Login,"--startup")&&Hash(File.ReadAllBytes(Login))==initial:!File.Exists(Login),"Update startup");
                Assert(Hash(File.ReadAllBytes(Menu))==menuHash&&File.ReadAllText(game)=="off"&&File.ReadAllText(custom)=="kept","Preserve preferences");
                log.WriteLine("PASS update "+oldVersion+" -> "+VersionName+" (original executable="+(previous!=null)+
                    ", startup="+on+"), game preference and menu preserved");
            }
            File.Delete(Menu);
            Install(Operation.Repair,bytes,false);
            Assert(OwnShortcut(Menu,"")&&OwnShortcut(Login,"--startup"),"Repair");
            using(var key=Registry.CurrentUser.OpenSubKey(Key,true)){
                Assert(ParseRelease("0.5.0-preview12")<ParseRelease(VersionName)&&
                    ParseRelease("0.5-preview12")>ParseRelease("0.5.0-preview5"),"Precedence");
                key.SetValue("DisplayVersion","0.5.1-preview1");ExpectBlocked();
                key.SetValue("DisplayVersion","0.5.1");ExpectBlocked();
                key.SetValue("DisplayVersion",VersionName);
                key.SetValue("InstallLocation",Path.GetDirectoryName(Target));ExpectBlocked();
                key.SetValue("InstallLocation",Target);
            }
            log.WriteLine("PASS repair missing menu, block newer preview, final release and mismatched location");
            Remove();
            Assert(!File.Exists(App)&&!File.Exists(Installer)&&!File.Exists(Login)&&!File.Exists(Menu)&&
                !File.Exists(game)&&File.ReadAllText(custom)=="kept","Remove");
            File.Delete(custom);Directory.Delete(Target);
            Install(Operation.Install,bytes,false);
            WriteShortcut(Login,"--different");
            Remove();
            Assert(OwnShortcut(Login,"--different")&&!Directory.Exists(Target),"Preserve unrelated shortcut");
            log.WriteLine("PASS uninstall, remove owned Startup shortcut only, preserve user files and unrelated shortcut");
        }
    }
}
