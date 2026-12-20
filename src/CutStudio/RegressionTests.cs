using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
namespace CutStudio {
 static class RegressionTests {
  public static Drawing Modelo11()=>ReadFixture("Modelo11");
  public static Drawing Modelo11Completo()=>ReadFixture("Modelo11Completo");
  public static Drawing Cartera()=>ReadFixture("Cartera");
  static Drawing ReadFixture(string name){
   string path=Path.Combine(Path.GetTempPath(),"CutStudio-modelo11-"+Guid.NewGuid().ToString("N")+".svg");
   try{
    using(var input=typeof(RegressionTests).Assembly.GetManifestResourceStream("CutStudio.Regression."+name+".svg"))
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
   var wallet=Job.Build(Cartera(),460,630,500,10,40,40,false,true,1);
   if(wallet.Paths.Count!=486||Math.Abs(wallet.Height-268)>0.01||wallet.Bytes<=Job.PilotMaxBytes||wallet.Bytes>262144)throw new Exception($"Cartera inválida: {wallet.Paths.Count}, {wallet.Bytes} bytes, {wallet.Height} mm.");
   foreach(int blockSize in UsbProfile.Blocks){
    var blocks=UsbBlockPlan.Create(wallet.Commands,262144,blockSize,true);
    if(blocks.Any(b=>b.Length>blockSize||b[b.Length-1]!=59)||!blocks.SelectMany(b=>b).SequenceEqual(System.Text.Encoding.ASCII.GetBytes(wallet.Commands)))throw new Exception("Bloques no equivalentes.");
    int written=0,last=0;UsbBlockPlan.Execute(blocks,0,System.Threading.CancellationToken.None,b=>written+=b.Length,v=>last=v);if(written!=wallet.Bytes||last!=100)throw new Exception("Progreso inválido.");
    using var cancel=new System.Threading.CancellationTokenSource();int count=0;
    try{UsbBlockPlan.Execute(blocks,0,cancel.Token,b=>{count++;cancel.Cancel();},v=>{});throw new Exception("No se canceló.");}catch(OperationCanceledException){if(count!=1)throw new Exception("Bloques posteriores a cancelación.");}
   }
   try{UsbBlockPlan.Create(wallet.Commands,2048,512,false);throw new Exception("Límite no aplicado.");}catch(InvalidOperationException){}
   var complex=new Drawing();var points=new List<System.Windows.Point>();for(int i=0;i<=100;i++)points.Add(new System.Windows.Point(i,0));points.Add(new System.Windows.Point(100,20));points.Add(new System.Windows.Point(0,20));points.Add(new System.Windows.Point(0,0));complex.Paths.Add(points);complex.Paths.Add(points.ToList());
   var opt=Job.Build(complex,100,630,500,10,40,40,false,true,1,true,0.05,true);
   if(opt.Paths.Count!=1||opt.Nodes>=opt.OriginalNodes||opt.RemovedPaths!=1||opt.Paths[0][0]!=opt.Paths[0][^1]||opt.Width!=100||opt.Height!=20)throw new Exception("Optimización inválida.");
   var rotated=points.Skip(12).Take(points.Count-13).Concat(points.Take(12)).ToList();rotated.Add(rotated[0]);
   if(PathOptimizer.ExactKey(points)!=PathOptimizer.ExactKey(rotated)||PathOptimizer.ExactKey(points)!=PathOptimizer.ExactKey(rotated.AsEnumerable().Reverse().ToList())||opt.MaxDeviation>0.050001)throw new Exception("Duplicados cíclicos o desviación inválida.");
   records.Add($"Geometría: duplicados cíclicos e inversos verificados, desviación máxima {opt.MaxDeviation:F5} mm.");
   records.Add($"Cartera: {wallet.Paths.Count} contornos, {wallet.Bytes} bytes, 460 x 268 mm. Bloques conservan comandos; cancelación y progreso simulados.");
   records.Add($"Optimización: {opt.OriginalNodes} -> {opt.Nodes} nodos; {opt.RemovedPaths} duplicado exacto eliminado.");
   var mixed=Modelo11Completo();var groups=Operations.Groups(mixed);
   var cut=Operations.Select(mixed,groups,Operation.Corte);var fold=Operations.Select(mixed,groups,Operation.Doblez);
   var cutJob=Job.Build(cut,364,630,500,10,40,40,false,true,1);
   var foldJob=Job.Build(fold,364,630,500,10,40,40,false,true,1);
   var pure=Job.Build(d,364,630,500,10,40,40,false,true,1);
   if(cut.Paths.Count!=3||fold.Paths.Count!=14||cutJob.Commands!=pure.Commands||cutJob.Width!=foldJob.Width||cutJob.Height!=foldJob.Height||cut.Bounds!=fold.Bounds)throw new Exception("Filtro Modelo11 o escala incorrectos.");
   var walletDrawing=Cartera();var walletGroups=Operations.Groups(walletDrawing);if(Operations.Select(walletDrawing,walletGroups,Operation.Corte).Paths.Count!=9||Operations.Select(walletDrawing,walletGroups,Operation.Perforacion).Paths.Count!=477)throw new Exception("Clasificación de cartera incorrecta.");
   var test=new Drawing();test.Add(points,new PathInfo("Sin capa","#ff0000",false,Operation.SinClasificar));test.Add(points,new PathInfo("Referencia","#808080",false,Operation.Referencia));
   var unknown=Operations.Groups(test);if(Operations.Select(test,unknown,Operation.Corte).Paths.Count!=0||Operations.ColorSuggestion("#ff0000")!=Operation.Corte)throw new Exception("Color desconocido no debe autorizar corte.");
   unknown[0].Assigned=Operation.Corte;unknown[1].Assigned=Operation.Corte;if(Operations.Select(test,unknown,Operation.Corte).Paths.Count!=1)throw new Exception("Referencia protegida no debe enviarse.");
   records.Add("Operaciones: Modelo11 3 corte / 14 doblez, origen y escala compartidos; color sin clasificar y referencia bloqueados.");
   if(Environment.GetCommandLineArgs().Contains("--ci-self-test"))File.WriteAllLines("regression-result.txt",records);
  }
 }
}
