using System;
using System.Diagnostics;
using System.IO;
using System.IO.Compression;
using System.Reflection;
using System.Security.Cryptography;
using System.Text;
using System.Threading.Tasks;
using System.Xml;
namespace CutStudio {
 public static class Converter {
  public static string RuntimeFolder { get { return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"CutStudioEH721-v010","runtime"); } }
  static readonly object gate=new object();
  public static string FindConverter() {return Path.Combine(RuntimeFolder,"cdr2xhtml.exe");}
  public static string EnsureRuntime() {
   lock(gate){
    string root=RuntimeFolder;Directory.CreateDirectory(root);
    using(var stream=Assembly.GetExecutingAssembly().GetManifestResourceStream("CutStudio.Runtime.zip"))
    using(var zip=new ZipArchive(stream,ZipArchiveMode.Read)){
     foreach(var item in zip.Entries){
      var dest=Path.GetFullPath(Path.Combine(root,item.FullName));
      if(!dest.StartsWith(Path.GetFullPath(root)+Path.DirectorySeparatorChar,StringComparison.OrdinalIgnoreCase))throw new InvalidDataException("Ruta de componente inválida.");
      if(item.Name==""){Directory.CreateDirectory(dest);continue;}
      Directory.CreateDirectory(Path.GetDirectoryName(dest));
      bool same=false;
      if(File.Exists(dest)&&new FileInfo(dest).Length==item.Length){using(var disk=File.OpenRead(dest))using(var embedded=item.Open()){same=CryptographicOperations.FixedTimeEquals(SHA256.HashData(disk),SHA256.HashData(embedded));}}
      if(!same){string temp=dest+"."+Guid.NewGuid().ToString("N")+".tmp";try{item.ExtractToFile(temp,true);File.Move(temp,dest,true);}finally{if(File.Exists(temp))File.Delete(temp);}}
     }
    }
    return Path.Combine(root,"cdr2xhtml.exe");
   }
  }
  static async Task LimitCopy(Stream input,Stream output,int max){byte[] buf=new byte[32768];int total=0;for(;;){int n=await input.ReadAsync(buf);if(n==0)break;total+=n;if(total>max)throw new InvalidDataException("La conversión excede el límite de tamaño.");await output.WriteAsync(buf.AsMemory(0,n));}}
  public static Drawing Import(string filename,string ignored) {
   string ext=Path.GetExtension(filename).ToLowerInvariant();if(ext==".svg")return SvgReader.Read(filename);
   if(ext!=".cdr")throw new ArgumentException("Sólo archivos SVG y CDR.");
   if(new FileInfo(filename).Length>50*1024*1024)throw new ArgumentException("CDR excede 50 MB.");
   var exe=EnsureRuntime();string temp=Path.Combine(Path.GetTempPath(),"CutStudio-"+Guid.NewGuid().ToString("N"));Directory.CreateDirectory(temp);
   try{
    string input=Path.Combine(temp,"input.cdr"),html=Path.Combine(temp,"output.xhtml"),svg=Path.Combine(temp,"output.svg");File.Copy(filename,input);
    var si=new ProcessStartInfo{FileName=exe,WorkingDirectory=temp,UseShellExecute=false,RedirectStandardOutput=true,RedirectStandardError=true,CreateNoWindow=true};si.ArgumentList.Add(input);
    // Search DLLs in the bundled executable directory; avoid relying on user PATH.
    si.Environment["PATH"]=RuntimeFolder+";"+Environment.GetFolderPath(Environment.SpecialFolder.System);
    using(var p=Process.Start(si))using(var output=File.Create(html))using(var error=new MemoryStream()){
     var stdout=LimitCopy(p.StandardOutput.BaseStream,output,24*1024*1024);var stderr=LimitCopy(p.StandardError.BaseStream,error,1024*1024);
     try{Task.WhenAll(stdout,stderr,p.WaitForExitAsync()).WaitAsync(TimeSpan.FromSeconds(90)).GetAwaiter().GetResult();}
     catch{try{if(!p.HasExited)p.Kill(true);}catch{}throw;}
     if(p.ExitCode!=0||output.Length==0)throw new InvalidOperationException("libcdr no pudo abrir el CDR. "+Encoding.UTF8.GetString(error.ToArray()));
    }
    ExtractSvg(html,svg);
    return SvgReader.Read(svg);
   }finally{try{Directory.Delete(temp,true);}catch{}}
  }
  public static void ExtractSvg(string html,string svg){
   var doc=new XmlDocument{XmlResolver=null};
   var settings=new XmlReaderSettings{DtdProcessing=DtdProcessing.Ignore,XmlResolver=null,MaxCharactersInDocument=25*1024*1024};
   using(var reader=XmlReader.Create(html,settings))doc.Load(reader);
   var pages=doc.GetElementsByTagName("svg","http://www.w3.org/2000/svg");
   if(pages.Count!=1)throw new FormatException(pages.Count==0?"No se detectó una página SVG vectorial.":"CDR multipágina: exporte una página por archivo.");
   var output=new XmlDocument{XmlResolver=null};output.AppendChild(output.ImportNode(pages[0],true));output.Save(svg);
  }
 }
}
