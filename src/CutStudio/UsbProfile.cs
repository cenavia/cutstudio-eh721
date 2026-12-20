using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Text.Json;
using System.Threading;
namespace CutStudio {
 public sealed class UsbProfile {
  public int MaxBytes {get;set;}=16384;
  public int BlockBytes {get;set;}=512;
  public int DelayMs {get;set;}=1000;
  public double Tolerance {get;set;}=0;
  public bool Deduplicate {get;set;}=false;
  public static readonly int[] Limits={2048,16384,65536,262144,500000};
  public static readonly int[] Blocks={128,256,512,1024,2048};
  static string PathName=>Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"CutStudioEH721-v010","usb-profile.json");
  public bool Valid=>Array.IndexOf(Limits,MaxBytes)>=0&&Array.IndexOf(Blocks,BlockBytes)>=0&&DelayMs>=250&&DelayMs<=5000&&Tolerance>=0&&Tolerance<=0.25;
  public static UsbProfile Load(){try{var p=JsonSerializer.Deserialize<UsbProfile>(File.ReadAllText(PathName));if(p!=null&&p.Valid)return p;}catch{}return new UsbProfile();}
  public void Save(){if(!Valid)throw new ArgumentException("Perfil inválido.");Directory.CreateDirectory(Path.GetDirectoryName(PathName));File.WriteAllText(PathName,JsonSerializer.Serialize(this));}
 }
 static class UsbBlockPlan {
  // Only job streams emitted by the existing HP-GL encoder. Never split commands.
  public static List<byte[]> Create(string commands,int maxBytes,int blockBytes,bool extended){
   int total=Encoding.ASCII.GetByteCount(commands);
   if(total<=0||total>maxBytes||maxBytes>500000||(!extended&&total>Job.PilotMaxBytes))throw new InvalidOperationException("Trabajo fuera del límite USB autorizado.");
   if(total<=Job.PilotMaxBytes)return new List<byte[]>{Encoding.ASCII.GetBytes(commands)};
   if(Array.IndexOf(UsbProfile.Blocks,blockBytes)<0)throw new InvalidOperationException("Tamaño de bloque inválido.");
   if(!commands.EndsWith(";")||commands.IndexOf('\n')>=0)throw new InvalidOperationException("Transmisión extendida solo HP-GL.");
   var result=new List<byte[]>();var chunk=new StringBuilder();
   foreach(string cmd in commands.Split(';',StringSplitOptions.RemoveEmptyEntries)){
    string wire=cmd+";";if(wire.Length>blockBytes)throw new InvalidOperationException("Un comando supera el bloque configurado.");
    if(chunk.Length+wire.Length>blockBytes){result.Add(Encoding.ASCII.GetBytes(chunk.ToString()));chunk.Clear();}
    chunk.Append(wire);
   }
   if(chunk.Length>0)result.Add(Encoding.ASCII.GetBytes(chunk.ToString()));
   return result;
  }
  public static void Execute(List<byte[]> blocks,int delay,CancellationToken token,Action<byte[]> write,Action<int> report){
   int total=0,sent=0;foreach(var block in blocks)total+=block.Length;
   for(int i=0;i<blocks.Count;i++){
    token.ThrowIfCancellationRequested();write(blocks[i]);sent+=blocks[i].Length;report(sent*100/total);
    if(i+1<blocks.Count&&token.WaitHandle.WaitOne(delay))token.ThrowIfCancellationRequested();
   }
  }
 }
}
