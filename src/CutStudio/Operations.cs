using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Windows;
namespace CutStudio {
 public enum Operation { SinClasificar,Corte,Interior,Doblez,Perforacion,Marcado,Referencia }
 public sealed class PathInfo {
  public string Layer {get;} public string Color {get;} public bool Dashed {get;} public Operation Initial {get;}
  public PathInfo(string layer,string color,bool dashed,Operation initial){Layer=layer;Color=color;Dashed=dashed;Initial=initial;}
  public static PathInfo Trusted=>new PathInfo("Prueba local","#171717",false,Operation.Corte);
 }
 public sealed class OperationGroup {
  public string Layer,Color;public bool Dashed,Locked;public Operation Assigned;
  public readonly List<int> Indices=new List<int>();
  public override string ToString()=>$"{Layer} · {Color} · {Assigned} ({Indices.Count})";
 }
 public static class Operations {
  static string Normalize(string s)=>string.Concat(s.Normalize(NormalizationForm.FormD).Where(c=>CharUnicodeInfo.GetUnicodeCategory(c)!=UnicodeCategory.NonSpacingMark)).ToUpperInvariant();
  public static Operation Infer(string layer,bool dashed){
   var words=Regex.Split(Normalize(layer),"[^A-Z0-9]+");bool H(params string[] terms)=>terms.Any(t=>words.Contains(t));
   if(H("REFERENCIA","REFERENCIAS","GUIA","GUIAS","REFERENCE","GUIDE","LABEL","LABELS","TEXTO","COTAS"))return Operation.Referencia;
   if(H("DOBLEZ","DOBLECES","PLEGADO","HENDIDO","FOLD","CREASE","SCORE")||dashed)return Operation.Doblez;
   if(H("PERFORACION","PERFORACIONES","PERFORAR","PERFORATION","HOLES"))return Operation.Perforacion;
   if(H("MARCADO","COSTURA","MARK","STITCH"))return Operation.Marcado;
   if(H("INTERIOR","INTERIORES","INNER"))return Operation.Interior;
   if(H("CORTE","CUT","CUTTING"))return Operation.Corte;
   return Operation.SinClasificar;
  }
  public static string CanonicalColor(string color){
   color=(color??"").Trim().ToLowerInvariant();
   var map=new Dictionary<string,string>{{"red","#ff0000"},{"blue","#0000ff"},{"green","#008000"},{"yellow","#ffff00"},{"gray","#808080"},{"grey","#808080"},{"black","#000000"},{"orange","#ffa500"}};
   if(map.TryGetValue(color,out string named))return named;
   if(Regex.IsMatch(color,"^#[0-9a-f]{3}$"))return "#"+string.Concat(color.Skip(1).Select(c=>new string(c,2)));
   var m=Regex.Match(color,@"^rgb\(\s*(\d+)\s*,\s*(\d+)\s*,\s*(\d+)\s*\)$");
   if(m.Success){var rgb=m.Groups.Cast<Group>().Skip(1).Select(g=>int.TryParse(g.Value,out int n)?n:999).ToArray();if(rgb.All(x=>x>=0&&x<=255))return "#"+string.Concat(rgb.Select(x=>x.ToString("x2")));}
   return color.Length==0?"sin color":color;
  }
  public static Operation ColorSuggestion(string color)=>CanonicalColor(color) switch {
   "#ff0000"=>Operation.Corte,"#008000"=>Operation.Interior,"#00ff00"=>Operation.Interior,
   "#0000ff"=>Operation.Doblez,"#ffff00"=>Operation.Perforacion,"#ffa500"=>Operation.Marcado,"#808080"=>Operation.Referencia,_=>Operation.SinClasificar
  };
  public static List<OperationGroup> Groups(Drawing d){
   var groups=new Dictionary<(string,string,bool,Operation),OperationGroup>();
   for(int i=0;i<d.Paths.Count;i++){
    var m=d.Info(i);var key=(m.Layer,m.Color,m.Dashed,m.Initial);
    if(!groups.TryGetValue(key,out var g)){g=new OperationGroup{Layer=m.Layer,Color=m.Color,Dashed=m.Dashed,Assigned=m.Initial,Locked=m.Initial==Operation.Referencia};groups[key]=g;}
    g.Indices.Add(i);
   }
   return groups.Values.ToList();
  }
  public static bool Includes(Operation requested,Operation assigned)=>requested!=Operation.SinClasificar&&requested!=Operation.Referencia&&(requested==assigned||(requested==Operation.Corte&&assigned==Operation.Interior));
  public static Drawing Select(Drawing original,IEnumerable<OperationGroup> groups,Operation requested){
   var selected=new Drawing{FixedBounds=original.Bounds};var included=new HashSet<int>();
   foreach(var g in groups)if(!g.Locked&&Includes(requested,g.Assigned))foreach(int i in g.Indices)included.Add(i);
   for(int i=0;i<original.Paths.Count;i++)if(included.Contains(i))selected.Add(original.Paths[i],original.Info(i));
   return selected;
  }
 }
}
