using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Threading.Tasks;

partial class Widget {
 // Map the bevel normal separately for each wavelength. Interior content stays in WPF.
 static BitmapSource Lens(byte[] input,int h,bool strong,bool pressed){
   const int width=660;
   if(!strong&&!pressed)return Frame(input,h);
   byte[] pixels=(byte[])input.Clone();
   double depth=strong?(pressed?97:67):35;
   double reach=strong?(pressed?65:49):31;
   double fringe=strong?(pressed?8:4):2;
   for(int y=0;y<h;y++){
     double vy=y+.5-h*.5,dy=Math.Max(0,Math.Abs(vy)-h*.5+49);
     for(int x=0;x<width;x++){
       double vx=x+.5-width*.5,dx=Math.Max(0,Math.Abs(vx)-width*.5+49);
       double len=Math.Sqrt(dx*dx+dy*dy);
       double d=49-len;
       double nx=dx/Math.Max(.001,len)*Math.Sign(vx),ny=dy/Math.Max(.001,len)*Math.Sign(vy);
       if(len<.001){
         if(width*.5-Math.Abs(vx)<h*.5-Math.Abs(vy)){nx=Math.Sign(vx);d=width*.5-Math.Abs(vx);}
         else{ny=Math.Sign(vy);d=h*.5-Math.Abs(vy);}
       }
       if(d<0||d>=reach)continue;
       double r=Math.Max(0,1-d/reach);
       double bend=r*r*(1.1-.1*r);
       double tilt=.5+.5*Math.Cos(.016*x+.011*y+nx-ny);
       double gloss=.37+.63*Math.Pow(Math.Abs(.62*nx+.7846*ny),2);
       double light=.37+.63*tilt;
       double offset=depth*bend*(.7+.3*tilt);
       double spectral=fringe*bend*(.72+.28*gloss);
       int i=(y*width+x)*4;
       double white=114*gloss*Math.Exp(-Math.Pow((d-1.6)/1.4,2));
       double body=17*bend+29*gloss*Math.Exp(-d/8);
       for(int channel=0;channel<3;channel++){
         int side=1-channel;
         double dist=offset+side*spectral;
         double u=Clamp(x-dist*nx,0,width-1.01),v=Clamp(y-dist*ny,0,h-1.01);
         int ix=(int)u,iy=(int)v,j=(iy*width+ix)*4+channel;
         double fx=u-ix,fy=v-iy;
         double sample=(input[j]*(1-fx)+input[j+4]*fx)*(1-fy)+(input[j+width*4]*(1-fx)+input[j+width*4+4]*fx)*fy;
         double locus=.5+.5*Math.Cos(.015*x-.017*y+ny*1.5);
         double separation=(channel==0?1:(channel==1?.52:-1));
         double crest=d-(strong?6.6:4.8)-(pressed?3:0)-separation*(strong?3.7:1.4)*(.55+.45*light)+2.2*locus;
         double prism=(strong?40:16)*Math.Exp(-crest*crest*.20)*light*(.43+.57*gloss)*(.35+.65*locus);
         double inner=(strong?22:9)*Math.Exp(-Math.Pow((d-15-4*tilt+side*2)/2.7,2))*tilt;
         pixels[i+channel]=Byte(sample*(1-.21*bend)+white+body+prism+inner+side*9*bend);
       }
     }
   }
   return Frame(pixels,h);
 }
 static BitmapSource Frame(byte[] pixels,int h){
   var bmp=BitmapSource.Create(660,h,192,192,PixelFormats.Bgra32,null,pixels,660*4);
   bmp.Freeze();return bmp;
 }
 class Pair{public BitmapSource normal,down;public byte[] tex;}
 Pair[] cache=new Pair[2];
 void ClearFrames(){cache=new Pair[2];}
 void SetPair(int index,Pair pair){
   cache[index]=pair;
   if(index==0){scene.Source=pair.normal;lens.Source=pair.down;}else{wide.Source=pair.normal;wideLens.Source=pair.down;}
   if(cache[1-index]==null){if(index==0){wide.Source=pair.normal;wideLens.Source=pair.down;}else{scene.Source=pair.normal;lens.Source=pair.down;}}
 }
 async void Repaint(){
   int first=pref.expand?1:0,id=++paintId;
   if(pref.clear)return;
   var settings=Json.Deserialize<Preferences>(Json.Serialize(pref));
   try{
     foreach(var index in new[]{first,1-first}){
       if(cache[index]!=null)continue;
       int height=index==1?980:648;
       var both=await Task.Run(()=>MakeFrames(height,settings));
       if(closing||id!=paintId)return;
       SetPair(index,both);
     }
   }catch{
     if(id==paintId&&!string.IsNullOrEmpty(pref.picture)){
       pref.picture="";ClearFrames();SavePref();Repaint();Status("无法读取图片，已恢复默认背景");
     }
   }
 }
 static Pair MakeFrames(int height,Preferences options){
   var input=Texture(height,options);
   var pair=new Pair{normal=Lens(input,height,options.strong,false),down=Lens(input,height,options.strong,true),tex=new byte[height*2640]};pair.normal.CopyPixels(pair.tex,2640,0);return pair;
 }
 static BitmapSource Surface(int height,Preferences options){
   return Lens(Texture(height,options),height,options.strong,false);
 }
}
