using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Printing;
using System.IO;
using System.IO.Ports;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;
using P=System.Windows.Point;
namespace CutStudio {
 static class Program {
  [STAThread] static void Main(string[] args){if(args.Contains("--ci-self-test")){try{Installer.SelfTest();PlotterDiscovery.Scan();Environment.ExitCode=0;}catch(Exception ex){Console.Error.WriteLine(ex);Environment.ExitCode=1;}return;}Application.SetHighDpiMode(HighDpiMode.PerMonitorV2);Application.EnableVisualStyles();Application.SetCompatibleTextRenderingDefault(false);if(args.Contains("--ci-connection-test")){try{MainForm.VerifyConnection();Environment.ExitCode=0;}catch(Exception ex){File.WriteAllText("connection-error.txt",ex.ToString());Environment.ExitCode=1;}return;}if(args.Contains("--ci-layout-test")){try{using var form=new MainForm(false);form.VerifyLayout();Environment.ExitCode=0;}catch(Exception ex){Console.Error.WriteLine(ex);try{File.WriteAllText("layout-error.txt",ex.ToString());}catch{}Environment.ExitCode=1;}return;}try{if(Installer.Handle(args))return;Application.Run(new MainForm());}catch(Exception e){MessageBox.Show(e.Message,"CutStudio",MessageBoxButtons.OK,MessageBoxIcon.Error);}}
 }
 sealed class Canvas:Panel {
  public Job Current; public bool ShowOriginal;public readonly List<(List<P> Points,Color Color)> Context=new List<(List<P>,Color)>(); public double MaterialW=630,MaterialH=500;
  public Canvas(){DoubleBuffered=true;BackColor=Color.FromArgb(225,234,234);Dock=DockStyle.Fill;AccessibleName="Vista previa del corte";}
  protected override void OnPaint(PaintEventArgs e){
   base.OnPaint(e);var g=e.Graphics;g.SmoothingMode=SmoothingMode.AntiAlias;
   float availW=Math.Max(1,Width-65),availH=Math.Max(1,Height-65);float scale=(float)Math.Min(availW/MaterialW,availH/MaterialH);
   float w=(float)MaterialW*scale,h=(float)MaterialH*scale;float x=(Width-w)/2,y=(Height-h)/2;
   var area=new RectangleF(x,y,w,h);g.FillRectangle(Brushes.White,area);
   using(var grid=new Pen(Color.FromArgb(228,233,238))) {
    double step=MaterialW>1000||MaterialH>1000?100:50;for(double i=step;i<MaterialW;i+=step)g.DrawLine(grid,x+(float)i*scale,y,x+(float)i*scale,y+h);
    for(double i=step;i<MaterialH;i+=step)g.DrawLine(grid,x,y+(float)i*scale,x+w,y+(float)i*scale);
   }
   using(var pen=new Pen(Color.FromArgb(159,174,184)))g.DrawRectangle(pen,x,y,w,h);
   foreach(var path in Context){using(var contextPen=new Pen(path.Color,1.25f)){contextPen.DashStyle=DashStyle.Dash;g.SetClip(area);var points=path.Points.Select(q=>new PointF(x+(float)q.X*scale,y+(float)q.Y*scale)).ToArray();if(points.Length>1)g.DrawLines(contextPen,points);g.ResetClip();}}
   if(Current!=null&&ShowOriginal){using(var originalPen=new Pen(Color.FromArgb(219,123,40),3f)){
    g.SetClip(area);foreach(var p in Current.OriginalPaths){var points=p.Select(q=>new PointF(x+(float)q.X*scale,y+(float)q.Y*scale)).ToArray();if(points.Length>1)g.DrawLines(originalPen,points);}g.ResetClip();
   }}
   if(Current!=null){using(var pen=new Pen(Color.FromArgb(5,116,93),1.8f)){
    g.SetClip(area);foreach(var p in Current.Paths){var result=p.Select(q=>new PointF(x+(float)q.X*scale,y+(float)q.Y*scale)).ToArray();if(result.Length>1)g.DrawLines(pen,result);}g.ResetClip();
   }}
   using(var brush=new SolidBrush(Color.FromArgb(64,83,100))){
    g.DrawString(MaterialW.ToString("0.#")+" mm",Font,brush,x+4,y-22);
    g.DrawString(MaterialH.ToString("0.#")+" mm",Font,brush,x+4,y+h+4);
    if(Current==null&&Context.Count==0)g.DrawString("Importe un CDR o SVG para comenzar",Font,brush,x+12,y+12);
   }
  }
 }
 sealed class MainForm:Form {
  readonly Color Dark=Color.FromArgb(19,45,55), Accent=Color.FromArgb(8,126,112), Muted=Color.FromArgb(71,91,102);
  readonly Canvas canvas=new Canvas();
  readonly Label title=new Label(),status=new Label(),metrics=new Label(),fileLabel=new Label(),converterLabel=new Label(),sendReason=new Label();
  readonly NumericUpDown width=Number(50,0.1m,10000,2),materialW=Number(630,10,630,1),materialH=Number(500,10,10000,1),margin=Number(10,0,100,1),unitX=Number(40,1,200,3),unitY=Number(40,1,200,3);
  readonly CheckBox mirror=new CheckBox{Text="Espejo X",AutoSize=true},invert=new CheckBox{Text="Invertir eje Y",AutoSize=true,Checked=true},confirmed=new CheckBox{Text="Confirmé puerto, origen y escala",AutoSize=true},large=new CheckBox{Text="Permitir envío > 2 KB (avanzado)",AutoSize=true};
  readonly ComboBox ports=new ComboBox(),baud=new ComboBox(),flow=new ComboBox(),protocol=new ComboBox();
  readonly ComboBox maxUsb=new ComboBox(),blockUsb=new ComboBox();
  readonly NumericUpDown delayUsb=Number(1000,250,5000,0),tolerance=Number(0,0,0.25m,3);
  readonly CheckBox extendedUsb=new CheckBox{Text="Habilitar USB extendido (piloto)",AutoSize=true},deduplicate=new CheckBox{Text="Eliminar contornos idénticos",AutoSize=true};
  readonly Button saveProfile=new Button();
  readonly ComboBox groupSelect=new ComboBox(),assignment=new ComboBox(),activeOperation=new ComboBox();
  readonly CheckBox toolConfirmed=new CheckBox{Text="Confirmé herramienta de esta operación",AutoSize=true};readonly Label groupStatus=new Label(),operationStatus=new Label();
  List<OperationGroup> groups=new List<OperationGroup>();bool mapping;
  Operation ActiveOp=>activeOperation.SelectedItem is Operation op?op:Operation.Corte;
  readonly CheckBox showOriginal=new CheckBox{Text="Superponer original (naranja)",AutoSize=true}; readonly Label geoReport=new Label();
  readonly Button send=new Button(),cancel=new Button(),import=new Button(),sample=new Button(),export=new Button(),proof=new Button(),convert=new Button(),refresh=new Button();
  readonly Label connection=new Label(); readonly Button probe=new Button(); readonly System.Windows.Forms.Timer detectionTimer=new System.Windows.Forms.Timer(); string probedKey=""; bool refreshing, targetSeen, scanFailed; string scanError="";
  readonly System.Windows.Forms.Timer deviceDebounce=new System.Windows.Forms.Timer(); readonly List<IntPtr> notifications=new List<IntPtr>();
  readonly bool liveDetection; readonly Func<(List<PlotterEndpoint> Items,bool TargetPresent)> discover; readonly Action<PlotterEndpoint> usbProbe;
  string probeError=""; long connectionEpoch; DateTime nextProbe=DateTime.MinValue; bool automaticProbe, pendingDeviceChange;
  PlotterEndpoint Selected=>ports.SelectedItem as PlotterEndpoint;
  readonly ProgressBar progress=new ProgressBar(); readonly Label lastResult=new Label(); readonly TextBox log=new TextBox(); readonly Button copyLog=new Button(),verifyCdr=new Button(); TableLayoutPanel sidebar;
  Drawing drawing;Job job;string converter=Converter.FindConverter(); CancellationTokenSource sending;bool busy,changing;
  readonly TabControl tabs=new TabControl();
  readonly Color Surface=Color.FromArgb(246,248,249), Border=Color.FromArgb(212,222,225);
  public MainForm(bool liveDetection=true,Func<(List<PlotterEndpoint> Items,bool TargetPresent)> discover=null,Action<PlotterEndpoint> usbProbe=null){
   this.liveDetection=liveDetection;this.discover=discover??PlotterDiscovery.Scan;this.usbProbe=usbProbe??UsbPlotter.Probe;
   Text="CutStudio · EH721 · v0.10.0";StartPosition=FormStartPosition.CenterScreen;Size=new Size(1120,720);MinimumSize=new Size(800,540);WindowState=FormWindowState.Maximized;
   Font=new Font("Segoe UI",10);AutoScaleDimensions=new SizeF(96,96);AutoScaleMode=AutoScaleMode.Dpi;BackColor=Surface;
   try{Icon=System.Drawing.Icon.ExtractAssociatedIcon(Environment.ProcessPath);}catch{}
   var top=Grid(3,1,Dark);top.Padding=new Padding(16,9,16,9);
   top.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute,54));top.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,52));top.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,48));
   var logo=new PictureBox{Dock=DockStyle.Fill,SizeMode=PictureBoxSizeMode.Zoom,Margin=new Padding(0,2,9,2),AccessibleName="CutStudio"};
   if(Icon!=null)logo.Image=Icon.ToBitmap();top.Controls.Add(logo,0,0);
   var brand=Grid(1,2,Dark);brand.RowStyles.Add(new RowStyle(SizeType.Percent,60));brand.RowStyles.Add(new RowStyle(SizeType.Percent,40));
   title.Text="CutStudio";title.ForeColor=Color.White;title.Font=new Font("Segoe UI",18,FontStyle.Bold);title.Dock=DockStyle.Fill;title.TextAlign=ContentAlignment.MiddleLeft;title.Margin=Padding.Empty;
   var subtitle=new Label{Text="EH721 · Preparación y corte",ForeColor=Color.FromArgb(188,210,212),Dock=DockStyle.Fill,TextAlign=ContentAlignment.MiddleLeft,Margin=Padding.Empty,AutoEllipsis=true};
   brand.Controls.Add(title,0,0);brand.Controls.Add(subtitle,0,1);top.Controls.Add(brand,1,0);
   connection.Dock=DockStyle.Fill;connection.Padding=new Padding(12,2,4,2);connection.Margin=new Padding(5,0,0,0);connection.BackColor=Color.FromArgb(31,51,62);connection.TextAlign=ContentAlignment.MiddleLeft;connection.Font=new Font("Segoe UI",9,FontStyle.Bold);connection.ForeColor=Color.White;connection.Text="Buscando plotter...";top.Controls.Add(connection,2,0);
   var toolbar=Grid(5,1,Color.White);toolbar.Padding=new Padding(14,7,14,7);
   toolbar.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute,162));toolbar.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute,154));toolbar.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute,132));toolbar.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute,174));toolbar.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,100));
   ButtonStyle(import,"Abrir CDR / SVG",true);ButtonStyle(sample,"Diseño de prueba",false);ButtonStyle(export,"Exportar PLT",false);ButtonStyle(proof,"Imprimir vista",false);
   toolbar.Controls.Add(import,0,0);toolbar.Controls.Add(sample,1,0);toolbar.Controls.Add(export,2,0);toolbar.Controls.Add(proof,3,0);
   var body=Grid(2,1,Surface);body.Padding=new Padding(14,10,14,10);body.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,100));body.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute,350));
   var left=Grid(1,3,Color.White);left.Margin=new Padding(0,0,10,0);left.Padding=new Padding(12,6,12,9);
   left.RowStyles.Add(new RowStyle(SizeType.Absolute,38));left.RowStyles.Add(new RowStyle(SizeType.Percent,100));left.RowStyles.Add(new RowStyle(SizeType.Absolute,32));
   fileLabel.Text="Sin diseño";fileLabel.Dock=DockStyle.Fill;fileLabel.AutoEllipsis=true;fileLabel.Font=new Font("Segoe UI",12,FontStyle.Bold);fileLabel.ForeColor=Dark;fileLabel.TextAlign=ContentAlignment.MiddleLeft;fileLabel.Margin=Padding.Empty;
   metrics.Text="Contornos: —";metrics.Dock=DockStyle.Fill;metrics.ForeColor=Muted;metrics.Font=new Font("Segoe UI",9);metrics.TextAlign=ContentAlignment.MiddleLeft;metrics.Margin=new Padding(0,5,0,0);metrics.AutoEllipsis=true;
   canvas.Margin=Padding.Empty;left.Controls.Add(fileLabel,0,0);left.Controls.Add(canvas,0,1);left.Controls.Add(metrics,0,2);
   tabs.Dock=DockStyle.Fill;tabs.Padding=new Point(8,5);tabs.Margin=Padding.Empty;tabs.Font=new Font("Segoe UI",10);
   sidebar=AddTab("Conexión");
   Combo(ports);ports.DropDownWidth=470;FullField("Dispositivo detectado",ports);
   ButtonStyle(refresh,"Buscar dispositivos",false);ButtonStyle(probe,"Comprobar acceso",false);Pair(refresh,probe,39);
   Combo(protocol);protocol.DropDownWidth=310;protocol.Items.AddRange(new object[]{"HP-GL básico","HP-GL inicializado (IN/SP1)","DMPL experimental (USB)"});protocol.SelectedIndex=1;FullField("Protocolo de corte",protocol);
   Combo(baud);baud.Items.AddRange(new object[]{"2400","4800","9600","19200","38400","57600","115200"});baud.SelectedItem="9600";Field("Baudios (solo COM)",baud);
   Combo(flow);flow.Items.AddRange(new object[]{"Sin control","XON/XOFF","RTS/CTS","RTS/CTS + XON/XOFF"});flow.SelectedIndex=0;Field("Flujo (solo COM)",flow);
   sidebar=AddTab("Material");
   Field("Ancho diseño (mm)",width);Field("Ancho útil (mm)",materialW);Field("Longitud útil (mm)",materialH);Field("Margen / origen (mm)",margin);
   Field("Unidades/mm X",unitX);Field("Unidades/mm Y",unitY);Pair(mirror,invert,33);Full(large,36);
   sidebar=AddTab("CDR");
   Full(new Label{Text="Motor de conversión local",Font=new Font("Segoe UI",11,FontStyle.Bold),ForeColor=Dark,TextAlign=ContentAlignment.MiddleLeft},32);
   converterLabel.ForeColor=Muted;converterLabel.TextAlign=ContentAlignment.MiddleLeft;Full(converterLabel,60);
   ButtonStyle(verifyCdr,"Verificar motor CDR",true);Full(verifyCdr,39);
   ButtonStyle(convert,"Controladores y diagnóstico",false);Full(convert,39);
   var help=new Label{Text="Formatos admitidos: SVG y CDR vectorial.\nRevise los contornos y las medidas antes del corte.",ForeColor=Muted,TextAlign=ContentAlignment.TopLeft};Full(help,66);
   var logPage=new TabPage("Registro");tabs.TabPages.Add(logPage);
   var logLayout=Grid(1,2,Color.White);logLayout.Padding=new Padding(10);
   logLayout.RowStyles.Add(new RowStyle(SizeType.Absolute,40));logLayout.RowStyles.Add(new RowStyle(SizeType.Percent,100));ButtonStyle(copyLog,"Copiar registro",false);copyLog.Click+=(s,e)=>{if(log.TextLength>0)try{Clipboard.SetText(log.Text);}catch(Exception ex){MessageBox.Show(ex.Message);}};
   log.Multiline=true;log.ReadOnly=true;log.ScrollBars=ScrollBars.Both;log.WordWrap=false;log.Dock=DockStyle.Fill;log.Font=new Font("Consolas",9);log.Margin=new Padding(0,5,0,0);logLayout.Controls.Add(copyLog,0,0);logLayout.Controls.Add(log,0,1);logPage.Controls.Add(logLayout);
   sidebar=AddTab("USB");
   var profile=liveDetection?UsbProfile.Load():new UsbProfile();
   Combo(maxUsb);maxUsb.Items.AddRange(UsbProfile.Limits.Cast<object>().ToArray());maxUsb.SelectedItem=profile.MaxBytes;
   Combo(blockUsb);blockUsb.Items.AddRange(UsbProfile.Blocks.Cast<object>().ToArray());blockUsb.SelectedItem=profile.BlockBytes;
   delayUsb.Value=profile.DelayMs;delayUsb.Increment=250;tolerance.Value=(decimal)profile.Tolerance;tolerance.Increment=0.025m;
   deduplicate.Checked=profile.Deduplicate;
   Full(extendedUsb,30);Field("Máximo trabajo (bytes)",maxUsb);Field("Bloque (bytes)",blockUsb);Field("Pausa USB (ms)",delayUsb);

   ButtonStyle(saveProfile,"Guardar perfil",false);Full(saveProfile,39);
   Full(new Label{Text="Piloto: USB extendido sin confirmación de búfer. Pruebe con portabolígrafo.",ForeColor=Muted,TextAlign=ContentAlignment.TopLeft},78);
   sidebar=AddTab("Geometría");
   Field("Tolerancia (mm)",tolerance);Full(deduplicate,30);Full(showOriginal,30);
   geoReport.ForeColor=Muted;geoReport.TextAlign=ContentAlignment.TopLeft;Full(geoReport,105);
   Full(new Label{Text="0 conserva nodos. Duplicados exactos incluyen contornos cerrados con otro inicio. Naranja: original. Verde: resultado.",ForeColor=Muted},76);
   sidebar=AddTab("Capas");
   Combo(groupSelect);groupSelect.DropDownWidth=520;FullField("Grupo / color",groupSelect);
   Combo(assignment);assignment.Items.AddRange(Enum.GetValues<Operation>().Cast<object>().ToArray());Field("Asignar operación",assignment);
   groupStatus.ForeColor=Muted;groupStatus.TextAlign=ContentAlignment.MiddleLeft;Full(groupStatus,47);
   Combo(activeOperation);activeOperation.Items.AddRange(new object[]{Operation.Corte,Operation.Doblez,Operation.Perforacion,Operation.Marcado});activeOperation.SelectedItem=Operation.Corte;
   Field("Enviar solo",activeOperation);Full(toolConfirmed,32);
   operationStatus.ForeColor=Muted;operationStatus.TextAlign=ContentAlignment.TopLeft;Full(operationStatus,65);
   body.Controls.Add(left,0,0);body.Controls.Add(tabs,1,0);
   var footer=Grid(2,1,Color.White);footer.Padding=new Padding(14,8,14,8);footer.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,100));footer.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute,398));
   var feedback=Grid(1,3,Color.White);feedback.Margin=new Padding(0,0,10,0);for(int i=0;i<3;i++)feedback.RowStyles.Add(new RowStyle(SizeType.Percent,100f/3));
   lastResult.Dock=DockStyle.Fill;lastResult.ForeColor=Muted;lastResult.Font=new Font("Segoe UI",9,FontStyle.Bold);lastResult.AutoEllipsis=true;lastResult.Text="Último envío: ninguno.";lastResult.TextAlign=ContentAlignment.MiddleLeft;lastResult.Margin=Padding.Empty;feedback.Controls.Add(lastResult,0,0);
   status.Dock=DockStyle.Fill;status.ForeColor=Dark;status.Font=new Font("Segoe UI",9);status.AutoEllipsis=true;status.Text="Simulación — ningún comando enviado.";status.TextAlign=ContentAlignment.MiddleLeft;status.Margin=Padding.Empty;feedback.Controls.Add(status,0,1);
   sendReason.Dock=DockStyle.Fill;sendReason.Font=new Font("Segoe UI",9,FontStyle.Bold);sendReason.TextAlign=ContentAlignment.MiddleLeft;sendReason.AutoEllipsis=true;sendReason.Margin=Padding.Empty;feedback.Controls.Add(sendReason,0,2);
   var actions=Grid(3,2,Color.White);actions.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,41));actions.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,35));actions.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,24));actions.RowStyles.Add(new RowStyle(SizeType.Absolute,32));actions.RowStyles.Add(new RowStyle(SizeType.Percent,100));
   confirmed.Text="Confirmé origen, escala y dispositivo";confirmed.Dock=DockStyle.Fill;confirmed.Margin=new Padding(3,0,0,0);confirmed.AutoSize=false;actions.Controls.Add(confirmed,0,0);actions.SetColumnSpan(confirmed,3);
   ButtonStyle(send,"Enviar al plotter",true);ButtonStyle(cancel,"Cancelar envío",false);actions.Controls.Add(send,0,1);actions.Controls.Add(cancel,1,1);
   progress.Dock=DockStyle.Fill;progress.Margin=new Padding(5,10,2,10);actions.Controls.Add(progress,2,1);
   footer.Controls.Add(feedback,0,0);footer.Controls.Add(actions,1,0);
   var layout=Grid(1,4,Surface);layout.RowStyles.Add(new RowStyle(SizeType.Absolute,76));layout.RowStyles.Add(new RowStyle(SizeType.Absolute,52));layout.RowStyles.Add(new RowStyle(SizeType.Percent,100));layout.RowStyles.Add(new RowStyle(SizeType.Absolute,93));layout.Controls.Add(top,0,0);layout.Controls.Add(toolbar,0,1);layout.Controls.Add(body,0,2);layout.Controls.Add(footer,0,3);Controls.Add(layout);
   import.Click+=async (s,e)=>await ImportFile();
   sample.Click+=(s,e)=>LoadSample();
   export.Click+=(s,e)=>Export();
   proof.Click+=(s,e)=>PrintProof();
   convert.Click+=(s,e)=>ChooseConverter();verifyCdr.Click+=async(s,e)=>{busy=true;Buttons();try{await Task.Run(()=>Converter.EnsureRuntime());UpdateConverter();status.Text="Archivos del motor CDR verificados. La conversión depende del diseño.";Record(status.Text);}catch(Exception ex){converterLabel.Text="Motor CDR: error al preparar archivos.";status.Text=ex.Message;Record(status.Text);}finally{busy=false;Buttons();}};
   refresh.Click+=async(s,e)=>await DetectAndProbe(true); probe.Click+=async(s,e)=>await Probe(false);
   send.Click+=async(s,e)=>await Send();
   cancel.Click+=(s,e)=>{if(sending!=null){sending.Cancel();status.Text="Cancelando envío local; el buffer del plotter puede seguir ejecutándose.";cancel.Enabled=false;}};
   foreach(var n in new[]{width,materialW,materialH,margin,unitX,unitY})n.ValueChanged+=(s,e)=>{if(!changing){confirmed.Checked=false;UpdateJob();}};
   mirror.CheckedChanged+=(s,e)=>{confirmed.Checked=false;UpdateJob();};invert.CheckedChanged+=(s,e)=>{confirmed.Checked=false;UpdateJob();};
   ports.SelectedIndexChanged+=(s,e)=>{if(!refreshing)InvalidateProbe();};baud.SelectedIndexChanged+=(s,e)=>InvalidateProbe();flow.SelectedIndexChanged+=(s,e)=>InvalidateProbe();
   extendedUsb.CheckedChanged+=(s,e)=>{confirmed.Checked=false;Buttons();};
   maxUsb.SelectedIndexChanged+=(s,e)=>{confirmed.Checked=false;Buttons();};blockUsb.SelectedIndexChanged+=(s,e)=>{confirmed.Checked=false;Buttons();};
   delayUsb.ValueChanged+=(s,e)=>{confirmed.Checked=false;Buttons();};tolerance.ValueChanged+=(s,e)=>{confirmed.Checked=false;UpdateJob();};deduplicate.CheckedChanged+=(s,e)=>{confirmed.Checked=false;UpdateJob();};
   groupSelect.SelectedIndexChanged+=(s,e)=>SelectGroup();
   assignment.SelectedIndexChanged+=(s,e)=>{if(mapping||groupSelect.SelectedItem is not OperationGroup g||g.Locked||assignment.SelectedItem is not Operation op)return;g.Assigned=op;mapping=true;int idx=groupSelect.SelectedIndex;groupSelect.Items[idx]=g;groupSelect.SelectedIndex=idx;mapping=false;SelectGroup();InvalidateOperation();};
   activeOperation.SelectedIndexChanged+=(s,e)=>{if(!mapping)InvalidateOperation();};
   toolConfirmed.CheckedChanged+=(s,e)=>{if(!mapping){confirmed.Checked=false;Buttons();}};
   showOriginal.CheckedChanged+=(s,e)=>{canvas.ShowOriginal=showOriginal.Checked;canvas.Invalidate();};
   saveProfile.Click+=(s,e)=>{try{CurrentProfile().Save();status.Text="Perfil guardado. USB extendido requiere activación por sesión.";Record(status.Text);}catch(Exception ex){status.Text=ex.Message;}};
   confirmed.CheckedChanged+=(s,e)=>Buttons();large.CheckedChanged+=(s,e)=>Buttons();protocol.SelectedIndexChanged+=(s,e)=>{if(protocol.SelectedIndex==2){unitX.Value=39.370m;unitY.Value=39.370m;}else{unitX.Value=40;unitY.Value=40;}confirmed.Checked=false;UpdateJob();};
   FormClosing+=(s,e)=>{if(busy){e.Cancel=true;MessageBox.Show("Espere a que termine la importación o cancele el envío local. La máquina puede conservar datos en su buffer.");}};
   UpdateConverter();Buttons();
   detectionTimer.Interval=3500;detectionTimer.Tick+=async(s,e)=>await DetectAndProbe();
   deviceDebounce.Interval=450;deviceDebounce.Tick+=async(s,e)=>{deviceDebounce.Stop();await DetectAndProbe();};
   if(liveDetection)Shown+=async(s,e)=>{detectionTimer.Start();await DetectAndProbe(true);};
   FormClosed+=(s,e)=>{detectionTimer.Dispose();deviceDebounce.Dispose();logo.Image?.Dispose();};
  }
  public static void VerifyConnection(){
   var target=new PlotterEndpoint{Name="Test EH721",Path="test",Identity="VID_0483&PID_5750",Usb=true};
   var com=new PlotterEndpoint{Name="Test COM",Path="COM9",Identity="test",Usb=false};
   var endpoints=new List<PlotterEndpoint>{com};bool present=false,fail=false;int probes=0;
   using var form=new MainForm(false,()=> (endpoints.ToList(),present),e=>{Interlocked.Increment(ref probes);if(fail)throw new IOException("Acceso simulado fallido");});
   form.Show();form.LoadSample();
   void Require(bool condition,string message){if(!condition)throw new InvalidOperationException(message);}
   void Run(bool force=false){var task=form.DetectAndProbe(force);var until=DateTime.UtcNow.AddSeconds(10);while(!task.IsCompleted){Application.DoEvents();Thread.Sleep(10);if(DateTime.UtcNow>until)throw new TimeoutException("Prueba de conexión");}task.GetAwaiter().GetResult();}
   Run();Require(form.Selected==null&&probes==0&&!form.send.Enabled,"COM no debe seleccionarse ni sondearse automáticamente.");
   endpoints.Add(target);present=true;Run();Require(form.Selected==target&&probes==1&&form.probedKey==target.Key&&!form.send.Enabled,"USB conectado; debe requerir confirmación.");
   form.confirmed.Checked=true;Require(form.send.Enabled,"El envío confirmado debería estar disponible.");Run();Require(probes==1,"No repetir sondeo de un dispositivo conectado.");
   endpoints.Remove(target);present=false;form.OnTargetChange(true);Run();Require(!form.confirmed.Checked&&!form.send.Enabled&&form.Selected==null,"Desconexión debe revocar autorización.");
   endpoints.Add(target);present=true;fail=true;Run();Require(probes==2&&!form.send.Enabled&&form.probeError.Length>0,"Acceso fallido debe bloquear envío.");Run();Require(probes==2,"Respetar intervalo de reintento.");
   fail=false;Run(true);Require(probes==3&&form.probedKey==target.Key&&!form.send.Enabled,"Reconexión sin envío automático.");
   form.LoadDrawing(RegressionTests.Modelo11(),"Modelo11_Corte.svg");
   form.confirmed.Checked=true;Require(form.job!=null&&form.job.Compact&&form.send.Enabled,"Modelo11 debe habilitar envío al confirmar.");
   var excessive=new Drawing();var zigzag=new List<P>();for(int i=0;i<1000;i++)zigzag.Add(new P(i%2==0?0:100,i%400));excessive.Paths.Add(zigzag);
   form.LoadDrawing(excessive,"Trabajo grande");form.confirmed.Checked=true;
   Require(form.job!=null&&form.job.Bytes>Job.PilotMaxBytes&&!form.send.Enabled&&form.sendReason.Text.Contains("Límite USB"),"Trabajo mayor al límite debe bloquearse con motivo visible.");
   form.extendedUsb.Checked=true;form.maxUsb.SelectedItem=500000;form.confirmed.Checked=true;Require(form.send.Enabled,"Perfil ampliado debe habilitar HP-GL válido.");
   form.extendedUsb.Checked=false;Require(!form.send.Enabled&&!form.confirmed.Checked,"Desactivar piloto debe revocar autorización.");
   form.LoadDrawing(RegressionTests.Modelo11Completo(),"Modelo11_Completo.svg");form.confirmed.Checked=true;
   Require(form.job!=null&&form.job.Paths.Count==3&&form.send.Enabled,"Solo corte debe habilitarse para el completo.");
   form.activeOperation.SelectedItem=Operation.Doblez;form.confirmed.Checked=true;
   Require(form.job!=null&&form.job.Paths.Count==14&&!form.send.Enabled,"Doblez debe exigir confirmación de herramienta.");
   form.toolConfirmed.Checked=true;form.confirmed.Checked=true;Require(form.send.Enabled,"Doblez confirmado, solo trayectorias de doblez.");
   form.LoadSample();
   form.confirmed.Checked=true;form.OnTargetChange(true);Require(!form.send.Enabled&&!form.confirmed.Checked,"La retirada invalida inmediatamente incluso con la misma ruta.");
   form.Close();
  }
  public void VerifyLayout(){
   WindowState=FormWindowState.Normal;StartPosition=FormStartPosition.Manual;Location=new Point(10,10);ShowInTaskbar=false;
   Size=new Size(1024,640);Show();Application.DoEvents();LoadSample();Application.DoEvents();
   void Inside(Control c){var screen=c.RectangleToScreen(c.ClientRectangle);var area=RectangleToScreen(ClientRectangle);if(!c.Visible||screen.Width<=0||screen.Height<=0||!area.Contains(screen)){var details="";for(Control a=c;a!=null;a=a.Parent){details+=" | "+a.GetType().Name+" "+a.RectangleToScreen(a.ClientRectangle);if(a is TableLayoutPanel table)details+=" rows="+string.Join(",",table.GetRowHeights());}throw new InvalidOperationException("Control fuera de ventana: "+c.Text+" "+screen+" / "+area+details);}}
   foreach(var size in new[]{new Size(1024,640),new Size(1280,720)}){
    Size=size;PerformLayout();Application.DoEvents();Inside(send);Inside(cancel);Inside(confirmed);Inside(lastResult);Inside(status);Inside(sendReason);Inside(connection);Inside(import);
    tabs.SelectedIndex=0;Application.DoEvents();Inside(ports);Inside(probe);Inside(protocol);
    tabs.SelectedIndex=1;Application.DoEvents();Inside(width);Inside(materialW);Inside(unitY);
    tabs.SelectedIndex=2;Application.DoEvents();Inside(verifyCdr);Inside(convert);
    tabs.SelectedIndex=3;Application.DoEvents();Inside(copyLog);Inside(log);
    tabs.SelectedIndex=4;Application.DoEvents();Inside(extendedUsb);Inside(maxUsb);
    tabs.SelectedIndex=5;Application.DoEvents();Inside(tolerance);Inside(showOriginal);Inside(geoReport);
    tabs.SelectedIndex=6;Application.DoEvents();Inside(groupSelect);Inside(assignment);Inside(activeOperation);Inside(toolConfirmed);
   }
   tabs.SelectedIndex=1;Application.DoEvents();using(var bitmap=new Bitmap(ClientSize.Width,ClientSize.Height)){DrawToBitmap(bitmap,new Rectangle(Point.Empty,ClientSize));bitmap.Save("layout-preview.png",System.Drawing.Imaging.ImageFormat.Png);}
   if(Icon==null)throw new InvalidOperationException("Icono no disponible.");
   Close();
  }
  static TableLayoutPanel Grid(int cols,int rows,Color bg){var g=new TableLayoutPanel{Dock=DockStyle.Fill,ColumnCount=cols,RowCount=rows,Margin=Padding.Empty,BackColor=bg,CellBorderStyle=TableLayoutPanelCellBorderStyle.None,AutoSize=false};if(cols==1)g.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,100));if(rows==1)g.RowStyles.Add(new RowStyle(SizeType.Percent,100));return g;}
  TableLayoutPanel AddTab(string name){
   var page=new TabPage(name){Padding=Padding.Empty,BackColor=Color.White};
   var viewport=new Panel{Dock=DockStyle.Fill,AutoScroll=true,BackColor=Color.White};
   var table=Grid(2,0,Color.White);table.Dock=DockStyle.Top;table.AutoSize=true;table.AutoSizeMode=AutoSizeMode.GrowAndShrink;table.Padding=new Padding(12,8,12,8);table.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,52));table.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,48));
   viewport.Controls.Add(table);page.Controls.Add(viewport);tabs.TabPages.Add(page);return table;
  }
  int Row(int height){int index=sidebar.RowCount++;sidebar.RowStyles.Add(new RowStyle(SizeType.Absolute,height));return index;}
  void Full(Control c,int height){int row=Row(height);c.Dock=DockStyle.Fill;c.Margin=new Padding(0,3,0,3);sidebar.Controls.Add(c,0,row);sidebar.SetColumnSpan(c,2);}
  void Pair(Control a,Control b,int height){int row=Row(height);a.Dock=b.Dock=DockStyle.Fill;a.Margin=new Padding(0,3,4,3);b.Margin=new Padding(4,3,0,3);sidebar.Controls.Add(a,0,row);sidebar.Controls.Add(b,1,row);}
  void Field(string caption,Control ctr){var l=new Label{Text=caption,ForeColor=Muted,TextAlign=ContentAlignment.MiddleLeft,AutoEllipsis=true};Pair(l,ctr,36);}
  void FullField(string caption,Control ctr){Full(new Label{Text=caption,ForeColor=Muted,TextAlign=ContentAlignment.MiddleLeft},28);Full(ctr,34);}
  void Record(string message){log.AppendText(DateTime.Now.ToString("HH:mm:ss")+"  "+message+Environment.NewLine);if(log.TextLength>100000)log.Text=log.Text.Substring(log.TextLength-75000);log.SelectionStart=log.TextLength;log.ScrollToCaret();}
  static NumericUpDown Number(decimal v,decimal min,decimal max,int precision){return new NumericUpDown{Minimum=min,Maximum=max,DecimalPlaces=precision,Value=v,Increment=precision==3?0.1m:1m,ThousandsSeparator=false,TextAlign=HorizontalAlignment.Right};}
  void Combo(ComboBox box){box.DropDownStyle=ComboBoxStyle.DropDownList;box.IntegralHeight=true;}
  void ButtonStyle(Button b,string t,bool primary){b.Text=t;b.AutoSize=false;b.Dock=DockStyle.Fill;b.Margin=new Padding(3,3,3,3);b.Padding=new Padding(5,0,5,0);b.TextAlign=ContentAlignment.MiddleCenter;b.FlatStyle=FlatStyle.Flat;b.FlatAppearance.BorderSize=1;b.FlatAppearance.BorderColor=primary?Accent:Border;b.BackColor=primary?Accent:Color.White;b.ForeColor=primary?Color.White:Dark;b.Cursor=Cursors.Hand;b.UseVisualStyleBackColor=false;}
  protected override void OnHandleCreated(EventArgs e){
   base.OnHandleCreated(e);if(!liveDetection)return;
   foreach(var guid in DeviceNotifications.Classes){var registration=DeviceNotifications.Register(Handle,guid);if(registration!=IntPtr.Zero)notifications.Add(registration);}
  }
  protected override void OnHandleDestroyed(EventArgs e){
   foreach(var registration in notifications)DeviceNotifications.Unregister(registration);notifications.Clear();base.OnHandleDestroyed(e);
  }
  protected override void WndProc(ref Message message){
   if(liveDetection&&message.Msg==0x219){
    int code=message.WParam.ToInt32();
    if(code==0x8000||code==0x8004||code==7){
     var path=DeviceNotifications.InterfacePath(message.LParam);
     bool relevant=path.IndexOf("vid_0483&pid_5750",StringComparison.OrdinalIgnoreCase)>=0||
      (Selected?.Usb==true&&string.Equals(path,Selected.Path,StringComparison.OrdinalIgnoreCase));
     if(relevant){OnTargetChange(code==0x8004);}
     pendingDeviceChange=true;deviceDebounce.Stop();deviceDebounce.Start();
    }
   }
   base.WndProc(ref message);
  }
  void OnTargetChange(bool removed){
   InvalidateProbe();if(removed&&sending!=null){sending.Cancel();Record("USB desconectado: cancelación local solicitada, no se reanudará el envío.");}
  }
  void InvalidateProbe(){connectionEpoch++;probedKey="";probeError="";nextProbe=DateTime.MinValue;confirmed.Checked=false;ConnectionStatus();Buttons();}
  void ConnectionStatus(){
   var e=Selected;
   if(scanFailed){connection.Text="Error de detección\n"+scanError;connection.ForeColor=Color.OrangeRed;return;}
   if(e==null){connection.Text=targetSeen?"USB STM32 detectado · sin interfaz USBPRINT\nRevise controlador nativo / conexión.":"Plotter no seleccionado / no detectado\nConecte el USB · detección automática.";connection.ForeColor=Color.Gold;return;}
   bool opened=probedKey==e.Key;
   connection.Text=(e.Usb?"USB STM32 · EH721 detectado":"Puerto COM · identidad no confirmada")+"\n"+(opened?"Conectado · acceso comprobado":automaticProbe?"Comprobando acceso automáticamente…":probeError.Length>0?"Acceso fallido · revise conexión/controlador":e.Usb?"Esperando comprobación automática":"Pulse Comprobar acceso (manual)");
   connection.ForeColor=opened?Color.LightGreen:probeError.Length>0?Color.OrangeRed:Color.Gold;
  }
  void RefreshPorts(){
   var old=Selected?.Key;refreshing=true;
   try{
    var result=discover();targetSeen=result.TargetPresent;scanFailed=false;scanError="";
    var existing=ports.Items.Cast<PlotterEndpoint>().Select(x=>x.Key);
    if(!existing.SequenceEqual(result.Items.Select(x=>x.Key))){
     ports.Items.Clear();ports.Items.AddRange(result.Items.Cast<object>().ToArray());
     var chosen=result.Items.FirstOrDefault(x=>x.Key==old);
     if(chosen==null&&result.Items.Count(x=>x.Usb)==1)chosen=result.Items.Single(x=>x.Usb);
     if(chosen!=null)ports.SelectedItem=chosen;
    }
   }catch(Exception ex){scanFailed=true;scanError=ex.Message;ports.Items.Clear();}
   finally{refreshing=false;}
   if(old!=Selected?.Key||scanFailed){InvalidateProbe();if(old!=Selected?.Key)Record(Selected==null?"Dispositivo desconectado / sin selección.":"Detectado: "+Selected.Name);}
   ConnectionStatus();Buttons();
  }
  async Task DetectAndProbe(bool force=false){
   if(busy||ports.DroppedDown||IsDisposed)return;
   pendingDeviceChange=false;RefreshPorts();
   var e=Selected;
   if(!scanFailed&&e?.Usb==true&&probedKey!=e.Key&&(force||DateTime.UtcNow>=nextProbe))await Probe(true);
  }
  async Task Probe(bool automatic){
   if(busy||scanFailed)return;
   if(!automatic)RefreshPorts();
   var e=Selected;if(e==null||scanFailed||(automatic&&!e.Usb))return;
   int rate=int.Parse(baud.Text);Handshake hs=new[]{Handshake.None,Handshake.XOnXOff,Handshake.RequestToSend,Handshake.RequestToSendXOnXOff}[flow.SelectedIndex];
   InvalidateProbe();long epoch=connectionEpoch;busy=true;automaticProbe=automatic;ConnectionStatus();Buttons();
   if(!automatic)status.Text="Comprobando acceso al dispositivo, sin enviar comandos...";
   try{
    await Task.Run(()=>{if(!discover().Items.Any(x=>x.Key==e.Key))throw new IOException("El dispositivo se desconectó.");if(e.Usb)usbProbe(e);else Device.Probe(e.Path,rate,hs);});
    if(epoch==connectionEpoch){probedKey=e.Key;probeError="";Record("Acceso sin comandos ("+(automatic?"automático":"manual")+"): "+e.Name);if(!automatic)status.Text="Acceso abierto y cerrado. No confirma el protocolo.";}
   }catch(Exception ex){
    if(epoch==connectionEpoch){probeError=ex.Message;nextProbe=DateTime.UtcNow.AddSeconds(10);Record("Acceso fallido: "+ex.Message);}
    if(!automatic){status.Text="Acceso fallido: "+ex.Message;MessageBox.Show(ex.Message,"No se pudo abrir el dispositivo",MessageBoxButtons.OK,MessageBoxIcon.Warning);}
   }
   finally{automaticProbe=false;busy=false;RefreshPorts();if(liveDetection&&pendingDeviceChange){deviceDebounce.Stop();deviceDebounce.Start();}}
  }
  void UpdateConverter(){converterLabel.Text=File.Exists(Converter.FindConverter())?"Motor CDR local: archivos disponibles.\nlibcdr 0.1.11 · sin Inkscape.":"Motor CDR incluido. Pulse Verificar motor CDR para preparar los archivos.";}
  void ChooseConverter(){try{Converter.EnsureRuntime();System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo{FileName=System.IO.Path.Combine(Converter.RuntimeFolder,"drivers"),UseShellExecute=true});}catch(Exception ex){MessageBox.Show(ex.Message);}}
  async Task ImportFile(){
   using(var dlg=new OpenFileDialog{Filter="CorelDRAW y SVG|*.cdr;*.svg|CorelDRAW|*.cdr|SVG|*.svg",Title="Abrir diseño vectorial"}) {
    if(dlg.ShowDialog()!=DialogResult.OK)return;
    string path=dlg.FileName;

    busy=true;Buttons();status.Text="Interpretando contornos...";try {
     // WPF Geometry se ejecuta en un hilo STA independiente.
     Drawing parsed=await RunSta(()=>Converter.Import(path,converter));LoadDrawing(parsed,Path.GetFileName(path));
    }catch(Exception ex){MessageBox.Show(ex.Message,"No se pudo importar",MessageBoxButtons.OK,MessageBoxIcon.Warning);status.Text="Importación rechazada; no se enviaron datos.";}
    finally{busy=false;Buttons();}
   }
  }
  static Task<T> RunSta<T>(Func<T> f){var tcs=new TaskCompletionSource<T>();var thread=new Thread(()=>{try{tcs.SetResult(f());}catch(Exception ex){tcs.SetException(ex);}});thread.SetApartmentState(ApartmentState.STA);thread.IsBackground=true;thread.Start();return tcs.Task;}
  void LoadSample(){var d=new Drawing();d.Paths.Add(new List<P>{new P(0,0),new P(50,0),new P(50,50),new P(0,50),new P(0,0)});d.Paths.Add(new List<P>{new P(18,18),new P(32,18),new P(25,32),new P(18,18)});LoadDrawing(d,"Prueba de calibración · 50 mm");}
  void LoadDrawing(Drawing d,string name){
   drawing=d;fileLabel.Text=name;changing=true;mapping=true;
   groups=Operations.Groups(d);groupSelect.Items.Clear();groupSelect.Items.AddRange(groups.Cast<object>().ToArray());if(groups.Count>0)groupSelect.SelectedIndex=0;
   activeOperation.SelectedItem=Operation.Corte;toolConfirmed.Checked=false;mapping=false;SelectGroup();
   double w=d.Bounds.Width>0?d.Bounds.Width:d.Bounds.Height;width.Value=Math.Max(width.Minimum,Math.Min(width.Maximum,(decimal)w));changing=false;confirmed.Checked=false;UpdateJob();
  }
  void SelectGroup(){
   if(mapping)return;mapping=true;
   if(groupSelect.SelectedItem is OperationGroup g){
    assignment.SelectedItem=g.Assigned;assignment.Enabled=!busy&&!g.Locked;
    var suggested=Operations.ColorSuggestion(g.Color);groupStatus.Text=g.Locked?"Referencia protegida: no se envía.":$"{g.Indices.Count} contornos · {g.Assigned}"+(g.Assigned==Operation.SinClasificar&&suggested!=Operation.SinClasificar?$"\nSugerencia color: {suggested}":"");
   }else{assignment.SelectedIndex=-1;groupStatus.Text="Importe un diseño.";}
   mapping=false;
  }
  void InvalidateOperation(){mapping=true;toolConfirmed.Checked=false;mapping=false;confirmed.Checked=false;UpdateJob();}
  static Color OpColor(Operation op)=>op switch {Operation.Doblez=>Color.RoyalBlue,Operation.Perforacion=>Color.DarkGoldenrod,Operation.Marcado=>Color.DarkOrange,Operation.Referencia=>Color.Gray,Operation.SinClasificar=>Color.DarkGray,_=>Color.Firebrick};
  void ContextPreview(){
   canvas.Context.Clear();if(drawing==null)return;
   var b=drawing.Bounds;double baseWidth=b.Width>0?b.Width:Math.Max(b.Width,b.Height);if(baseWidth<=0)return;double scale=(double)width.Value/baseWidth,offset=(double)margin.Value;
   foreach(var g in groups){
    if(Operations.Includes(ActiveOp,g.Assigned)&&!g.Locked)continue;
    foreach(int i in g.Indices){var pp=drawing.Paths[i].Select(p=>new P(offset+(mirror.Checked?b.Right-p.X:p.X-b.Left)*scale,offset+(invert.Checked?b.Bottom-p.Y:p.Y-b.Top)*scale)).ToList();canvas.Context.Add((pp,OpColor(g.Assigned)));}
   }
  }
  void UpdateJob(){
   job=null;canvas.MaterialW=(double)materialW.Value;canvas.MaterialH=(double)materialH.Value;
   if(drawing!=null)try{var selected=Operations.Select(drawing,groups,ActiveOp);job=Job.Build(selected,(double)width.Value,(double)materialW.Value,(double)materialH.Value,(double)margin.Value,(double)unitX.Value,(double)unitY.Value,mirror.Checked,invert.Checked,protocol.SelectedIndex,true,(double)tolerance.Value,deduplicate.Checked);
    metrics.Text=string.Format("Tamaño: {0:0.00} × {1:0.00} mm   |   {2} contornos   |   {3:0.0} mm de corte   |   {4} bytes",job.Width,job.Height,job.Paths.Count,job.Length,job.Bytes);status.Text=$"Nodos {job.OriginalNodes} → {job.Nodes}; duplicados {job.RemovedPaths}. "+(job.Compact?$"HP-GL {job.OriginalBytes} → {job.Bytes} B.":"Vista previa lista.");
   }catch(Exception ex){metrics.Text="Trabajo inválido: "+ex.Message;status.Text="Envío bloqueado.";}
   int active=groups.Where(g=>!g.Locked&&Operations.Includes(ActiveOp,g.Assigned)).Sum(g=>g.Indices.Count),total=groups.Sum(g=>g.Indices.Count),unknown=groups.Where(g=>g.Assigned==Operation.SinClasificar).Sum(g=>g.Indices.Count);
   operationStatus.Text=$"{ActiveOp}: {active} activos / {total} total.\nSin clasificar: {unknown}. Excluidos: {total-active}.\nVerde: envío. Punteado: excluido.";
   ContextPreview();
   geoReport.Text=job==null?"Sin trabajo válido.":$"Nodos: {job.OriginalNodes} → {job.Nodes}\nDuplicados: {job.RemovedPaths}\nDesviación máx.: {job.MaxDeviation:0.0000} mm\nContornos protegidos: {job.RetainedPaths}";
   canvas.Current=job;canvas.Invalidate();Buttons();
  }
  UsbProfile CurrentProfile()=>new UsbProfile{MaxBytes=(int)(maxUsb.SelectedItem??16384),BlockBytes=(int)(blockUsb.SelectedItem??512),DelayMs=(int)delayUsb.Value,Tolerance=(double)tolerance.Value,Deduplicate=deduplicate.Checked};
  string SendBlockReason(){
   var e=Selected;
   if(busy)return "Operación en curso.";
   if(job==null)return drawing==null?"Abra un diseño para cortar.":"Revise operación activa, capas y material.";
   if(scanFailed)return "Error de detección USB/COM.";
   if(e==null)return "Conecte el plotter.";
   if(probedKey!=e.Key)return "Acceso al plotter no comprobado.";
   if(protocol.SelectedIndex==2&&!e.Usb)return "DMPL solo está habilitado para USB.";
   if(e.Usb&&job.Bytes>Job.PilotMaxBytes){
    if(protocol.SelectedIndex==2||!extendedUsb.Checked)return $"Límite USB: {job.Bytes} / {Job.PilotMaxBytes} bytes. Consulte USB.";
    var profile=CurrentProfile();if(job.Bytes>profile.MaxBytes)return $"Límite USB: {job.Bytes} / {profile.MaxBytes} bytes.";
   }
   if(!e.Usb&&job.Bytes>Job.PilotMaxBytes&&!large.Checked)return $"Límite COM: {job.Bytes} / {Job.PilotMaxBytes} bytes.";
   if(ActiveOp!=Operation.Corte&&!toolConfirmed.Checked)return "Confirme herramienta de la operación.";
   if(!confirmed.Checked)return "Confirme origen, escala y dispositivo.";
   return "";
  }
  void Buttons(){
   var endpoint=Selected;import.Enabled=sample.Enabled=convert.Enabled=verifyCdr.Enabled=refresh.Enabled=!busy;export.Enabled=proof.Enabled=!busy&&job!=null;probe.Enabled=!busy&&!scanFailed&&endpoint!=null;
   string reason=SendBlockReason();send.Enabled=reason.Length==0;
   sendReason.Text=send.Enabled?"Listo para enviar — requiere confirmación.":reason;
   sendReason.ForeColor=send.Enabled?Accent:Color.DarkGoldenrod;
   cancel.Enabled=sending!=null&&!sending.IsCancellationRequested;
   foreach(Control c in new Control[]{width,materialW,materialH,margin,unitX,unitY,mirror,invert,ports,baud,flow,protocol,confirmed,large})c.Enabled=!busy;
   foreach(Control c in new Control[]{extendedUsb,maxUsb,blockUsb,delayUsb,tolerance,deduplicate,saveProfile})c.Enabled=!busy;
   groupSelect.Enabled=activeOperation.Enabled=!busy&&drawing!=null;assignment.Enabled=!busy&&groupSelect.SelectedItem is OperationGroup g&&!g.Locked;toolConfirmed.Enabled=!busy&&drawing!=null&&ActiveOp!=Operation.Corte;
   baud.Enabled=flow.Enabled=!busy&&endpoint!=null&&!endpoint.Usb;large.Enabled=!busy&&endpoint!=null&&!endpoint.Usb;confirmed.Enabled=!busy&&endpoint!=null&&probedKey==endpoint.Key;
  }
  void Export(){if(job==null)return;using(var dlg=new SaveFileDialog{Filter="Comandos de plotter / PLT|*.plt",FileName=ActiveOp.ToString()+".plt"})if(dlg.ShowDialog()==DialogResult.OK)try{File.WriteAllText(dlg.FileName,job.Commands,System.Text.Encoding.ASCII);status.Text="PLT exportado; no enviado al plotter.";}catch(Exception ex){MessageBox.Show(ex.Message);}}
  void PrintProof(){
   if(job==null)return;
   using(var doc=new PrintDocument())using(var dlg=new PrintDialog{Document=doc,UseEXDialog=true}){
    doc.DocumentName="CutStudio - prueba visual (no es corte)";
    doc.PrintPage+=(s,e)=>{var r=e.MarginBounds;float size=(float)Math.Min((r.Width-20)/Math.Max(1,job.Width+2*(double)margin.Value),(r.Height-20)/Math.Max(1,job.Height+2*(double)margin.Value));using(var pen=new Pen(Color.Black,1.2f))foreach(var p in job.Paths){var points=p.Select(q=>new PointF(r.X+10+(float)q.X*size,r.Y+10+(float)q.Y*size)).ToArray();if(points.Length>1)e.Graphics.DrawLines(pen,points);}e.HasMorePages=false;};
    try{if(dlg.ShowDialog()==DialogResult.OK){doc.Print();status.Text="Prueba visual enviada a impresora Windows (escala ajustada a página).";}}catch(Exception ex){MessageBox.Show(ex.Message);}
   }
  }
  async Task Send(){
   RefreshPorts();var endpoint=Selected;if(SendBlockReason().Length!=0)return;
   long authorizationEpoch=connectionEpoch;Job authorizedJob=job;UsbProfile activeProfile=CurrentProfile();bool extended=endpoint.Usb&&job.Bytes>Job.PilotMaxBytes&&extendedUsb.Checked;
   if(extended&&MessageBox.Show("USB extendido experimental. Windows confirma escritura, no disponibilidad del búfer ni corte terminado. Use portabolígrafo o cuchilla retirada en la primera prueba. Si hay movimientos incorrectos, detenga físicamente el equipo. No se reintenta automáticamente. ¿Autoriza la prueba por bloques?","Prueba USB extendida",MessageBoxButtons.YesNo,MessageBoxIcon.Warning,MessageBoxDefaultButton.Button2)!=DialogResult.Yes)return;
   if(SendBlockReason().Length!=0||authorizationEpoch!=connectionEpoch||job!=authorizedJob)return;
   var answer=MessageBox.Show("Se moverá físicamente el plotter.\n\nCompruebe que usa portabolígrafo o que la cuchilla está retirada durante la calibración; material sujeto, origen configurado, velocidad y presión desde el panel, sin personas ni objetos en la trayectoria.\n\nCancelar el envío NO garantiza detener la máquina. Tenga disponible el control físico.\n\nOperación: "+ActiveOp+". El software no cambia presión ni herramienta.\nOptimización geométrica: "+(tolerance.Value>0||deduplicate.Checked?"activa; revise el contorno.":"desactivada.")+".\nProtocolo: "+protocol.Text+(job.Compact?" (compacto: múltiples coordenadas por comando; primera prueba con portabolígrafo).":"")+". La inicialización puede cambiar el origen o los ajustes del equipo.\n\n¿Enviar este trabajo de "+job.Bytes+" bytes a "+ports.Text+"?","Confirmar movimiento",MessageBoxButtons.YesNo,MessageBoxIcon.Warning,MessageBoxDefaultButton.Button2);
   if(answer!=DialogResult.Yes)return;
   RefreshPorts();if(SendBlockReason().Length!=0||authorizationEpoch!=connectionEpoch||Selected?.Key!=endpoint.Key||job!=authorizedJob){status.Text="Conexión o trabajo cambiado. Revise y confirme de nuevo.";return;}
   Job current=job;string port=endpoint.Path;int rate=int.Parse(baud.Text);Handshake handshake=new[]{Handshake.None,Handshake.XOnXOff,Handshake.RequestToSend,Handshake.RequestToSendXOnXOff}[flow.SelectedIndex];sending=new CancellationTokenSource();var token=sending.Token;
   var report=new Progress<int>(v=>progress.Value=Math.Min(100,Math.Max(0,v)));busy=true;progress.Value=0;Buttons();status.Text="Transmitiendo por "+endpoint.Name+"...";lastResult.Text="Último envío: en curso.";lastResult.ForeColor=Muted;Record("Envío "+protocol.Text+" / "+endpoint.Name+" / "+current.Bytes+" bytes");Record("Comandos (máx. 2048 caracteres): "+current.Commands.Substring(0,Math.Min(2048,current.Commands.Length)).Replace("\r","\\r").Replace("\n","\\n"));
   try{await Task.Run(()=>{if(!PlotterDiscovery.Scan().Items.Any(x=>x.Key==endpoint.Key))throw new IOException("El dispositivo se desconectó.");Action<int> update=v=>((IProgress<int>)report).Report(v);if(endpoint.Usb)UsbPlotter.Send(endpoint,current,token,update,activeProfile,extended);else Device.Send(port,rate,handshake,current,token,update);});status.Text="Windows finalizó la escritura; verifique el movimiento físico.";lastResult.Text="Último envío: "+current.Bytes+" bytes aceptados por Windows. Corte NO confirmado.";lastResult.ForeColor=Color.DarkGoldenrod;Record(lastResult.Text);}
   catch(OperationCanceledException){probedKey="";ConnectionStatus();status.Text="Envío cancelado localmente; inspeccione la máquina y su buffer.";lastResult.Text="Último envío: cancelación local; movimiento desconocido.";Record(lastResult.Text);}
   catch(Exception ex){status.Text="Transmisión fallida; pueden quedar comandos en el dispositivo.";lastResult.Text="Último envío: error — "+ex.Message;lastResult.ForeColor=Color.Firebrick;Record(lastResult.Text);probedKey="";ConnectionStatus();MessageBox.Show(ex.Message,"Error de comunicación",MessageBoxButtons.OK,MessageBoxIcon.Warning);}
   finally{sending.Dispose();sending=null;busy=false;confirmed.Checked=false;RefreshPorts();if(liveDetection&&pendingDeviceChange){deviceDebounce.Stop();deviceDebounce.Start();}}
  }
 }
}
