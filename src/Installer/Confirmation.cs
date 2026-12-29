using System;
using System.Drawing;
using System.IO;
using System.Windows.Forms;

namespace AionPepoInstaller {
    sealed partial class Setup {
        string LoginStatus() {
            try {
                if(!File.Exists(Login))return "Inicio con Windows desactivado";
                if(OwnShortcut(Login,"--startup"))return "Inicio con Windows activado";
            }catch(Exception){}
            return "Se conservará el acceso de inicio existente";
        }

        Form Confirmation(Operation op) {
            string action=op==Operation.Install?"Instalar":op==Operation.Update?"Actualizar":"Reparar";
            var form=new Form {
                Text=action+" Aion Pepo",MaximizeBox=false,MinimizeBox=false,ShowInTaskbar=true,
                FormBorderStyle=FormBorderStyle.FixedDialog,StartPosition=FormStartPosition.CenterScreen,
                Font=new Font("Segoe UI",10),AutoScaleDimensions=new SizeF(96,96),AutoScaleMode=AutoScaleMode.Dpi,
                ClientSize=new Size(467,349),BackColor=Color.FromArgb(250,249,247),
                ForeColor=Color.FromArgb(49,42,60),Icon=Icon.ExtractAssociatedIcon(Source)
            };
            var title=new Label {Left=23,Top=19,Width=423,Height=35,Text=action+" Aion Pepo",
                Font=new Font("Segoe UI",16,FontStyle.Bold)};
            string version=op==Operation.Update?installedVersion+"   →   "+VersionName:"Versión "+VersionName;
            var badge=new Label {Left=24,Top=64,Width=419,Height=40,Text=version,
                TextAlign=ContentAlignment.MiddleLeft,Padding=new Padding(11,0,0,0),
                Font=new Font("Segoe UI",10,FontStyle.Bold),BackColor=Color.FromArgb(249,228,208)};
            var detail=new Label{Left=24,Top=121,Width=419,Height=49,Text=op==Operation.Install?
                "Se instalará para tu usuario y se agregará un acceso al menú Inicio.":
                "Se usará la misma carpeta. Si la copia instalada está abierta, se cerrará antes de continuar."};
            var path=new Label{Left=24,Top=170,Width=419,Height=45,AutoEllipsis=true,UseMnemonic=false,
                Text=Target,ForeColor=Color.FromArgb(86,79,97),Font=new Font("Segoe UI",9)};
            var status=new Label {Left=24,Top=220,Width=419,Height=25,Text=LoginStatus(),Font=new Font("Segoe UI",10,FontStyle.Bold)};
            var hint=new Label {Left=24,Top=245,Width=419,Height=24,Text="Podés cambiarlo desde el panel o la bandeja de Pepo.",
                ForeColor=path.ForeColor,Font=new Font("Segoe UI",9)};
            var cancel=new Button {Left=183,Top=287,Width=119,Height=39,Text="Cancelar",DialogResult=DialogResult.Cancel};
            var accept=new Button {Left=313,Top=287,Width=130,Height=39,Text=action,DialogResult=DialogResult.OK,
                FlatStyle=FlatStyle.Flat,BackColor=Color.FromArgb(82,62,106),ForeColor=Color.White};
            accept.FlatAppearance.BorderSize=0;
            form.Controls.AddRange(new Control[]{title,badge,detail,path,status,hint,cancel,accept});
            form.CancelButton=cancel;form.ActiveControl=cancel;
            return form;
        }
    }
}
