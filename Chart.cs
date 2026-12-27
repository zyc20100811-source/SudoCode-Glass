using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Globalization;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Controls;
using System.Web;
using Microsoft.Web.WebView2.Core;
using Map=System.Collections.Generic.Dictionary<string,object>;
partial class Widget {
 class Totals{public long requests,tokens;}
 Dictionary<string,Totals> stats;
 string period="";
 int epoch=0;
 bool stale=false;
 static long Number(Map o,string key){
   long n;
   return o.ContainsKey(key)&&long.TryParse(Convert.ToString(o[key]),out n)&&n>0?n:0;
 }
 void Aggregate(string raw,string range){
   var parsed=Json.Deserialize<Map>(raw);
   if(!object.Equals(parsed["success"],true))throw new InvalidDataException();
   var map=new Dictionary<string,Totals>();
   foreach(Map row in (System.Collections.IEnumerable)parsed["data"]){
     string name=Convert.ToString(row["model_name"]).Trim();
     if(name=="")name="未分类";
     if(!map.ContainsKey(name))map.Add(name,new Totals());
     checked{map[name].requests+=Number(row,"count");map[name].tokens+=Number(row,"token_used");}
   }
   stats=map;period=range;stale=false;Chart();
 }
 async void Receive(object sender,CoreWebView2WebResourceResponseReceivedEventArgs e){
   int id=epoch;
   try{
     var uri=new Uri(e.Request.Uri);
     if(uri.GetLeftPart(UriPartial.Authority)!="https://sudocode.chat"||uri.AbsolutePath!="/api/data/self"||e.Request.Method!="GET")return;
     var query=HttpUtility.ParseQueryString(uri.Query);
     var start=DateTimeOffset.FromUnixTimeSeconds(long.Parse(query["start_timestamp"])).LocalDateTime;
     var end=DateTimeOffset.FromUnixTimeSeconds(long.Parse(query["end_timestamp"])).LocalDateTime;
     string dates=start.Date==end.Date?start.ToString("MM/dd"):start.ToString("MM/dd")+" – "+end.ToString("MM/dd");
     using(var stream=await e.Response.GetContentAsync())
     using(var reader=new StreamReader(stream)){
       string raw=await reader.ReadToEndAsync();
       if(id==epoch&&!closing)Aggregate(raw,dates);
     }
   }catch{if(id==epoch&&!closing){stale=true;Chart();}}
 }
 static SolidColorBrush ColorOf(string s){return new SolidColorBrush((Color)ColorConverter.ConvertFromString(s));}
 void Chart(){
   var grid=(StackPanel)w.FindName("Bars");grid.Children.Clear();
   B("Metric").Content=pref.tokens?"Token  ⇄":"请求数  ⇄";
   T("Range").Text=stats==null?"":period+(stale?" · 旧":"");
   if(stats==null||stats.Count==0){
     var hint=signedOut?"登录控制台后查看模型用量":stats==null?"暂未读取到模型统计":"此时段暂无调用";
     grid.Children.Add(new TextBlock{Text=hint,Foreground=ColorOf("#D2DFEF"),HorizontalAlignment=HorizontalAlignment.Center,Margin=new Thickness(0,39,0,0)});return;
   }
   var sorted=stats.Select(k=>new {name=k.Key,n=pref.tokens?k.Value.tokens:k.Value.requests}).OrderByDescending(x=>x.n).ToList();
   long total=sorted.Sum(x=>x.n);
   var series=sorted.Take(4).ToList();
   if(sorted.Count>4){series.RemoveAt(3);series.Add(new {name="其他 "+(sorted.Count-3)+" 个模型",n=sorted.Skip(3).Sum(x=>x.n)});}
   double max=Math.Max(1,series.Max(x=>x.n));
   string[] shades={"#80F9D9","#8CDAFF","#B6B0FF","#FFCAA7"};
   int rank=0;
   foreach(var model in series){
     var row=new Grid{Height=31};
     row.ToolTip=String.Format("{0}   {1:N0} {2}   ·   {3:P1}",model.name,model.n,pref.tokens?"Token":"次",model.n/(double)Math.Max(1,total));
     var txt=new TextBlock{Text=model.name,FontSize=12,Margin=new Thickness(0,0,96,9),TextTrimming=TextTrimming.CharacterEllipsis,Foreground=Brushes.White};
     var cnt=new TextBlock{Text=model.n.ToString("N0"),FontSize=12,FontWeight=FontWeights.SemiBold,Margin=new Thickness(0,0,0,9),HorizontalAlignment=HorizontalAlignment.Right,Foreground=Brushes.White};
     row.Children.Add(txt);row.Children.Add(cnt);
     var track=new Border{CornerRadius=new CornerRadius(2),Height=4,VerticalAlignment=VerticalAlignment.Bottom,Margin=new Thickness(0,0,0,3),Background=ColorOf("#25FFFFFF")};
     var fill=new Border{CornerRadius=new CornerRadius(2),Background=new LinearGradientBrush(ColorOf(shades[rank++]).Color,ColorOf("#DAFFFFFF").Color,0),HorizontalAlignment=HorizontalAlignment.Left,Width=model.n==0?0:Math.Max(2,264*model.n/max)};
     track.Child=fill;row.Children.Add(track);grid.Children.Add(row);
     if(w.IsLoaded&&pref.expand){var anim=new ScaleTransform(1,1);fill.RenderTransform=anim;anim.BeginAnimation(ScaleTransform.ScaleXProperty,new DoubleAnimation(.05,1,TimeSpan.FromMilliseconds(255)){EasingFunction=new QuadraticEase{EasingMode=EasingMode.EaseOut}});}
   }
 }
 void Demo(){
   Aggregate("{\"success\":true,\"data\":[{\"model_name\":\"gpt-5.4\",\"count\":358,\"token_used\":50230},{\"model_name\":\"gpt-5.4\",\"count\":54,\"token_used\":20530},{\"model_name\":\"claude-sonnet-4.6\",\"count\":273,\"token_used\":58200},{\"model_name\":\"gpt-5.4-mini\",\"count\":126,\"token_used\":14313},{\"model_name\":\"deepseek-v3.2\",\"count\":56,\"token_used\":13448}]}","12/19 – 12/25");
   if(stats["gpt-5.4"].requests!=412||stats["gpt-5.4"].tokens!=70760)throw new Exception("chart");
   pref.expand=true;PositionFold(1);
   SetPair(1,MakeFrames(980,pref));Render("sample.png");
   pref.tokens=true;pref.theme=1;Chart();SetPair(1,MakeFrames(980,pref));Render("tokens.png");
   pref.picture=Path.GetFullPath("sample.png");SetPair(1,MakeFrames(980,pref));Render("custom.png");
 }
}

