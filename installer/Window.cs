using System;
using System.IO;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Reflection;
using System.Windows.Forms;
using System.Threading;
using System.Collections.Generic;

[assembly:AssemblyTitle("无限手套 · 全地图音频库")]
[assembly:AssemblyDescription("《求生之路 2》无限手套工坊版音频库安装、检查与卸载工具")]
[assembly:AssemblyProduct("无限手套 | C Gauntlet · Workshop Audio")]
[assembly:AssemblyCompany("C Gauntlet Mod")]
[assembly:AssemblyVersion("0.9.18.0")]
[assembly:AssemblyFileVersion("0.9.18.0")]

namespace Gauntlet {
    internal sealed class Window : Form {
        readonly Color paper=Color.FromArgb(251,241,222),ink=Color.FromArgb(24,19,20),
            field=Color.FromArgb(39,33,34),gold=Color.FromArgb(248,192,110),
            text=Color.FromArgb(206,196,187),muted=Color.FromArgb(174,163,160),
            green=Color.FromArgb(148,223,174),warn=Color.FromArgb(255,171,117);
        readonly Bitmap cover;
        readonly float scale;
        readonly ToolTip tips=new ToolTip();
        readonly Label path,status,heading,subtitle;
        readonly Button action,remove,locate,read;
        string root,backup;
        bool done;
        int D(int px){return (int)Math.Round(px*scale);}
        Font F(int size,bool bold){
            return new Font("Microsoft YaHei UI",D(size),bold?FontStyle.Bold:FontStyle.Regular,GraphicsUnit.Pixel);
        }
        Rectangle R(int x,int y,int w,int h){return new Rectangle(D(x),D(y),D(w),D(h));}
        Label L(string s,int x,int y,int w,int h,int font,Color color,bool bold=false,bool right=false) {
            var l=new Label{AutoSize=false,Text=s,Bounds=R(x,y,w,h),ForeColor=color,BackColor=BackColor,Font=F(font,bold),
                TextAlign=right?ContentAlignment.MiddleRight:ContentAlignment.MiddleLeft,UseMnemonic=false};
            Controls.Add(l);return l;
        }
        Button B(string s,int x,int y,int w,int h,int size,bool main=false) {
            var b=new Button{FlatStyle=FlatStyle.Flat,Text=s,Bounds=R(x,y,w,h),UseVisualStyleBackColor=false,
                Font=F(size,main),BackColor=main?gold:BackColor,ForeColor=main?ink:paper,Cursor=Cursors.Hand};
            b.FlatAppearance.BorderSize=0;b.FlatAppearance.MouseOverBackColor=main?Color.FromArgb(255,215,151):field;
            b.FlatAppearance.MouseDownBackColor=main?Color.FromArgb(228,158,79):Color.FromArgb(65,53,45);
            Controls.Add(b);return b;
        }
        protected override void OnPaint(PaintEventArgs e){
            base.OnPaint(e);
            var g=e.Graphics;
            g.InterpolationMode=InterpolationMode.HighQualityBicubic;
            g.PixelOffsetMode=PixelOffsetMode.HighQuality;
            int sh=(int)(cover.Width*186f/648f);
            g.DrawImage(cover,R(0,0,648,186),new Rectangle(0,(int)((cover.Height-sh)*.48),cover.Width,sh),GraphicsUnit.Pixel);
            using(var br=new LinearGradientBrush(new Point(0,0),new Point(Width,0),Color.FromArgb(122,66,29),gold))g.FillRectangle(br,R(0,186,648,2));
            using(var br=new SolidBrush(field))g.FillRectangle(br,R(32,323,584,45));
            using(var br=new SolidBrush(Color.FromArgb(61,52,52)))g.FillRectangle(br,R(32,439,584,1));
        }
        internal Window(List<string> roots) {
            using(var g=CreateGraphics())scale=Math.Min(g.DpiX/96f,Math.Min((Screen.PrimaryScreen.WorkingArea.Height-70)/532f,(Screen.PrimaryScreen.WorkingArea.Width-20)/648f));
            AutoScaleMode=AutoScaleMode.None;StartPosition=FormStartPosition.CenterScreen;
            FormBorderStyle=FormBorderStyle.FixedSingle;MaximizeBox=false;
            ClientSize=new Size(D(648),D(532));DoubleBuffered=true;
            Text="无限手套  ·  全地图音频库";BackColor=Color.FromArgb(22,19,22);
            Icon=Icon.ExtractAssociatedIcon(typeof(Window).Assembly.Location);
            using(var stream=Install.Asset("cover"))using(var img=Image.FromStream(stream))cover=new Bitmap(img);
            heading=L("全地图音频库",32,207,367,40,26,paper,true);
            L("创意工坊版   /   0.9.18",390,213,226,33,15,gold,true,true);
            subtitle=L("补齐检视、六石归位与响指等 16 段声音。手套主包请在工坊订阅。",32,250,590,32,16,text);
            L("Steam 游戏目录",32,291,320,28,14,muted,true);
            path=L("",45,324,460,43,15,paper);path.BackColor=field;path.AutoEllipsis=true;
            locate=B("更改目录",510,325,104,41,14);locate.BackColor=field;locate.ForeColor=gold;
            locate.FlatAppearance.MouseOverBackColor=Color.FromArgb(64,51,45);
            status=L("",32,373,588,59,15,text);
            read=B("安装说明与署名",19,465,136,39,14);read.ForeColor=muted;
            remove=B("卸载音频库",171,465,113,39,14);remove.ForeColor=text;
            action=B("一键安装",412,459,204,52,18,true);action.TabIndex=0;locate.TabIndex=1;
            read.TabIndex=2;remove.TabIndex=3;AcceptButton=action;
            locate.Click+=delegate{Choose();};
            read.Click+=delegate{Notes();};
            action.Click+=delegate{if(done)Close();else if(root==null)Choose();else Run(false);};
            remove.Click+=delegate{
                if(MessageBox.Show(this,"将移除音频加载行，把音频库移到备份目录。保留工坊订阅和其他模组。","卸载全地图音频库？",
                    MessageBoxButtons.OKCancel,MessageBoxIcon.Question,MessageBoxDefaultButton.Button2)==DialogResult.OK) Run(true);
            };
            if(roots.Count==1)SelectGame(roots[0]);
            else {
                path.Text=roots.Count==0?"未自动找到游戏":"发现多个游戏目录，请选择要使用的版本";
                status.Text="请选择 Steam 游戏目录里的 left4dead2.exe。";status.ForeColor=gold;
                locate.Visible=false;action.Text="选择游戏";remove.Visible=false;
            }
        }
        void SelectGame(string p){
            if(!Steam.Valid(p)){MessageBox.Show(this,"请选中《求生之路 2》安装目录里的 left4dead2.exe。");return;}
            root=Path.GetFullPath(p);
            string display=Path.GetPathRoot(root).ToUpperInvariant()+root.Substring(Path.GetPathRoot(root).Length);
            if(TextRenderer.MeasureText(display,path.Font).Width>path.Width-8) {
                string suffix=Path.GetFileName(root);
                string middle=Path.GetDirectoryName(root);
                while(!String.IsNullOrEmpty(middle)){
                    string more=Path.GetFileName(middle);
                    if(more.Length==0||TextRenderer.MeasureText("C:\\…\\"+more+"\\"+suffix,path.Font).Width>path.Width-8)break;
                    suffix=more+"\\"+suffix;middle=Path.GetDirectoryName(middle);
                }
                display=Path.GetPathRoot(root).ToUpperInvariant()+"…\\"+suffix;
            }
            path.Text=display;tips.SetToolTip(path,root);
            bool folder=Directory.Exists(Path.Combine(root,GameInfo.Library));
            bool line=false;
            try{line=new GameInfo(root).Mounted;}catch{}
            action.Text=folder||line?"检查并修复":"一键安装";locate.Visible=true;remove.Visible=folder||line;
            status.ForeColor=text;
            if(Steam.Playing(root)) {status.Text="游戏正在运行。请完全退出《求生之路 2》后再继续。";status.ForeColor=warn;}
            else if(line&&folder)status.Text="发现现有音频库。将检查文件和加载顺序，已正常的内容保持原样。";
            else if(line||folder) {status.Text="检测到音频库安装不完整，可以自动补齐文件和加载行。";status.ForeColor=warn;}
            else status.Text="安装前自动备份 gameinfo.txt，再添加音频库和加载行。";
            if(File.Exists(Path.Combine(root,@"left4dead2\addons\cg_gauntlet_tonfa.vpk")))
                status.Text+="\r\n检测到本地主包，订阅工坊版时请避免同时启用两份。";
        }
        void Choose(){
            using(var f=new OpenFileDialog{Filter="求生之路 2 |left4dead2.exe",Title="选择游戏目录中的 left4dead2.exe",CheckFileExists=true,RestoreDirectory=true}) {
                if(root!=null)f.InitialDirectory=root;
                if(f.ShowDialog(this)==DialogResult.OK&&Path.GetFileName(f.FileName).Equals("left4dead2.exe",StringComparison.OrdinalIgnoreCase))SelectGame(Path.GetDirectoryName(f.FileName));
            }
        }
        internal void Run(bool uninstall) {
            if(root==null||done)return;
            UseWaitCursor=true;
            try {
                status.Text=uninstall?"正在卸载音频库…":"正在检查游戏配置和声音文件…";status.Refresh();
                backup=Install.Apply(root,uninstall);
                done=true;
                heading.Text=uninstall?"全地图音频库已卸载":(backup==null?"音频库已是最新状态":"全地图音频库已就绪");
                subtitle.Text=uninstall?"已移除音频加载项。要一起移除手套主包，请在工坊取消订阅。":"16 段声音校验通过。启动游戏并启用手套，拿起警棍后右键试听响指。";
                status.ForeColor=green;
                status.Text=backup==null?"无需修改游戏文件。":("备份已保存在游戏目录下的 "+Install.Backups+" 文件夹。");
                if(backup!=null)tips.SetToolTip(status,backup);
                action.Text="完成";locate.Visible=false;remove.Visible=false;
            } catch(Exception e) {
                status.ForeColor=warn;status.Text="未完成。请按提示检查后重试。";UseWaitCursor=false;
                MessageBox.Show(this,e is UnauthorizedAccessException?"没有写入权限，请确认 Steam 库可写，且文件未设为只读。":e.Message,"无限手套",MessageBoxButtons.OK,MessageBoxIcon.Warning);
            } finally {UseWaitCursor=false;}
        }
        void Notes(){
            using(var f=new Form{Text="安装说明与署名",ClientSize=new Size(D(592),D(420)),StartPosition=FormStartPosition.CenterParent,
                ShowInTaskbar=false,Icon=Icon,MinimizeBox=false,MaximizeBox=false,BackColor=BackColor,Padding=new Padding(D(20))})
            using(var sr=new StreamReader(Install.Asset("credits"))) {
                string note="全地图音频库  /  Windows · Steam\r\n\r\n"
                   +"先订阅手套主包并退出游戏。确认目录后点「一键安装」。程序只在本地读写，保留其他游戏配置和模组。音频库在游戏根目录 cg_gauntlet_audio，备份在 "+Install.Backups+"。\r\n\r\n"
                   +"游戏更新后失声时，退出游戏重新运行此程序，点「检查并修复」。要移除音效，请点「卸载音频库」。取消订阅只处理工坊主包。\r\n\r\n"
                   +"按需加载本机现有声音清单。服务器可能限制附加内容。主包和封面仅限非商业用途。\r\n\r\n";
                f.Controls.Add(new TextBox{Multiline=true,ReadOnly=true,ScrollBars=ScrollBars.Vertical,Dock=DockStyle.Fill,Font=F(14,false),
                    Text=note+sr.ReadToEnd().Replace("\r","").Replace("\n","\r\n"),BorderStyle=BorderStyle.None,BackColor=BackColor,ForeColor=text,SelectionLength=0});
                f.Shown+=delegate{((TextBox)f.Controls[0]).Select(0,0);};
                f.ShowDialog(this);
            }
        }
        protected override void Dispose(bool disposing) {
            if(disposing){if(cover!=null)cover.Dispose();tips.Dispose();}
            base.Dispose(disposing);
        }
        [STAThread] public static void Main() {
            Application.EnableVisualStyles();Application.SetCompatibleTextRenderingDefault(false);
            bool first;
            using(var m=new Mutex(true,@"Local\CGauntletWorkshopAudio018",out first)){
                if(!first){MessageBox.Show("安装器已经打开，请使用现有窗口。","无限手套");return;}
                try{Application.Run(new Window(Steam.Detect()));}
                catch(Exception e){MessageBox.Show(e.Message,"无限手套 · 安装器",MessageBoxButtons.OK,MessageBoxIcon.Warning);}
                finally{m.ReleaseMutex();}
            }
        }
    }
}
