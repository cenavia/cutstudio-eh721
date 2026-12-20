using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
namespace CutStudio {
 static class RegressionTests {
  public static Drawing Modelo11(){
   string path=Path.Combine(Path.GetTempPath(),"CutStudio-modelo11-"+Guid.NewGuid().ToString("N")+".svg");
   try{
    using(var input=typeof(RegressionTests).Assembly.GetManifestResourceStream("CutStudio.Regression.Modelo11.svg"))
    using(var output=File.Create(path)){if(input==null)throw new IOException("Falta fixture Modelo11.");input.CopyTo(output);}
    return SvgReader.Read(path);
   }finally{if(File.Exists(path))File.Delete(path);}
  }
  static IEnumerable<string> Expand(string text){
   foreach(string c in text.Split(';',StringSplitOptions.RemoveEmptyEntries)){
    if(!c.StartsWith("PD",StringComparison.Ordinal)){yield return c;continue;}
    var pairs=c.Substring(2).Split(',');
    if(pairs.Length%2!=0||pairs.Length>8)throw new Exception("Comando PD inválido.");
    for(int i=0;i<pairs.Length;i+=2)yield return "PD"+pairs[i]+","+pairs[i+1];
   }
  }
  public static void Verify(){
   var d=Modelo11();var records=new List<string>();
   foreach(int protocol in new[]{0,1}){
    var legacy=Job.Build(d,364,630,500,10,40,40,false,true,protocol,false);
    var compact=Job.Build(d,364,630,500,10,40,40,false,true,protocol,true);
    if(legacy.Bytes<=Job.PilotMaxBytes||!compact.Compact||compact.Bytes>Job.PilotMaxBytes||compact.OriginalBytes!=legacy.Bytes||!Expand(compact.Commands).SequenceEqual(Expand(legacy.Commands))||compact.Paths.Count!=3||Math.Abs(compact.Width-364)>0.01||Math.Abs(compact.Height-460)>0.01||compact.Length!=legacy.Length)throw new Exception($"Modelo11: {legacy.Bytes} → {compact.Bytes} bytes; regresión no superada.");
    records.Add($"Modelo11 protocolo {protocol}: {legacy.Bytes} -> {compact.Bytes} bytes; 3 contornos, 364 x 460 mm, secuencia equivalente.");
   }
   var small=new Drawing();small.Paths.Add(new List<System.Windows.Point>{new System.Windows.Point(0,0),new System.Windows.Point(50,50)});
   foreach(int protocol in new[]{0,1,2}){
    var before=Job.Build(small,50,630,500,10,40,40,false,true,protocol,false);
    var after=Job.Build(small,50,630,500,10,40,40,false,true,protocol,true);
    if(before.Commands!=after.Commands||after.Compact)throw new Exception("El trabajo pequeño cambió.");
   }
   var dm0=Job.Build(d,364,630,500,10,39.37,39.37,false,true,2,false);
   var dm1=Job.Build(d,364,630,500,10,39.37,39.37,false,true,2,true);
   if(dm0.Commands!=dm1.Commands)throw new Exception("DMPL cambió.");
   if(Environment.GetCommandLineArgs().Contains("--ci-self-test"))File.WriteAllLines("regression-result.txt",records);
  }
 }
}
