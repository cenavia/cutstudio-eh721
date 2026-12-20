using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.IO.Ports;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using Microsoft.Win32.SafeHandles;

namespace CutStudio {
 sealed class PlotterEndpoint {
  public string Name, Path, Identity;
  public bool Usb;
  public string Key => (Usb?"USB:":"COM:")+Identity+"|"+Path;
  public override string ToString()=>Name;
 }
 static class PlotterDiscovery {
  static readonly Guid UsbPrint=new Guid("28d78fad-5a12-11d1-ae5b-0000f803a8c2");
  static readonly Guid Ports=new Guid("4d36e978-e325-11ce-bfc1-08002be10318");
  const uint Present=2, AllClasses=4, Interface=16;
  const string Target="VID_0483&PID_5750";
  static readonly IntPtr Invalid=new IntPtr(-1);
  [StructLayout(LayoutKind.Sequential)] struct DeviceInfo { public uint Size; public Guid Class; public uint DevInst; public IntPtr Reserved; }
  [StructLayout(LayoutKind.Sequential)] struct InterfaceInfo { public uint Size; public Guid Class; public uint Flags; public IntPtr Reserved; }
  [DllImport("setupapi.dll",CharSet=CharSet.Unicode,SetLastError=true)] static extern IntPtr SetupDiGetClassDevsW(ref Guid guid,string enumerator,IntPtr parent,uint flags);
  [DllImport("setupapi.dll",CharSet=CharSet.Unicode,SetLastError=true,EntryPoint="SetupDiGetClassDevsW")] static extern IntPtr AllDevices(IntPtr guid,string enumerator,IntPtr parent,uint flags);
  [DllImport("setupapi.dll",SetLastError=true)] static extern bool SetupDiEnumDeviceInfo(IntPtr set,uint index,ref DeviceInfo info);
  [DllImport("setupapi.dll",SetLastError=true)] static extern bool SetupDiEnumDeviceInterfaces(IntPtr set,IntPtr dev,ref Guid guid,uint index,ref InterfaceInfo info);
  [DllImport("setupapi.dll",CharSet=CharSet.Unicode,SetLastError=true)] static extern bool SetupDiGetDeviceInterfaceDetailW(IntPtr set,ref InterfaceInfo info,IntPtr detail,uint size,out uint needed,ref DeviceInfo device);
  [DllImport("setupapi.dll",CharSet=CharSet.Unicode,SetLastError=true)] static extern bool SetupDiGetDeviceInstanceIdW(IntPtr set,ref DeviceInfo info,StringBuilder id,uint cap,out uint needed);
  [DllImport("setupapi.dll",CharSet=CharSet.Unicode,SetLastError=true)] static extern bool SetupDiGetDeviceRegistryPropertyW(IntPtr set,ref DeviceInfo info,uint property,out uint type,byte[] buffer,uint cap,out uint needed);
  [DllImport("setupapi.dll",SetLastError=true)] static extern bool SetupDiDestroyDeviceInfoList(IntPtr set);
  static DeviceInfo NewDevice()=>new DeviceInfo{Size=(uint)Marshal.SizeOf<DeviceInfo>()};
  static string Instance(IntPtr set,ref DeviceInfo info){var b=new StringBuilder(1024);if(!SetupDiGetDeviceInstanceIdW(set,ref info,b,(uint)b.Capacity,out _))throw new Win32Exception(Marshal.GetLastWin32Error());return b.ToString();}
  static string Property(IntPtr set,ref DeviceInfo info,uint p){var b=new byte[4096];if(!SetupDiGetDeviceRegistryPropertyW(set,ref info,p,out _,b,(uint)b.Length,out uint size))return "";return Encoding.Unicode.GetString(b,0,(int)size).TrimEnd('\0');}
  [DllImport("cfgmgr32.dll")] static extern uint CM_Get_Parent(out uint parent,uint child,uint flags);
  [DllImport("cfgmgr32.dll",CharSet=CharSet.Unicode)] static extern uint CM_Get_Device_IDW(uint node,StringBuilder id,uint cap,uint flags);
  static string TargetAncestor(uint node){for(int depth=0;depth<16;depth++){var b=new StringBuilder(1024);if(CM_Get_Device_IDW(node,b,(uint)b.Capacity,0)==0&&IsTarget(b.ToString()))return b.ToString();if(CM_Get_Parent(out uint parent,node,0)!=0)break;node=parent;}return "";}
  static bool IsTarget(string s)=>s.IndexOf(Target,StringComparison.OrdinalIgnoreCase)>=0;
  static void EndOrThrow(){int error=Marshal.GetLastWin32Error();if(error!=259)throw new Win32Exception(error);}
  public static (List<PlotterEndpoint> Items,bool TargetPresent) Scan(){
   var items=new List<PlotterEndpoint>();bool target=false;
   var all=AllDevices(IntPtr.Zero,null,IntPtr.Zero,Present|AllClasses);
   if(all==Invalid)throw new Win32Exception(Marshal.GetLastWin32Error());
   try{for(uint i=0;;i++){var d=NewDevice();if(!SetupDiEnumDeviceInfo(all,i,ref d)){EndOrThrow();break;}if(IsTarget(Instance(all,ref d)))target=true;}}finally{SetupDiDestroyDeviceInfoList(all);}
   var g=UsbPrint;var set=SetupDiGetClassDevsW(ref g,null,IntPtr.Zero,Present|Interface);
   if(set==Invalid)throw new Win32Exception(Marshal.GetLastWin32Error());
   try{
    for(uint i=0;;i++){
     var inf=new InterfaceInfo{Size=(uint)Marshal.SizeOf<InterfaceInfo>()};
     if(!SetupDiEnumDeviceInterfaces(set,IntPtr.Zero,ref g,i,ref inf)){EndOrThrow();break;}
     var dev=NewDevice();SetupDiGetDeviceInterfaceDetailW(set,ref inf,IntPtr.Zero,0,out uint size,ref dev);
     if(size<8||size>65536)throw new IOException("Ruta USB inválida.");
     var mem=Marshal.AllocHGlobal((int)size);
     try{
      Marshal.WriteInt32(mem,IntPtr.Size==8?8:6);dev=NewDevice();
      if(!SetupDiGetDeviceInterfaceDetailW(set,ref inf,mem,size,out _,ref dev))throw new Win32Exception(Marshal.GetLastWin32Error());
      string path=Marshal.PtrToStringUni(IntPtr.Add(mem,4))??"",id=Instance(set,ref dev);
      string ancestor=TargetAncestor(dev.DevInst);if((IsTarget(path)||IsTarget(id)||ancestor.Length>0)&&path.Length>0){
       target=true;items.Add(new PlotterEndpoint{Name="EH721 / STM32 · USB directo (0483:5750)",Path=path,Identity=ancestor.Length>0?ancestor:id,Usb=true});
      }
     }finally{Marshal.FreeHGlobal(mem);}
    }
   }finally{SetupDiDestroyDeviceInfoList(set);}
   g=Ports;set=SetupDiGetClassDevsW(ref g,null,IntPtr.Zero,Present);
   if(set==Invalid)throw new Win32Exception(Marshal.GetLastWin32Error());
   try{
    var available=new HashSet<string>(SerialPort.GetPortNames(),StringComparer.OrdinalIgnoreCase);
    for(uint i=0;;i++){
     var dev=NewDevice();if(!SetupDiEnumDeviceInfo(set,i,ref dev)){EndOrThrow();break;}
     string id=Instance(set,ref dev),name=Property(set,ref dev,12);
     if(id.StartsWith("BTH",StringComparison.OrdinalIgnoreCase)||name.IndexOf("Bluetooth",StringComparison.OrdinalIgnoreCase)>=0)continue;
     var match=Regex.Match(name,@"\((COM\d+)\)",RegexOptions.IgnoreCase);
     if(!match.Success||!available.Contains(match.Groups[1].Value))continue;
     string port=match.Groups[1].Value.ToUpperInvariant();
     items.Add(new PlotterEndpoint{Name=name,Path=port,Identity=id,Usb=false});
    }
   }finally{SetupDiDestroyDeviceInfoList(set);}
   return (items.GroupBy(e=>e.Key,StringComparer.OrdinalIgnoreCase).Select(x=>x.First()).OrderByDescending(e=>e.Usb).ThenBy(e=>e.Name).ToList(),target);
  }
 }
 static class UsbPlotter {
  [StructLayout(LayoutKind.Sequential)] struct Overlap { public IntPtr Internal,InternalHigh; public uint Offset,OffsetHigh; public IntPtr Event; }
  [DllImport("kernel32.dll",CharSet=CharSet.Unicode,SetLastError=true)] static extern SafeFileHandle CreateFileW(string name,uint access,uint share,IntPtr security,uint disposition,uint flags,IntPtr template);
  [DllImport("kernel32.dll",SetLastError=true)] static extern bool WriteFile(SafeFileHandle file,IntPtr bytes,uint count,IntPtr written,IntPtr overlap);
  [DllImport("kernel32.dll",SetLastError=true)] static extern bool GetOverlappedResult(SafeFileHandle file,IntPtr overlap,out uint written,bool wait);
  [DllImport("kernel32.dll",SetLastError=true)] static extern bool CancelIoEx(SafeFileHandle file,IntPtr overlap);
  static SafeFileHandle Open(PlotterEndpoint e){
   if(!e.Usb||!e.Path.Contains("vid_0483&pid_5750",StringComparison.OrdinalIgnoreCase)&&!e.Identity.Contains("VID_0483&PID_5750",StringComparison.OrdinalIgnoreCase))throw new InvalidOperationException("Interfaz USB fuera del perfil piloto.");
   var file=CreateFileW(e.Path,0x40000000,3,IntPtr.Zero,3,0x40000000,IntPtr.Zero);
   if(file.IsInvalid){int error=Marshal.GetLastWin32Error();file.Dispose();throw new Win32Exception(error,"No se pudo abrir USBPRINT (Win32 "+error+"): "+new Win32Exception(error).Message);}
   return file;
  }
  public static void Probe(PlotterEndpoint e){using var file=Open(e);}
  public static void Send(PlotterEndpoint e,Job job,CancellationToken token,Action<int> report,UsbProfile profile=null,bool extended=false){
   profile??=new UsbProfile();
   if(!profile.Valid)throw new InvalidOperationException("Perfil USB inválido.");
   var blocks=UsbBlockPlan.Create(job.Commands,extended?profile.MaxBytes:Job.PilotMaxBytes,profile.BlockBytes,extended);
   token.ThrowIfCancellationRequested();
   using var file=Open(e);
   UsbBlockPlan.Execute(blocks,profile.DelayMs,token,bytes=>WriteBlock(file,bytes,token),report);
  }
  static void WriteBlock(SafeFileHandle file,byte[] bytes,CancellationToken token){
   using var done=new EventWaitHandle(false,EventResetMode.ManualReset);
   var mem=Marshal.AllocHGlobal(Marshal.SizeOf<Overlap>());var pin=GCHandle.Alloc(bytes,GCHandleType.Pinned);
   try{
    Marshal.StructureToPtr(new Overlap{Event=done.SafeWaitHandle.DangerousGetHandle()},mem,false);
    token.ThrowIfCancellationRequested();
    if(!WriteFile(file,pin.AddrOfPinnedObject(),(uint)bytes.Length,IntPtr.Zero,mem)){
     int err=Marshal.GetLastWin32Error();if(err!=997)throw new Win32Exception(err);
     var watch=Stopwatch.StartNew();bool timed=false,cancelled=false;
     while(!done.WaitOne(100)){
      if(token.IsCancellationRequested||watch.ElapsedMilliseconds>=5000){
       cancelled=token.IsCancellationRequested;timed=!cancelled;CancelIoEx(file,mem);
       // Do not release the pinned buffer until the driver completes the pending I/O.
       done.WaitOne();break;
      }
     }
     bool ok=GetOverlappedResult(file,mem,out uint sent,false);int error=Marshal.GetLastWin32Error();
     if(cancelled||token.IsCancellationRequested)throw new OperationCanceledException(token);
     if(timed)throw new TimeoutException("Tiempo agotado en USB; pueden quedar datos en el plotter.");
     if(!ok)throw new Win32Exception(error);
     if(sent!=bytes.Length)throw new IOException("Envío USB parcial: "+sent+" bytes.");
    }else{
     if(!GetOverlappedResult(file,mem,out uint sent,false))throw new Win32Exception(Marshal.GetLastWin32Error());
     if(sent!=bytes.Length)throw new IOException("Envío USB parcial: "+sent+" bytes.");
    }

   }finally{pin.Free();Marshal.FreeHGlobal(mem);}
  }
 }
}
