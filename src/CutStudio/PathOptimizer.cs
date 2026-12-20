using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Globalization;
namespace CutStudio {
 static class PathOptimizer {
  // Bounded point-to-segment deviation on the flattened path, in physical mm.
  // Keep endpoints and extrema. Retain small closed paths. No automatic topology claim.
  public static List<Point> Simplify(List<Point> p,double tolerance){
   if(tolerance<=0||p.Count<=4||p.Count>10000)return p;
   bool closed=p[0]==p[p.Count-1];
   double minX=p.Min(q=>q.X),maxX=p.Max(q=>q.X),minY=p.Min(q=>q.Y),maxY=p.Max(q=>q.Y);
   if(closed&&(p.Count<9||Math.Min(maxX-minX,maxY-minY)<=8*tolerance))return p;
   var anchors=new SortedSet<int>{0,p.Count-1,p.FindIndex(q=>q.X==minX),p.FindIndex(q=>q.X==maxX),p.FindIndex(q=>q.Y==minY),p.FindIndex(q=>q.Y==maxY)};
   if(closed)anchors.Add((p.Count-1)/2);
   var keep=new bool[p.Count];var points=anchors.ToArray();foreach(int k in points)keep[k]=true;
   var stack=new Stack<(int,int)>();for(int i=1;i<points.Length;i++)stack.Push((points[i-1],points[i]));
   double threshold=tolerance*tolerance;
   while(stack.Count>0){
    var (a,b)=stack.Pop();if(b<=a+1)continue;
    var ab=p[b]-p[a];double denom=ab.LengthSquared,max=threshold;int best=-1;
    for(int i=a+1;i<b;i++){
     var ap=p[i]-p[a];double t=denom==0?0:Math.Clamp(Vector.Multiply(ap,ab)/denom,0,1);
     double distance=(p[i]-(p[a]+t*ab)).LengthSquared;
     if(distance>max){max=distance;best=i;}
    }
    if(best>=0){keep[best]=true;stack.Push((a,best));stack.Push((best,b));}
   }
   var result=p.Where((q,i)=>keep[i]).ToList();
   return closed&&result.Count<4?p:result;
  }
  static string Key(Point p)=>p.X.ToString("R",CultureInfo.InvariantCulture)+","+p.Y.ToString("R",CultureInfo.InvariantCulture);
  public static string ExactKey(List<Point> p){
   string forward=string.Join(";",p.Select(Key)),reverse=string.Join(";",p.AsEnumerable().Reverse().Select(Key));
   return string.CompareOrdinal(forward,reverse)<=0?forward:reverse;
  }
 }
}
