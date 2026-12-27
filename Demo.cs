using System;
using System.IO;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Controls;
partial class Widget {
 void CreateDemo(){
   smoke=true;pref=new Preferences();
   StyleClear();
   Directory.CreateDirectory("frames");
   var small=MakeFrames(648,pref);var big=MakeFrames(980,pref);
   pref.tokens=false;Chart();
   PositionFold(0);SetPair(0,small);SetPair(1,big);Render("compact.png");
   var glow=(Grid)w.FindName("HoverLayer");var colors=(Grid)w.FindName("Colors");glow.Opacity=colors.Opacity=1;
   int frames=103;
   for(int i=0;i<frames;i++){
     double t=i/30.0;
     var point=new Point(175+125*Math.Sin(4*t),80+185*Math.Min(1,t/.8));
     if(i>44)point.Y=265+Math.Min(100,Math.Max(0,(i-75)*4));
     Aim(point,t);
     if(i==21||i==42||i==68){isDown=true;}
     if(i==24||i==45||i==71){
       isDown=false;press.target=0;inFold=true;pref.expand=!pref.expand;fold.target=pref.expand?1:0;
     }
     if(i==62){pref.clear=true;StyleClear();}
     Integrate(1.0/30);
     ApplyMotion();
     if(i==16)Render("prism.png");
     var ui=(FrameworkElement)w.Content;
     ui.Measure(new Size(w.Width,w.Height));ui.Arrange(new Rect(0,0,w.Width,w.Height));ui.UpdateLayout();
     var bmp=new RenderTargetBitmap(380,536,96,96,PixelFormats.Pbgra32);
     var visual=new DrawingVisual();
     using(var ctx=visual.RenderOpen()){
       ctx.DrawRectangle(new LinearGradientBrush(Color.FromRgb(32,53,69),Color.FromRgb(66,37,72),55),null,new Rect(0,0,380,536));
       ctx.DrawEllipse(new SolidColorBrush(Color.FromArgb(110,63,126,153)),null,new Point(383,154),228,184);
       ctx.DrawEllipse(new SolidColorBrush(Color.FromArgb(110,108,102,195)),null,new Point(39,496),220,178);
       ctx.PushTransform(new TranslateTransform(17+pullX.x*12,13+pullY.x*9));
       var frame=new RenderTargetBitmap(346,506,96,96,PixelFormats.Pbgra32);
       frame.Render(ui);ctx.DrawImage(frame,new Rect(0,0,346,506));
       ctx.DrawEllipse(new SolidColorBrush(Color.FromArgb(65,220,255,252)),new Pen(Brushes.White,1.3),point,isDown?7:11,isDown?7:11);
       ctx.Pop();
     }
     bmp.Render(visual);
     var png=new PngBitmapEncoder();png.Frames.Add(BitmapFrame.Create(bmp));
     using(var f=File.Create("frames/"+i+".png"))png.Save(f);
   }
   glow.Opacity=colors.Opacity=0;Render("clear.png");pref.plain=true;StyleClear();Render("pure.png");
   if(inFold||!press.Quiet||!pullX.Quiet||!pullY.Quiet||w.Height!=506)throw new Exception("spring did not settle");
   for(int i=0;i<360;i++){
     if(i<180&&i%7==0){inFold=true;pref.expand=!pref.expand;fold.target=pref.expand?1:0;}
     Integrate(1.0/120);ApplyMotion();
     if(w.Height!=506||graph.Height!=160||Double.IsNaN(displayHeight)||displayHeight<340||displayHeight>506)throw new Exception("fold bounds");
   }
   if(inFold||!fold.Quiet||drawn!=1)throw new Exception("reversal");
 }
}
