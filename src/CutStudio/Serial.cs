using System;
using System.IO.Ports;
using System.Text;
using System.Threading;
namespace CutStudio {
 public static class Device {
  public static void Probe(string port,int baud,Handshake flow){
   using(var serial=new SerialPort(port,baud,Parity.None,8,StopBits.One)){
    serial.Handshake=flow;serial.DtrEnable=false;if(flow!=Handshake.RequestToSend&&flow!=Handshake.RequestToSendXOnXOff)serial.RtsEnable=false;serial.Open();
   }
  }
  public static void Send(string port,int baud,Handshake flow,Job job,CancellationToken cancellation,Action<int> progress) {
   if(Array.IndexOf(SerialPort.GetPortNames(),port)<0)throw new ArgumentException("Puerto no disponible. Actualice la lista.");
   using(var serial=new SerialPort(port,baud,Parity.None,8,StopBits.One)){
    serial.Handshake=flow;serial.Encoding=Encoding.ASCII;serial.WriteTimeout=3000;serial.ReadTimeout=1000;
    serial.DtrEnable=false;if(flow!=Handshake.RequestToSend&&flow!=Handshake.RequestToSendXOnXOff)serial.RtsEnable=false;
    cancellation.ThrowIfCancellationRequested();serial.Open();
    int count=0;foreach(string command in job.Commands.Split(new[]{';'},StringSplitOptions.RemoveEmptyEntries)){
     cancellation.ThrowIfCancellationRequested();
     string wire=command+";";serial.Write(wire);count+=wire.Length;
     // Limita el ritmo a aproximadamente la mitad de la capacidad teórica 8N1.
     if(cancellation.WaitHandle.WaitOne(Math.Max(10,(int)Math.Ceiling(wire.Length*20000.0/baud))))cancellation.ThrowIfCancellationRequested();
     progress(count*100/job.Bytes);
    }
    // No implica que el firmware terminó el movimiento.
    int waits=0;while(serial.BytesToWrite>0&&waits++<30){cancellation.ThrowIfCancellationRequested();Thread.Sleep(100);}
    if(serial.BytesToWrite>0)throw new TimeoutException("Quedan datos pendientes en el puerto; inspeccione el plotter.");
   }
  }
 }
}
