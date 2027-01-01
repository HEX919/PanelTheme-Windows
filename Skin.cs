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
 [DllImport("user32.dll",EntryPoint="SendMessageTimeoutW",CharSet=CharSet.Unicode,ExactSpelling=true)]
 static extern IntPtr SendCaption(IntPtr window,uint msg,IntPtr unused,string text,uint flags,uint timeout,out IntPtr result);
 static void RefreshCaption(Process app){
 try{
 app.Refresh();
 var window=app.MainWindowHandle;
 if(window==IntPtr.Zero)return;
 string current=app.MainWindowTitle;
 if(current==title || (current!="ChatGPT" && current!="Codex"))return;
 IntPtr result;
 SendCaption(window,0x000C,IntPtr.Zero,title,2,200,out result);
 }catch(InvalidOperationException){}catch(System.ComponentModel.Win32Exception){}
 }
 // Create only on explicit request. Never replace an existing shortcut.
 static void MakeShortcut(){
 string dir=AppDomain.CurrentDomain.BaseDirectory;
 string path=Path.Combine(dir,"PanelTheme - "+title+".lnk");
 string ico=Path.ChangeExtension(path,".ico");
 if(File.Exists(path)||File.Exists(ico))throw new Exception("同名快捷方式或图标已存在，请先移走旧文件。");
 if(!File.Exists(avatar))throw new Exception("请先准备头像文件 "+avatar);
 if(new FileInfo(avatar).Length>3000000)throw new Exception("头像过大");
 using(var icon=ThemeIcon())
 using(var output=new FileStream(ico,FileMode.CreateNew,FileAccess.Write))icon.Save(output);
 dynamic shell=Activator.CreateInstance(Type.GetTypeFromProgID("WScript.Shell"));
 dynamic link=shell.CreateShortcut(path);
 link.TargetPath=System.Windows.Forms.Application.ExecutablePath;
 link.WorkingDirectory=dir;
 link.IconLocation=ico+",0";
 link.Save();
 System.Windows.Forms.MessageBox.Show("已创建快捷方式："+path,"PanelTheme");
 }
 [DllImport("user32.dll")] static extern bool DestroyIcon(IntPtr icon);
 static System.Drawing.Icon ThemeIcon(){
 if(File.Exists(avatar)){
 try{
 using(var img=System.Drawing.Image.FromFile(avatar))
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
 static string title="工作空间",avatar="avatar.png";
 static string Field(System.Collections.Generic.Dictionary<string,string> config,string key,string fallback){
 string value;
 if(!config.TryGetValue(key,out value))return fallback;
 if(string.IsNullOrWhiteSpace(value)||!System.Text.RegularExpressions.Regex.IsMatch(value,@"\A[\p{L}\p{M}\p{Nd} ._·，！？?-]{1,24}\z"))throw new Exception("请检查 config.json 的 "+key+"（1 至 24 个汉字、字母、数字或简单分隔符）");
 return value.Trim();
 }
 static void Configure(ref string css,ref string labels){
 var json=new JavaScriptSerializer{MaxJsonLength=16384};
 var map=File.Exists("config.json")?json.Deserialize<System.Collections.Generic.Dictionary<string,string>>(File.ReadAllText("config.json",Encoding.UTF8)):new System.Collections.Generic.Dictionary<string,string>();
 if(map==null)throw new Exception("config.json 应为 JSON 对象");
 title=Field(map,"workName","工作空间");
 avatar=Field(map,"avatar","avatar.png");
 if(!avatar.EndsWith(".png",StringComparison.OrdinalIgnoreCase)||avatar.StartsWith("."))throw new Exception("avatar 仅允许同目录 PNG 文件名");
 if(map.ContainsKey("avatar")&&!File.Exists(avatar))throw new Exception("找不到 "+avatar+"，请放到程序旁边。");
 css=css.Replace("__HOME__",Field(map,"welcome","今天想做点什么")).Replace("__WORK__",title);
 labels=labels.Replace("__APP__",Field(map,"appName","对话")).Replace("__WORK__",title).Replace("__DOT__",Field(map,"assistantName","助手")).Replace("__MODEL__",Field(map,"modelPrefix","对话"));
 }
 [ComImport,Guid("2E941141-7F97-4756-BA1D-9DECDE894A3D"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
 interface Activation {
 [PreserveSig] int ActivateApplication([MarshalAs(UnmanagedType.LPWStr)] string id,[MarshalAs(UnmanagedType.LPWStr)] string args,uint options,out uint pid);
 }
 [DllImport("kernel32.dll",CharSet=CharSet.Unicode,ExactSpelling=true)]
 static extern int GetPackageFamilyName(IntPtr process,ref uint length,StringBuilder name);
 static Process StartPackage(string family,int port){
 var manager=(Activation)Activator.CreateInstance(Type.GetTypeFromCLSID(new Guid("45BA127D-10A8-46EA-8AB7-56EA9078943C")));
 try{
 uint pid;
 Marshal.ThrowExceptionForHR(manager.ActivateApplication(appId,"--remote-debugging-address=127.0.0.1 --remote-debugging-port="+port,0,out pid));
 var process=Process.GetProcessById(checked((int)pid));
 uint size=256;
 var actual=new StringBuilder((int)size);
 int code=GetPackageFamilyName(process.Handle,ref size,actual);
 if(code!=0||actual.ToString()!=family)throw new Exception("未确认商店程序包身份，已停止换肤。错误码 "+code);
 return process;
 }finally{Marshal.ReleaseComObject(manager);}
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
 static void RequestQuit(Process app,int port){
 if(app.HasExited)return;
 string host="127.0.0.1:"+port;
 var req=(HttpWebRequest)WebRequest.Create("http://"+host+"/json/version");
 req.Proxy=null;req.AllowAutoRedirect=false;req.Timeout=2500;req.ReadWriteTimeout=2500;
 Uri uri;
 using(var response=req.GetResponse())
 using(var reader=new StreamReader(response.GetResponseStream())){
 var data=new JavaScriptSerializer().Deserialize<System.Collections.Generic.Dictionary<string,object>>(reader.ReadToEnd());
 uri=new Uri((string)data["webSocketDebuggerUrl"]);
 }
 if(uri.Scheme!="ws"||uri.Authority!=host||!uri.AbsolutePath.StartsWith("/devtools/browser/")||app.HasExited)return;
 try{
 using(var socket=new ClientWebSocket())
 using(var timeout=new CancellationTokenSource(3000)){
 socket.Options.Proxy=null;
 socket.ConnectAsync(uri,timeout.Token).GetAwaiter().GetResult();
 if(app.HasExited)return;
 var bytes=Encoding.UTF8.GetBytes("{\"id\":1,\"method\":\"Browser.close\"}");
 socket.SendAsync(new ArraySegment<byte>(bytes),WebSocketMessageType.Text,true,timeout.Token).GetAwaiter().GetResult();
 socket.ReceiveAsync(new ArraySegment<byte>(new byte[4096]),timeout.Token).GetAwaiter().GetResult();
 }
 }finally{app.WaitForExit(1800);}
 }
 static void Tray(Process app,int port,System.Drawing.Icon icon){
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
 tray.Icon=icon;tray.Text=""+title+" · PanelTheme 2.0.1";
 tray.MouseClick+=(s,e)=>{if(e.Button==System.Windows.Forms.MouseButtons.Left)show();};
 menu.Items.Add("打开"+title+"窗口",null,(s,e)=>show());
 var quit=menu.Items.Add("关闭"+title+"");
 quit.Click+=async (s,e)=>{
 quit.Enabled=false;
 try{
 await System.Threading.Tasks.Task.Run(()=>{
 try{RequestQuit(app,port);}catch(Exception){}
 if(!app.HasExited){
 app.Refresh();
 if(app.MainWindowHandle!=IntPtr.Zero && app.CloseMainWindow())app.WaitForExit(2200);
 }
 });
 if(!app.HasExited){
 var answer=System.Windows.Forms.MessageBox.Show("Codex 仍在后台运行。是否强制结束本次启动的 Codex？可能丢失未保存的工作或中断任务。\n\n选“否”仅退出主题托盘，调试端口会随 Codex 继续运行。","关闭"+title+"",System.Windows.Forms.MessageBoxButtons.YesNo,System.Windows.Forms.MessageBoxIcon.Warning,System.Windows.Forms.MessageBoxDefaultButton.Button2);
 if(answer==System.Windows.Forms.DialogResult.Yes&&!app.HasExited){
 app.Kill();
 if(!app.WaitForExit(2500))throw new Exception("进程尚未退出");
 }
 }
 }catch(Exception ex){
 if(!app.HasExited)System.Windows.Forms.MessageBox.Show("无法确认 Codex 已退出，请从原版托盘检查。\n"+ex.Message,"PanelTheme");
 }finally{if(!menu.IsDisposed)System.Windows.Forms.Application.ExitThread();}
 };
 tray.ContextMenuStrip=menu;timer.Interval=750;
 RefreshCaption(app);
 timer.Tick+=(s,e)=>{if(app.HasExited)System.Windows.Forms.Application.ExitThread();else RefreshCaption(app);};
 timer.Start();tray.Visible=true;
 try{System.Windows.Forms.Application.Run();}finally{tray.Visible=false;}
 }}
 [DllImport("user32.dll")] static extern IntPtr SendMessageTimeout(IntPtr h,uint m,IntPtr w,IntPtr l,uint flags,uint timeout,out IntPtr r);
 static string Query(string exe,string args){
 var p=Process.Start(new ProcessStartInfo(exe,args){UseShellExecute=false,CreateNoWindow=true,RedirectStandardOutput=true});
 return p.StandardOutput.ReadToEnd().Trim();}
 static byte[] Asset(string name){
 using(var src=typeof(Skin).Assembly.GetManifestResourceStream(name))
 using(var dst=new MemoryStream()){src.CopyTo(dst);return dst.ToArray();}
 }
 static string TextAsset(string name){return Encoding.UTF8.GetString(Asset(name)).TrimStart((char)0xFEFF);}
 [STAThread] static void Main(string[] args){ if(args.Length==1 && (args[0]=="--check" || args[0]=="--shortcut")){try{Directory.SetCurrentDirectory(AppDomain.CurrentDomain.BaseDirectory);string css=TextAsset("theme.css"),labels=TextAsset("labels.js");Configure(ref css,ref labels);if(args[0]=="--shortcut")MakeShortcut();else using(var icon=ThemeIcon()){} }catch(Exception e){if(args[0]=="--shortcut")System.Windows.Forms.MessageBox.Show(e.Message,"PanelTheme");Environment.ExitCode=1;}return;}
 System.Windows.Forms.Application.EnableVisualStyles();
 bool first;
 using(var guard=new Mutex(true,@"Local\PanelThemeWindows2",out first)){
 if(!first)return;
 try{Run();}catch(Exception e){System.Windows.Forms.MessageBox.Show(e.Message+"\n若桌面应用已启动，请完全退出后重试。","PanelTheme · 启动失败");}
 }}
 static void Run(){
 Directory.SetCurrentDirectory(AppDomain.CurrentDomain.BaseDirectory);
 string sys=Environment.SystemDirectory;
 string package=Query(sys+@"\WindowsPowerShell\v1.0\powershell.exe","-NoProfile -NonInteractive -Command \"$p=Get-AppxPackage OpenAI.Codex; $p.PackageFamilyName; $p.InstallLocation\"");
 string[] parts=package.Split(new[]{(char)13,(char)10},StringSplitOptions.RemoveEmptyEntries);
 if(parts.Length!=2)throw new Exception("未找到商店版 Codex");
 appId=parts[0]+"!App";string exe=Path.Combine(parts[1],@"app\ChatGPT.exe");
 if(!File.Exists(exe))throw new Exception("未找到商店版 Codex。");
 foreach(var proc in Process.GetProcessesByName("ChatGPT")){
 try{
 if(string.Equals(proc.MainModule.FileName,exe,StringComparison.OrdinalIgnoreCase)){
 System.Windows.Forms.MessageBox.Show("请先保存工作，从托盘完全退出当前 ChatGPT 或 Codex，再双击本程序。","PanelTheme · 已有应用在运行");return;
 }}catch(System.ComponentModel.Win32Exception){}catch(InvalidOperationException){}
 }
 string css=TextAsset("theme.css");
 string labels=TextAsset("labels.js");Configure(ref css,ref labels);
 if(File.Exists(avatar)){
 if(new FileInfo(avatar).Length>3000000)throw new Exception("avatar.png 超过 3 MB，请缩小图片。");
 using(var image=System.Drawing.Image.FromFile(avatar)){
 if(image.Width>4096||image.Height>4096)throw new Exception("请将头像缩小到 4096 像素以内。");
 using(var bmp=new System.Drawing.Bitmap(image,256,256))
 using(var stream=new MemoryStream()){
 bmp.Save(stream,System.Drawing.Imaging.ImageFormat.Png);
 css=css.Replace("avatar.png","data:image/png;base64,"+Convert.ToBase64String(stream.ToArray()));
 }}
 }else css=css.Replace("url(\"avatar.png\")","linear-gradient(135deg,#a2ddff,#4866cd)");
 var js=new JavaScriptSerializer{MaxJsonLength=16000000};
 var listener=new TcpListener(IPAddress.Loopback,0);listener.Start();int port=((IPEndPoint)listener.LocalEndpoint).Port;listener.Stop();
 var app=StartPackage(parts[0],port);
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
 if(page["type"]!="page"||!page["url"].StartsWith("app://"))continue;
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
 while(!ready.WaitOne(500)){if(!worker.IsAlive||app.HasExited)throw new Exception("商店入口未能加载主题，可能未传递调试参数。");}
 Console.WriteLine("主题已加载。完全退出 Codex 后调试端口关闭，原入口下次启动恢复。");
 {
 IntPtr h=IntPtr.Zero;
 for(int retry=0;retry<25&&!app.HasExited;retry++){
 app.Refresh();h=app.MainWindowHandle;if(h!=IntPtr.Zero)break;Thread.Sleep(200);
 }
 if(h!=IntPtr.Zero){var icon=ThemeIcon();
 IntPtr r;foreach(int n in new[]{0,1})SendMessageTimeout(h,128,(IntPtr)n,icon.Handle,2,1200,out r);
 try{
 WindowGroup.Property(h,5,"Local.PanelTheme.Windows2",true);
 Console.WriteLine("已设置主题独立任务栏分组。");
 }catch(Exception){Console.WriteLine("独立分组不可用，保留窗口图标。");}
 Tray(app,port,icon);GC.KeepAlive(icon);return;}
 else System.Windows.Forms.MessageBox.Show("未找到主窗口，未能应用图标。","PanelTheme");}

 Console.WriteLine("保留启动器可为新窗口应用主题。");app.WaitForExit();
 }}



public static class WindowGroup {
 [StructLayout(LayoutKind.Sequential)] public struct K{public Guid fmt;public uint id;}
 [StructLayout(LayoutKind.Explicit,Size=24)]public struct V{[FieldOffset(0)]public ushort type;[FieldOffset(8)]public IntPtr data;}
 [ComImport,Guid("886D8EEB-8CF2-4446-8D02-CDBA1DBDCF99"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
 interface Store{void Count(out uint n); void At(uint i,out K k); void GetValue(ref K k,out V v); void SetValue(ref K k,ref V v); void Commit();}
 [DllImport("shell32.dll")]static extern int SHGetPropertyStoreForWindow(IntPtr w,ref Guid g,[MarshalAs(UnmanagedType.Interface)]out Store store);
 [DllImport("ole32.dll")]static extern int PropVariantClear(ref V v);
 public static string Property(IntPtr w,uint id,string val,bool write){
 var g=typeof(Store).GUID; Store st;Marshal.ThrowExceptionForHR(SHGetPropertyStoreForWindow(w,ref g,out st));
 K k=new K{fmt=new Guid("9F4C2855-9F79-4B39-A8D0-E1D42DE1D5F3"),id=id};
 V v=new V();
 try{if(write){if(val!=null){v.type=31;v.data=Marshal.StringToCoTaskMemUni(val);}st.SetValue(ref k,ref v);return val;}
 st.GetValue(ref k,out v);if(v.type==0)return null;if(v.type!=31)throw new Exception("Unexpected property type: "+v.type);return Marshal.PtrToStringUni(v.data);
 }finally{PropVariantClear(ref v);Marshal.ReleaseComObject(st);}
 }
}
