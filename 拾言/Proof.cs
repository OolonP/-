using System;
using System.Threading;
using System.Threading.Tasks;
using System.Net.Http;
using System.Linq;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Collections.Generic;
using System.Net;
using System.Text;
namespace Shiyan {
partial class Studio{
 class Fake:HttpMessageHandler{
 public int Chats;
 protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage m,CancellationToken ct){
 if(m.RequestUri.Host!="api.deepseek.com")throw new Exception("host");
 string json;
 if(m.RequestUri.AbsolutePath.Contains("tools/search"))json=Local.Json().Serialize(new{results=new[]{new{title="测试",url="https://example.org",summary="测试新闻"}}});
 else if(m.RequestUri.AbsolutePath.Contains("tools/asr")){
 if(!(m.Content is MultipartFormDataContent))throw new Exception("asr");json="{\"text\":\"用户录音。\"}";}
 else{
 string payload=await m.Content.ReadAsStringAsync();
 if(Chats>=2&&payload.Contains("仅供原始文稿"))throw new Exception("raw data leak");
 string[] values={"仅供原始文稿 会议通过花艺展览。","已决定办展","## 总结\n已决定办展","|项目|说明|\n|---|---|\n|主题|花艺|","{\"title\":\"花艺\",\"nodes\":[{\"name\":\"任务\",\"detail\":\"办展\"}],\"cards\":[{\"title\":\"展览\",\"body\":\"花艺展\"}]}"};var t=values[Chats++];
 json=Local.Json().Serialize(new{choices=new[]{new{finish_reason="stop",message=new{content=t}}}});
 }
 return new HttpResponseMessage(HttpStatusCode.OK){Content=new StringContent(json,Encoding.UTF8,"application/json")};
 }}
 void Snap(string name){
 var content=(FrameworkElement)w.Content;
 int width=1160,height=745;
 content.Measure(new Size(width,height));content.Arrange(new Rect(0,0,width,height));content.UpdateLayout();
 var img=new RenderTargetBitmap(width,height,96,96,PixelFormats.Pbgra32);img.Render(content);
 var enc=new PngBitmapEncoder();enc.Frames.Add(BitmapFrame.Create(img));using(var f=File.Create(name+".png"))enc.Save(f);
 }
 static IEnumerable<DependencyObject> Elements(DependencyObject parent){for(int i=0;i<VisualTreeHelper.GetChildrenCount(parent);i++){var child=VisualTreeHelper.GetChild(parent,i);yield return child;foreach(var el in Elements(child))yield return el;}}
 public int Proof(){
 Directory.CreateDirectory(Local.Root);
 F<StackPanel>("Hist").Children.Clear();
 Snap("screen");
 w.Opacity=0;w.ShowActivated=false;w.ShowInTaskbar=false;w.Show();
 Action<Action,string> dialog=(open,tag)=>{
 w.Dispatcher.BeginInvoke(new Action(delegate{
 var d=w.OwnedWindows.Cast<Window>().FirstOrDefault();
 if(d==null)throw new Exception("dialog");
 d.UpdateLayout(); Console.WriteLine(tag+" "+d.ActualWidth+"x"+d.ActualHeight);
 foreach(var c in Elements(d).OfType<Button>())if(c.Content as string=="取消"){c.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));return;}
 d.Close();
 }),System.Windows.Threading.DispatcherPriority.ApplicationIdle);
 open();
 };
 dialog(Config,"settings");dialog(Options,"medium");dialog(Expand,"fulltext");
 View(Example(),true);Snap("report");
 var temp=Flow.Export(current);
 if(Directory.GetFiles(temp,"*.png").Length<4)throw new Exception("pictures");
 var sample=Path.Combine(Local.Root,"sample.wav");
 using(var file=File.Create(sample)){file.SetLength(32044);SpeechFormat.Header(file);}
 var test=new Job{Original="仅供原始文稿",Paths=new List<string>{sample},Search=true,Query="花艺"};
 var fake=new Fake();using(var api=new Deep(new Prefs{Key="test"},CancellationToken.None,fake)){
 Task.Run(()=>Flow.Run(test,api,(i,s)=>Console.WriteLine(i),CancellationToken.None)).GetAwaiter().GetResult();
 if(fake.Chats!=5||!test.Raw.Contains("用户录音")||!test.News.Contains("example.org")||!Local.Read<Job>(Local.Place(test)).Done)throw new Exception("integration");
 }
 View(test,false);Page(test,"结构图",test.Summary);Snap("map");Page(test,"表格",test.Tables);Snap("table");
 w.Close();Console.WriteLine("PASS");return 0;
 }
}
}
