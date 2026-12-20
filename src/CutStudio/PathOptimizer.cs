using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Globalization;
namespace CutStudio {
 static class PathOptimizer {
  // Bounded point-to-segment deviation on the flattened path, in physical mm.
  // Keep endpoints and extrema. Retain small closed paths. No automatic topology claim.
  public static List<Point> Simplify(List<Point> p,double tolerance,out double deviation,out bool retained){
   deviation=0;retained=false;
   if(tolerance<=0||p.Count<=4)return p;if(p.Count>10000){retained=true;return p;}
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
   if(closed&&result.Count<4){retained=true;return p;}
   // Conservative topology guard: refuse a changed path if its resulting segments cross/touch.
   // Bound quadratic work; large candidates are left untouched.
   if(result.Count<p.Count&&(result.Count>1000||HasSelfIntersection(result,closed))){retained=true;return p;}
   int last=0;for(int i=1;i<keep.Length;i++)if(keep[i]){
    for(int j=last+1;j<i;j++)deviation=Math.Max(deviation,Math.Sqrt(DistanceSquared(p[j],p[last],p[i])));
    last=i;
   }
   return result;
  }
  static double DistanceSquared(Point p,Point a,Point b){var ab=b-a;double t=ab.LengthSquared==0?0:Math.Clamp(Vector.Multiply(p-a,ab)/ab.LengthSquared,0,1);return (p-(a+t*ab)).LengthSquared;}
  static double Cross(Point a,Point b,Point c)=>Vector.CrossProduct(b-a,c-a);
  static bool On(Point a,Point b,Point c)=>Math.Abs(Cross(a,b,c))<1e-10&&c.X>=Math.Min(a.X,b.X)-1e-10&&c.X<=Math.Max(a.X,b.X)+1e-10&&c.Y>=Math.Min(a.Y,b.Y)-1e-10&&c.Y<=Math.Max(a.Y,b.Y)+1e-10;
  static bool Intersects(Point a,Point b,Point c,Point d){
   double x=Cross(a,b,c),y=Cross(a,b,d),z=Cross(c,d,a),w=Cross(c,d,b);
   return ((x>0&&y<0||x<0&&y>0)&&(z>0&&w<0||z<0&&w>0))||On(a,b,c)||On(a,b,d)||On(c,d,a)||On(c,d,b);
  }
  static bool HasSelfIntersection(List<Point> p,bool closed){
   for(int i=0;i<p.Count-1;i++)for(int j=i+2;j<p.Count-1;j++){
    if(closed&&i==0&&j==p.Count-2)continue;
    if(Intersects(p[i],p[i+1],p[j],p[j+1]))return true;
   }return false;
  }
  static string Key(Point p)=>p.X.ToString("R",CultureInfo.InvariantCulture)+","+p.Y.ToString("R",CultureInfo.InvariantCulture);
  // Booth's least cyclic rotation; exact closed duplicates regardless of start/direction.
  static string CanonicalCycle(string[] a){
   int n=a.Length,i=0,j=1,k=0;
   while(i<n&&j<n&&k<n){
    int cmp=string.CompareOrdinal(a[(i+k)%n],a[(j+k)%n]);
    if(cmp==0){k++;continue;}
    if(cmp>0){i+=k+1;if(i==j)i++;}else{j+=k+1;if(j==i)j++;}k=0;
   }
   int start=Math.Min(i,j);return string.Join(";",Enumerable.Range(0,n).Select(q=>a[(start+q)%n]));
  }
  public static string ExactKey(List<Point> p){
   bool closed=p.Count>2&&p[0]==p[^1];var a=p.Take(closed?p.Count-1:p.Count).Select(Key).ToArray();
   string forward=closed?CanonicalCycle(a):string.Join(";",a);
   Array.Reverse(a);string reverse=closed?CanonicalCycle(a):string.Join(";",a);
   return (closed?"C:":"O:")+(string.CompareOrdinal(forward,reverse)<=0?forward:reverse);
  }
 }
}
