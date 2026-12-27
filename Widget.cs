using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Security.Cryptography;
using System.Text;
using System.Threading.Tasks;
using System.Web.Script.Serialization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Markup;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using Microsoft.Web.WebView2.Core;
using Microsoft.Web.WebView2.Wpf;
using Map = System.Collections.Generic.Dictionary<string,object>;
partial class Widget {
 const string Home="https://sudocode.chat/dashboard/overview";
 static readonly string Root=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"SudoCodeMeter");
 static readonly string Secret=Path.Combine(Root,"key.bin");
 static readonly string Pos=Path.Combine(Root,"position");
 static readonly JavaScriptSerializer Json=new JavaScriptSerializer();
 static readonly HttpClient Http=new HttpClient(new HttpClientHandler{AllowAutoRedirect=false,UseCookies=false}){Timeout=TimeSpan.FromSeconds(18)};
 static string Resource(string name){using(var r=new StreamReader(typeof(Widget).Assembly.GetManifestResourceStream(name)))return r.ReadToEnd();}
 readonly Window w=(Window)XamlReader.Parse(Resource("Panel.xaml"));
 readonly Window site=new Window{Width=1050,Height=740,Title="SudoCode · https://sudocode.chat",WindowStartupLocation=WindowStartupLocation.CenterScreen,ShowActivated=false,ShowInTaskbar=false,Opacity=0};
 readonly WebView2 view=new WebView2();
 readonly DispatcherTimer timer=new DispatcherTimer{Interval=TimeSpan.FromSeconds(2)};
 readonly string script=Resource("read.js");
 bool closing,ready,busy,visible,signedOut,opening,failed,loading,smoke;
 int keyGeneration;
 DateTime started,next,last=DateTime.MinValue;
 string status="连接中…";
 Button B(string name){return (Button)w.FindName(name);}
 TextBlock T(string name){return (TextBlock)w.FindName(name);}
 void Status(string s,bool ok=false){
   status=T("State").Text=s;
   ((System.Windows.Shapes.Ellipse)w.FindName("Dot")).Fill=(Brush)new BrushConverter().ConvertFromString(ok?"#67EBC1":"#F5B968");
 }
 void ResetValues(){
   stats=null;Chart();
   T("Balance").Text=T("Requests").Text=T("Used").Text="—";
   last=DateTime.MinValue; B("Connect").Visibility=Visibility.Visible;
 }
 void Populate(string[] v){
   T("Balance").Text=v[0];T("Used").Text=v[1];T("Requests").Text=v[2];
   B("Connect").Visibility=Visibility.Collapsed;
   last=DateTime.Now;Status("更新于 "+last.ToString("HH:mm:ss")+"  ·  2 分钟刷新",true);
 }
 void Problem(string reason){
   failed=true;stale=true;Chart();
   Status(last==DateTime.MinValue?reason:"旧数据 "+last.ToString("HH:mm")+" · "+reason);
 }
 void SetPin(bool value){
   w.Topmost=value; B("Pin").Foreground=value?Brushes.Aquamarine:Brushes.LightSteelBlue;
   B("Pin").ToolTip=value?"取消置顶":"置顶";
 }
 void Save(){
   if(smoke)return;
   try{File.WriteAllLines(Pos,new[]{w.Left.ToString(CultureInfo.InvariantCulture),w.Top.ToString(CultureInfo.InvariantCulture),w.Topmost.ToString()});}catch{}
 }
 void Setup(){
   var screen=SystemParameters.WorkArea;
   w.Left=Math.Max(screen.Left,screen.Right-w.Width-24);w.Top=screen.Top+36;
   try{var p=File.ReadAllLines(Pos);double x=double.Parse(p[0],CultureInfo.InvariantCulture),y=double.Parse(p[1],CultureInfo.InvariantCulture);
     if(screen.Contains(new Rect(x+8,y+8,w.Width-16,LogicalHeight-16))){w.Left=x;w.Top=y;}SetPin(bool.Parse(p[2]));}catch{}
   B("Pin").Click+=delegate{SetPin(!w.Topmost);Save();};
   B("Refresh").Click+=delegate{Refresh();};
   B("Connect").Click+=delegate{ShowSite(true);};
   B("Dash").Click+=delegate{ShowSite(false);};
   B("Key").Click+=delegate{EditKey();};
   var menu=new ContextMenu();GlassMenu(menu);InitOrb(menu);
   Action<string,Action> add=(title,run)=>{var m=new MenuItem{Header=title};m.Click+=delegate{run();};menu.Items.Add(m);};
   add("打开账户概览",()=>ShowSite(true));
   add("关联或移除 Key",EditKey);
   add("隐藏到任务栏",()=>w.WindowState=WindowState.Minimized);
   add("退出挂件",()=>w.Close());
   w.ContextMenu=menu;B("More").Click+=delegate{menu.PlacementTarget=B("More");menu.IsOpen=true;};
   site.Content=view;
   site.Closing+=(o,e)=>{if(!closing){e.Cancel=true;HideSite();}};
   w.Closing+=delegate{closing=true;};w.Closed+=delegate{closing=true;Save();timer.Stop();view.Dispose();site.Close();Application.Current.Shutdown();};
   timer.Tick+=async delegate{if(pref.follow && Mouse.LeftButton!=MouseButtonState.Pressed)Place(false);if(DateTime.UtcNow>=next){Refresh();}await Read();};
   w.ContentRendered+=async delegate{await Init();};
 }
 async Task Init(){
   if(ready||opening)return;
   opening=true;Status("正在连接 SudoCode…");
   try {
     site.Show();
     var env=await CoreWebView2Environment.CreateAsync(null,smoke?Path.GetFullPath("test-profile"):Path.Combine(Root,"Browser"));
     await view.EnsureCoreWebView2Async(env);
     var core=view.CoreWebView2;
     core.Settings.IsPasswordAutosaveEnabled=false;
     core.Settings.IsGeneralAutofillEnabled=false;
     core.Settings.IsWebMessageEnabled=false;
     core.WebResourceResponseReceived+=Receive;
     core.NavigationStarting+=(o,e)=>{Uri uri;if(!Uri.TryCreate(e.Uri,UriKind.Absolute,out uri)||uri.Scheme!="https"){e.Cancel=true;return;}
       epoch++;stale=stats!=null;Chart();loading=true;failed=false;started=DateTime.UtcNow;
       site.Title="SudoCode   ·   https://"+uri.Host;
     };
     core.NavigationCompleted+=(o,e)=>{loading=false;if(!e.IsSuccess)Problem("连接失败，点击刷新");};
     core.PermissionRequested+=(o,e)=>e.State=CoreWebView2PermissionState.Deny;
     core.DownloadStarting+=(o,e)=>e.Cancel=true;
     core.NewWindowRequested+=(o,e)=>{e.Handled=true;if(visible&&e.Uri.StartsWith("https://",StringComparison.OrdinalIgnoreCase))core.Navigate(e.Uri);};
     ready=true;
     site.Hide();
     if(smoke){
       string cards="";
       string[] parts={"当前余额","¥ 18.60","历史使用情况","¥ 20.85","请求计数","2,078"};
       for(int j=0;j<6;j+=2)cards+="<div class='group flex flex-col'><div><div><span>"+parts[j]+"</span></div></div><div><div class='font-mono tabular-nums'>"+parts[j+1]+"</div></div></div>";
       var fixture="(()=>{ document.body.innerHTML="+Json.Serialize(cards)+";return "+script.Replace("location.origin","'https://sudocode.chat'").Replace("location.pathname","'/dashboard/overview'")+"})()";
       var res=await view.ExecuteScriptAsync(fixture);
       File.WriteAllText("smoke.txt",res+"\n");
     }
     Refresh();timer.Start();
   } catch {site.Hide();Status("浏览器初始化失败，请重试");}
   finally{opening=false;}
 }
 async void ShowSite(bool overview){
   if(!ready)await Init();
   if(!ready)return;
   if(!visible){site.Opacity=1;site.ShowInTaskbar=true;site.ShowActivated=true;site.Show();visible=true;}
   site.WindowState=WindowState.Normal;site.Activate();
   if((overview&&!signedOut)||failed||view.CoreWebView2.Source=="about:blank"){failed=false;view.CoreWebView2.Navigate(Home);}
 }
 void HideSite(){
   visible=false;site.Hide();
   if(ready&&!signedOut)Refresh();
 }
 void Refresh(){
   next=DateTime.UtcNow.AddMinutes(2);
   if(!ready){InitLater();return;}
   if(!smoke)FetchKey();
   if(visible)return;
   if(signedOut && DateTime.UtcNow-started<TimeSpan.FromSeconds(4))return;
   failed=false;started=DateTime.UtcNow;Status(last==DateTime.MinValue?"正在连接…":"刷新中 · 上次 "+last.ToString("HH:mm:ss"));
   try{view.CoreWebView2.Navigate(Home);}catch{Problem("请重启挂件");}
 }
 async void InitLater(){await Init();}
 async Task Read(){
   if(loading&&!visible&&!failed&&DateTime.UtcNow-started>TimeSpan.FromSeconds(50)){Problem("连接超时，请刷新");return;}
   if(busy||!ready||loading||failed||closing)return;
   busy=true;
   try{
     var uri=new Uri(view.CoreWebView2.Source);
     if(uri.GetLeftPart(UriPartial.Authority)!="https://sudocode.chat"){
       if(!visible&&DateTime.UtcNow-started>TimeSpan.FromSeconds(12))Problem("请打开控制台");return;
     }
     if(uri.AbsolutePath.StartsWith("/sign-in")||uri.AbsolutePath=="/otp"){
       signedOut=true;ResetValues();Status("请在挂件中登录");return;
     }
     if(!uri.AbsolutePath.StartsWith("/dashboard")){
       if(!visible&&DateTime.UtcNow-started>TimeSpan.FromSeconds(18))Problem("请打开控制台");return;
     }
     if(!signedOut && last!=DateTime.MinValue && last.ToUniversalTime()>=started)return;
     if(DateTime.UtcNow-started<TimeSpan.FromSeconds(2))return;
     var result=await view.ExecuteScriptAsync(script);
     if(closing||loading)return;
     if(result=="null"||string.IsNullOrEmpty(result)){
       if(DateTime.UtcNow-started>TimeSpan.FromSeconds(45)&&!visible)Problem("未读到数据，请刷新");
       return;
     }
     var values=Json.Deserialize<string[]>(result);
     if(values!=null&&values.Length==3){
       bool login=signedOut;signedOut=false;
       Populate(values);
       if(login&&visible){visible=false;site.Hide();}
     }
   }catch{if(!closing)Problem("读取失败，点击刷新");}
   finally{busy=false;}
 }
 static string Parse(string raw){
   var root=Json.Deserialize<Map>(raw);
   if(!object.Equals(root["success"],true))throw new Exception();
   var data=(Map)root["data"];var token=(Map)data["token"];
   foreach(string field in new[]{"unlimited","unlimited_quota"})if(token.ContainsKey(field)&&object.Equals(token[field],true))return "无限额";
   decimal number;
   if(token.ContainsKey("remaining")&&decimal.TryParse(Convert.ToString(token["remaining"],CultureInfo.InvariantCulture),NumberStyles.Float,CultureInfo.InvariantCulture,out number))
     return "¥ "+number.ToString("#,##0.00##",CultureInfo.InvariantCulture);
   return "未提供额度";
 }
 static async Task<string> Query(string key){
   using(var req=new HttpRequestMessage(HttpMethod.Get,"https://api.sudocode.chat/api/account/balance")){
     req.Headers.Authorization=new AuthenticationHeaderValue("Bearer",key);
     using(var response=await Http.SendAsync(req)){
       response.EnsureSuccessStatusCode();return Parse(await response.Content.ReadAsStringAsync());
     }
   }
 }
 async void FetchKey(){
   int id=++keyGeneration;if(!File.Exists(Secret))return;
   B("Key").Content="查询中…";
   try{
     var bytes=ProtectedData.Unprotect(File.ReadAllBytes(Secret),null,DataProtectionScope.CurrentUser);
     string key=Encoding.UTF8.GetString(bytes);Array.Clear(bytes,0,bytes.Length);
     string result=await Query(key);
     if(id==keyGeneration)B("Key").Content=result;
   }catch{if(id==keyGeneration)B("Key").Content="查询失败 · 检查 Key";}
 }
 void EditKey(){
   var p=new StackPanel{Margin=new Thickness(22)};
   var dlg=new Window{Owner=w,Title="关联 SudoCode Key",Width=410,SizeToContent=SizeToContent.Height,WindowStartupLocation=WindowStartupLocation.CenterScreen,Content=p,ResizeMode=ResizeMode.NoResize,FontFamily=new FontFamily("Microsoft YaHei UI")};
   p.Children.Add(new TextBlock{Text="输入 SudoCode API Key",FontSize=17,FontWeight=FontWeights.SemiBold});
   p.Children.Add(new TextBlock{Text="每 2 分钟仅向 api.sudocode.chat 查询余额。Key 由当前 Windows 用户加密保存。请确认与控制台属于同一账户。",Margin=new Thickness(0,10,0,14),TextWrapping=TextWrapping.Wrap});
   var pass=new PasswordBox{Padding=new Thickness(7),MaxLength=512};p.Children.Add(pass);
   var note=new TextBlock{Text="可单独查询 Key 额度。请求次数来自账户概览。",Margin=new Thickness(0,10,0,14)};p.Children.Add(note);
   var actions=new StackPanel{Orientation=Orientation.Horizontal,HorizontalAlignment=HorizontalAlignment.Right};p.Children.Add(actions);
   var clear=new Button{Content="移除本地 Key",Padding=new Thickness(12,6,12,6),IsEnabled=File.Exists(Secret)};
   var ok=new Button{Content="验证并保存",Padding=new Thickness(12,6,12,6),Margin=new Thickness(10,0,0,0),IsDefault=true};
   actions.Children.Add(clear);actions.Children.Add(ok);
   clear.Click+=delegate{try{File.Delete(Secret);keyGeneration++;B("Key").Content="＋ 关联 Key";dlg.Close();}catch{note.Text="移除失败，请检查目录权限。";}};
   ok.Click+=async delegate{
     string k=pass.Password.Trim();
     if(!System.Text.RegularExpressions.Regex.IsMatch(k,@"^sk-[a-zA-Z0-9._\-]{8,}$")){note.Text="请检查 Key 格式，需以 sk- 开头。";return;}
     actions.IsEnabled=pass.IsEnabled=false;note.Text="正在验证…";
     try{string val=await Query(k);if(!dlg.IsVisible)return;
       File.WriteAllBytes(Secret,ProtectedData.Protect(Encoding.UTF8.GetBytes(k),null,DataProtectionScope.CurrentUser));
       keyGeneration++;B("Key").Content=val;dlg.Close();
     }catch{note.Text="验证或保存失败，请检查网络和 Key。";actions.IsEnabled=pass.IsEnabled=true;}
   };
   dlg.ContentRendered+=delegate{pass.Focus();};dlg.ShowDialog();pass.Clear();
 }
 void Render(string file){
   var surface=(FrameworkElement)w.Content;
   surface.Measure(new Size(w.Width,w.Height));surface.Arrange(new Rect(0,0,w.Width,w.Height));surface.UpdateLayout();
   var bmp=new RenderTargetBitmap((int)w.Width*2,(int)LogicalHeight*2,192,192,PixelFormats.Pbgra32);bmp.Render(surface);
   var png=new PngBitmapEncoder();png.Frames.Add(BitmapFrame.Create(bmp));using(var f=File.Create(file))png.Save(f);
 }
 static System.Threading.Mutex mutex;
 [STAThread]static int Main(string[] args){
   var app=new Application{ShutdownMode=ShutdownMode.OnExplicitShutdown};
   bool test=args.Length>0&&args[0]=="--test";
   try{
     if(!test){bool fresh;mutex=new System.Threading.Mutex(true,@"Local\SudoCodeMeterWidget",out fresh);if(!fresh)return 0;}
     var widget=new Widget();
     if(test){
       widget.smoke=true;widget.EnableMotion(new ContextMenu());widget.PositionFold(0);widget.BackgroundImage(Surface(648,widget.pref));widget.Render("start.png");
       widget.Populate(new[]{"¥ 128.46","¥ 371.54","12,806"});
       widget.B("Key").Content=Parse("{\"success\":true,\"data\":{\"token\":{\"remaining\":53.41}}}");
       widget.Status("演示数据 · 非真实账户",true);widget.Demo();if(args.Length>1)widget.CreateDemo();
       if(Parse("{\"success\":true,\"data\":{\"token\":{\"remaining\":0}}}")!="¥ 0.00")throw new Exception("zero");
       widget.Problem("连接失败");if(!widget.status.StartsWith("旧数据"))throw new Exception("offline");
       widget.ResetValues();if(widget.T("Balance").Text!="—")throw new Exception("logout");
       return 0;
     }
     widget.smoke=args.Length>0&&args[0]=="--smoke";
     if(widget.smoke){
       widget.w.Opacity=0;widget.w.ShowInTaskbar=false;
       var probe=new DispatcherTimer{Interval=TimeSpan.FromSeconds(1)};int age=0;
       probe.Tick+=delegate{
         age++;
         if(widget.signedOut||age>36||widget.failed){
           File.AppendAllText("smoke.txt",widget.status+" "+widget.ready+" "+widget.signedOut+"\n");
           probe.Stop();widget.w.Close();
         }
       };probe.Start();
     }
     Directory.CreateDirectory(Root);widget.Setup();app.Run(widget.w);GC.KeepAlive(mutex);return 0;
   }catch(Exception e){if(test)File.WriteAllText("check.txt",e.ToString());else MessageBox.Show("启动失败，请将挂件与配套 DLL 放在同一目录，并检查 Edge WebView2。","SudoCode");return 1;}
 }
}


