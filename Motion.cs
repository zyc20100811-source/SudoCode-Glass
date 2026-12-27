using System;
using System.Windows;
using System.Windows.Input;
using System.Windows.Controls;
using System.Windows.Media;
using System.Diagnostics;
using System.Windows.Threading;
using System.Windows.Media.Animation;

partial class Widget {
 // Integrate spring state in small time steps even on low-refresh screens.
 class Spring{
   public double x,v,target;
   public void Step(double dt,double speed,double damping){
     v+=((target-x)*speed*speed-2*damping*speed*v)*dt;x+=v*dt;
   }
   public bool Quiet {get{return Math.Abs(x-target)<.001&&Math.Abs(v)<.012;}}
   public void Rest(){x=target;v=0;}
 }
 readonly Spring press=new Spring(),pullX=new Spring(),pullY=new Spring(),fold=new Spring();
 readonly Stopwatch clock=new Stopwatch();
 bool running,isDown,drag,hasMoved,inFold,hover;
 double tick,ux,uy,dragStamp;
 Point dragStart,oldWindow,previous;
 RadialGradientBrush shine,halo;
 Border light,gloss;
 FrameworkElement shell,graph;
 Image lens;
 MatrixTransform stretch=new MatrixTransform();

 bool MotionEnabled {get{return SystemParameters.ClientAreaAnimation;}}
 void EnableMotion(ContextMenu menu){
   shell=(FrameworkElement)w.FindName("Shell");
   light=(Border)w.FindName("Glint");gloss=(Border)w.FindName("Halo");
   graph=(FrameworkElement)w.FindName("Graph");lens=(Image)w.FindName("Liquid");
   shell.RenderTransform=stretch;shell.RenderTransformOrigin=new Point(.5,.5);
   InitFluid(menu);
   shine=new RadialGradientBrush(Color.FromArgb(60,231,247,255),Color.FromArgb(0,130,204,255)){MappingMode=BrushMappingMode.Absolute,RadiusX=120,RadiusY=116};
   halo=new RadialGradientBrush(Color.FromArgb(200,241,255,255),Color.FromArgb(0,146,208,255)){MappingMode=BrushMappingMode.Absolute,RadiusX=164,RadiusY=145};
   light.Background=shine;gloss.BorderBrush=halo;
   var effects=new MenuItem{Header="玻璃与弹性"};
   var normal=new MenuItem{Header="标准",IsCheckable=true};
   var vivid=new MenuItem{Header="强烈",IsCheckable=true};
   normal.Click+=delegate{ChangeStrength(false);};
   vivid.Click+=delegate{ChangeStrength(true);};
   effects.SubmenuOpened+=delegate{normal.IsChecked=!pref.strong;vivid.IsChecked=pref.strong;};
   effects.Items.Add(normal);effects.Items.Add(vivid);menu.Items.Add(effects);
   clock.Start();
   w.MouseEnter+=delegate{hover=true;Glare(Mouse.GetPosition(w));Fade(true);};
   w.MouseLeave+=delegate{hover=false;if(!isDown)Fade(false);};
   w.PreviewMouseLeftButtonDown+=(o,e)=>{Point p=e.GetPosition(w);Glare(p);if(!B("Fold").IsMouseOver)Press(p);};
   w.PreviewMouseLeftButtonUp+=delegate{Release();};
   w.MouseLeftButtonDown+=(o,e)=>{
     if(e.LeftButton!=MouseButtonState.Pressed)return;
     dragStart=previous=w.PointToScreen(e.GetPosition(w));oldWindow=new Point(w.Left,w.Top);
     hasMoved=false;dragStamp=clock.Elapsed.TotalSeconds;drag=w.CaptureMouse();
   };
   w.MouseMove+=(o,e)=>{
     var p=e.GetPosition(w);
     if(!drag){Glare(p);return;}
     if(e.LeftButton==MouseButtonState.Released){Release();return;}
     var screen=w.PointToScreen(p);
     var delta=PresentationSource.FromVisual(w).CompositionTarget.TransformFromDevice.Transform(screen-dragStart);
     if(!hasMoved&&delta.Length<3)return;
     hasMoved=true;
     var now=clock.Elapsed.TotalSeconds;
     var velocity=(screen-previous)/Math.Max(.008,now-dragStamp);
     pullX.target=Clamp(velocity.X/1250,-1,1);pullY.target=Clamp(velocity.Y/1250,-1,1);
     previous=screen;dragStamp=now;Wake();
     w.Left=oldWindow.X+delta.X;w.Top=oldWindow.Y+delta.Y;
   };
   w.LostMouseCapture+=delegate{if(drag&&!w.IsMouseCaptured)Release();};
   w.Deactivated+=delegate{if(drag||isDown)Release();};
   w.Closed+=delegate{CompositionTarget.Rendering-=Draw;};
 }
 void ChangeStrength(bool vivid){
   pref.strong=vivid;ClearFrames();SavePref();Repaint();
   if(MotionEnabled){press.v=16;Wake();}
 }
 void Glare(Point p){
   Aim(p,clock.Elapsed.TotalSeconds);if(MotionEnabled)Wake();else{slowX.Rest();slowY.Rest();DrawPrism();}
 }
 void Fade(bool enter){
   var fade=new DoubleAnimation(enter?1:0,TimeSpan.FromMilliseconds(enter?95:230));
   ((Grid)w.FindName("HoverLayer")).BeginAnimation(UIElement.OpacityProperty,fade);
   ((Grid)w.FindName("Colors")).BeginAnimation(UIElement.OpacityProperty,fade);
 }
 void Press(Point p){
   ux=Clamp((p.X/w.Width-.5)*2,-1,1);uy=Clamp((p.Y/displayHeight-.5)*2,-1,1);
   isDown=true;press.target=1;press.v=Math.Max(press.v,11);Wake();
 }
 void Release(){
   if(!isDown&&!drag)return;
   if(drag){
     drag=false;if(w.IsMouseCaptured)w.ReleaseMouseCapture();
     if(hasMoved){pref.follow=false;SavePref();Save();}
   }
   isDown=false;press.target=0;
   if(press.x<.52){press.x=.52;press.v=5;}else press.v=Math.Min(0,press.v);
   pullX.target=pullY.target=0;if(!hover)Fade(false);Wake();
 }
 void Wake(){
   if(!MotionEnabled){press.target=pullX.target=pullY.target=0;press.Rest();pullX.Rest();pullY.Rest();fold.Rest();ApplyMotion();return;}
   if(running)return;
   running=true;tick=clock.Elapsed.TotalSeconds;CompositionTarget.Rendering+=Draw;
 }
 void Draw(object sender,EventArgs e){
   double now=clock.Elapsed.TotalSeconds;
   if(isDown&&Mouse.LeftButton==MouseButtonState.Released)Release();
   if(now-glareTime>.044)speed.target=0;
   if(now-dragStamp>.055)pullX.target=pullY.target=0;
   phase+=Math.Min(.06,now-tick)*(.24+speed.x*.46);Integrate(Math.Min(.06,now-tick));tick=now;
   if(speed.Quiet&&speed.target==0&&Math.Abs(slowX.x-slowX.target)<.025&&Math.Abs(slowY.x-slowY.target)<.025&&press.Quiet&&pullX.Quiet&&pullY.Quiet&&fold.Quiet&&pullX.target==0&&pullY.target==0){
     slowX.Rest();slowY.Rest();speed.Rest();press.Rest();pullX.Rest();pullY.Rest();fold.Rest();
     running=false;CompositionTarget.Rendering-=Draw;
   }
   ApplyMotion();
 }
 void Integrate(double seconds){
   while(seconds>0){
     double h=Math.Min(1.0/240,seconds);seconds-=h;
     press.Step(h,isDown?34:28,isDown?.72:.34);
     pullX.Step(h,26,.45);pullY.Step(h,26,.45);fold.Step(h,21,.81);slowX.Step(h,43,.88);slowY.Step(h,43,.88);speed.Step(h,24,.82);
   }
 }
 void ApplyMotion(){
   double strength=pref.strong?1:.48;
   double p=Clamp(press.x,-.40,1.1)*strength;
   double x=Clamp(pullX.x,-1,1)*strength,y=Clamp(pullY.x,-1,1)*strength;
   double ax=Math.Abs(x),ay=Math.Abs(y);
   double sx=1-.039*p+.044*ax-.017*ay,sy=1-.055*p+.060*ay-.019*ax;
   double kx=(.013*ux*uy*p-.017*x)*340/displayHeight,ky=-.012*ux*uy*p-.016*y;
   double tx=3.8*ux*p-4.8*x,ty=4.4*uy*p-5*y;
   if(inFold){
     double u=Clamp(fold.x,0,1);PositionFold(u);
     double overshoot=Clamp(fold.x-u,-.04,.04);sx-=overshoot*.24;sy+=overshoot*.43;
     if(fold.Quiet){inFold=false;fold.Rest();PositionFold(fold.target);}
   }
   // Pivot about the visible content without invalidating layout as its height changes.
   double adjust=(OpenHeight+16-displayHeight)*.5;
   var matrix=new Matrix(sx,ky,kx,sy,tx+kx*adjust,ty+(sy-1)*adjust);
   if(stretch.Matrix!=matrix)stretch.Matrix=matrix;
   double wet=Clamp(Math.Abs(p)*1.12+(ax+ay)*.36,0,1);
   lens.Opacity=wet*(1-wide.Opacity);wideLens.Opacity=wet*wide.Opacity;
   shine.RadiusX=120-47*p+28*ax;shine.RadiusY=116-45*p+24*ay;
   DrawPrism();
 }
 void ToggleGraph(){
   BeginSlide(!pref.expand);saveWaiting=true;deferSave.Stop();deferSave.Start();
 }
}
