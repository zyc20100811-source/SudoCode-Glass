using System;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Controls;

partial class Widget{
 const int W=166,H=134;
 readonly byte[] water=new byte[W*H*4];
 readonly WriteableBitmap patch=new WriteableBitmap(W,H,96,96,PixelFormats.Bgra32,null);
 readonly double[] randomField=MakeField();
 static double[] MakeField(){
   var rng=new Random();var values=new double[4096];
   for(int i=0;i<values.Length;i++)values[i]=2*rng.NextDouble()-1;
   return values;
 }
 double Noise(double x,double y){
   int ix=(int)Math.Floor(x),iy=(int)Math.Floor(y);
   x-=ix;y-=iy;x*=x*(3-2*x);y*=y*(3-2*y);
   int a=(iy&63)*64,b=((iy+1)&63)*64,c=ix&63,d=(ix+1)&63;
   return (randomField[a+c]*(1-x)+randomField[a+d]*x)*(1-y)+(randomField[b+c]*(1-x)+randomField[b+d]*x)*y;
 }
 double phase;
 void DrawPrism(){
   if(!tracking)return;
   double move=Clamp(speed.x,0,1),power=pref.strong?1:.55;
   double dx=Clamp((slowX.target-slowX.x)*.48,-16,16),dy=Clamp((slowY.target-slowY.x)*.48,-16,16);
   double px=slowX.x+dx,py=slowY.x+dy;
   double tall=displayHeight-16;
   int left=(int)Math.Round(px-W*.5),top=(int)Math.Round(py-H*.5);
   spectrumOffset.X=left;spectrumOffset.Y=top;
   var p=cache[drawn>.5?1:0];
   bool clear=pref.clear;
   if(clear&&pref.plain||!clear&&p==null){spectrum.Opacity=0;}
   else{
     double sy=clear?1:p.normal.PixelHeight/tall;
     double stretch=1+.21*move;
     double force=power*(.76+.45*move+.28*Clamp(press.x,0,1));
     // Smooth the displacement field in space and advect it with the pointer.
     for(int j=0;j<H;j++){
       double y=j+top,v=(j-H*.5)/62;
       for(int i=0;i<W;i++){
         int offset=(j*W+i)*4;
         double x=i+left,u=(i-W*.5)/76, k=1-u*u-v*v;
         if(k<=0||x<0||x>=330||y<0||y>=tall){water[offset+3]=0;continue;}
         double a=x*.033+phase,b=y*.033-phase*.57;
         double n=Noise(a,b),m=Noise(b+27,a+17);
         double f=(.6+.4*k)*force;
         double du=(u*41+n*19+dx*.72)*f*stretch,dv=(v*36+m*19+dy*.68)*f;
         double edge=Math.Min(Math.Min(x,330-x),Math.Min(y,tall-y));
         double light=Clamp((n*.64+m*.36+.32*u-.35*v-.31)*2,0,1);
         double slope=Clamp(1-edge/22,0,1);
         double glow=force*(light*light*78+9+34*slope);
         if(clear){
           double boundary=Math.Min(edge,Math.Min(Math.Abs(y-229),Math.Abs(y-235)));
           double glint=Clamp(1-boundary/14,0,1);
           water[offset]=255;water[offset+1]=Byte(235+15*n);water[offset+2]=Byte(226+22*m);
           water[offset+3]=y>229&&y<235?(byte)0:Byte(k*k*force*(16+light*light*54+85*glint*glint));
           continue;
         }
         double chroma=.037+.08*light+.095*slope;
         for(int c=0;c<3;c++){
           double ratio=1+(c-1)*chroma;
           double xx=Clamp(x*2-du*ratio,2,657),yy=Clamp(y*sy-dv*ratio,2,p.normal.PixelHeight-3);
           int sx=(int)xx,row=(int)yy,index=(row*660+sx)*4+c;
           var tex=p.tex;
           double fx=xx-sx,fy=yy-row;
           double sample=(tex[index]*(1-fx)+tex[index+4]*fx)*(1-fy)+(tex[index+2640]*(1-fx)+tex[index+2644]*fx)*fy;
           water[offset+c]=Byte(sample+glow*(1+.08*(1-c)));
         }
         water[offset+3]=Byte(248*k*k*(3-2*k)*Clamp(edge/4,0,1));
       }
     }
     patch.WritePixels(new Int32Rect(0,0,W,H),water,W*4,0);spectrum.Opacity=1;
   }
   double scale=OpenHeight/tall;
   double jitter=Noise(px*.018+phase,py*.018)*15;
   shine.Center=shine.GradientOrigin=new Point(px+jitter,py+dy);
   halo.Center=halo.GradientOrigin=new Point(px+dx,(py+dy)*scale);
   double split=(6+move*11)*power;
   rimCold.Center=rimCold.GradientOrigin=new Point(px+split+jitter,(py-split)*scale);
   rimWarm.Center=rimWarm.GradientOrigin=new Point(px-split,(py+split+jitter)*scale);
   halo.RadiusY=110*scale;rimWarm.RadiusY=rimCold.RadiusY=87*scale;
 }
 void Cards(){
   bool on=pref.clear&&!pref.plain;
   ((Grid)w.FindName("TopLayer")).RenderTransform=new TranslateTransform(0,on?-5:0);
   B("Fold").RenderTransform=new TranslateTransform(0,on?6:0);
   ((Grid)w.FindName("Colors")).Visibility=on?Visibility.Hidden:Visibility.Visible;
   var stack=(Grid)w.FindName("Notifications");
   stack.Visibility=on?Visibility.Visible:Visibility.Hidden;
   if(on){
     frame.Background=Brushes.Transparent;frame.BorderBrush=Brushes.Transparent;
     ((Border)w.FindName("Summary")).BorderBrush=Brushes.Transparent;
     ((Border)graph).BorderBrush=Brushes.Transparent;
     B("Fold").Background=ColorOf("#01000000");
   }else{
     ((Border)w.FindName("Summary")).BorderBrush=ColorOf("#36DCFAFF");
     ((Border)graph).BorderBrush=ColorOf("#34F3FFFF");
   }
   ColorsForText(on);
 }
 void ColorsForText(bool on){
   T("Balance").Foreground=on?Brushes.White:ColorOf("#AAFFE4");
   B("Key").Foreground=on?Brushes.White:ColorOf("#ADFFE8");
 }
 readonly RectangleGeometry cardSize=new RectangleGeometry(new Rect(.5,235.5,329,88),26,26);
 void SetupCards(ContextMenu menu){
   ((System.Windows.Shapes.Path)w.FindName("LowerCard")).Data=cardSize;
   var pure=new MenuItem{Header="纯透明 · 无底色",IsCheckable=true};
   menu.Items.Add(pure);
   menu.Opened+=delegate{pure.IsChecked=pref.clear&&pref.plain;};
   pure.Click+=delegate{pref.clear=pure.IsChecked;pref.plain=pref.clear;StyleClear();SavePref();if(!pref.clear)Repaint();};
 }
}

