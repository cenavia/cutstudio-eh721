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
  [STAThread] static void Main(string[] args){if(args.Contains("--ci-self-test")){try{Installer.SelfTest();PlotterDiscovery.Scan();Environment.ExitCode=0;}catch(Exception ex){Console.Error.WriteLine(ex);Environment.ExitCode=1;}return;}Application.EnableVisualStyles();Application.SetCompatibleTextRenderingDefault(false);try{if(Installer.Handle(args))return;Application.Run(new MainForm());}catch(Exception e){MessageBox.Show(e.Message,"CutStudio",MessageBoxButtons.OK,MessageBoxIcon.Error);}}
 }
 sealed class Canvas:Panel {
  public Job Current; public double MaterialW=630,MaterialH=500;
  public Canvas(){DoubleBuffered=true;BackColor=Color.FromArgb(232,237,241);Dock=DockStyle.Fill;AccessibleName="Vista previa del corte";}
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
   if(Current!=null){using(var pen=new Pen(Color.FromArgb(5,116,93),1.8f)){
    g.SetClip(area);foreach(var p in Current.Paths){var result=p.Select(q=>new PointF(x+(float)q.X*scale,y+(float)q.Y*scale)).ToArray();if(result.Length>1)g.DrawLines(pen,result);}g.ResetClip();
   }}
   using(var brush=new SolidBrush(Color.FromArgb(64,83,100))){
    g.DrawString(MaterialW.ToString("0.#")+" mm",Font,brush,x+4,y-22);
    g.DrawString(MaterialH.ToString("0.#")+" mm",Font,brush,x+4,y+h+4);
    if(Current==null)g.DrawString("Importe un CDR o SVG para comenzar",Font,brush,x+12,y+12);
   }
  }
 }
 sealed class MainForm:Form {
  readonly Color Dark=Color.FromArgb(23,35,48), Accent=Color.FromArgb(6,119,98), Muted=Color.FromArgb(86,103,118);
  readonly Canvas canvas=new Canvas();
  readonly Label title=new Label(),status=new Label(),metrics=new Label(),fileLabel=new Label(),converterLabel=new Label();
  readonly NumericUpDown width=Number(50,0.1m,10000,2),materialW=Number(630,10,630,1),materialH=Number(500,10,10000,1),margin=Number(10,0,100,1),unitX=Number(40,1,200,3),unitY=Number(40,1,200,3);
  readonly CheckBox mirror=new CheckBox{Text="Espejo X",AutoSize=true},invert=new CheckBox{Text="Invertir eje Y",AutoSize=true,Checked=true},confirmed=new CheckBox{Text="Confirmé puerto, origen y escala",AutoSize=true},large=new CheckBox{Text="Permitir envío > 2 KB (avanzado)",AutoSize=true};
  readonly ComboBox ports=new ComboBox(),baud=new ComboBox(),flow=new ComboBox(),protocol=new ComboBox();
  readonly Button send=new Button(),cancel=new Button(),import=new Button(),sample=new Button(),export=new Button(),proof=new Button(),convert=new Button(),refresh=new Button();
  readonly Label connection=new Label(); readonly Button probe=new Button(); readonly System.Windows.Forms.Timer detectionTimer=new System.Windows.Forms.Timer(); string probedKey=""; bool refreshing, targetSeen, scanFailed; string scanError="";
  PlotterEndpoint Selected=>ports.SelectedItem as PlotterEndpoint;
  readonly ProgressBar progress=new ProgressBar(); readonly Label lastResult=new Label(); readonly TextBox log=new TextBox(); readonly Button copyLog=new Button(),verifyCdr=new Button(); FlowLayoutPanel sidebar;
  Drawing drawing;Job job;string converter=Converter.FindConverter(); CancellationTokenSource sending;bool busy,changing;
  public MainForm(){
   Text="CutStudio | EH721 - v0.4 piloto";StartPosition=FormStartPosition.CenterScreen;Size=new Size(1100,680);MinimumSize=new Size(760,510);WindowState=FormWindowState.Maximized;Font=new Font("Segoe UI",10);BackColor=Color.White;
   var top=new Panel{Dock=DockStyle.Fill,Height=70,BackColor=Dark,Padding=new Padding(20,11,20,8)};
   title.Text="CutStudio   /   EH721";title.ForeColor=Color.White;title.Font=new Font("Segoe UI",19,FontStyle.Bold);title.AutoSize=true;title.Location=new Point(20,8);top.Controls.Add(title);
   var subtitle=new Label{Text="Preparación vectorial y corte · USB piloto",ForeColor=Color.FromArgb(173,193,205),AutoSize=true,Location=new Point(23,48)};top.Controls.Add(subtitle);
   connection.Dock=DockStyle.Right;connection.Width=410;connection.Padding=new Padding(5,4,4,0);connection.Font=new Font("Segoe UI",10,FontStyle.Bold);connection.ForeColor=Color.White;connection.Text="Buscando plotter...";top.Controls.Add(connection);
   var toolbar=new FlowLayoutPanel{Dock=DockStyle.Fill,Height=52,Padding=new Padding(14,10,8,5),BackColor=Color.White,WrapContents=false};
   ButtonStyle(import,"Abrir CDR / SVG",true);ButtonStyle(sample,"Diseño de prueba",false);ButtonStyle(export,"Exportar PLT",false);ButtonStyle(proof,"Imprimir vista (papel)",false);
   toolbar.Controls.AddRange(new Control[]{import,sample,export,proof});
   var body=new TableLayoutPanel{Dock=DockStyle.Fill,ColumnCount=2,RowCount=1};body.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,100));body.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute,380));
   var left=new TableLayoutPanel{Dock=DockStyle.Fill,RowCount=3,ColumnCount=1,Padding=new Padding(14,0,8,12)};left.RowStyles.Add(new RowStyle(SizeType.Absolute,42));left.RowStyles.Add(new RowStyle(SizeType.Percent,100));left.RowStyles.Add(new RowStyle(SizeType.Absolute,55));
   fileLabel.Text="Sin diseño";fileLabel.Dock=DockStyle.Fill;fileLabel.AutoEllipsis=true;fileLabel.Font=new Font("Segoe UI",12,FontStyle.Bold);fileLabel.TextAlign=ContentAlignment.MiddleLeft;
   metrics.Text="Contornos: —";metrics.Dock=DockStyle.Fill;metrics.ForeColor=Muted;metrics.TextAlign=ContentAlignment.MiddleLeft;
   left.Controls.Add(fileLabel,0,0);left.Controls.Add(canvas,0,1);left.Controls.Add(metrics,0,2);
   var tabs=new TabControl{Dock=DockStyle.Fill,Padding=new Point(7,4)};
   sidebar=AddTab(tabs,"Conexión");
   Combo(ports);Field("Dispositivo detectado",ports);ButtonStyle(refresh,"Buscar dispositivos",false);sidebar.Controls.Add(refresh);ButtonStyle(probe,"Comprobar acceso (sin corte)",false);probe.Width=295;sidebar.Controls.Add(probe);
   Combo(baud);baud.Items.AddRange(new object[]{"2400","4800","9600","19200","38400","57600","115200"});baud.SelectedItem="9600";Field("Baudios (8N1)",baud);
   Combo(flow);flow.Items.AddRange(new object[]{"Sin control","XON/XOFF","RTS/CTS","RTS/CTS + XON/XOFF"});flow.SelectedIndex=0;Field("Control de flujo",flow);
   Combo(protocol);protocol.Items.AddRange(new object[]{"HP-GL básico","HP-GL inicializado (IN/SP1)","DMPL experimental (USB)"});protocol.SelectedIndex=1;Field("Protocolo de corte",protocol);
   sidebar=AddTab(tabs,"Material");
   Field("Ancho del diseño (mm)",width);Field("Ancho útil (mm)",materialW);Field("Longitud útil (mm)",materialH);Field("Margen / origen (mm)",margin);sidebar.Controls.Add(mirror);sidebar.Controls.Add(invert);
   Field("Unidades por mm · X",unitX);Field("Unidades por mm · Y",unitY);
   sidebar.Controls.Add(large);
   sidebar=AddTab(tabs,"CDR");
   Section("Conversión CDR");
   converterLabel.AutoSize=false;converterLabel.Size=new Size(310,55);converterLabel.ForeColor=Muted;sidebar.Controls.Add(converterLabel);
   var help=new Label{AutoSize=false,Size=new Size(310,105),Text="Formatos: CDR y SVG vectorial.\nUse Abrir CDR / SVG en la barra superior.\nCompruebe los contornos y las medidas antes de cortar. No requiere Inkscape.",ForeColor=Muted};sidebar.Controls.Add(help);
   ButtonStyle(verifyCdr,"Verificar motor CDR",false);sidebar.Controls.Add(verifyCdr);ButtonStyle(convert,"Controladores y diagnóstico",false);sidebar.Controls.Add(convert);
   var logPage=new TabPage("Registro");tabs.TabPages.Add(logPage);
   var logLayout=new TableLayoutPanel{Dock=DockStyle.Fill,RowCount=2,ColumnCount=1,Padding=new Padding(6)};
   logLayout.RowStyles.Add(new RowStyle(SizeType.Absolute,43));logLayout.RowStyles.Add(new RowStyle(SizeType.Percent,100));ButtonStyle(copyLog,"Copiar registro",false);copyLog.Click+=(s,e)=>{if(log.TextLength>0)try{Clipboard.SetText(log.Text);}catch(Exception ex){MessageBox.Show(ex.Message);}};
   log.Multiline=true;log.ReadOnly=true;log.ScrollBars=ScrollBars.Both;log.WordWrap=false;log.Dock=DockStyle.Fill;log.Font=new Font("Consolas",9);logLayout.Controls.Add(copyLog,0,0);logLayout.Controls.Add(log,0,1);logPage.Controls.Add(logLayout);
   body.Controls.Add(left,0,0);body.Controls.Add(tabs,1,0);
   var footer=new TableLayoutPanel{Dock=DockStyle.Fill,ColumnCount=1,RowCount=3,Padding=new Padding(14,3,14,3),BackColor=Color.FromArgb(242,246,248)};
   footer.RowStyles.Add(new RowStyle(SizeType.Absolute,40));footer.RowStyles.Add(new RowStyle(SizeType.Absolute,23));footer.RowStyles.Add(new RowStyle(SizeType.Percent,100));
   var actions=new FlowLayoutPanel{Dock=DockStyle.Fill,WrapContents=false};confirmed.Text="Confirmé origen, escala y dispositivo";confirmed.Margin=new Padding(2,10,10,0);ButtonStyle(send,"Enviar al plotter",true);ButtonStyle(cancel,"Cancelar envío",false);actions.Controls.AddRange(new Control[]{confirmed,send,cancel});
   progress.Width=100;progress.Height=16;progress.Margin=new Padding(10,12,0,0);actions.Controls.Add(progress);footer.Controls.Add(actions,0,0);
   lastResult.Dock=DockStyle.Fill;lastResult.ForeColor=Muted;lastResult.AutoEllipsis=true;lastResult.Text="Último envío: ninguno.";footer.Controls.Add(lastResult,0,1);
   status.Dock=DockStyle.Fill;status.Padding=new Padding(5,1,5,0);status.ForeColor=Dark;status.AutoEllipsis=true;status.Text="Simulación — ningún comando enviado.";footer.Controls.Add(status,0,2);
   var layout=new TableLayoutPanel{Dock=DockStyle.Fill,RowCount=4,ColumnCount=1};layout.RowStyles.Add(new RowStyle(SizeType.Absolute,70));layout.RowStyles.Add(new RowStyle(SizeType.Absolute,52));layout.RowStyles.Add(new RowStyle(SizeType.Percent,100));layout.RowStyles.Add(new RowStyle(SizeType.Absolute,101));layout.Controls.Add(top,0,0);layout.Controls.Add(toolbar,0,1);layout.Controls.Add(body,0,2);layout.Controls.Add(footer,0,3);Controls.Add(layout);
   import.Click+=async (s,e)=>await ImportFile();
   sample.Click+=(s,e)=>LoadSample();
   export.Click+=(s,e)=>Export();
   proof.Click+=(s,e)=>PrintProof();
   convert.Click+=(s,e)=>ChooseConverter();verifyCdr.Click+=async(s,e)=>{busy=true;Buttons();try{await Task.Run(()=>Converter.EnsureRuntime());UpdateConverter();status.Text="Archivos del motor CDR verificados. La conversión depende del diseño.";Record(status.Text);}catch(Exception ex){converterLabel.Text="Motor CDR: error al preparar archivos.";status.Text=ex.Message;Record(status.Text);}finally{busy=false;Buttons();}};
   refresh.Click+=(s,e)=>RefreshPorts(); probe.Click+=async(s,e)=>await Probe();
   send.Click+=async(s,e)=>await Send();
   cancel.Click+=(s,e)=>{if(sending!=null){sending.Cancel();status.Text="Cancelando envío local; el buffer del plotter puede seguir ejecutándose.";cancel.Enabled=false;}};
   foreach(var n in new[]{width,materialW,materialH,margin,unitX,unitY})n.ValueChanged+=(s,e)=>{if(!changing){confirmed.Checked=false;UpdateJob();}};
   mirror.CheckedChanged+=(s,e)=>{confirmed.Checked=false;UpdateJob();};invert.CheckedChanged+=(s,e)=>{confirmed.Checked=false;UpdateJob();};
   ports.SelectedIndexChanged+=(s,e)=>{if(!refreshing)InvalidateProbe();};baud.SelectedIndexChanged+=(s,e)=>InvalidateProbe();flow.SelectedIndexChanged+=(s,e)=>InvalidateProbe();
   confirmed.CheckedChanged+=(s,e)=>Buttons();large.CheckedChanged+=(s,e)=>Buttons();protocol.SelectedIndexChanged+=(s,e)=>{if(protocol.SelectedIndex==2){unitX.Value=39.370m;unitY.Value=39.370m;}else{unitX.Value=40;unitY.Value=40;}confirmed.Checked=false;UpdateJob();};
   FormClosing+=(s,e)=>{if(busy){e.Cancel=true;MessageBox.Show("Espere a que termine la importación o cancele el envío local. La máquina puede conservar datos en su buffer.");}};
   RefreshPorts();UpdateConverter();Buttons();detectionTimer.Interval=3500;detectionTimer.Tick+=(s,e)=>{if(!busy&&!ports.DroppedDown)RefreshPorts();};detectionTimer.Start();FormClosed+=(s,e)=>detectionTimer.Dispose();
  }
  FlowLayoutPanel AddTab(TabControl tabs,string name){var page=new TabPage(name);var panel=new FlowLayoutPanel{Dock=DockStyle.Fill,AutoScroll=true,FlowDirection=FlowDirection.TopDown,WrapContents=false,Padding=new Padding(8),BackColor=Color.FromArgb(247,249,251)};page.Controls.Add(panel);tabs.TabPages.Add(page);return panel;}
  void Record(string message){log.AppendText(DateTime.Now.ToString("HH:mm:ss")+"  "+message+Environment.NewLine);if(log.TextLength>100000)log.Text=log.Text.Substring(log.TextLength-75000);log.SelectionStart=log.TextLength;log.ScrollToCaret();}
  static NumericUpDown Number(decimal v,decimal min,decimal max,int precision){return new NumericUpDown{Minimum=min,Maximum=max,DecimalPlaces=precision,Value=v,Width=294,Increment=precision==3?0.1m:1m,ThousandsSeparator=false};}
  void Combo(ComboBox box){box.DropDownStyle=ComboBoxStyle.DropDownList;box.Width=294;}
  void Section(string caption){var label=new Label{Text=caption,AutoSize=false,Size=new Size(296,35),Font=new Font("Segoe UI",12,FontStyle.Bold),TextAlign=ContentAlignment.BottomLeft,ForeColor=Dark};sidebar.Controls.Add(label);}
  void Field(string caption,Control ctr){var l=new Label{Text=caption,AutoSize=true,ForeColor=Muted,Margin=new Padding(3,7,0,0)};sidebar.Controls.Add(l);sidebar.Controls.Add(ctr);}
  void ButtonStyle(Button b,string t,bool primary){b.Text=t;b.AutoSize=true;b.MinimumSize=new Size(120,35);b.Padding=new Padding(8,3,8,3);b.FlatStyle=FlatStyle.Flat;b.FlatAppearance.BorderColor=Color.FromArgb(186,197,205);b.BackColor=primary?Accent:Color.White;b.ForeColor=primary?Color.White:Dark;b.Cursor=Cursors.Hand;}
  void InvalidateProbe(){probedKey="";confirmed.Checked=false;ConnectionStatus();Buttons();}
  void ConnectionStatus(){
   var e=Selected;
   if(scanFailed){connection.Text="Error de detección\n"+scanError;connection.ForeColor=Color.OrangeRed;return;}
   if(e==null){connection.Text=targetSeen?"USB STM32 detectado · sin interfaz USBPRINT\nRevise controlador nativo / conexión.":"Plotter no seleccionado / no detectado\nConecte USB y pulse Buscar dispositivos.";connection.ForeColor=Color.Gold;return;}
   bool opened=probedKey==e.Key;
   connection.Text=(e.Usb?"USB STM32 detectado":"Puerto COM detectado (identidad del plotter no confirmada)")+"\n"+(opened?"Acceso comprobado · corte aún no validado":"Pulse Comprobar acceso antes de enviar");
   connection.ForeColor=opened?Color.LightGreen:Color.Gold;
  }
  void RefreshPorts(){
   var old=Selected?.Key;refreshing=true;
   try{
    var result=PlotterDiscovery.Scan();targetSeen=result.TargetPresent;scanFailed=false;scanError="";
    var existing=ports.Items.Cast<PlotterEndpoint>().Select(x=>x.Key);
    if(!existing.SequenceEqual(result.Items.Select(x=>x.Key))){
     ports.Items.Clear();ports.Items.AddRange(result.Items.Cast<object>().ToArray());
     var chosen=result.Items.FirstOrDefault(x=>x.Key==old);
     if(chosen==null&&result.Items.Count(x=>x.Usb)==1)chosen=result.Items.Single(x=>x.Usb);
     if(chosen!=null)ports.SelectedItem=chosen;
    }
   }catch(Exception ex){scanFailed=true;scanError=ex.Message;ports.Items.Clear();}
   finally{refreshing=false;}
   if(old!=Selected?.Key||scanFailed){probedKey="";confirmed.Checked=false;}
   ConnectionStatus();Buttons();
  }
  async Task Probe(){
   RefreshPorts();var e=Selected;if(e==null||busy||scanFailed)return;
   int rate=int.Parse(baud.Text);Handshake hs=new[]{Handshake.None,Handshake.XOnXOff,Handshake.RequestToSend,Handshake.RequestToSendXOnXOff}[flow.SelectedIndex];
   InvalidateProbe();busy=true;Buttons();status.Text="Comprobando acceso al dispositivo, sin enviar comandos...";
   try{await Task.Run(()=>{if(!PlotterDiscovery.Scan().Items.Any(x=>x.Key==e.Key))throw new IOException("El dispositivo se desconectó.");if(e.Usb)UsbPlotter.Probe(e);else Device.Probe(e.Path,rate,hs);});
    probedKey=e.Key;status.Text="Acceso abierto y cerrado. No confirma el protocolo.";Record("Acceso sin comandos: "+e.Name);
   }catch(Exception ex){status.Text="Acceso fallido: "+ex.Message;Record(status.Text);MessageBox.Show(ex.Message,"No se pudo abrir el dispositivo",MessageBoxButtons.OK,MessageBoxIcon.Warning);}
   finally{busy=false;RefreshPorts();}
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
  void LoadDrawing(Drawing d,string name){drawing=d;fileLabel.Text=name;changing=true;double w=d.Bounds.Width>0?d.Bounds.Width:d.Bounds.Height;width.Value=Math.Max(width.Minimum,Math.Min(width.Maximum,(decimal)w));changing=false;confirmed.Checked=false;UpdateJob();}
  void UpdateJob(){
   job=null;canvas.MaterialW=(double)materialW.Value;canvas.MaterialH=(double)materialH.Value;
   if(drawing!=null)try{job=Job.Build(drawing,(double)width.Value,(double)materialW.Value,(double)materialH.Value,(double)margin.Value,(double)unitX.Value,(double)unitY.Value,mirror.Checked,invert.Checked,protocol.SelectedIndex);
    metrics.Text=string.Format("Tamaño: {0:0.00} × {1:0.00} mm   |   {2} contornos   |   {3:0.0} mm de corte   |   {4} bytes",job.Width,job.Height,job.Paths.Count,job.Length,job.Bytes);status.Text="Vista previa lista. No se envió ningún comando.";
   }catch(Exception ex){metrics.Text="Trabajo inválido: "+ex.Message;status.Text="Envío bloqueado.";}
   canvas.Current=job;canvas.Invalidate();Buttons();
  }
  void Buttons(){
   var endpoint=Selected;import.Enabled=sample.Enabled=convert.Enabled=verifyCdr.Enabled=refresh.Enabled=!busy;export.Enabled=proof.Enabled=!busy&&job!=null;probe.Enabled=!busy&&!scanFailed&&endpoint!=null;
   send.Enabled=!busy&&!scanFailed&&job!=null&&endpoint!=null&&probedKey==endpoint.Key&&confirmed.Checked&&(protocol.SelectedIndex!=2||endpoint.Usb)&&(job.Bytes<=2048||(!endpoint.Usb&&large.Checked));
   cancel.Enabled=sending!=null&&!sending.IsCancellationRequested;
   foreach(Control c in new Control[]{width,materialW,materialH,margin,unitX,unitY,mirror,invert,ports,baud,flow,protocol,confirmed,large})c.Enabled=!busy;
   baud.Enabled=flow.Enabled=!busy&&endpoint!=null&&!endpoint.Usb;large.Enabled=!busy&&endpoint!=null&&!endpoint.Usb;confirmed.Enabled=!busy&&endpoint!=null&&probedKey==endpoint.Key;
  }
  void Export(){if(job==null)return;using(var dlg=new SaveFileDialog{Filter="Comandos de plotter / PLT|*.plt",FileName="corte.plt"})if(dlg.ShowDialog()==DialogResult.OK)try{File.WriteAllText(dlg.FileName,job.Commands,System.Text.Encoding.ASCII);status.Text="PLT exportado; no enviado al plotter.";}catch(Exception ex){MessageBox.Show(ex.Message);}}
  void PrintProof(){
   if(job==null)return;
   using(var doc=new PrintDocument())using(var dlg=new PrintDialog{Document=doc,UseEXDialog=true}){
    doc.DocumentName="CutStudio - prueba visual (no es corte)";
    doc.PrintPage+=(s,e)=>{var r=e.MarginBounds;float size=(float)Math.Min((r.Width-20)/Math.Max(1,job.Width+2*(double)margin.Value),(r.Height-20)/Math.Max(1,job.Height+2*(double)margin.Value));using(var pen=new Pen(Color.Black,1.2f))foreach(var p in job.Paths){var points=p.Select(q=>new PointF(r.X+10+(float)q.X*size,r.Y+10+(float)q.Y*size)).ToArray();if(points.Length>1)e.Graphics.DrawLines(pen,points);}e.HasMorePages=false;};
    try{if(dlg.ShowDialog()==DialogResult.OK){doc.Print();status.Text="Prueba visual enviada a impresora Windows (escala ajustada a página).";}}catch(Exception ex){MessageBox.Show(ex.Message);}
   }
  }
  async Task Send(){
   RefreshPorts();var endpoint=Selected;if(job==null||busy||scanFailed||!confirmed.Checked||endpoint==null||probedKey!=endpoint.Key||(protocol.SelectedIndex==2&&!endpoint.Usb)||(job.Bytes>2048&&(endpoint.Usb||!large.Checked)))return;
   var answer=MessageBox.Show("Se moverá físicamente el plotter.\n\nCompruebe que usa portabolígrafo o que la cuchilla está retirada durante la calibración; material sujeto, origen configurado, velocidad y presión desde el panel, sin personas ni objetos en la trayectoria.\n\nCancelar el envío NO garantiza detener la máquina. Tenga disponible el control físico.\n\nProtocolo: "+protocol.Text+". La inicialización puede cambiar el origen o los ajustes del equipo.\n\n¿Enviar este trabajo de "+job.Bytes+" bytes a "+ports.Text+"?","Confirmar movimiento",MessageBoxButtons.YesNo,MessageBoxIcon.Warning,MessageBoxDefaultButton.Button2);
   if(answer!=DialogResult.Yes)return;
   Job current=job;string port=endpoint.Path;int rate=int.Parse(baud.Text);Handshake handshake=new[]{Handshake.None,Handshake.XOnXOff,Handshake.RequestToSend,Handshake.RequestToSendXOnXOff}[flow.SelectedIndex];sending=new CancellationTokenSource();var token=sending.Token;
   var report=new Progress<int>(v=>progress.Value=Math.Min(100,Math.Max(0,v)));busy=true;progress.Value=0;Buttons();status.Text="Transmitiendo por "+endpoint.Name+"...";lastResult.Text="Último envío: en curso.";lastResult.ForeColor=Muted;Record("Envío "+protocol.Text+" / "+endpoint.Name+" / "+current.Bytes+" bytes");Record("Comandos (máx. 2048 caracteres): "+current.Commands.Substring(0,Math.Min(2048,current.Commands.Length)).Replace("\r","\\r").Replace("\n","\\n"));
   try{await Task.Run(()=>{if(!PlotterDiscovery.Scan().Items.Any(x=>x.Key==endpoint.Key))throw new IOException("El dispositivo se desconectó.");Action<int> update=v=>((IProgress<int>)report).Report(v);if(endpoint.Usb)UsbPlotter.Send(endpoint,current,token,update);else Device.Send(port,rate,handshake,current,token,update);});status.Text="Windows finalizó la escritura; verifique el movimiento físico.";lastResult.Text="Último envío: "+current.Bytes+" bytes aceptados por Windows. Corte NO confirmado.";lastResult.ForeColor=Color.DarkGoldenrod;Record(lastResult.Text);}
   catch(OperationCanceledException){probedKey="";ConnectionStatus();status.Text="Envío cancelado localmente; inspeccione la máquina y su buffer.";lastResult.Text="Último envío: cancelación local; movimiento desconocido.";Record(lastResult.Text);}
   catch(Exception ex){status.Text="Transmisión fallida; pueden quedar comandos en el dispositivo.";lastResult.Text="Último envío: error — "+ex.Message;lastResult.ForeColor=Color.Firebrick;Record(lastResult.Text);probedKey="";ConnectionStatus();MessageBox.Show(ex.Message,"Error de comunicación",MessageBoxButtons.OK,MessageBoxIcon.Warning);}
   finally{sending.Dispose();sending=null;busy=false;confirmed.Checked=false;Buttons();}
  }
 }
}
