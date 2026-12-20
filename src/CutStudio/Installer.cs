using System;
using System.IO;
using System.Diagnostics;
using System.Linq;
using System.Windows.Forms;
namespace CutStudio {
 static class Installer {
  static void Shortcut(string path,string target,string working,string arguments){var type=Type.GetTypeFromProgID("WScript.Shell");dynamic shell=Activator.CreateInstance(type);dynamic shortcut=shell.CreateShortcut(path);shortcut.TargetPath=target;shortcut.WorkingDirectory=working;shortcut.Arguments=arguments;if(target.EndsWith(".exe",StringComparison.OrdinalIgnoreCase))shortcut.IconLocation=target+",0";shortcut.Save();}
  public static void SelfTest(){Converter.EnsureRuntime(); var d=SvgReader.Read(Path.Combine(Converter.RuntimeFolder,"examples","calibracion_50mm.svg"));var j=Job.Build(d,50,630,500,10,40,40,false,true);if(d.Paths.Count!=2||Math.Abs(d.Bounds.Width-50)>0.001||j.Bytes>=2048)throw new Exception("Falló la autoprueba geométrica.");var h=Job.Build(d,50,630,500,10,40,40,false,true,1);var dm=Job.Build(d,50,630,500,10,39.370,39.370,false,true,2);if(!h.Commands.StartsWith("IN;SP1;")||!dm.Commands.StartsWith(";:H A EC1\n")||!dm.Commands.EndsWith("P0 @\n")||dm.Bytes>2048)throw new Exception("Falló la autoprueba de formatos.");RegressionTests.Verify();}
  public static bool Handle(string[] args) {
   string thisExe=Environment.ProcessPath;
   string root=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"CutStudioEH721-v010");
   string destination=Path.Combine(root,"CutStudio.exe");
   if(args.Contains("--self-test")){
    // Windows smoke check: embedded runtime + basic geometry. No hardware commands.
    SelfTest();
    MessageBox.Show("Motor local y geometría: OK. No se enviaron comandos.","CutStudio");return true;
   }
   if(!args.Contains("--install")&&!Path.GetFileNameWithoutExtension(thisExe).Contains("Setup",StringComparison.OrdinalIgnoreCase))return false;
   var response=MessageBox.Show("CutStudio EH721 v0.10\n\nInstalar en su perfil de Windows, sin permisos de administrador.\nIncluye .NET 10 y el conversor CDR nativo. No instala controladores USB.\n\n¿Continuar?","Instalador CutStudio",MessageBoxButtons.YesNo,MessageBoxIcon.Question);
   if(response!=DialogResult.Yes)return true;
   Directory.CreateDirectory(root);Converter.EnsureRuntime();
   if(!string.Equals(Path.GetFullPath(thisExe),Path.GetFullPath(destination),StringComparison.OrdinalIgnoreCase))File.Copy(thisExe,destination,true);
   string desktop=Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory);
   string menu=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Programs),"CutStudio EH721 v0.10");Directory.CreateDirectory(menu);
   foreach(string dir in new[]{desktop,menu})if(Directory.Exists(dir))Shortcut(Path.Combine(dir,"CutStudio EH721 v0.10.lnk"),destination,root,"");
   Shortcut(Path.Combine(menu,"Controladores EH721.lnk"),Path.Combine(Converter.RuntimeFolder,"drivers","Controladores_oficiales.html"),root,"");
   File.WriteAllText(Path.Combine(root,"Desinstalar.cmd"),"@echo off\r\necho Cierre CutStudio antes de desinstalar.\r\nchoice /C SN /M \"Eliminar CutStudio (S/N)\"\r\nif errorlevel 2 exit /b 0\r\ncd /d \"%TEMP%\"\r\npowershell -NoProfile -Command \"$p=Get-Process CutStudio -ErrorAction SilentlyContinue;if($p){throw 'Cierre CutStudio'};$r=Join-Path $env:LOCALAPPDATA 'CutStudioEH721-v010';$d=Join-Path ([Environment]::GetFolderPath('DesktopDirectory')) 'CutStudio EH721 v0.10.lnk';$m=Join-Path ([Environment]::GetFolderPath('Programs')) 'CutStudio EH721 v0.10';foreach($x in @($d,$m,$r)){if(Test-Path -LiteralPath $x){Remove-Item -LiteralPath $x -Force -Recurse}}\"\r\n");
   Shortcut(Path.Combine(menu,"Desinstalar CutStudio.lnk"),Path.Combine(root,"Desinstalar.cmd"),root,"");
   Shortcut(Path.Combine(menu,"Autoprueba CutStudio.lnk"),destination,root,"--self-test");
   MessageBox.Show("Instalación completada. No se ha activado el plotter. Los controladores se encuentran en el botón Controladores y diagnóstico.","CutStudio");
   Process.Start(new ProcessStartInfo{FileName=destination,UseShellExecute=true});return true;
  }
 }
}
