/* SPDX-License-Identifier: GPL-3.0-only */
using System;
using System.IO;
using System.Diagnostics;
using System.Net;
using System.Net.Sockets;
using System.Net.WebSockets;
using System.Threading;
using System.Text;
using System.Web.Script.Serialization;
using System.Runtime.InteropServices;
class Skin {
 static string appId;
 static string Resource(string name){
 using(var r=new StreamReader(typeof(Skin).Assembly.GetManifestResourceStream(name),Encoding.UTF8))return r.ReadToEnd();
 }
 [DllImport("user32.dll")] static extern bool DestroyIcon(IntPtr icon);
 static System.Drawing.Icon ThemeIcon(){
 if(File.Exists("avatar.png")){
 try{
 using(var img=System.Drawing.Image.FromFile("avatar.png"))
 using(var bmp=new System.Drawing.Bitmap(img,32,32)){
 var h=bmp.GetHicon();
 try{return (System.Drawing.Icon)System.Drawing.Icon.FromHandle(h).Clone();}finally{DestroyIcon(h);}
 }
 }catch(Exception){Console.WriteLine("头像无法作为图标，使用默认图标。");}
 }
 if(File.Exists("PanelTheme.ico")){
 try{return new System.Drawing.Icon("PanelTheme.ico",32,32);}
 catch(Exception){Console.WriteLine("无法读取 PanelTheme.ico，使用默认图标。");}
 }
 return System.Drawing.Icon.ExtractAssociatedIcon(System.Reflection.Assembly.GetExecutingAssembly().Location);
 }
 [DllImport("user32.dll")] static extern bool SetForegroundWindow(IntPtr h);
 [DllImport("user32.dll")] static extern bool IsIconic(IntPtr h);
 [DllImport("user32.dll")] static extern bool IsWindowVisible(IntPtr h);
 static void Activate(Process app){
 if(app.HasExited)return;
 app.Refresh();var current=app.MainWindowHandle;
 if(current!=IntPtr.Zero && IsWindowVisible(current)&&!IsIconic(current)&&SetForegroundWindow(current))return;
 Process.Start(new ProcessStartInfo(Environment.GetFolderPath(Environment.SpecialFolder.Windows)+@"\explorer.exe",@"shell:AppsFolder\"+appId){UseShellExecute=false});
 }
 static void Tray(Process app,IntPtr h,System.Drawing.Icon icon){
 using(var tray=new System.Windows.Forms.NotifyIcon())
 using(var menu=new System.Windows.Forms.ContextMenuStrip())
 using(var timer=new System.Windows.Forms.Timer()){
 DateTime last=DateTime.MinValue;
 Action show=delegate{
 if(app.HasExited||(DateTime.UtcNow-last).TotalSeconds<2)return;
 last=DateTime.UtcNow;
 ThreadPool.QueueUserWorkItem(delegate{
 try{Activate(app);}
 catch(Exception ex){Console.WriteLine(ex.GetType().Name);}
 });};
 tray.Icon=icon;tray.Text="PanelTheme Windows v1.0.0 · 打开窗口";
 tray.MouseClick+=(s,e)=>{if(e.Button==System.Windows.Forms.MouseButtons.Left)show();};
 menu.Items.Add("打开应用窗口",null,(s,e)=>show());
 menu.Items.Add("移除主题托盘图标",null,(s,e)=>System.Windows.Forms.Application.ExitThread());
 tray.ContextMenuStrip=menu;timer.Interval=750;
 timer.Tick+=(s,e)=>{if(app.HasExited)System.Windows.Forms.Application.ExitThread();};
 timer.Start();tray.Visible=true;
 try{System.Windows.Forms.Application.Run();}finally{tray.Visible=false;}
 }}
 [DllImport("user32.dll")] static extern IntPtr SendMessageTimeout(IntPtr h,uint m,IntPtr w,IntPtr l,uint flags,uint timeout,out IntPtr r);
 static string Query(string exe,string args){
 var p=Process.Start(new ProcessStartInfo(exe,args){UseShellExecute=false,CreateNoWindow=true,RedirectStandardOutput=true});
 return p.StandardOutput.ReadToEnd().Trim();}
 [STAThread] static void Main(){try{Run();}catch(Exception e){Console.WriteLine(e.Message);Console.WriteLine("若已启动，请完全退出 Codex 后从原入口打开。按回车关闭。");Environment.ExitCode=1;if(!Console.IsInputRedirected)Console.ReadLine();}}
 static void Run(){
 Directory.SetCurrentDirectory(AppDomain.CurrentDomain.BaseDirectory);
 string sys=Environment.SystemDirectory;
 string package=Query(sys+@"\WindowsPowerShell\v1.0\powershell.exe","-NoProfile -NonInteractive -Command \"$p=Get-AppxPackage OpenAI.Codex; $p.PackageFamilyName; $p.InstallLocation\"");
 string[] parts=package.Split(new[]{(char)13,(char)10},StringSplitOptions.RemoveEmptyEntries);
 if(parts.Length!=2)throw new Exception("未找到商店版 Codex");
 appId=parts[0]+"!App";string exe=Path.Combine(parts[1],@"app\ChatGPT.exe");
 if(!File.Exists(exe))throw new Exception("未找到商店版 Codex。");
 if(Array.IndexOf(Environment.GetCommandLineArgs(),"--check")>=0){
 using(var ico=ThemeIcon()){Console.WriteLine("Icon: "+ico.Width+"px");} if(!Resource("theme.css").Contains("ComposerLayoutRoot")||!Resource("labels.js").Contains("MutationObserver"))throw new Exception("Embedded resources missing");
 Console.WriteLine("OK: host and embedded resources");return;}
 Console.WriteLine("PanelTheme Windows v1.0.0  |  已定位 "+exe);
 if(Array.IndexOf(Environment.GetCommandLineArgs(),"--tray")>=0){
 foreach(var p in Process.GetProcessesByName("ChatGPT")){
 try{
 if(p.MainWindowHandle==IntPtr.Zero||!string.Equals(p.MainModule.FileName,exe,StringComparison.OrdinalIgnoreCase))continue;
 using(var icon=ThemeIcon()){
 Console.WriteLine("仅托盘模式。保留本窗口。右键头像可退出。");
 Tray(p,p.MainWindowHandle,icon);return;}
 }catch(System.ComponentModel.Win32Exception){}catch(InvalidOperationException){}
 }
 Console.WriteLine("请先从任务栏打开现有的 Codex 主窗口，再重试。");Console.ReadLine();return;
 }
 Console.WriteLine("PanelTheme | 仅本次启动。将开启本机随机调试端口，其他本机程序可能控制此会话。仅在可信电脑上使用。");
 Console.WriteLine("按 1 只换肤，按 2 尝试替换窗口图标，按 3 再加独立托盘头像，其他键取消。");
 char key=Console.ReadKey(true).KeyChar;if(key!='1'&&key!='2'&&key!='3')return;
 bool shown=false;
 while(true){
 bool active=false;
 foreach(var proc in Process.GetProcessesByName("ChatGPT")){
 try{if(string.Equals(proc.MainModule.FileName,exe,StringComparison.OrdinalIgnoreCase))active=true;}catch(System.ComponentModel.Win32Exception){}catch(InvalidOperationException){}
 }
 if(!active)break;
 if(!shown){Console.WriteLine("正在等待 ChatGPT / Codex 完全退出。请保存工作，从托盘退出应用。按 Esc 取消。");shown=true;}
 if(Console.KeyAvailable&&Console.ReadKey(true).Key==ConsoleKey.Escape)return;
 Thread.Sleep(900);
 }
 string css=Resource("theme.css");
 if(File.Exists("avatar.png")){
 if(new FileInfo("avatar.png").Length>3000000)throw new Exception("avatar.png 超过 3 MB，请缩小图片。");
 using(var image=System.Drawing.Image.FromFile("avatar.png")){
 if(image.Width>4096||image.Height>4096)throw new Exception("请将头像缩小到 4096 像素以内。");
 using(var bmp=new System.Drawing.Bitmap(image,256,256))
 using(var stream=new MemoryStream()){
 bmp.Save(stream,System.Drawing.Imaging.ImageFormat.Png);
 css=css.Replace("avatar.png","data:image/png;base64,"+Convert.ToBase64String(stream.ToArray()));
 }}
 }else css=css.Replace("url(\"avatar.png\")","linear-gradient(135deg,#a2ddff,#4866cd)");
 string labels=Resource("labels.js");
 var js=new JavaScriptSerializer{MaxJsonLength=16000000};
 var listener=new TcpListener(IPAddress.Loopback,0);listener.Start();int port=((IPEndPoint)listener.LocalEndpoint).Port;listener.Stop();
 var app=Process.Start(new ProcessStartInfo(exe,"--remote-debugging-address=127.0.0.1 --remote-debugging-port="+port){UseShellExecute=false,WorkingDirectory=Path.GetDirectoryName(exe)});
 string host="127.0.0.1:"+port;
 Console.WriteLine("已启动桌面进程 PID "+app.Id+"，等待本机端口 "+port);
 var ready=new ManualResetEvent(false);
 var worker=new Thread(delegate(){
 try{
 var done=new System.Collections.Generic.HashSet<string>();bool verified=false;
 string stage="桌面程序未开启指定端口";
 for(int i=0;!app.HasExited;i++){
 Thread.Sleep(verified?3000:600);if(app.HasExited)return; if(!verified&&i>=65){Console.WriteLine(stage);return;}
 if(!verified){
 bool own=false;
 foreach(string line in Query(sys+@"\netstat.exe","-ano -p tcp").Split('\n')){
 string[] cols=line.Split((char[])null,StringSplitOptions.RemoveEmptyEntries);
 if(cols.Length==5&&cols[1]==host&&cols[4]==app.Id.ToString())own=true;}
 if(!own)continue;}
 stage="端口已打开，未取得页面列表"; dynamic pages;
 try{using(var wc=new WebClient{Proxy=null,Encoding=Encoding.UTF8})pages=js.DeserializeObject(wc.DownloadString("http://"+host+"/json/list"));}catch(WebException){continue;}
 stage="已连接，未找到 app:// 主页面"; foreach(var page in pages){
 if(page["type"]!="page"||!page["url"].StartsWith("app://-/index.html"))continue;
 if(done.Contains((string)page["id"]))continue;try{
 Uri u=new Uri(page["webSocketDebuggerUrl"]);if(u.Scheme!="ws"||u.Port!=port||(u.Host!="127.0.0.1"&&u.Host!="localhost"))continue;
 using(var sock=new ClientWebSocket()){
 var ct=new CancellationTokenSource(10000).Token;
 sock.Options.Proxy=null; sock.ConnectAsync(u,ct).GetAwaiter().GetResult();
 string expression="(()=>{if(!document.head||!document.querySelector('main,[role=main],[data-sidebar-navigation-root],.composer-surface-chrome,[data-testid=home-icon]'))return false;let s=document.getElementById('paneltheme-local-style')||document.createElement('style');s.id='paneltheme-local-style';s.textContent="+js.Serialize(css)+";document.head.append(s);"+labels+";return !!s.sheet?.cssRules.length && (getComputedStyle(document.body,'::after').backgroundImage.startsWith('url(')||Array.from(document.querySelectorAll('span:has(>svg[viewBox])')).some(el=>getComputedStyle(el,'::after').content.includes('PanelTheme'))||getComputedStyle(document.body).fontFamily.includes('Microsoft YaHei UI'))})()";
 byte[] msg=Encoding.UTF8.GetBytes(js.Serialize(new{id=1,method="Runtime.evaluate",@params=new{expression=expression,returnByValue=true}}));
 sock.SendAsync(new ArraySegment<byte>(msg),WebSocketMessageType.Text,true,ct).GetAwaiter().GetResult();
 byte[] buf=new byte[65536];var result=sock.ReceiveAsync(new ArraySegment<byte>(buf),ct).GetAwaiter().GetResult();
 dynamic reply=js.DeserializeObject(Encoding.UTF8.GetString(buf,0,result.Count));
 if(!result.EndOfMessage||!reply.ContainsKey("result")||reply["result"].ContainsKey("exceptionDetails"))throw new Exception("界面未接受样式。");
 if(reply["result"]["result"]["value"]!=true){stage="已连接，未匹配到主界面控件";continue;}
 }
 done.Add((string)page["id"]);verified=true;ready.Set();
 }catch(Exception err){if(!verified&&i%10==0)Console.WriteLine(err.GetType().Name);}
 }} }catch(Exception ex){Console.WriteLine(ex.GetType().Name);} });
 worker.IsBackground=true;worker.Start();
 while(!ready.WaitOne(500)){if(!worker.IsAlive||app.HasExited)throw new Exception("未找到可换肤的窗口。");}
 Console.WriteLine("主题已加载。完全退出 Codex 后调试端口关闭，原入口下次启动恢复。");
 if(key=='2'||key=='3'){
 app.Refresh();var h=app.MainWindowHandle;
 if(h!=IntPtr.Zero){var icon=ThemeIcon();
 IntPtr r;foreach(int n in new[]{0,1})SendMessageTimeout(h,128,(IntPtr)n,icon.Handle,2,1200,out r);
 Console.WriteLine("图标模式请保留此窗口至 Codex 退出。");if(key=='3')Tray(app,h,icon);app.WaitForExit();GC.KeepAlive(icon);}
 else Console.WriteLine("没有可用窗口，已跳过图标。");}

 Console.WriteLine("保留启动器可为新窗口应用主题。");app.WaitForExit();
 }}




