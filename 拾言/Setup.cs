using System;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Windows.Forms;
using System.Diagnostics;
using System.Runtime.InteropServices;
[assembly: AssemblyTitle("拾言 · 安装向导")]
[assembly: AssemblyProduct("拾言")]
[assembly: AssemblyVersion("1.0.0.0")]
public class Installer : Form {
    readonly TextBox location=new TextBox();
    readonly CheckBox desktop=new CheckBox(),launch=new CheckBox();
    static readonly Color dark=Color.FromArgb(16,62,54),green=Color.FromArgb(8,117,94);
    Label Caption(string text,int x,int y,int width,int height,float size,Color color,bool bold=false){
        var l=new Label{Text=text,Left=x,Top=y,Width=width,Height=height,Font=new Font("Microsoft YaHei UI",size,bold?FontStyle.Bold:FontStyle.Regular),ForeColor=color,BackColor=Color.Transparent};
        Controls.Add(l);return l;
    }
    Button Btn(string text,int x,int y,int width,bool primary){
        var b=new Button{Text=text,Left=x,Top=y,Width=width,Height=35,FlatStyle=FlatStyle.Flat,BackColor=primary?green:Color.FromArgb(224,237,230),ForeColor=primary?Color.White:dark,Cursor=Cursors.Hand};
        b.FlatAppearance.BorderSize=0;Controls.Add(b);return b;
    }
    public Installer(){
        SuspendLayout();AutoScaleMode=AutoScaleMode.Dpi;AutoScaleDimensions=new SizeF(96,96);
        Text="拾言安装向导";FormBorderStyle=FormBorderStyle.FixedDialog;MaximizeBox=false;MinimizeBox=false;StartPosition=FormStartPosition.CenterScreen;
        Icon=Icon.ExtractAssociatedIcon(Application.ExecutablePath);BackColor=Color.FromArgb(248,250,246);Font=new Font("Microsoft YaHei UI",10);
        ClientSize=new Size(555,389);
        var top=new Panel{Left=0,Top=0,Width=555,Height=104,BackColor=dark};
        Controls.Add(top);
        top.Controls.Add(Caption("拾言   /   对话工作室",24,16,422,40,18,Color.White,true));
        top.Controls.Add(Caption("Windows   ·   1.0     /     文稿、要点、结构图与图文创作",26,62,485,30,10,Color.FromArgb(190,238,214)));
        Caption("安装到",24,123,300,27,11,dark,true);
        location.SetBounds(28,161,401,35);
        location.Text=Path.Combine(DriveInfo.GetDrives().Any(d=>d.Name=="E:\\"&&d.DriveType==DriveType.Fixed&&d.IsReady)?"E:\\":Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"拾言");
        Controls.Add(location);
        Btn("选择位置",438,155,88,false).Click+=(s,e)=>{using(var pick=new FolderBrowserDialog{Description="选择存放拾言的文件夹",ShowNewFolderButton=true}){
            if(pick.ShowDialog(this)==DialogResult.OK)location.Text=Path.GetFileName(pick.SelectedPath)=="拾言"?pick.SelectedPath:Path.Combine(pick.SelectedPath,"拾言");}};
        Caption("请选择可写的文件夹。录音、资料库和导出结果均保存在程序旁。",24,201,507,28,9.5f,Color.FromArgb(75,100,90));
        desktop.Text="创建桌面快捷方式";launch.Text="完成后打开拾言";desktop.Checked=launch.Checked=true;
        desktop.SetBounds(28,237,228,27);launch.SetBounds(271,237,240,27);
        Controls.Add(desktop);Controls.Add(launch);
        Caption("联机整理需在软件内配置自己的 DeepSeek API 密钥。",24,280,506,30,9.5f,green);
        CancelButton=Btn("取消",319,328,84,false);((Button)CancelButton).Click+=(s,e)=>Close();
        var submit=Btn("安装拾言",414,328,112,true);AcceptButton=submit;
        submit.Click+=(s,e)=>Perform();
        ResumeLayout(true);
    }
    static byte[] LoadFile(string name){
        using(var src=Assembly.GetExecutingAssembly().GetManifestResourceStream(name))
        using(var buf=new MemoryStream()){src.CopyTo(buf);return buf.ToArray();}
    }
    static void Place(string path,string resource){
        var body=LoadFile(resource);
        if(File.Exists(path)){
            if(File.ReadAllBytes(path).SequenceEqual(body))return;
            throw new IOException("该文件夹已有其他版本或同名文件，请选择新的目录。\n"+path);
        }
        using(var output=new FileStream(path,FileMode.CreateNew,FileAccess.Write))output.Write(body,0,body.Length);
    }
    static void Link(string desk,string target){
        var dest=Path.Combine(desk,"拾言.lnk");
        dynamic shell=Activator.CreateInstance(Type.GetTypeFromProgID("WScript.Shell"));
        for(int i=2;File.Exists(dest);i++){
            dynamic existing=shell.CreateShortcut(dest);
            if(string.Equals((string)existing.TargetPath,target,StringComparison.OrdinalIgnoreCase)&&string.IsNullOrEmpty(existing.Arguments))return;
            dest=Path.Combine(desk,"拾言 ("+i+").lnk");
        }
        dynamic link=shell.CreateShortcut(dest);
        link.TargetPath=target;link.WorkingDirectory=Path.GetDirectoryName(target);link.IconLocation=target+",0";link.Description="拾言 · 对话工作室";link.Save();
        if(!File.Exists(dest))throw new IOException("请检查桌面是否可写。");
    }
    static string Install(string folder,string desk){
        var dest=Path.GetFullPath(folder);
        if(dest.StartsWith(@"\\")||dest==Path.GetPathRoot(dest))throw new IOException("请选择本地磁盘上的文件夹。");
        Directory.CreateDirectory(dest);
        var exe=Path.Combine(dest,"拾言.exe");
        Place(exe,"app");Place(Path.Combine(dest,"使用说明.txt"),"guide");
        if(!string.IsNullOrEmpty(desk))Link(desk,exe);
        return exe;
    }
    void Perform(){
        try{
            var folder=location.Text.Trim();
            if(folder.Length<4||folder[1]!=':'||folder[2]!='\\'||!Path.IsPathRooted(folder))throw new IOException("请先选择安装目录。");
            var target=Install(folder,desktop.Checked?Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory):null);
            MessageBox.Show(this,"安装完成。\n"+target+"\n首次使用可以先点击「查看示例」。","拾言",MessageBoxButtons.OK,MessageBoxIcon.Information);
            if(launch.Checked)Process.Start(new ProcessStartInfo(target){UseShellExecute=true,WorkingDirectory=Path.GetDirectoryName(target)});
            Close();
        }catch(Exception ex){MessageBox.Show(this,ex.Message+"\n请检查所选目录的写入权限。如桌面不可写，请取消勾选创建快捷方式。","安装提示");}
    }
    [STAThread] public static void Main(){
        Application.EnableVisualStyles();Application.SetCompatibleTextRenderingDefault(false);
        Application.Run(new Installer());
    }
}
