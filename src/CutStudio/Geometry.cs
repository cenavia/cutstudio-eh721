using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Xml;
using System.Windows;
using System.Windows.Media;

namespace CutStudio {
 public sealed class Drawing {
  public readonly List<List<Point>> Paths=new List<List<Point>>();
  public readonly List<PathInfo> Metadata=new List<PathInfo>();
  public Rect? FixedBounds;
  public void Add(List<Point> points,PathInfo info){Paths.Add(points);Metadata.Add(info);}
  public PathInfo Info(int i)=>i<Metadata.Count?Metadata[i]:PathInfo.Trusted;
  public Rect Bounds {
   get { if(FixedBounds.HasValue)return FixedBounds.Value;if(Paths.Count==0) return Rect.Empty; var all=Paths.SelectMany(p=>p).ToArray(); return new Rect(new Point(all.Min(p=>p.X),all.Min(p=>p.Y)),new Point(all.Max(p=>p.X),all.Max(p=>p.Y))); }
  }
 }
 public static class SvgReader {
  static readonly CultureInfo Inv=CultureInfo.InvariantCulture;
  static readonly Regex Number=new Regex(@"[-+]?(?:\d*\.\d+|\d+\.?\d*)(?:[eE][-+]?\d+)?",RegexOptions.Compiled);
  static double Num(string s) { return double.Parse(s,NumberStyles.Float,Inv); }
  static double[] Numbers(string s) { return Number.Matches(s).Cast<Match>().Select(m=>Num(m.Value)).ToArray(); }
  static double Len(string text,double fallback=0) {
   if(string.IsNullOrWhiteSpace(text)) return fallback;
   var m=Regex.Match(text.Trim(),@"^([-+]?(?:\d*\.\d+|\d+\.?\d*)(?:[eE][-+]?\d+)?)(px|mm|cm|in|pt|pc)?$");
   if(!m.Success) throw new FormatException("Unidad SVG no admitida: "+text);
   double n=Num(m.Groups[1].Value); switch(m.Groups[2].Value) {
    case "mm":return n*96/25.4; case "cm":return n*96/2.54; case "in":return n*96; case "pt":return n*96/72;case "pc":return n*16; default:return n;
   }
  }
  static double A(XmlElement e,string k,double d=0) { return Len(e.GetAttribute(k),d); }
  static string F(double x) {return x.ToString("R",Inv);}
  static string P(double x,double y) {return F(x)+","+F(y);}
  static string Style(XmlElement e,string name) {
   foreach(string item in e.GetAttribute("style").Split(';')) { int i=item.IndexOf(':'); if(i>=0&&item.Substring(0,i).Trim()==name) return item.Substring(i+1).Trim(); }
   return e.GetAttribute(name);
  }
  public static Matrix Transform(string raw) {
   Matrix result=Matrix.Identity;
   if(string.IsNullOrWhiteSpace(raw)) return result;
   var re=new Regex(@"([A-Za-z]+)\s*\(([^)]*)\)"); int end=0;
   foreach(Match m in re.Matches(raw)) {
    if(raw.Substring(end,m.Index-end).Trim(' ', '\t','\r','\n',',').Length!=0) throw new FormatException("Transformación SVG inválida");
    end=m.Index+m.Length; var n=Numbers(m.Groups[2].Value); Matrix t=Matrix.Identity;
    switch(m.Groups[1].Value) {
     case "matrix": if(n.Length!=6) throw new FormatException("matrix"); t=new Matrix(n[0],n[1],n[2],n[3],n[4],n[5]); break;
     case "translate":if(n.Length<1||n.Length>2)throw new FormatException("translate");t.Translate(n[0],n.Length==2?n[1]:0);break;
     case "scale":if(n.Length<1||n.Length>2)throw new FormatException("scale");t.Scale(n[0],n.Length==2?n[1]:n[0]);break;
     case "rotate":if(n.Length==1)t.Rotate(n[0]);else if(n.Length==3)t.RotateAt(n[0],n[1],n[2]);else throw new FormatException("rotate");break;
     case "skewX":if(n.Length!=1)throw new FormatException("skewX");t.Skew(n[0],0);break;
     case "skewY":if(n.Length!=1)throw new FormatException("skewY");t.Skew(0,n[0]);break;
     default:throw new FormatException("Transformación no admitida: "+m.Groups[1].Value);
    }
    t.Append(result); result=t;
   }
   if(raw.Substring(end).Trim().Length!=0)throw new FormatException("Transformación SVG inválida");
   return result;
  }
  public static Drawing Read(string file) {
   var doc=new XmlDocument(); doc.XmlResolver=null;
   var settings=new XmlReaderSettings {DtdProcessing=DtdProcessing.Prohibit,XmlResolver=null,MaxCharactersInDocument=25*1024*1024};
   using(var reader=XmlReader.Create(file,settings))doc.Load(reader);
   var root=doc.DocumentElement;if(root==null||root.LocalName!="svg")throw new FormatException("No es SVG.");
   double[] v=Numbers(root.GetAttribute("viewBox"));
   Matrix page=Matrix.Identity;
   if(v.Length==4) {
    if(v[2]<=0||v[3]<=0)throw new FormatException("viewBox no válido.");
    double w=A(root,"width",v[2]),h=A(root,"height",v[3]); if(w<=0||h<=0)throw new FormatException("Tamaño inválido.");
    var ratio=root.GetAttribute("preserveAspectRatio").Trim(); if(ratio==""||ratio=="xMidYMid meet"||ratio=="xMidYMid") {
     double s=Math.Min(w/v[2],h/v[3]);page.Translate(-v[0],-v[1]);page.Scale(s,s);page.Translate((w-v[2]*s)/2,(h-v[3]*s)/2);
    } else if(ratio=="none") {page.Translate(-v[0],-v[1]);page.Scale(w/v[2],h/v[3]);}
    else throw new FormatException("preserveAspectRatio no admitido: "+ratio);
   } else if(v.Length!=0)throw new FormatException("viewBox no válido.");
   page.Scale(25.4/96,25.4/96);
   var d=new Drawing(); Visit(root,page,d,true,"black","none",0,"",false);
   if(d.Paths.Count==0)throw new FormatException("El documento no contiene contornos vectoriales visibles.");
   return d;
  }
  static void Visit(XmlElement e,Matrix parent,Drawing d,bool root,string fill,string stroke,int depth,string layer,bool dashed) {
   if(depth>80)throw new FormatException("SVG demasiado anidado.");
   string tag=e.LocalName, display=Style(e,"display"),visibility=Style(e,"visibility"),opacity=Style(e,"opacity");
   if(display=="none"||visibility=="hidden"||visibility=="collapse"||opacity=="0")return;
   if(tag=="defs"||tag=="metadata"||tag=="title"||tag=="desc"||tag=="namedview")return;
   if(Style(e,"clip-path").Trim(' ')!=""&&Style(e,"clip-path")!="none"||Style(e,"mask")!=""&&Style(e,"mask")!="none"||Style(e,"filter")!=""&&Style(e,"filter")!="none")throw new FormatException("El dibujo usa recortes, máscaras o filtros. Simplifique a contornos antes de cortar.");
   string f=Style(e,"fill"),s=Style(e,"stroke"); if(f!=""&&f!="inherit")fill=f;if(s!=""&&s!="inherit")stroke=s;
   string dash=Style(e,"stroke-dasharray");if(dash!="")dashed=!string.Equals(dash,"none",StringComparison.OrdinalIgnoreCase);
   if(tag=="g"){
    string label=e.GetAttribute("label","http://www.inkscape.org/namespaces/inkscape");if(label=="")label=e.GetAttribute("id");
    if(label!="")layer=layer==""?label:layer+"/"+label;
   }
   Matrix m=Transform(e.GetAttribute("transform"));m.Append(parent);
   if(tag=="g"||(tag=="svg"&&root)) {
    foreach(XmlNode child in e.ChildNodes)if(child is XmlElement)Visit((XmlElement)child,m,d,false,fill,stroke,depth+1,layer,dashed);return;
   }
   if(tag=="style")throw new FormatException("Estilos CSS externos o por clase no admitidos; guarde como SVG simple.");
   if(e.HasAttribute("class"))throw new FormatException("Clases CSS no admitidas; exporte como SVG simple.");
   if(Operations.Infer(layer,dashed)==Operation.Referencia&&(tag=="text"||tag=="tspan"||tag=="image"))return;
   if(tag=="text"||tag=="tspan"||tag=="image"||tag=="use"||tag=="svg"||tag=="foreignObject")throw new FormatException("Objeto no admitido: "+tag+". Convierta texto y clones a curvas; retire imágenes.");
   string path;
   switch(tag) {
    case "path":path=e.GetAttribute("d");break;
    case "line":path="M"+P(A(e,"x1"),A(e,"y1"))+"L"+P(A(e,"x2"),A(e,"y2"));break;
    case "polyline":case "polygon":
     var n=Numbers(e.GetAttribute("points"));if(n.Length<4||n.Length%2!=0)throw new FormatException("points inválido");
     path="M"+P(n[0],n[1]);for(int i=2;i<n.Length;i+=2)path+="L"+P(n[i],n[i+1]);if(tag=="polygon")path+="Z";break;
    case "rect":
     double x=A(e,"x"),y=A(e,"y"),w=A(e,"width"),h=A(e,"height");if(w<=0||h<=0)return;
     double rx=Math.Min(w/2,A(e,"rx",A(e,"ry"))),ry=Math.Min(h/2,A(e,"ry",rx));
     if(rx<=0||ry<=0)path="M"+P(x,y)+"H"+F(x+w)+"V"+F(y+h)+"H"+F(x)+"Z";
     else {string arc="A"+P(rx,ry)+" 0 0 1 ";path="M"+P(x+rx,y)+"H"+F(x+w-rx)+arc+P(x+w,y+ry)+"V"+F(y+h-ry)+arc+P(x+w-rx,y+h)+"H"+F(x+rx)+arc+P(x,y+h-ry)+"V"+F(y+ry)+arc+P(x+rx,y)+"Z";}break;
    case "circle":case "ellipse":
     double cx=A(e,"cx"),cy=A(e,"cy"),r1=tag=="circle"?A(e,"r"):A(e,"rx"),r2=tag=="circle"?r1:A(e,"ry");if(r1<=0||r2<=0)return;
     string a="A"+P(r1,r2)+" 0 1 0 "; path="M"+P(cx+r1,cy)+a+P(cx-r1,cy)+a+P(cx+r1,cy)+"Z";break;
    default:throw new FormatException("Elemento SVG no admitido: "+tag);
   }
   if(fill=="none"&&stroke=="none")return;
   if(string.IsNullOrWhiteSpace(path))return;
   double mag=Math.Sqrt(m.M11*m.M11+m.M12*m.M12+m.M21*m.M21+m.M22*m.M22); if(double.IsInfinity(mag)||double.IsNaN(mag)||mag==0)throw new FormatException("Escala inválida.");
   var g=Geometry.Parse(path).GetFlattenedPathGeometry(Math.Min(0.25,0.05/mag),ToleranceType.Absolute);
   foreach(PathFigure fig in g.Figures) {
    var points=new List<Point>(); points.Add(m.Transform(fig.StartPoint));
    foreach(PathSegment seg in fig.Segments) {
     var ls=seg as LineSegment;if(ls!=null){points.Add(m.Transform(ls.Point));continue;}
     var ps=seg as PolyLineSegment;if(ps!=null){foreach(Point p in ps.Points)points.Add(m.Transform(p));continue;}
     throw new FormatException("No se pudo aplanar una curva.");
    }
    if(fig.IsClosed&&points[0]!=points[points.Count-1])points.Add(points[0]);
    var clean=new List<Point>();foreach(Point p in points) {
     if(double.IsNaN(p.X)||double.IsNaN(p.Y)||double.IsInfinity(p.X)||double.IsInfinity(p.Y)||Math.Abs(p.X)>100000||Math.Abs(p.Y)>100000)throw new FormatException("Coordenada fuera de rango.");
     if(clean.Count==0|| (p-clean[clean.Count-1]).Length>0.0001)clean.Add(p);
    }
    if(clean.Count>1)d.Add(clean,new PathInfo(layer==""?"Sin capa":layer,Operations.CanonicalColor(stroke!="none"?stroke:fill),dashed,Operations.Infer(layer,dashed)));
    if(d.Paths.Count>10000||d.Paths.Sum(q=>q.Count)>100000)throw new FormatException("Diseño demasiado complejo para esta versión.");
   }
  }
 }
 public sealed class Job {
  public readonly List<List<Point>> Paths=new List<List<Point>>();
  public readonly List<List<Point>> OriginalPaths=new List<List<Point>>();
  public const int PilotMaxBytes=2048;
  public string Commands; public int OriginalBytes,OriginalNodes,Nodes,RemovedPaths,RetainedPaths; public double MaxDeviation; public bool Compact; public double Width,Height,Length; public int Bytes {get{return Encoding.ASCII.GetByteCount(Commands);}}
  public static Job Build(Drawing d,double width,double materialW,double materialH,double offset,double unitsX,double unitsY,bool mirror,bool invertY,int protocol=0,bool optimize=true,double tolerance=0,bool deduplicate=false) {
   if(d.Paths.Count==0)throw new ArgumentException("No hay contornos para la operación.");
   var b=d.Bounds;if(b.IsEmpty)throw new ArgumentException("Sin geometría.");
   double original=Math.Max(b.Width,b.Height);if(original<=0)throw new ArgumentException("Geometría vacía.");
   double scale=b.Width>0?width/b.Width:width/original;
   if(scale<=0||width<=0||unitsX<=0||unitsY<=0)throw new ArgumentException("Escala inválida.");
   var j=new Job{Width=b.Width*scale,Height=b.Height*scale};
   if(j.Width+2*offset>materialW+0.00001||j.Height+2*offset>materialH+0.00001)throw new ArgumentException("El diseño excede el material o sus márgenes.");
   if(tolerance<0||tolerance>0.25||double.IsNaN(tolerance))throw new ArgumentException("Tolerancia inválida.");
   var seen=new HashSet<string>();
   foreach(var path in d.Paths){
    var next=path.Select(p=>new Point(offset+(mirror?b.Right-p.X:p.X-b.Left)*scale,offset+(invertY?b.Bottom-p.Y:p.Y-b.Top)*scale)).ToList();j.OriginalNodes+=next.Count;j.OriginalPaths.Add(next);
    if(deduplicate&&!seen.Add(PathOptimizer.ExactKey(next))){j.RemovedPaths++;continue;}
    next=PathOptimizer.Simplify(next,tolerance,out double deviation,out bool retained);j.MaxDeviation=Math.Max(j.MaxDeviation,deviation);if(retained)j.RetainedPaths++;j.Nodes+=next.Count;j.Paths.Add(next);
   }
   // Los interiores pequeños se procesan antes de los exteriores grandes; no reorienta los contornos.
   j.Paths.Sort((a,c)=>Area(a).CompareTo(Area(c)));
   if(protocol<0||protocol>2)throw new ArgumentException("Protocolo inválido.");
   foreach(var path in j.Paths)for(int i=1;i<path.Count;i++)j.Length+=(path[i]-path[i-1]).Length;
   j.Commands=Encode(j.Paths,unitsX,unitsY,protocol,1);
   j.OriginalBytes=j.Bytes;
   // Keep the exact previously tested single-coordinate stream for small jobs.
   // For HP-GL only, group up to four consecutive coordinate pairs in PD.
   // Same absolute coordinates, same pen transitions, same order; no geometry simplification.
   if(optimize&&protocol!=2&&j.Bytes>PilotMaxBytes){
    j.Commands=Encode(j.Paths,unitsX,unitsY,protocol,4);j.Compact=true;
   }
   if(j.Bytes>500000)throw new ArgumentException("Trabajo excede 500 KB. Simplifique o divida el diseño.");return j;
  }
  static string Encode(List<List<Point>> paths,double unitsX,double unitsY,int protocol,int groupSize){
   var sb=new StringBuilder(protocol==1?"IN;SP1;PA;PU;":protocol==2?";:H A EC1\n":"PA;PU;");
   foreach(var p in paths){
    string prev=Coordinate(p[0],unitsX,unitsY);sb.Append(protocol==2?"U ":"PU").Append(prev).Append(protocol==2?"\n":";");
    int count=0;
    for(int i=1;i<p.Count;i++){
     string current=Coordinate(p[i],unitsX,unitsY);
     if(current!=prev){
      if(protocol==2)sb.Append("D ").Append(current).Append("\n");
      else{
       sb.Append(count==0?"PD":",").Append(current);count++;
       if(count==groupSize){sb.Append(";");count=0;}
      }
     }
     prev=current;
    }
    if(count>0)sb.Append(";");
    if(protocol==2)sb.Append("U ").Append(prev).Append("\n");else sb.Append("PU;");
   }
   if(protocol==2)sb.Append("P0 @\n");return sb.ToString();
  }
  static double Area(List<Point> p){double a=0;for(int i=1;i<p.Count;i++)a+=p[i-1].X*p[i].Y-p[i].X*p[i-1].Y;return Math.Abs(a);}
  static string Coordinate(Point p,double ux,double uy){return Math.Round(p.X*ux,MidpointRounding.AwayFromZero).ToString("0",CultureInfo.InvariantCulture)+","+Math.Round(p.Y*uy,MidpointRounding.AwayFromZero).ToString("0",CultureInfo.InvariantCulture);}
 }
}
