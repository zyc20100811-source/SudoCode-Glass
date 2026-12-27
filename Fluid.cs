using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Media.Effects;
using System.Windows.Media.Animation;
using System.Windows.Threading;
using System.Windows.Interop;
using System.Threading.Tasks;
partial class Widget {
 // One stable native surface. Only render transforms and clips change during a fold.
 const double ClosedHeight=324,Travel=166,OpenHeight=490;
 readonly RectangleGeometry chartClip=new RectangleGeometry();
 readonly RectangleGeometry shimmerClip=new RectangleGeometry();
 readonly TranslateTransform footerSlide=new TranslateTransform();
 readonly ScaleTransform panelScale=new ScaleTransform(1,1);
 readonly TranslateTransform spectrumOffset=new TranslateTransform();
 readonly RotateTransform arrowTurn=new RotateTransform();
 readonly Spring slowX=new Spring(),slowY=new Spring(),speed=new Spring();
 readonly DispatcherTimer deferSave=new DispatcherTimer{Interval=TimeSpan.FromMilliseconds(550)};
 bool saveWaiting,tracking;
 Point previousGlare;
 double glareTime,drawn=-1,displayHeight=340;
 Image scene,wide,wideLens,spectrum;
 FrameworkElement footer;
 Border frame;
 RadialGradientBrush rimCold,rimWarm;
 Brush normalEdge;
 double LogicalHeight {get{return pref.expand?506:340;}}
 void InitFluid(ContextMenu menu){
   scene=(Image)w.FindName("Scene");
   wide=(Image)w.FindName("Wide");wideLens=(Image)w.FindName("WideLiquid");
   spectrum=(Image)w.FindName("Spectrum");
   footer=(FrameworkElement)w.FindName("Foot");
   frame=(Border)w.FindName("GlassEdge");normalEdge=frame.BorderBrush;
   ((FrameworkElement)w.FindName("Skin")).RenderTransform=panelScale;
   footer.RenderTransform=footerSlide;
   graph.Clip=chartClip;
   ((Grid)w.FindName("HoverLayer")).Clip=shimmerClip;
   spectrum.RenderTransform=spectrumOffset;spectrum.Source=patch;
   rimCold=Rim("Ice",Color.FromArgb(165,156,235,255));rimWarm=Rim("Rose",Color.FromArgb(130,255,213,180));
   T("Arrow").RenderTransformOrigin=new Point(.5,.5);T("Arrow").RenderTransform=arrowTurn;
   var clear=new MenuItem{Header="全透明 · 通知卡片",IsCheckable=true,ToolTip="透出桌面，保留两张半透明通知卡片"};
   menu.Items.Add(clear);SetupCards(menu);
   menu.Opened+=delegate{clear.IsChecked=pref.clear&&!pref.plain;};
   clear.Click+=delegate{pref.plain=false;pref.clear=clear.IsChecked;StyleClear();SavePref();if(!pref.clear)Repaint();};
   deferSave.Tick+=delegate{FlushPref();};
   w.Closed+=delegate{FlushPref();};
   StyleClear();
 }
 void FlushPref(){deferSave.Stop();if(saveWaiting){saveWaiting=false;SavePref();}}
 RadialGradientBrush Rim(string element,Color hue){
   var b=new RadialGradientBrush(hue,Color.FromArgb(0,hue.R,hue.G,hue.B)){
     MappingMode=BrushMappingMode.Absolute,RadiusX=118,RadiusY=118};
   ((Border)w.FindName(element)).BorderBrush=b;
   return b;
 }
 void StyleClear(){
   bool clear=pref.clear;
   ((UIElement)w.FindName("Textures")).Visibility=clear?Visibility.Hidden:Visibility.Visible;
   frame.Background=clear?Brushes.Transparent:ColorOf("#01000000");
   frame.BorderBrush=clear?ColorOf("#57E0F6FF"):normalEdge;
   ((Border)w.FindName("Summary")).Background=clear?Brushes.Transparent:ColorOf("#5A0C152D");
   ((Border)graph).Background=clear?Brushes.Transparent:ColorOf("#6009152B");
   B("Connect").Background=clear?ColorOf("#01000000"):ColorOf("#214843");
   // Keep a one-step hit target only on control strips. Blank glass is fully clear.
   ((Grid)w.FindName("Header")).Background=clear?ColorOf("#01000000"):Brushes.Transparent;
   foreach(string key in new[]{"Fold","Metric","Picture","Refresh","Pin","Dock","More","Dash","Key"})
      B(key).Background=clear?ColorOf("#01000000"):Brushes.Transparent;
   var shadow=new DropShadowEffect{Color=Color.FromRgb(5,12,29),Opacity=1,ShadowDepth=1,BlurRadius=2,Direction=270,RenderingBias=RenderingBias.Performance};
   shadow.Freeze();
   foreach(string part in new[]{"Headline","Details","ChartInk","FootInk","Header","TopLayer","Fold"}){
     var ink=(FrameworkElement)w.FindName(part);
     ink.Effect=clear&&pref.plain?shadow:null;
   }
   Cards();
 }
 void PositionFold(double u){
   u=Clamp(u,0,1);
   if(u==drawn)return;
   drawn=u;
   double height=ClosedHeight+Travel*u;
   displayHeight=height+16;
   panelScale.ScaleY=height/OpenHeight;cardSize.Rect=new Rect(.5,235.5,329,height-236);
   footerSlide.Y=Travel*(u-1);
   arrowTurn.Angle=-180*u;
   graph.Opacity=Clamp(u*1.65,0,1);
   graph.IsHitTestVisible=u>.995;
   B("Metric").IsTabStop=u>.995;
   chartClip.Rect=new Rect(0,0,292,Math.Min(160,Travel*u));
   shimmerClip.Rect=new Rect(0,0,330,height);
   shimmerClip.RadiusX=24;shimmerClip.RadiusY=24;
   double mix=u*u*(3-2*u);
   wide.Opacity=mix;
   if(u==0)graph.Visibility=Visibility.Hidden;
   else if(graph.Visibility!=Visibility.Visible)graph.Visibility=Visibility.Visible;
 }
 void KeepOnScreen(){
   if(!w.IsLoaded||smoke)return;
   var area=System.Windows.Forms.Screen.FromHandle(new WindowInteropHelper(w).Handle).WorkingArea;
   double scale=PresentationSource.FromVisual(w).CompositionTarget.TransformToDevice.M11;
   w.Top=Clamp(w.Top,area.Top/scale,area.Bottom/scale-LogicalHeight);
 }
 void BeginSlide(bool expand){
   pref.expand=expand;
   if(!inFold)fold.v=0;
   fold.target=expand?1:0;
   inFold=true;
   if(expand)KeepOnScreen();
   if(!MotionEnabled){fold.Rest();PositionFold(fold.target);inFold=false;return;}
   Wake();
 }
 void Aim(Point p,double now){
   Point at=new Point(p.X-8,p.Y-8);
   double elapsed=now-glareTime;
   if(!tracking||elapsed>.25){
     slowX.x=at.X;slowY.x=at.Y;slowX.v=slowY.v=0;speed.target=0;
   }else if(elapsed>0){
     double intensity=Clamp((at-previousGlare).Length/(Math.Max(.003,elapsed)*1100),0,1);
     speed.target=Math.Max(speed.target*.87,intensity);
   }
   if(tracking)phase+=Math.Min(.093,(at-previousGlare).Length*.0024);tracking=true;glareTime=now;previousGlare=at;slowX.target=at.X;slowY.target=at.Y;
 }
}


