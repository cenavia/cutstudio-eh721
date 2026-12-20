using System;
using System.Runtime.InteropServices;

namespace CutStudio {
 // Windows device-interface notifications complement periodic SetupAPI enumeration.
 static class DeviceNotifications {
  public static readonly Guid[] Classes={
   new Guid("28d78fad-5a12-11d1-ae5b-0000f803a8c2"), // USBPRINT
   new Guid("a5dcbf10-6530-11d2-901f-00c04fb951ed")  // USB device
  };
  [StructLayout(LayoutKind.Sequential)] struct Filter {
   public int Size,Type,Reserved;public Guid ClassGuid;public short Name;
  }
  [DllImport("user32.dll",CharSet=CharSet.Unicode,SetLastError=true)] static extern IntPtr RegisterDeviceNotificationW(IntPtr recipient,ref Filter filter,int flags);
  [DllImport("user32.dll",SetLastError=true)] static extern bool UnregisterDeviceNotification(IntPtr registration);
  public static IntPtr Register(IntPtr window,Guid guid){
   var filter=new Filter{Size=Marshal.SizeOf<Filter>(),Type=5,ClassGuid=guid};
   return RegisterDeviceNotificationW(window,ref filter,0);
  }
  public static void Unregister(IntPtr registration)=>UnregisterDeviceNotification(registration);
  public static string InterfacePath(IntPtr data){
   if(data==IntPtr.Zero)return "";
   int size=Marshal.ReadInt32(data);if(size<30||size>65536||Marshal.ReadInt32(data,4)!=5)return "";
   return (Marshal.PtrToStringUni(IntPtr.Add(data,28),(size-28)/2)??"").TrimEnd('\0');
  }
 }
}
