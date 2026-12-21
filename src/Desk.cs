using System;
using System.IO;
using System.Text;
using System.Text.RegularExpressions;
using System.Linq;
using System.Net;
using System.Net.Sockets;
using System.Diagnostics;
using System.Threading;
using System.Collections.Generic;
using System.Windows.Forms;
using System.Web.Script.Serialization;
using System.Security.Cryptography;

class AuthorDesk {
 static string root,build,main,pdf,log,host,key,html,cache,stateFile,engine,stem;
 static bool test;
 static object gate=new object();
 static UTF8Encoding utf=new UTF8Encoding(false,true);
 static JavaScriptSerializer json=new JavaScriptSerializer{MaxJsonLength=8000000};
 static string H(byte[] b){return BitConverter.ToString(SHA256.Create().ComputeHash(b)).Replace("-","").ToLowerInvariant();}
 class Query{public string op,path,value,expected;}
 static long use=DateTime.UtcNow.Ticks;
 static string status="就绪",problem="",last="";
 static bool compiling,queued;
 static int version;
 static string Safe(string rel){
 if(String.IsNullOrEmpty(rel)||rel.IndexOfAny(new[]{':','\\','\0'})>=0||rel.StartsWith("/"))throw new Exception("路径无效");
 string f=root;
 foreach(string part in rel.Split('/')){
 if(part==""||part.Trim()!=part||part.EndsWith(".")||part.IndexOfAny(Path.GetInvalidFileNameChars())>=0||part=="01_来源")throw new Exception("受保护的目录");
 f=Path.Combine(f,part);
 if((File.Exists(f)||Directory.Exists(f))&&(File.GetAttributes(f)&FileAttributes.ReparsePoint)!=0)throw new Exception("不支持目录链接");
 }return f;}
 static void Atomic(string f,string data){
 Directory.CreateDirectory(Path.GetDirectoryName(f));
 var tmp=f+"."+Guid.NewGuid().ToString("N")+".tmp";
 File.WriteAllText(tmp,data,utf);
 if(File.Exists(f))File.Replace(tmp,f,null);else File.Move(tmp,f);}
 static void Schedule(){
 if(compiling){queued=true;return;}
 compiling=true;status="正在编译";problem="";
 ThreadPool.QueueUserWorkItem(_=>{
 try{
 var pi=new ProcessStartInfo(engine,"-no-shell-escape -interaction=nonstopmode -halt-on-error -file-line-error -output-directory=\""+cache+"\" "+stem+".tex"){
 WorkingDirectory=build,UseShellExecute=false,CreateNoWindow=true,RedirectStandardOutput=true,RedirectStandardError=true};
 pi.EnvironmentVariables["PATH"]=Path.GetDirectoryName(engine)+";"+Environment.GetEnvironmentVariable("PATH");
 var tail=new Queue<string>();
 DataReceivedEventHandler capture=(o,e)=>{if(e.Data!=null)lock(tail){tail.Enqueue(e.Data);if(tail.Count>18)tail.Dequeue();}};
 using(var p=Process.Start(pi)){
 p.OutputDataReceived+=capture;p.ErrorDataReceived+=capture;p.BeginOutputReadLine();p.BeginErrorReadLine();
 if(!p.WaitForExit(600000)){p.Kill();throw new Exception("编译超时");}
 p.WaitForExit();
 if(p.ExitCode!=0)throw new Exception(String.Join("\n",tail.ToArray()));}
 var output=Path.Combine(cache,stem+".pdf");
 if(!File.Exists(output))throw new Exception("没有生成 PDF");
 lock(gate){
 if(!queued){string next=Path.Combine(cache,"preview.pdf");File.Copy(output,next+".new",true);
 if(File.Exists(next))File.Replace(next+".new",next,null);else File.Move(next+".new",next);
 pdf=next;version++;status="已编译 "+DateTime.Now.ToString("HH:mm:ss");}}
 }catch(Exception e){lock(gate){problem=e.Message;status="编译失败 · 查看";}}
 finally{lock(gate){compiling=false;if(queued){queued=false;Schedule();}}}
 });}
 static object Run(Query q){
 if(q.op=="quit"){ThreadPool.QueueUserWorkItem(_=>{Thread.Sleep(400);lock(gate)if(!compiling)Environment.Exit(0);});return true;}
 if(q.op=="build"){Schedule();return true;}
 if(q.op=="status")return new{status,problem,version,compiling,last,has=File.Exists(pdf),time=(long)(File.GetLastWriteTimeUtc(pdf)-new DateTime(1970,1,1)).TotalMilliseconds};
 if(q.op=="last"){if(q.path!=last&&q.path.EndsWith(".tex")){last=q.path;Atomic(stateFile,last);}return true;}
 if(q.op=="list")return Directory.Exists(log)?Directory.GetFiles(log,"*.json").Select(z=>Path.GetFileName(z)).ToArray():new string[0];
 string f=Safe(q.path);bool record=Path.GetDirectoryName(f).Equals(log,StringComparison.OrdinalIgnoreCase);
 if(q.op=="figure"){
 if(!q.path.StartsWith("03_图表/",StringComparison.Ordinal)||!q.path.EndsWith(".png",StringComparison.OrdinalIgnoreCase))return null;
 bool archive=false;
 if(!String.IsNullOrEmpty(q.expected)&&q.expected.Length<50000&&q.value!=null&&q.value.StartsWith("02_正文/")&&q.value.EndsWith(".tex")){
 var history=Safe("06_审查");
 if(Directory.Exists(history))foreach(string versionDir in Directory.GetDirectories(history,"AuthorDesk_v*").OrderByDescending(x=>x)){
 string prefix="06_审查/"+Path.GetFileName(versionDir)+"/改前/";
 string prior=Safe(prefix+q.value),png=Safe(prefix+q.path);
 if(File.Exists(prior)&&File.Exists(png)&&new FileInfo(prior).Length<4000000&&File.ReadAllText(prior,utf).Replace("\r\n","\n").Contains(q.expected.Replace("\r\n","\n"))){f=png;archive=true;break;}
 }}
 if(!File.Exists(f)||new FileInfo(f).Length>5400000)return null;
 return new{png=Convert.ToBase64String(File.ReadAllBytes(f)),archive};}

 if(q.op=="read"){
 if(!Regex.IsMatch(f,record?@"\.json$|作者交接摘要\.md$":@"\.(tex|aux|toc)$",RegexOptions.IgnoreCase))throw new Exception("不支持的类型");
 if(!File.Exists(f))return null;
 byte[] b=File.ReadAllBytes(f);return new{str=utf.GetString(b),hash=H(b),time=(long)(File.GetLastWriteTimeUtc(f)-new DateTime(1970,1,1)).TotalMilliseconds};}
 if(q.op=="write"){
 if(record){if(!Regex.IsMatch(Path.GetFileName(f),@"^(?:\d{13}-[a-f0-9-]+\.(json|tex\.bak|pending)|作者交接摘要\.md)$"))throw new Exception("记录名无效");}
 else if(!f.EndsWith(".tex")||String.IsNullOrEmpty(q.expected)||!File.Exists(f))throw new Exception("不可写");
 if(File.Exists(f)&&H(File.ReadAllBytes(f))!=q.expected)throw new Exception("外部改动，已停止写入");
 Atomic(f,q.value);
 if(record&&f.EndsWith(".json")){string pending=Path.ChangeExtension(f,"pending");if(File.Exists(pending))File.Delete(pending);}
 return true;}
 throw new Exception("未知请求");}


 static void Serve(TcpClient c){
 using(c)try{c.ReceiveTimeout=5000;c.SendTimeout=15000;var net=c.GetStream();var buf=new List<byte>();
 while(buf.Count<12000){int b=net.ReadByte();if(b<0)return;buf.Add((byte)b);int n=buf.Count;if(n>=4&&b==10&&buf[n-2]==13&&buf[n-3]==10&&buf[n-4]==13)break;}
 var lines=Encoding.ASCII.GetString(buf.ToArray()).Split(new[]{"\r\n"},StringSplitOptions.None);
 if(!lines.Contains("Host: "+host,StringComparer.OrdinalIgnoreCase))return;
 string url="/"+key+"/";bool doc=lines[0]=="GET "+url+" HTTP/1.1",pdfReq=lines[0]=="GET "+url+"paper.pdf HTTP/1.1";
 string result=html;
 if(!doc&&!pdfReq){
 if(lines[0]!="POST "+url+"api HTTP/1.1"||!lines.Any(x=>x.Equals("Content-Type: application/json",StringComparison.OrdinalIgnoreCase))||lines.Any(x=>x.StartsWith("Origin:",StringComparison.OrdinalIgnoreCase)&&!x.Equals("Origin: http://"+host,StringComparison.OrdinalIgnoreCase)))return;
 int size=int.Parse(lines.First(x=>x.StartsWith("Content-Length:",StringComparison.OrdinalIgnoreCase)).Substring(15));if(size>7000000)return;
 byte[] data=new byte[size];for(int i=0;i<size;){int read=net.Read(data,i,size-i);if(read==0)return;i+=read;}
 lock(gate){try{result=json.Serialize(new{value=Run(json.Deserialize<Query>(utf.GetString(data)))});}catch(Exception ex){result=json.Serialize(new{error=ex.Message});}}}
 var bytes=pdfReq?null:utf.GetBytes(result);using(var f=pdfReq?File.Open(pdf,FileMode.Open,FileAccess.Read,FileShare.ReadWrite|FileShare.Delete):null){
 var head=Encoding.ASCII.GetBytes("HTTP/1.1 200 OK\r\nContent-Type: "+(pdfReq?"application/pdf":doc?"text/html; charset=utf-8":"application/json; charset=utf-8")+"\r\n"+(pdfReq?"":"Content-Security-Policy: default-src 'none'; style-src 'unsafe-inline'; script-src 'unsafe-inline' blob:; worker-src blob:; font-src blob: data:; img-src blob: data:; connect-src 'self'; frame-ancestors 'none'; base-uri 'none'\r\n")+"Cache-Control: no-store\r\nReferrer-Policy: no-referrer\r\nConnection: close\r\nContent-Length: "+(pdfReq?f.Length:bytes.Length)+"\r\n\r\n");
 net.Write(head,0,head.Length);if(pdfReq)f.CopyTo(net);else net.Write(bytes,0,bytes.Length);}
 }catch{}}
 [STAThread]static void Main(string[] args){
 try{
 test=args.Length>=2&&args[0]=="--test";
 string home=test?Environment.CurrentDirectory:Path.Combine(Directory.Exists(@"D:\")?@"D:\AuthorDesk":AppDomain.CurrentDomain.BaseDirectory,"Live");
 Directory.CreateDirectory(home);
 string pref=Path.Combine(home,"project.txt");
 root=test?args[1]:args.Length>0?args[0]:File.Exists(pref)?File.ReadAllText(pref):"--choose";
 if(root=="--choose"||!Directory.Exists(root)){using(var dialog=new FolderBrowserDialog()){dialog.Description="选择受信任的论文项目根目录";if(dialog.ShowDialog()!=DialogResult.OK)return;root=dialog.SelectedPath;}}
 if(Path.GetFullPath(root)==Path.GetPathRoot(Path.GetFullPath(root)))throw new Exception("请选择工程文件夹。");
 root=Path.GetFullPath(root).TrimEnd('\\');
 main=new[]{@"05_构建\thesis\main.tex","main.tex","thesis.tex"}.Select(x=>Path.Combine(root,x)).FirstOrDefault(File.Exists);
 if(main==null)throw new Exception("未找到主文件。请拖放论文文件夹到启动器。");
 build=Path.GetDirectoryName(main);stem=Path.GetFileNameWithoutExtension(main);pdf=Path.ChangeExtension(main,"pdf");
 log=Path.Combine(root,build==root?"AuthorDesk":@"06_过程记录\作者手改\AuthorDesk");
 engine=Environment.GetEnvironmentVariable("AUTHORDESK_XELATEX");
 if(String.IsNullOrEmpty(engine)||!Path.IsPathRooted(engine)||!File.Exists(engine))engine=(Environment.GetEnvironmentVariable("PATH")??"").Split(';').Where(x=>Path.IsPathRooted(x)).Select(x=>Path.Combine(x,"xelatex.exe")).FirstOrDefault(File.Exists);
 if(engine==null)throw new Exception("需要在本机安装 XeLaTeX。");
 cache=Path.Combine(home,H(utf.GetBytes(root)).Substring(0,16));Directory.CreateDirectory(cache);
 stateFile=Path.Combine(cache,"last.txt");if(File.Exists(stateFile))last=File.ReadAllText(stateFile);
 foreach(var ext in new[]{".aux",".toc",".out",".bbl",".thm"}){
 var f=Path.ChangeExtension(main,ext);var d=Path.Combine(cache,stem+ext);
 if(File.Exists(f)&&(!File.Exists(d)||File.GetLastWriteTimeUtc(f)>File.GetLastWriteTimeUtc(d)))File.Copy(f,d,true);}
 string prev=Path.Combine(cache,"preview.pdf");if(File.Exists(prev)&&File.GetLastWriteTimeUtc(prev)>File.GetLastWriteTimeUtc(pdf))pdf=prev;
 if(!test)Atomic(pref,root);
 html=new StreamReader(typeof(AuthorDesk).Assembly.GetManifestResourceStream("page"),utf).ReadToEnd();
 var server=new TcpListener(IPAddress.Loopback,0);server.Start();host=server.LocalEndpoint.ToString();key=Guid.NewGuid().ToString("N");var address="http://"+host+"/"+key+"/";
 if(test)File.WriteAllText("address.txt",address);else Process.Start(address);
 while(true){
 if(!server.Pending()){if(!compiling&&DateTime.UtcNow.Ticks-Interlocked.Read(ref use)>TimeSpan.FromMinutes(10).Ticks)break;Thread.Sleep(30);continue;}
 Interlocked.Exchange(ref use,DateTime.UtcNow.Ticks);var client=server.AcceptTcpClient();ThreadPool.QueueUserWorkItem(x=>Serve(client));}
 }catch(Exception ex){if(test)File.WriteAllText("error.txt",ex.ToString());else MessageBox.Show(ex.Message);}}
}
