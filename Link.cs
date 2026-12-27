using System;
using System.IO;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Threading;
internal static class Link {
 internal static string Folder=AppDomain.CurrentDomain.BaseDirectory;
 internal static string Shortcut=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Startup),"SudoCode - ChatGPT.lnk");
 internal static string Watcher=Path.Combine(Folder,"SudoCodeLink.exe");
 internal static string Meter=Path.Combine(Folder,"SudoCode.exe");
 internal static void Enable(bool enabled){
   if(!enabled){File.Delete(Shortcut);return;}
   if(!File.Exists(Watcher))throw new FileNotFoundException();
   dynamic shell=Activator.CreateInstance(Type.GetTypeFromProgID("WScript.Shell"));
   dynamic lnk=shell.CreateShortcut(Shortcut);
   lnk.TargetPath=Watcher;lnk.WorkingDirectory=Folder;lnk.Description="ChatGPT 打开后启动 SudoCode 用量挂件";lnk.Save();
   Process.Start(Watcher);
 }
 [StructLayout(LayoutKind.Sequential)] internal struct Box {public int L,T,R,B;}
 [DllImport("user32.dll")] static extern bool GetWindowRect(IntPtr hwnd,out Box rect);
 [DllImport("user32.dll")] static extern bool IsIconic(IntPtr hwnd);
 [DllImport("user32.dll")] static extern bool IsWindowVisible(IntPtr hwnd);
 [DllImport("user32.dll")] static extern IntPtr GetForegroundWindow();
 [DllImport("user32.dll")] static extern bool SetWindowPos(IntPtr hwnd,IntPtr after,int x,int y,int cx,int cy,uint flags);
 internal static void AboveChat(IntPtr chat,IntPtr panel){
   if(GetForegroundWindow()==chat)SetWindowPos(panel,IntPtr.Zero,0,0,0,0,0x0013);
 }
 internal static IntPtr Locate(out Box rect){
   rect=new Box();IntPtr best=IntPtr.Zero,foreground=GetForegroundWindow();long max=0;
   foreach(Process p in Process.GetProcessesByName("ChatGPT"))using(p)try{
     IntPtr h=p.MainWindowHandle;Box b;
     if(h==IntPtr.Zero||!IsWindowVisible(h)||IsIconic(h)||!GetWindowRect(h,out b))continue;
     if(b.R-b.L<240||b.B-b.T<150)continue;
     long size=(long)(b.R-b.L)*(b.B-b.T);
     if(h==foreground)size+=1000000000;
     if(size>max){best=h;rect=b;max=size;}
   }catch(InvalidOperationException){}catch(System.ComponentModel.Win32Exception){}
   return best;
 }
#if WATCHER
 [STAThread]static int Main(string[] args){
   if(args.Length==1&&args[0]=="--enable"){try{Enable(true);return 0;}catch{return 1;}}
   bool first;
   using(var guard=new Mutex(true,@"Local\SudoCodeWindowLink",out first)){
     if(!first)return 0;
     IntPtr previous=IntPtr.Zero;
     while(File.Exists(Shortcut)&&File.Exists(Meter)){
       try{
         Box rect;var current=Locate(out rect);
         if(current!=IntPtr.Zero&&current!=previous){
           Mutex other;
           if(Mutex.TryOpenExisting(@"Local\SudoCodeMeterWidget",out other))other.Dispose();
           else Process.Start(new ProcessStartInfo(Meter,"--linked"){WorkingDirectory=Folder,UseShellExecute=false});
         }
         previous=current;
       }catch(Exception){}
       Thread.Sleep(3000);
     }
   }
   return 0;
 }
#endif
}
