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
  [STAThread] static void Main(string[] args){if(args.Contains("--ci-self-test")){try{Installer.SelfTest();PlotterDiscovery.Scan();Environment.ExitCode=0;}catch(Exception ex){Console.Error.WriteLine(ex);Environment.ExitCode=1;}return;}Application.SetHighDpiMode(HighDpiMode.PerMonitorV2);Application.EnableVisualStyles();Application.SetCompatibleTextRenderingDefault(false);if(args.Contains("--ci-layout-test")){try{using var form=new MainForm(false);form.VerifyLayout();Environment.ExitCode=0;}catch(Exception ex){Console.Error.WriteLine(ex);try{File.WriteAllText("layout-error.txt",ex.ToString());}catch{}Environment.ExitCode=1;}return;}try{if(Installer.Handle(args))return;Application.Run(new MainForm());}catch(Exception e){MessageBox.Show(e.Message,"CutStudio",MessageBoxButtons.OK,MessageBoxIcon.Error);}}
 }
 sealed class Canvas:Panel {
  public Job Current; public double MaterialW=630,MaterialH=500;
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
  readonly Color Dark=Color.FromArgb(19,45,55), Accent=Color.FromArgb(8,126,112), Muted=Color.FromArgb(71,91,102);
  readonly Canvas canvas=new Canvas();
  readonly Label title=new Label(),status=new Label(),metrics=new Label(),fileLabel=new Label(),converterLabel=new Label();
  readonly NumericUpDown width=Number(50,0.1m,10000,2),materialW=Number(630,10,630,1),materialH=Number(500,10,10000,1),margin=Number(10,0,100,1),unitX=Number(40,1,200,3),unitY=Number(40,1,200,3);
  readonly CheckBox mirror=new CheckBox{Text="Espejo X",AutoSize=true},invert=new CheckBox{Text="Invertir eje Y",AutoSize=true,Checked=true},confirmed=new CheckBox{Text="Confirmé puerto, origen y escala",AutoSize=true},large=new CheckBox{Text="Permitir envío > 2 KB (avanzado)",AutoSize=true};
  readonly ComboBox ports=new ComboBox(),baud=new ComboBox(),flow=new ComboBox(),protocol=new ComboBox();
  readonly Button send=new Button(),cancel=new Button(),import=new Button(),sample=new Button(),export=new Button(),proof=new Button(),convert=new Button(),refresh=new Button();
  readonly Label connection=new Label(); readonly Button probe=new Button(); readonly System.Windows.Forms.Timer detectionTimer=new System.Windows.Forms.Timer(); string probedKey=""; bool refreshing, targetSeen, scanFailed; string scanError="";
  PlotterEndpoint Selected=>ports.SelectedItem as PlotterEndpoint;
  readonly ProgressBar progress=new ProgressBar(); readonly Label lastResult=new Label(); readonly TextBox log=new TextBox(); readonly Button copyLog=new Button(),verifyCdr=new Button(); TableLayoutPanel sidebar;
  Drawing drawing;Job job;string converter=Converter.FindConverter(); CancellationTokenSource sending;bool busy,changing;
  readonly TabControl tabs=new TabControl();
  readonly Color Surface=Color.FromArgb(246,248,249), Border=Color.FromArgb(212,222,225);
  public MainForm(bool liveDetection=true){
   Text="CutStudio · EH721";StartPosition=FormStartPosition.CenterScreen;Size=new Size(1120,720);MinimumSize=new Size(800,540);WindowState=FormWindowState.Maximized;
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
   body.Controls.Add(left,0,0);body.Controls.Add(tabs,1,0);
   var footer=Grid(2,1,Color.White);footer.Padding=new Padding(14,8,14,8);footer.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,100));footer.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute,398));
   var feedback=Grid(1,2,Color.White);feedback.Margin=new Padding(0,0,10,0);feedback.RowStyles.Add(new RowStyle(SizeType.Percent,50));feedback.RowStyles.Add(new RowStyle(SizeType.Percent,50));
   lastResult.Dock=DockStyle.Fill;lastResult.ForeColor=Muted;lastResult.Font=new Font("Segoe UI",9,FontStyle.Bold);lastResult.AutoEllipsis=true;lastResult.Text="Último envío: ninguno.";lastResult.TextAlign=ContentAlignment.MiddleLeft;lastResult.Margin=Padding.Empty;feedback.Controls.Add(lastResult,0,0);
   status.Dock=DockStyle.Fill;status.ForeColor=Dark;status.Font=new Font("Segoe UI",9);status.AutoEllipsis=true;status.Text="Simulación — ningún comando enviado.";status.TextAlign=ContentAlignment.MiddleLeft;status.Margin=Padding.Empty;feedback.Controls.Add(status,0,1);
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
   refresh.Click+=(s,e)=>RefreshPorts(); probe.Click+=async(s,e)=>await Probe();
   send.Click+=async(s,e)=>await Send();
   cancel.Click+=(s,e)=>{if(sending!=null){sending.Cancel();status.Text="Cancelando envío local; el buffer del plotter puede seguir ejecutándose.";cancel.Enabled=false;}};
   foreach(var n in new[]{width,materialW,materialH,margin,unitX,unitY})n.ValueChanged+=(s,e)=>{if(!changing){confirmed.Checked=false;UpdateJob();}};
   mirror.CheckedChanged+=(s,e)=>{confirmed.Checked=false;UpdateJob();};invert.CheckedChanged+=(s,e)=>{confirmed.Checked=false;UpdateJob();};
   ports.SelectedIndexChanged+=(s,e)=>{if(!refreshing)InvalidateProbe();};baud.SelectedIndexChanged+=(s,e)=>InvalidateProbe();flow.SelectedIndexChanged+=(s,e)=>InvalidateProbe();
   confirmed.CheckedChanged+=(s,e)=>Buttons();large.CheckedChanged+=(s,e)=>Buttons();protocol.SelectedIndexChanged+=(s,e)=>{if(protocol.SelectedIndex==2){unitX.Value=39.370m;unitY.Value=39.370m;}else{unitX.Value=40;unitY.Value=40;}confirmed.Checked=false;UpdateJob();};
   FormClosing+=(s,e)=>{if(busy){e.Cancel=true;MessageBox.Show("Espere a que termine la importación o cancele el envío local. La máquina puede conservar datos en su buffer.");}};
   if(liveDetection)RefreshPorts();UpdateConverter();Buttons();detectionTimer.Interval=3500;detectionTimer.Tick+=(s,e)=>{if(!busy&&!ports.DroppedDown)RefreshPorts();};if(liveDetection)detectionTimer.Start();FormClosed+=(s,e)=>{detectionTimer.Dispose();logo.Image?.Dispose();};
  }
  public void VerifyLayout(){
   WindowState=FormWindowState.Normal;StartPosition=FormStartPosition.Manual;Location=new Point(10,10);ShowInTaskbar=false;
   Size=new Size(1024,640);Show();Application.DoEvents();LoadSample();Application.DoEvents();
   void Inside(Control c){var screen=c.RectangleToScreen(c.ClientRectangle);var area=RectangleToScreen(ClientRectangle);if(!c.Visible||screen.Width<=0||screen.Height<=0||!area.Contains(screen)){var details="";for(Control a=c;a!=null;a=a.Parent){details+=" | "+a.GetType().Name+" "+a.RectangleToScreen(a.ClientRectangle);if(a is TableLayoutPanel table)details+=" rows="+string.Join(",",table.GetRowHeights());}throw new InvalidOperationException("Control fuera de ventana: "+c.Text+" "+screen+" / "+area+details);}}
   foreach(var size in new[]{new Size(1024,640),new Size(1280,720)}){
    Size=size;PerformLayout();Application.DoEvents();Inside(send);Inside(cancel);Inside(confirmed);Inside(lastResult);Inside(status);Inside(connection);Inside(import);
    tabs.SelectedIndex=0;Application.DoEvents();Inside(ports);Inside(probe);Inside(protocol);
    tabs.SelectedIndex=1;Application.DoEvents();Inside(width);Inside(materialW);Inside(unitY);
    tabs.SelectedIndex=2;Application.DoEvents();Inside(verifyCdr);Inside(convert);
    tabs.SelectedIndex=3;Application.DoEvents();Inside(copyLog);Inside(log);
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
