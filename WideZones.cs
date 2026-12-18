using System;
using System.Drawing;
using System.Windows.Forms;
using System.Runtime.InteropServices;
using System.IO;
using System.Collections.Generic;
using System.Threading;
class WideZones : ApplicationContext {
 [StructLayout(LayoutKind.Sequential)] public struct R {public int l,t,r,b;}
 [StructLayout(LayoutKind.Sequential)] struct Placement {public int size,flags,show;public Point min,max;public R normal;}
 delegate bool Visitor(IntPtr h,IntPtr p);
 [DllImport("user32.dll")] static extern bool EnumWindows(Visitor v, IntPtr p);
 [DllImport("user32.dll")] static extern bool IsZoomed(IntPtr h);
 [DllImport("user32.dll")] static extern bool IsIconic(IntPtr h);
 [DllImport("user32.dll")] static extern bool IsWindowVisible(IntPtr h);
 [DllImport("user32.dll")] static extern int GetWindowLong(IntPtr h,int i);
 [DllImport("user32.dll")] static extern bool GetWindowPlacement(IntPtr h,ref Placement p);
 [DllImport("user32.dll")] static extern bool ShowWindowAsync(IntPtr h,int n);
 [DllImport("user32.dll")] static extern bool SetWindowPos(IntPtr h,IntPtr z,int x,int y,int w,int height,int flags);
 [DllImport("user32.dll")] static extern bool GetWindowRect(IntPtr h,out R r);
 [DllImport("user32.dll")] static extern bool SetProcessDpiAwarenessContext(IntPtr c);
 [DllImport("dwmapi.dll")] static extern int DwmGetWindowAttribute(IntPtr h,int n,out R r,int bytes);
 [DllImport("user32.dll")] static extern bool DestroyIcon(IntPtr h);
 static string path=Path.Combine(Application.StartupPath,"layout.txt");
 static int left=25,middle=50;
 HashSet<IntPtr> previous=new HashSet<IntPtr>();
 class Move {public Rectangle target,area;public int? originalLeft;public int attempts,passes;}
 Dictionary<IntPtr,Move> pending=new Dictionary<IntPtr,Move>();
 NotifyIcon tray=new NotifyIcon();
 System.Windows.Forms.Timer timer=new System.Windows.Forms.Timer();
 bool enabled=true;
 static void LoadLayout(){
  try {string[] s=File.ReadAllText(path).Trim().Split(',');int a=int.Parse(s[0]),b=int.Parse(s[1]);
   if(a>=5 && b>=5 && a+b<=95){left=a;middle=b;}}catch{}
 }
 void Settings(){
  using(Form f=new Form()){
   f.Text="WideZones  |  分割比率"; f.ClientSize=new Size(350,145);f.FormBorderStyle=FormBorderStyle.FixedDialog;f.MaximizeBox=f.MinimizeBox=false;f.StartPosition=FormStartPosition.CenterScreen;
   NumericUpDown a=new NumericUpDown{Left=20,Top=43,Width=85,Minimum=5,Maximum=90,Value=left};
   NumericUpDown b=new NumericUpDown{Left=130,Top=43,Width=85,Minimum=5,Maximum=90,Value=middle};
   Label c=new Label{Left=243,Top=45,Width=95};
   Button ok=new Button{Text="保存",Left=240,Top=95,Width=85,DialogResult=DialogResult.OK};
   EventHandler update=delegate{decimal n=100-a.Value-b.Value;c.Text=n+" %";ok.Enabled=n>=5;};
   a.ValueChanged+=update;b.ValueChanged+=update;update(null,null);
   f.Controls.AddRange(new Control[]{a,b,c,ok,new Label{Left=20,Top=17,Text="左 (%)"},new Label{Left=130,Top=17,Text="中央 (%)"},new Label{Left=243,Top=17,Text="右 (自動)"},new Label{Left=20,Top=98,Width=210,Text="各区画は 5% 以上に設定"}});
   f.AcceptButton=ok;
   if(f.ShowDialog()==DialogResult.OK){
    try{File.WriteAllText(path,a.Value+","+b.Value);LoadLayout();}catch(Exception ex){MessageBox.Show(ex.Message);}
   }
  }
 }
 WideZones(){
  LoadLayout();
  ContextMenuStrip menu=new ContextMenuStrip();
  ToolStripMenuItem active=new ToolStripMenuItem("最大化を区画内に収める"){Checked=true,CheckOnClick=true};
  active.CheckedChanged+=delegate{enabled=active.Checked;tray.Text=enabled?"WideZones":"WideZones (停止中)";};
  menu.Items.Add(active);menu.Items.Add("分割比率を変更…",null,delegate{Settings();});
  menu.Items.Add("終了",null,delegate{timer.Stop();tray.Visible=false;tray.Dispose();ExitThread();});
  using(Bitmap bmp=new Bitmap(32,32)){
   using(Graphics g=Graphics.FromImage(bmp)){g.Clear(Color.FromArgb(20,74,137));g.FillRectangle(Brushes.White,2,5,6,22);g.FillRectangle(Brushes.Aqua,10,5,12,22);g.FillRectangle(Brushes.White,24,5,6,22);}
   IntPtr i=bmp.GetHicon();tray.Icon=(Icon)Icon.FromHandle(i).Clone();DestroyIcon(i);
  }
  tray.ContextMenuStrip=menu;tray.Text="WideZones";tray.Visible=true;
  Scan(false);timer.Interval=150;timer.Tick+=delegate{Scan(enabled);};timer.Start();
 }
 void Scan(bool apply){
  HashSet<IntPtr> current=new HashSet<IntPtr>();
  EnumWindows(delegate(IntPtr h,IntPtr unused){
   if(!IsWindowVisible(h)||!IsZoomed(h)||IsIconic(h))return true;
   current.Add(h);
   if(!apply||previous.Contains(h)||pending.ContainsKey(h))return true;
   int style=GetWindowLong(h,-16);
   if((style&0x00C40000)!=0x00C40000 || (GetWindowLong(h,-20)&0x80)!=0)return true;
   Screen screen=Screen.FromHandle(h);Rectangle area=screen.WorkingArea,full=screen.Bounds;
   if(full.Width<2*full.Height)return true;
   R r;if(!GetWindowRect(h,out r))return true;
   if(r.l==full.Left&&r.r==full.Right&&r.t==full.Top&&r.b==full.Bottom && area!=full)return true;
   Placement p=new Placement();p.size=Marshal.SizeOf(p);
   if(!GetWindowPlacement(h,ref p)||p.show!=3)return true;
   int x=(p.normal.l+p.normal.r)/2+area.Left-full.Left;
   int one=area.Left+area.Width*left/100,two=area.Left+area.Width*(left+middle)/100;
   int start=x<one?area.Left:x<two?one:two,end=x<one?one:x<two?two:area.Right;
   if(ShowWindowAsync(h,9))pending[h]=new Move{area=area,originalLeft=x>=one && x<two?(int?)(p.normal.l+area.Left-full.Left):null,target=Rectangle.FromLTRB(start,area.Top,end,area.Bottom)};
   return true;
  },IntPtr.Zero);
  previous=current;
  foreach(IntPtr h in new List<IntPtr>(pending.Keys)){
   Move move=pending[h];
   if(!IsWindowVisible(h)||IsIconic(h)||++move.attempts>12){pending.Remove(h);continue;}
   if(IsZoomed(h))continue;
   if(++move.passes>=3)pending.Remove(h);
   Rectangle a=move.target;R raw,visible;
   int l=0,t=0,r=0,b=0;
   if(GetWindowRect(h,out raw)&&DwmGetWindowAttribute(h,9,out visible,16)==0){
    if(!move.originalLeft.HasValue && visible.l==a.Left && visible.t==a.Top && visible.r==a.Right && visible.b==a.Bottom){pending.Remove(h);continue;}
    l=visible.l-raw.l;t=visible.t-raw.t;r=raw.r-visible.r;b=raw.b-visible.b;
    if(l<0||t<0||r<0||b<0||Math.Max(Math.Max(l,t),Math.Max(r,b))>32)l=t=r=b=0;
   }
   // WINDOWPLACEMENT includes the invisible resize border. Keep the visible left edge.
   if(move.originalLeft.HasValue){
    a.X=Math.Max(move.area.Left,Math.Min(move.originalLeft.Value+l,move.area.Right-a.Width));
   }
   SetWindowPos(h,IntPtr.Zero,a.Left-l,a.Top-t,a.Width+l+r,a.Height+t+b,0x4014);
  }
 }
 [STAThread] static void Main(string[] args){
  SetProcessDpiAwarenessContext(new IntPtr(-4));Application.EnableVisualStyles();
  bool first;using(Mutex m=new Mutex(true,@"Local\WideZones.taker",out first)){
   if(first)Application.Run(new WideZones());
  }
 }
}

