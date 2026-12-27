using System;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Media.Animation;
using System.Threading.Tasks;
using System.Linq;
using Microsoft.Win32;
using System.Windows.Interop;
using System.Collections.Generic;
using System.Web;
using System.Globalization;
using Microsoft.Web.WebView2.Core;
using Map=System.Collections.Generic.Dictionary<string,object>;

partial class Widget {
 static string Options=Path.Combine(Root,"Glass.json");
 public class Preferences{public bool plain=false,clear=false,strong=true,follow=true,expand=false,tokens=false;public string picture="";public int theme=0;}
 Preferences pref=new Preferences();
 int paintId;
 static double Clamp(double n,double min,double max){return Math.Max(min,Math.Min(n,max));}
 static byte Byte(double x){return (byte)Clamp(x,0,255);}
 static byte[] Artwork(int width,int height,int theme,byte[] picture,int pw,int ph){
   int size=width*height*4;
   byte[] dst=new byte[size];
   int[][] palettes={
     new[]{0x10172f,0x3679ab,0x71f4d5,0x4748ab,0x8f9eff},
     new[]{0x201332,0x984562,0xffb784,0x743eb0,0xfdb5d6},
     new[]{0x071623,0x29445d,0xc8dfed,0x254f67,0x7399aa}
   };
   int[] colors=palettes[theme%3];
   double cover=picture==null?1:Math.Max((double)width/pw,(double)height/ph);
   for(int row=0;row<height;row++){
     double y=(row+.5)/height;
     for(int col=0;col<width;col++){
       int i=(row*width+col)*4;
       double x=(col+.5)/width;
       double dx=Math.Max(0,Math.Abs(col+.5-width*.5)-(width*.5-49)),dy=Math.Max(0,Math.Abs(row+.5-height*.5)-(height*.5-49));
       double len=Math.Sqrt(dx*dx+dy*dy),d=49-len;
       if(d < -1)continue;
       double nx=dx/Math.Max(len,.01)*Math.Sign(x-.5),ny=dy/Math.Max(len,.01)*Math.Sign(y-.5);
       double bend=Math.Pow(Math.Max(0,1-d/24),2),edge=Math.Exp(-Math.Max(d,0)/6);
       double u=x-nx*bend*.048,v=y-ny*bend*.042;
       double wave=.30+.19*Math.Cos(4.2*u+.2)-.09*u;
       double s=v-wave;
       double aqua=Math.Exp(-Math.Abs(s)*9)*(.12+.88*u);
       double haze=Math.Exp(-5*(u-.93)*(u-.93)-14*(v-.14)*(v-.14));
       double lower=v-.88+.27*Math.Sin(3.8*u+.7);
       double lilac=Math.Exp(-Math.Abs(lower)*7)*(.84-.57*u);
       double streak=(Math.Exp(-Math.Abs(s)*100)*.47+Math.Exp(-Math.Abs(s-.025)*180)*.24+Math.Exp(-Math.Abs(s+.04)*46)*.23)*u;
       double tip=Math.Exp(-Math.Abs(lower)*135)*(.56-.4*u);
       double shine=Math.Pow(Math.Abs(nx*.58+ny*.82),4);
       double rim=(8+65*shine)*edge+Math.Exp(-Math.Pow((d-2)/1.1,2))*86-8*Math.Exp(-Math.Pow((d-9)/4,2));
       double shade=(.82-.34*Math.Exp(-Math.Pow((u-.25)/.44,2)))*(.98-.38*v);
       for(int c=0;c<3;c++){
         double f;
         if(picture==null){
           int k=c*8;
           f=((colors[0]>>k)&255)+((colors[1]>>k)&255)*haze*.58+((colors[2]>>k)&255)*(aqua*.74+streak)+((colors[3]>>k)&255)*lilac+((colors[4]>>k)&255)*tip;
           f=f*shade+8;
         }else{
           int sx=(int)Clamp((u-.5)*width/cover+pw*.5+(c-1)*bend*nx*3,0,pw-1);
           int sy=(int)Clamp((v-.5)*height/cover+ph*.5+(c-1)*bend*ny*3,0,ph-1);
           f=picture[(sy*pw+sx)*4+c]*(.35+.21*u)+((colors[0]>>(8*c))&255)*.55;
         }
         dst[i+c]=Byte(f+rim+(c==0?14:0)+bend*(1-c)*nx*36);
       }
       dst[i+3]=Byte(249*Clamp(d+.5,0,1));
     }
   }
   return dst;
 }
 static byte[] Texture(int height,Preferences options){
   int width=660;
   byte[] pixels=null;int pw=0,ph=0;
   if(!String.IsNullOrEmpty(options.picture)){
     var image=new BitmapImage();
     using(var f=File.OpenRead(options.picture)){
       image.BeginInit();image.CacheOption=BitmapCacheOption.OnLoad;image.DecodePixelWidth=850;image.StreamSource=f;image.EndInit();
     }
     var source=new FormatConvertedBitmap(image,PixelFormats.Pbgra32,null,0);
     pw=source.PixelWidth;ph=source.PixelHeight;
     pixels=new byte[checked(pw*ph*4)];source.CopyPixels(pixels,pw*4,0);
   }
   return Artwork(width,height,options.theme,pixels,pw,ph);
 }
 void BackgroundImage(BitmapSource source){((System.Windows.Controls.Image)w.FindName("Scene")).Source=source;}
 void Paint(){pref.clear=false;StyleClear();SavePref();ClearFrames();Repaint();}
 void SavePref(){if(!smoke)try{File.WriteAllText(Options,Json.Serialize(pref));}catch{Status("设置未保存");}}
 void Choose(){
   var picker=new OpenFileDialog{Title="选择挂件背景",Filter="图片|*.jpg;*.jpeg;*.png;*.bmp;*.webp"};
   if(picker.ShowDialog(w)!=true)return;
   pref.picture=picker.FileName;Paint();
 }
 void Place(bool force){
   if(docked||inFold||!force&&!pref.follow||w.WindowState!=WindowState.Normal||smoke||visible||!w.IsEnabled)return;
   Link.Box box;var handle=Link.Locate(out box);if(handle==IntPtr.Zero){if(force)Status("未找到可见的 ChatGPT 窗口");return;}
   var area=System.Windows.Forms.Screen.FromHandle(handle).WorkingArea;
   var src=PresentationSource.FromVisual(w);if(src==null)return;
   double scale=src.CompositionTarget.TransformToDevice.M11;
   double width=w.Width*scale, height=LogicalHeight*scale,pad=7*scale;
   double left=box.R+width+pad<=area.Right?box.R+pad:box.L-width-pad>=area.Left?box.L-width-pad:box.R-width-12*scale;
   double top=box.T+(left>=box.R||left<box.L?10:64)*scale;
   double x=Clamp(left,area.Left,area.Right-width)/scale,y=Clamp(top,area.Top,area.Bottom-height)/scale;
   if(Math.Abs(w.Left-x)>.6)w.Left=x;if(Math.Abs(w.Top-y)>.6)w.Top=y;
   if(!w.Topmost&&left<box.R&&left+width>box.L)Link.AboveChat(handle,new WindowInteropHelper(w).Handle);
 }
 void GlassMenu(ContextMenu menu){
   if(!smoke)try{pref=Json.Deserialize<Preferences>(File.ReadAllText(Options))??new Preferences();}catch{}
   var link=new MenuItem{Header="随 ChatGPT 启动",IsCheckable=true};
   var snap=new MenuItem{Header="跟随 ChatGPT 窗口",IsCheckable=true};
   link.Click+=delegate{try{Link.Enable(link.IsChecked);}catch{Status("无法更改启动项");}};
   snap.Click+=delegate{pref.follow=snap.IsChecked;SavePref();if(pref.follow)Place(true);};
   menu.Opened+=delegate{link.IsChecked=File.Exists(Link.Shortcut);snap.IsChecked=pref.follow;};
   menu.Items.Add(link);menu.Items.Add(snap);
   var backgrounds=new MenuItem{Header="更换背景"};
   string[] names={"极光海湾","晚霞","月岩","本地图片…"};
   for(int i=0;i<names.Length;i++){int ix=i;var m=new MenuItem{Header=names[i]};m.Click+=delegate{if(ix==3){Choose();return;}pref.picture="";pref.theme=ix;Paint();};backgrounds.Items.Add(m);}
   EnableMotion(menu);menu.Items.Add(backgrounds);menu.Items.Add(new Separator());
   B("Picture").Click+=delegate{Choose();};
   B("Fold").Click+=delegate{ToggleGraph();};
   B("Metric").Click+=delegate{pref.tokens=!pref.tokens;Chart();SavePref();};
   w.Loaded+=delegate{LayoutGlass();};
 }
 void LayoutGlass(){
   fold.x=fold.target=pref.expand?1:0;PositionFold(fold.x);Chart();Repaint();if(w.IsLoaded){Place(false);KeepOnScreen();}
 }
}

