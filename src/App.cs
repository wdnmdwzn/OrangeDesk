using System;
using System.IO;
using System.Linq;
using System.Threading;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Interop;
using System.Windows.Markup;
using System.Windows.Threading;
using Forms=System.Windows.Forms;
using Microsoft.Win32;

namespace Orange {
 partial class App : Application {
    Window win;
    Store store;
    Notebook book;
    Forms.NotifyIcon tray;
    EventWaitHandle summon;
    IntPtr handle;
    bool history, quitting, test, moving, login;
    string folder;
    DateTime today;
    DateTime lastInput;
    DispatcherTimer pulse = new DispatcherTimer {Interval=TimeSpan.FromSeconds(1)};
    const string TitleText = "橘子清单";
    const string StartupKey = @"Software\Microsoft\Windows\CurrentVersion\Run";

    [STAThread]
    static int Main(string[] args) {
        var app=new App();
        app.ShutdownMode=ShutdownMode.OnExplicitShutdown;
        app.test=args.Contains("--test");
        app.login=args.Contains("--login");
#if DESKTOP_CHECK
        app.test=true;
#endif
        app.folder=app.test ? Path.Combine(Path.GetTempPath(),"OrangeCheck-"+Guid.NewGuid().ToString("N")) :
          Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"OrangeDesk");
        bool first;
        using(var gate=new Mutex(true, app.test ? null : @"Local\OrangeDesk.v1", out first)) {
            using(app.summon=new EventWaitHandle(false,EventResetMode.AutoReset,app.test ? null : @"Local\OrangeDesk.summon.v1")) {
                if(!first){app.summon.Set();return 0;}
                try {
                    app.Init();
#if DESKTOP_CHECK
                    app.RunDesktopCheck();
#else
                    if(app.test) {app.Test();return 0;}
#endif
                    return app.Run();
                } catch(Exception ex) {
                    if(app.test) File.WriteAllText("test.log",ex.ToString());
                    else MessageBox.Show("无法打开清单。数据目录为\n"+app.folder+"\n\n"+ex.GetBaseException().Message,TitleText);
                    return 1;
                } finally {
                    app.DetachWall();
                    if(app.tray!=null) app.tray.Dispose();
                    gate.ReleaseMutex();
                }
            }
        }
    }
    static Stream Asset(string name) {return Assembly.GetExecutingAssembly().GetManifestResourceStream(name);}
    T Ui<T>(string name) where T:FrameworkElement {return (T)win.FindName(name);}
    Button Btn(string name){return Ui<Button>(name);}
    void Click(string name, Action action){Btn(name).Click+=(s,e)=>action();}
    void ShowPart(string name,bool show) {Ui<FrameworkElement>(name).Visibility=show?Visibility.Visible:Visibility.Collapsed;}
    static SolidColorBrush ColorOf(string hex){return new SolidColorBrush((Color)ColorConverter.ConvertFromString(hex));}
    static string Exe {get{return Assembly.GetExecutingAssembly().Location;}}
    void Init() {
        store=new Store(folder);
        book=store.Read();
        using(var x=Asset("main.xaml"))win=(Window)XamlReader.Load(x);
        MainWindow=win;
        using(var icon=Asset("orange.ico"))
            win.Icon=BitmapFrame.Create(icon,BitmapCreateOptions.None,BitmapCacheOption.OnLoad);
        var banner=Ui<Border>("Banner");
        var bitmap=new BitmapImage();
        using(var s=Asset("morning.png")){
            bitmap.BeginInit();bitmap.CacheOption=BitmapCacheOption.OnLoad;
            bitmap.DecodePixelWidth=1020;bitmap.StreamSource=s;bitmap.EndInit();
        }
        banner.Background=new ImageBrush(bitmap);
        banner.MouseLeftButtonDown+=(s,e)=>{
            if(e.LeftButton!=MouseButtonState.Pressed)return;
            moving=true;
            try {win.DragMove();}
            finally {moving=false;}
            Clamp();
            Commit(b=>{b.X=win.Left;b.Y=win.Top;});
        };
        BindEditor();
        win.PreviewMouseDown+=(s,e)=>lastInput=DateTime.UtcNow;
        win.PreviewKeyDown+=(s,e)=>lastInput=DateTime.UtcNow;
        Click("History",()=>Page(true));
        Click("HideEditor",()=>win.Hide());
        Click("Tasks",()=>Page(false));
        Click("Options",OpenMenu);
        Click("Undo",Undo);
        Ui<Border>("Track").SizeChanged+=(s,e)=>UpdateProgress();
        win.PreviewKeyDown+=(s,e)=>{
            if(e.Key==Key.Escape){
                if(history) Page(false);
                else if(editId!=null) Reset();
                else if(Scheduled) SetTime(null);
                else Keyboard.ClearFocus();
                e.Handled=true;
            }
        };
        win.Closing+=(s,e)=>{if(!quitting){e.Cancel=true;win.Hide();}};
        win.SizeChanged+=(s,e)=>Clamp();
        win.SourceInitialized+=(s,e)=>handle=new WindowInteropHelper(win).Handle;
        win.Left=DefaultX;
        win.Top=DefaultY;
        Page(false);
        if(test)return;
        tray=new Forms.NotifyIcon{Icon=new System.Drawing.Icon(Asset("orange.ico")),Text=TitleText+" · 单击打开",Visible=true};
        tray.MouseClick+=(s,e)=>{if(e.Button==Forms.MouseButtons.Left)Bring();};
        var menu=new Forms.ContextMenuStrip();
        menu.Items.Add("打开橘子清单",null,(s,e)=>Bring());
        menu.Items.Add("完成记录",null,(s,e)=>{Bring();Page(true);});
        menu.Items.Add("收起管理窗口",null,(s,e)=>win.Hide());
        menu.Items.Add("退出并停止提醒",null,(s,e)=>Quit());
        tray.ContextMenuStrip=menu;
        if(!login)Bring();
        pulse.Tick+=(s,e)=>Tick();
        pulse.Start();
        Tick();
    }
    double DefaultX {get{return SystemParameters.WorkArea.Left+(SystemParameters.WorkArea.Width-win.Width)/2;}}
    double DefaultY {get{return SystemParameters.WorkArea.Top+SystemParameters.WorkArea.Height*.12;}}
    void Clamp(){
        if(moving)return;
        Rect r=SystemParameters.WorkArea;
        win.Left=Math.Max(r.Left-12,Math.Min(win.Left,r.Right-win.Width+12));
        win.Top=Math.Max(r.Top-12,Math.Min(win.Top,r.Bottom-win.ActualHeight+12));
    }
    void Tick(){
        if(summon.WaitOne(0)) Bring();
        // A blinking caret keeps a layered WPF window rendering even when idle.
        if(input.IsKeyboardFocused && input.Text.Length==0 && editId==null && !Scheduled &&
           DateTime.UtcNow-lastInput>TimeSpan.FromSeconds(30))Keyboard.ClearFocus();
        if(today!=DateTime.Today) {Page(false);Clamp();}
        SyncWall();
        if(!moving)Alert();
    }
    void Bring(){
        if(history)Page(false);
        win.Show();
        win.WindowState=WindowState.Normal;
        Clamp();
        SetWindowPos(handle,IntPtr.Zero,0,0,0,0,3);
        win.Activate();
        lastInput=DateTime.UtcNow;
        input.Focus();
    }
    void Quit(){quitting=true;pulse.Stop();if(tray!=null)tray.Dispose();Shutdown();}
    [DllImport("user32.dll")]static extern bool SetWindowPos(IntPtr h,IntPtr z,int x,int y,int w,int height,uint flags);
    [DllImport("user32.dll",CharSet=CharSet.Unicode)]static extern IntPtr FindWindowEx(IntPtr p,IntPtr after,string type,string name);
    [DllImport("user32.dll")]static extern bool IsWindowVisible(IntPtr h);
    // Locate the Explorer desktop hosting the user's icons.
    IntPtr Desktop(){
        foreach(string cls in new[]{"Progman","WorkerW"}){
            IntPtr h=IntPtr.Zero;
            while((h=FindWindowEx(IntPtr.Zero,h,cls,null))!=IntPtr.Zero)
                if(IsWindowVisible(h) && FindWindowEx(h,IntPtr.Zero,"SHELLDLL_DefView",null)!=IntPtr.Zero)return h;
        }
        return IntPtr.Zero;
    }
    static string LoginCommand {get{return "\""+Exe+"\" --login";}}
    bool AutoStart(){
        using(var k=Registry.CurrentUser.OpenSubKey(StartupKey))return k!=null && k.GetValue("OrangeDesk") as string==LoginCommand;
    }
    void OpenMenu(){
        var m=new ContextMenu{FontFamily=win.FontFamily,FontSize=14,Background=ColorOf("#FFFBF5"),Foreground=win.Foreground};
        Action<string,Action> add=(label,act)=>{
            var i=new MenuItem{Header=label,Padding=new Thickness(7,6,15,6)};
            i.Click+=(s,e)=>{try{act();}catch(Exception ex){MessageBox.Show(ex.Message,TitleText);}};
            m.Items.Add(i);
        };
        bool enabled=AutoStart();
        add(book.LightInk?"壁纸文字换成深棕色":"壁纸文字换成米白色",()=>Commit(b=>b.LightInk=!b.LightInk));
        string[] positions={"右侧","中间","左侧"};
        for(int n=0;n<3;n++){
            int choice=n;
            add((book.WallPosition==choice?"✓  ":"　 ")+"壁纸待办放在"+positions[n],()=>Commit(b=>b.WallPosition=choice));
        }
        m.Items.Add(new Separator());
        add(enabled?"关闭登录自启":"开启登录自启",()=>{
            using(var k=Registry.CurrentUser.CreateSubKey(StartupKey)){
                if(enabled)k.DeleteValue("OrangeDesk",false);
                else k.SetValue("OrangeDesk",LoginCommand);
            }
        });
        add(book.Sound?"关闭提醒音":"开启提醒音",()=>Commit(b=>b.Sound=!b.Sound));
        add("管理窗口居中",()=>{win.Left=DefaultX;win.Top=DefaultY;Clamp();Commit(b=>{b.X=null;b.Y=null;});});
        add("打开数据文件夹",()=>System.Diagnostics.Process.Start("explorer.exe","\""+folder+"\""));
        m.Items.Add(new Separator());
        add("收起应用，保留壁纸",()=>win.Hide());
        add("退出并停止提醒",Quit);
        m.PlacementTarget=Btn("Options");
        m.Placement=System.Windows.Controls.Primitives.PlacementMode.Bottom;
        m.IsOpen=true;
    }
    // Change only copies. A failed disk write leaves the displayed data intact.
    bool Commit(Action<Notebook> change){
        var copy=new Notebook{Items=book.Items.ToList(),Sound=book.Sound,X=book.X,Y=book.Y,
            LightInk=book.LightInk,WallPosition=book.WallPosition};
        change(copy);
        try {store.Save(copy);}
        catch(Exception ex){
            if(test)throw;
            MessageBox.Show("这次修改没有保存。\n"+ex.GetBaseException().Message,TitleText);
            return false;
        }
        book=copy;
        WallChanged();
        return true;
    }
 }
}
