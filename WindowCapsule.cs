using System;
using System.Windows.Forms;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Runtime.InteropServices;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Diagnostics;
using System.IO;
using H=System.IntPtr;
class Box:Form {
 const string U="user32.dll",key="WindowBox.Managed.6389";
 [DllImport(U)] static extern bool IsWindowVisible(H h);
 [DllImport(U)] static extern bool IsIconic(H h);
 [DllImport(U)] static extern bool ShowWindowAsync(H h,int n);
 [DllImport(U)] static extern bool SetForegroundWindow(H h);
 [DllImport(U)] static extern H GetWindow(H h,int n);
 [DllImport(U)] static extern H GetForegroundWindow();
 [DllImport(U)] static extern uint GetWindowThreadProcessId(H h,out int pid);
 [DllImport(U)] static extern bool PostMessage(H h,int m,H w,H l);
 [DllImport(U,CharSet=CharSet.Unicode)] static extern int GetWindowText(H h,StringBuilder s,int n);
 [DllImport(U)] static extern bool SetProp(H h,string k,H v);
 [DllImport(U)] static extern H GetProp(H h,string k);
 [DllImport(U)] static extern H RemoveProp(H h,string k);
 delegate bool Callback(H h,H p);
 [DllImport(U)] static extern bool EnumWindows(Callback f,H p);
 [DllImport(U)] static extern bool GetGUIThreadInfo(uint id,ref Info i);
 [StructLayout(LayoutKind.Sequential)] struct Info {public int size,flags; public H active,focus,capture,menu,move,caret; public Rectangle r;}
 static List<Box> boxes=new List<Box>();
 static Color[] colors={Color.Plum,Color.SkyBlue,Color.Aquamarine,Color.SandyBrown};
 static string file=Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"groups.txt");
 static int self=Process.GetCurrentProcess().Id;
 static string Title(H h){var s=new StringBuilder(512);GetWindowText(h,s,512);return s.ToString();}
 static List<H> All(){var a=new List<H>();EnumWindows(delegate(H h,H p){a.Add(h);return true;},H.Zero);return a;}
 static bool Managed(H h){return GetProp(h,key)!=H.Zero;}
 static bool CanCollect(H h){
 return IsWindowVisible(h)&&(Managed(h)?boxes.Any(b=>b.items.ContainsKey(h)):Eligible(h));}
 static bool Eligible(H h){int id;GetWindowThreadProcessId(h,out id);return id!=self && IsWindowVisible(h)&&GetWindow(h,4)==H.Zero&&!Managed(h)&&Title(h).Trim()!=""&&Title(h)!="Program Manager";}
 static void Release(H h){if(!Managed(h))return;RemoveProp(h,key);ShowWindowAsync(h,IsIconic(h)?9:8);}
 Dictionary<H,DateTime> items=new Dictionary<H,DateTime>();
 List<string> paths=new List<string>();
 string name; Label head,close,minus; bool folded; Panel body; bool pinned,drag,menu; Point start,origin; DateTime last;
 static void Save(){try{File.WriteAllLines(file,boxes.Select(b=>b.Left+"|"+b.Top+"|"+b.name+"|"+string.Join("|",b.paths)));}catch{ }}
 static Label L(Control c,string s,int x,int y,int w,int ht){
 var l=new Label{Text=s,Bounds=new Rectangle(x,y,w,ht),TextAlign=ContentAlignment.MiddleLeft,AutoEllipsis=true,UseMnemonic=false,Cursor=Cursors.Hand};
 c.Controls.Add(l);l.MouseEnter+=(o,e)=>l.BackColor=Color.FromArgb(78,91,113);l.MouseLeave+=(o,e)=>l.BackColor=Color.Transparent;return l;}
 Box(string n,int x,int y){
 name=n;Text="拾窗";FormBorderStyle=FormBorderStyle.None;ShowInTaskbar=false;TopMost=true;StartPosition=FormStartPosition.Manual;
 BackColor=Color.FromArgb(42,51,69);ForeColor=Color.White;Opacity=.91;Font=new Font("Microsoft YaHei UI",9);
 var a=Screen.FromPoint(new Point(x,y)).WorkingArea;
 Bounds=new Rectangle(Math.Max(a.Left,Math.Min(x,a.Right-148)),Math.Max(a.Top,Math.Min(y,a.Bottom-34)),148,34);
 var dot=L(this,"●",7,0,18,34);dot.Click+=(o,e)=>Choose();dot.ForeColor=colors[boxes.Count%4];head=L(this,n,25,0,74,34);minus=L(this,"−",99,0,22,34);minus.Click+=(o,e)=>Fold();close=L(this,"×",121,0,23,34);close.Visible=false;
 close.Click+=(o,e)=>Dissolve();
 body=new Panel{Left=0,Top=36,Width=148,AutoScroll=true,Visible=false};Controls.Add(body);
 head.MouseDown+=(o,e)=>{if(e.Button==MouseButtons.Left){drag=true;start=Cursor.Position;origin=Location;}};
 head.MouseMove+=(o,e)=>{if(drag){var p=Cursor.Position;if(Location==origin&&Math.Abs(p.X-start.X)<5&&Math.Abs(p.Y-start.Y)<5)return;Location=new Point(origin.X+p.X-start.X,origin.Y+p.Y-start.Y);}};
 head.MouseUp+=(o,e)=>{if(!drag)return;drag=false;if(Location!=origin){var a2=Screen.FromPoint(Cursor.Position).WorkingArea;Left=Math.Max(a2.Left,Math.Min(Left,a2.Right-Width));Top=Math.Max(a2.Top,Math.Min(Top,a2.Bottom-Height));}if(Location==origin){if((ModifierKeys&Keys.Shift)!=0){if(Explorer(recent)&&IsWindowVisible(recent))Collect(recent);else Choose();return;}Rename();}Save();};
 var m=new ContextMenuStrip();ContextMenuStrip=m;
 m.Opening+=(o,e)=>menu=true;m.Closed+=(o,e)=>{menu=false;last=DateTime.Now;};
 var pick=new ToolStripMenuItem("收纳已打开窗口");m.Items.Add(pick);
 pick.DropDownItems.Add("…");pick.DropDownOpening+=(o,e)=>{pick.DropDownItems.Clear();foreach(var h in All().Where(CanCollect)){H t=h;pick.DropDownItems.Add(Title(h).Replace("&","&&"),null,(u,v)=>Collect(t));}if(pick.DropDownItems.Count==0)pick.DropDownItems.Add("暂无可选窗口");};
 m.Items.Add("添加文件…",null,(o,e)=>{using(var dlg=new OpenFileDialog{Multiselect=true})if(dlg.ShowDialog(this)==DialogResult.OK)AddPaths(dlg.FileNames);});
 m.Items.Add("添加文件夹…",null,(o,e)=>{using(var dlg=new FolderBrowserDialog())if(dlg.ShowDialog(this)==DialogResult.OK)AddPaths(new[]{dlg.SelectedPath});});
 m.Items.Add("新建胶囊",null,(o,e)=>{var b=new Box("新分组",Left,Top+44);b.Rename();Save();});
 var pin=new ToolStripMenuItem("固定展开");m.Items.Add(pin);m.Opening+=(o,e)=>pin.Checked=pinned;
 pin.Click+=(o,e)=>{if(pinned)Fold();else{folded=false;pinned=true;Expand(true);}};
 Deactivate+=(o,e)=>Done(true);
 m.Items.Add("重命名",null,(o,e)=>Rename());
 m.Items.Add("释放本组窗口",null,(o,e)=>{foreach(var h in items.Keys)Release(h);items.Clear();RefreshRows();});
 m.Items.Add("退出拾窗并释放所有窗口",null,(o,e)=>Application.Exit());
 foreach(Control c in Controls)Wire(c);Wire(this);
 FormClosing+=(o,e)=>{if(e.CloseReason==CloseReason.UserClosing){e.Cancel=true;BeginInvoke(new Action(Dissolve));}}; boxes.Add(this);Expand(false);Show();}
 TextBox editor;
 void Rename(){
 if(editor!=null)return;
 var t=new TextBox{Left=23,Top=6,Width=103,Text=name,MaxLength=32,BorderStyle=BorderStyle.FixedSingle,BackColor=Color.FromArgb(65,78,102),ForeColor=Color.White};
 editor=t;Controls.Add(t);t.BringToFront();
 t.KeyDown+=(o,e)=>{if(e.KeyCode==Keys.Enter||e.KeyCode==Keys.Escape){e.SuppressKeyPress=true;Done(e.KeyCode==Keys.Enter);}};
 t.LostFocus+=(o,e)=>{if(editor==t)Done(true);};
 Activate();t.Focus();t.SelectAll();}
 void Done(bool commit){
 var t=editor;if(t==null)return;editor=null;
 string value=t.Text.Replace("|","").Trim();
 if(commit&&value.Length>0){name=head.Text=value;Save();}
 t.Dispose();last=DateTime.Now;} void Wire(Control c){
 c.AllowDrop=true;
 c.DragEnter+=Offer;c.DragOver+=Offer;
 c.DragLeave+=(o,e)=>{BackColor=Color.FromArgb(42,51,69);};
 c.DragDrop+=(o,e)=>{Offer(o,e);BackColor=Color.FromArgb(42,51,69);
 if(e.Effect==DragDropEffects.None)return;
 var files=e.Data.GetData(DataFormats.FileDrop) as string[];
 if(files==null)return;
 AddPaths(files);}; } void AddPaths(string[] files){foreach(var p in files)if(!paths.Contains(p,StringComparer.OrdinalIgnoreCase))paths.Add(p);
 Save();last=DateTime.Now;Expand(true);BringToFront();
 }
 void Offer(object sender,DragEventArgs e){
 e.Effect=DragDropEffects.None;
 if(!e.Data.GetDataPresent(DataFormats.FileDrop))return;
 foreach(var v in new[]{DragDropEffects.Link,DragDropEffects.Copy})if((e.AllowedEffect&v)!=0){e.Effect=v;break;}
 if(e.Effect!=DragDropEffects.None)BackColor=Color.FromArgb(42,109,103);
 }
 bool closing; DateTime deadline;
 void Dissolve(){if(items.Count+paths.Count>0){var r=MessageBox.Show(this,"是 = 请求关闭组内窗口\n否 = 释放窗口到桌面\n取消 = 保留分组\n解散会移除本组快捷入口，原文件不受影响。","解散 "+name,MessageBoxButtons.YesNoCancel,MessageBoxIcon.Question,MessageBoxDefaultButton.Button3);
 if(r==DialogResult.Cancel)return;if(r==DialogResult.Yes&&items.Count>0){closing=true;deadline=DateTime.Now.AddSeconds(3);foreach(var h in items.Keys.ToArray())Request(h);return;}}
 foreach(var h in items.Keys)Release(h);boxes.Remove(this);Dispose();Save();if(boxes.Count==0)Application.Exit();}
 void Request(H h){if(!Managed(h))return;Wake(h);PostMessage(h,16,H.Zero,H.Zero);}
 void Take(H h){if(!Eligible(h)||!SetProp(h,key,new H(self))){MessageBox.Show("无法收纳此窗口");return;}items[h]=DateTime.Now;ShowWindowAsync(h,0);RefreshRows();}
 void Wake(H h){if(!Managed(h))return;items[h]=DateTime.Now.AddSeconds(1);ShowWindowAsync(h,IsIconic(h)?9:5);SetForegroundWindow(h);}
 void RefreshRows(){if(body.Visible)Expand(true);}
 ToolTip tips=new ToolTip(); void Row(string s,int i,Action open,Action remove,Action release,H target=default(H)){
 int y=i*30;var l=L(body,"  "+s,3,y,target==H.Zero?103:81,30);tips.SetToolTip(l,s);var x=L(body,"×",108,y,23,30); Wire(l);Wire(x);x.Visible=false;
 if(target!=H.Zero){var min=L(body,"−",85,y,22,30);min.Visible=false;Wire(min);min.Click+=(o,e)=>HideOne(target);}
 l.MouseUp+=(o,e)=>{if(e.Button==MouseButtons.Left)open();if(e.Button==MouseButtons.Middle)remove();};x.Click+=(o,e)=>remove();
 if(release!=null){var m=new ContextMenuStrip();m.Items.Add("解除收纳",null,(o,e)=>release());l.ContextMenuStrip=m;}
 }
 void Expand(bool on){
 SuspendLayout();tips.RemoveAll();while(body.Controls.Count>0)body.Controls[0].Dispose();int i=0;
 if(on){foreach(var h in items.Keys){H t=h;Row(Title(t),i++,()=>Wake(t),()=>Request(t),()=>{Release(t);items.Remove(t);RefreshRows();},t);}
 foreach(var path in paths){string p=path;Row(Path.GetFileName(p.TrimEnd('\\'))==""?p:Path.GetFileName(p),i++,()=>{try{Process.Start(new ProcessStartInfo(p){UseShellExecute=true});}catch{MessageBox.Show("无法打开该路径");}},()=>{paths.Remove(p);Save();RefreshRows();},null);}
 if(i==0)Wire(L(body,"  拖入文件或文件夹",3,0,144,30));}
 body.Height=Math.Min(300,Math.Max(1,i)*30);body.Visible=on;minus.Visible=close.Visible=on;Size=on?new Size(148,body.Height+40):new Size(148,34);
 var a=Screen.FromControl(this).WorkingArea;if(Bottom>a.Bottom)Top=a.Bottom-Height;if(Right>a.Right)Left=a.Right-Width;
 var g=new GraphicsPath();int d=on?20:34;g.AddArc(0,0,d,d,180,90);g.AddArc(Width-d,0,d,d,270,90);g.AddArc(Width-d,Height-d,d,d,0,90);g.AddArc(0,Height-d,d,d,90,90);g.CloseFigure();Region=new Region(g);g.Dispose();ResumeLayout();}
 void Tick(){
 bool changed=false;foreach(var h in items.Keys.ToArray()){if(!Managed(h)){items.Remove(h);changed=true;}else if(IsWindowVisible(h)&&IsIconic(h)&&DateTime.Now>items[h])ShowWindowAsync(h,0);}
 if(changed)RefreshRows();if(DateTime.Now>deadline)closing=false;if(closing&&items.Count==0){paths.Clear();Dissolve();return;}
 if(editor!=null||menu||drag||Control.MouseButtons!=MouseButtons.None)return;
 Point p=Cursor.Position;if(!Bounds.Contains(p))folded=false;if(Bounds.Contains(p)){if(folded)return;last=DateTime.Now;if(!body.Visible){BringToFront();Expand(true);}
 foreach(Control c in body.Controls)if(c.Text=="×"||c.Text=="−")c.Visible=c.Top<=body.PointToClient(p).Y&&body.PointToClient(p).Y<c.Bottom;
 }else if(!pinned&&body.Visible&&(DateTime.Now-last).TotalMilliseconds>320)Expand(false);}
 void Fold(){pinned=false;folded=true;Expand(false);}
 void HideOne(H h){if(items.ContainsKey(h)&&Managed(h))ShowWindowAsync(h,0);}
 ContextMenuStrip activeList; void Choose(){
 var list=activeList=new ContextMenuStrip();list.Items.Add("选择要收进「"+name+"」的窗口").Enabled=false;
 list.Items.Add(new ToolStripSeparator());
 foreach(var h in All().Where(CanCollect)){H t=h;list.Items.Add(Title(t).Replace("&","&&"),null,(o,e)=>Collect(t));}
 if(list.Items.Count==2)list.Items.Add("暂无可选窗口").Enabled=false;
 menu=true;list.Closed+=(o,e)=>{menu=false;last=DateTime.Now;activeList=null;if(IsHandleCreated)BeginInvoke(new Action(list.Dispose));};
 list.Show(this,new Point(0,34));}
 [DllImport(U)] static extern H WindowFromPoint(Point p);
 [DllImport(U)] static extern H GetAncestor(H h,uint flags);
 [DllImport(U,CharSet=CharSet.Unicode)] static extern int GetClassName(H h,StringBuilder s,int n);
 static bool AtBar(Point p){
 var s=new StringBuilder(128);GetClassName(GetAncestor(WindowFromPoint(p),2),s,128);
 return s.ToString()=="Shell_TrayWnd"||s.ToString()=="Shell_SecondaryTrayWnd";}
 [DllImport(U)] static extern bool GetWindowRect(H h,out Rectangle bounds);
 [DllImport(U)] static extern uint GetDpiForWindow(H h);
 static H recent,source;
 static Point startPt;
 static bool Explorer(H h){var s=new StringBuilder(80);GetClassName(h,s,80);return s.ToString()=="CabinetWClass";}
 static bool InStrip(H h,Point pt){
 Rectangle r;if(!Explorer(h)||!GetWindowRect(h,out r))return false;
 double z=Math.Max(1,GetDpiForWindow(h)/96.0);
 return pt.Y>=r.Top&&pt.Y<r.Top+53*z&&pt.X>=r.Left&&pt.X<r.Width;}
 void Collect(H h){
 if(!IsWindowVisible(h))return;
 foreach(var old in boxes)if(old.items.ContainsKey(h)&&Managed(h)){
 if(old==this){HideOne(h);RefreshRows();return;}old.items.Remove(h);old.RefreshRows();items[h]=DateTime.Now;ShowWindowAsync(h,0);RefreshRows();return;}
 if(Eligible(h))Take(h);else Choose();}
 static bool held,bar;
 static Box hover;
 static Box Hit(Point p){return boxes.LastOrDefault(b=>!b.IsDisposed&&b.Bounds.Contains(p));}
 static void Poll(){
 bool down=(Control.MouseButtons&MouseButtons.Left)!=0;Point pt=Cursor.Position;Sample(down,pt);TrackMoving(down,pt);} static void Sample(bool down,Point pt){
  if(!down&&!held){H f=GetForegroundWindow();if(f!=recent){int pid;GetWindowThreadProcessId(f,out pid);if(pid!=self)recent=f;}return;}
 if(down&&!held){bar=AtBar(pt);startPt=pt;var h=GetAncestor(WindowFromPoint(pt),2);source=InStrip(h,pt)?h:H.Zero;}
 held=down;
 if(!bar&&source==H.Zero)return;
 var b=Hit(pt);
 if(hover!=null&&!hover.IsDisposed)hover.BackColor=Color.FromArgb(42,51,69);
 hover=null;
 if(down){if(b!=null){hover=b;b.BackColor=Color.FromArgb(42,109,103);}return;}
 bar=false;moving=H.Zero;
  H target=source;source=H.Zero;
 if(b==null)return;
 if(target==H.Zero)b.BeginInvoke(new Action(b.Choose));
 else if(Math.Abs(pt.X-startPt.X)+Math.Abs(pt.Y-startPt.Y)>10){
 var fg=GetForegroundWindow();
 if(Explorer(fg)&&fg!=target){b.BeginInvoke(new Action(b.Choose));return;}
 b.BeginInvoke(new Action(()=>{if(Explorer(target)&&IsWindowVisible(target))b.Collect(target);else b.Choose();}));}}
 static H moving;
 static void DropMoving(Point pt){
 H h=moving;moving=H.Zero;
 var b=Hit(pt);
 if(b!=null&&CanCollect(h))b.Collect(h);}
 static void TrackMoving(bool down,Point pt){
 if(source!=H.Zero||bar){moving=H.Zero;return;}
 if(!down){if(moving!=H.Zero)DropMoving(pt);return;}
 var info=new Info();info.size=Marshal.SizeOf(info);
 if(GetGUIThreadInfo(0,ref info)&&info.move!=H.Zero)moving=info.move;}
 static void Pulse(){ foreach(var b in boxes.ToArray())b.Tick();}
 [STAThread] static void Main(string[] args){
 Application.EnableVisualStyles();
  if(args.Length==2&&args[0]=="guard"){
 int pid=int.Parse(args[1]);try{Process.GetProcessById(pid).WaitForExit();}catch(ArgumentException){}
 foreach(var h in All())if(GetProp(h,key)==new H(pid))Release(h);return;}
 if(args.Length>0&&args[0]=="dummy"){Application.Run(new Form{Text="WindowBoxTestOnly",ShowInTaskbar=true});return;}
 if(args.Length>0&&args[0]=="check"){Test(args[1]);return;}
 bool first;using(var mutex=new System.Threading.Mutex(true,"Local\\WindowBox6389",out first)){if(!first){MessageBox.Show("拾窗正在运行。请先右键旧胶囊退出，再启动新版。");return;}Process.Start(Application.ExecutablePath,"guard "+self);
 foreach(var h in All().Where(Managed))Release(h);
 try{if(File.Exists(file))foreach(var line in File.ReadAllLines(file)){var p=line.Split('|');var b=new Box(p[2],int.Parse(p[0]),int.Parse(p[1]));b.paths.AddRange(p.Skip(3).Where(s=>s!=""));}}catch{}
 if(boxes.Count==0){int x=Screen.PrimaryScreen.WorkingArea.Width/2-234;foreach(var s in new[]{"毕业论文","课程学习","项目开发"}){new Box(s,x,16);x+=158;}}
 var poll=new Timer{Interval=15};poll.Tick+=(o,e)=>Poll();poll.Start();var timer=new Timer{Interval=100};timer.Tick+=(o,e)=>Pulse();timer.Start();
 try{Application.Run();}finally{foreach(var b in boxes)foreach(var h in b.items.Keys)Release(h);Save();}}}
 static void Wait(){for(int i=0;i<15;i++){Application.DoEvents();System.Threading.Thread.Sleep(30);}}
 static void Test(string log){
 var p=Process.Start(Application.ExecutablePath,"dummy");try{p.WaitForInputIdle(5000);Wait();H h=p.MainWindowHandle;if(h==H.Zero)throw new Exception("no window"); file=log+".config";
 var b=new Box("测试",100,100);
  Action<string> mouse=m=>typeof(Control).GetMethod(m,System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Instance).Invoke(b.head,new object[]{new MouseEventArgs(MouseButtons.Left,1,10,10,0)});
 Action<Keys> keypress=k=>typeof(Control).GetMethod("OnKeyDown",System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Instance).Invoke(b.editor,new object[]{new KeyEventArgs(k)});
 mouse("OnMouseDown");mouse("OnMouseUp");bool selected=b.editor.SelectedText=="测试";b.editor.Text="中文名称";keypress(Keys.Enter);
 bool stored=File.ReadAllText(file).Contains("中文名称");b.Rename();b.editor.Text="取消";keypress(Keys.Escape);bool cancel=b.name=="中文名称";
 b.Rename();b.editor.Text="  ";keypress(Keys.Enter);bool blank=b.name=="中文名称";
 b.Rename();b.editor.Text="改名成功";b.ActiveControl=null;b.Focus();Wait();
 File.WriteAllText(log+".rename","selected="+selected+" saved="+stored+" cancel="+cancel+" blank="+blank+" blur="+(b.name=="改名成功"));
 var d=new DataObject();d.SetData(DataFormats.FileDrop,new string[]{Application.ExecutablePath,Path.GetDirectoryName(log)});
 var ev=new DragEventArgs(d,0,0,0,DragDropEffects.Copy,DragDropEffects.None);
 Action<Control,string> fire=(c,m)=>typeof(Control).GetMethod(m,System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Instance).Invoke(c,new object[]{ev});
 fire(b.head,"OnDragEnter");fire(b.head,"OnDragDrop");fire(b.body.Controls[0],"OnDragDrop");
 string result="copy="+(ev.Effect==DragDropEffects.Copy)+" fileFolderDedup="+(b.paths.Count==2&&File.ReadAllText(file).Contains(Application.ExecutablePath))+" width="+b.Width;
 var bottom=Screen.PrimaryScreen.Bounds;
 Sample(true,new Point(bottom.Width/2,bottom.Bottom-9));var pos=new Point(b.Left+40,b.Top+10);
 Sample(true,pos);Sample(false,pos);Wait();
 var pop=b.activeList;bool fallback=pop==null;if(fallback){b.Choose();pop=b.activeList;}
 var item=pop.Items.Cast<ToolStripItem>().First(i=>i.Text=="WindowBoxTestOnly");item.PerformClick();if(pop.Visible)pop.Close();Wait();
 string r=result+" fallback="+fallback+" picker="+b.items.ContainsKey(h)+" hidden="+!IsWindowVisible(h);b.Expand(true);b.Wake(h);Wait();  r+=" restored="+IsWindowVisible(h);
 moving=h;TrackMoving(false,pos);Wait();r+=" repeat="+(!IsWindowVisible(h)&&b.items.Count==1);
 b.Wake(h);Wait();var other=new Box("second",330,100);
 moving=h;TrackMoving(false,new Point(other.Left+35,other.Top+10));Wait();
 r+=" transfer="+(!IsWindowVisible(h)&&b.items.Count==0&&other.items.ContainsKey(h));
 other.Wake(h);Wait();moving=h;TrackMoving(false,pos);Wait();
 r+=" back="+(!IsWindowVisible(h)&&b.items.Count==1&&other.items.Count==0);
 b.Wake(h);Wait();
 Action<Control> click=c=>typeof(Control).GetMethod("OnClick",System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Instance).Invoke(c,new object[]{EventArgs.Empty});
 click(b.body.Controls.Cast<Control>().First(c=>c.Text=="−"));Wait();r+=" rowMinus="+(!IsWindowVisible(h)&&Managed(h));
 click(b.minus);r+=" fold="+(!b.body.Visible&&b.Height==34&&b.folded);
 r+=" hit="+(Hit(new Point(b.Left+12,b.Top+10))==b);
 var bounds=Screen.PrimaryScreen.Bounds;r+=" bar="+AtBar(new Point(bounds.Width/2,bounds.Bottom-9));
 b.Wake(h);Wait();Wait();Wait();ShowWindowAsync(h,6);Wait();b.Tick();Wait();r+=" recaptured="+!IsWindowVisible(h);Release(h);Wait();r+=" released="+IsWindowVisible(h); b.Take(h);Wait();var owner=Process.Start(Application.ExecutablePath,"dummy");owner.WaitForInputIdle(5000);Wait();
 SetProp(h,key,new H(owner.Id));var guard=Process.Start(Application.ExecutablePath,"guard "+owner.Id);Wait();owner.CloseMainWindow();guard.WaitForExit(3500);Wait();r+=" guard="+(IsWindowVisible(h)&&!Managed(h));
 var info=new Info();info.size=Marshal.SizeOf(info);
 r+=" explorerStrip="+All().Where(t=>Explorer(t)&&IsWindowVisible(t)&&!IsIconic(t)).Count(t=>{Rectangle rc;return GetWindowRect(t,out rc)&&InStrip(t,new Point(rc.Left+60,rc.Top+25))&&!InStrip(t,new Point(rc.Left+60,rc.Top+250));});r+=" gui="+GetGUIThreadInfo(0,ref info);
 File.WriteAllText(log,r);}catch(Exception e){File.WriteAllText(log,e.ToString());}finally{p.Refresh();p.CloseMainWindow();}}
}










