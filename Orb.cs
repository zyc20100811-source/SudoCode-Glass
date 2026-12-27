using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Threading;
using System.Windows.Interop;
using System.Windows.Markup;
using Screen=System.Windows.Forms.Screen;

partial class Widget{
 Window orb;
 bool docked,rightEdge,holding,slid;
 Point finger,origin;
 TranslateTransform retreat=new TranslateTransform();
 DispatcherTimer tuck=new DispatcherTimer{Interval=TimeSpan.FromMilliseconds(850)};
 void InitOrb(ContextMenu menu){
   orb=(Window)XamlReader.Parse(Resource("Orb.xaml"));
   var ball=(Grid)orb.Content;
   ball.RenderTransform=retreat;
   B("Dock").Click+=delegate{ShowOrb();};
   var entry=new MenuItem{Header="收起为侧边悬浮球"};
   entry.Click+=delegate{ShowOrb();};menu.Items.Add(entry);
   var actions=new ContextMenu();
   var back=new MenuItem{Header="展开挂件"};back.Click+=delegate{ReturnPanel();};
   var quit=new MenuItem{Header="退出挂件"};quit.Click+=delegate{w.Close();};
   actions.Items.Add(back);actions.Items.Add(quit);orb.ContextMenu=actions;
   tuck.Tick+=delegate{tuck.Stop();if(!orb.IsMouseOver&&!holding&&!actions.IsOpen)Slide(true);};
   actions.Closed+=delegate{if(docked)tuck.Start();};
   orb.MouseEnter+=delegate{tuck.Stop();Slide(false);};
   orb.MouseLeave+=delegate{if(!holding)tuck.Start();};
   orb.MouseLeftButtonDown+=(o,e)=>{
     finger=orb.PointToScreen(e.GetPosition(orb));origin=new Point(orb.Left,orb.Top);
     slid=false;holding=orb.CaptureMouse();tuck.Stop();Slide(false);
   };
   orb.MouseMove+=(o,e)=>{
     if(!holding)return;
     var delta=PresentationSource.FromVisual(orb).CompositionTarget.TransformFromDevice.Transform(orb.PointToScreen(e.GetPosition(orb))-finger);
     if(!slid&&delta.Length<4)return;
     slid=true;orb.Left=origin.X+delta.X;orb.Top=origin.Y+delta.Y;
   };
   orb.MouseLeftButtonUp+=delegate{
     if(!holding)return;
     holding=false;orb.ReleaseMouseCapture();
     if(slid)Snap(orb,orb.Top);else ReturnPanel();
   };
   orb.LostMouseCapture+=delegate{if(holding){holding=false;Snap(orb,orb.Top);}};
   orb.KeyDown+=(o,e)=>{if(e.Key==Key.Return||e.Key==Key.Space||e.Key==Key.Escape)ReturnPanel();};
   orb.Closing+=(o,e)=>{if(!closing){e.Cancel=true;orb.Dispatcher.BeginInvoke(new Action(ReturnPanel));}};
   w.Closed+=delegate{tuck.Stop();orb.Close();};
   orb.DpiChanged+=delegate{if(docked&&!holding)orb.Dispatcher.BeginInvoke(new Action(()=>{if(docked)Snap(orb,orb.Top);}));};
 }
 void Slide(bool hide){
   double to=hide?(rightEdge?21:-21):0;
   var a=new DoubleAnimation(to,TimeSpan.FromMilliseconds(MotionEnabled?(hide?260:160):0));
   a.EasingFunction=new CubicEase{EasingMode=EasingMode.EaseOut};
   retreat.BeginAnimation(TranslateTransform.XProperty,a);
   ((Grid)orb.Content).BeginAnimation(UIElement.OpacityProperty,new DoubleAnimation(hide?.74:1,a.Duration));
 }
 void Snap(Window source,double top){
   var box=Screen.FromHandle(new WindowInteropHelper(source).Handle).WorkingArea;
   double s=PresentationSource.FromVisual(source).CompositionTarget.TransformToDevice.M11;
   rightEdge=(source.Left+source.Width/2)*s>=(box.Left+box.Right)*.5;
   orb.Left=rightEdge?box.Right/s-orb.Width:box.Left/s;
   orb.Top=Clamp(top,box.Top/s,box.Bottom/s-orb.Height);
   Slide(false);tuck.Stop();tuck.Start();
 }
 void ShowOrb(){
   if(docked||closing)return;
   Save();docked=true;Snap(w,w.Top+12);
   orb.Show();w.Hide();
 }
 void ReturnPanel(){
   if(!docked||closing)return;
   docked=false;tuck.Stop();orb.Hide();
   w.Show();w.WindowState=WindowState.Normal;Place(false);KeepOnScreen();w.Activate();
 }
}
