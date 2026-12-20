#if DESKTOP_CHECK
using System;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Runtime.InteropServices;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Threading;
namespace Orange {
 partial class App {
    [DllImport("user32.dll")] static extern IntPtr WindowFromPoint(System.Drawing.Point pt);
    [DllImport("user32.dll")] static extern IntPtr GetAncestor(IntPtr h,uint flags);
    [DllImport("user32.dll")] static extern int GetWindowThreadProcessId(IntPtr h,out int pid);
    [DllImport("user32.dll")] static extern bool GetWindowRect(IntPtr h,out System.Drawing.Rectangle rect);
    void CheckWallOutput(IntPtr parent,System.Text.StringBuilder log){
        // Inspect only the task area, and only while the desktop is exposed.
        var area=SystemParameters.WorkArea;
        var dpi=GetDpiForSystem()/96.0;
        int x=(int)Math.Round((area.Right-area.Width*.288)*dpi);
        int y=(int)Math.Round((area.Top+area.Height*.155)*dpi);
        int w=(int)(area.Width*.25*dpi), h=(int)(175*dpi);
        for(int j=0;j<h;j+=14)
        for(int i=0;i<w;i+=14){
            var hit=WindowFromPoint(new System.Drawing.Point(x+i,y+j));
            if(GetAncestor(hit,2)==parent)continue;
            int pid;GetWindowThreadProcessId(hit,out pid);
            if(keysSource!=null && hit==keysSource.Handle)continue;
            if(Describe(hit).Contains("橘子清单.exe") && (GetWindowLong(hit,-20)&0x8000080)==0x8000080)continue;
            log.AppendLine("covered at "+(x+i)+","+(y+j)+" by "+Describe(hit));return;
        }
        using(var b=new System.Drawing.Bitmap(w,h)){
            using(var g=System.Drawing.Graphics.FromImage(b))
                g.CopyFromScreen(x,y,0,0,b.Size,System.Drawing.CopyPixelOperation.SourceCopy);
            b.Save(Path.Combine(Path.GetDirectoryName(Exe),"wall-live.png"),System.Drawing.Imaging.ImageFormat.Png);
            log.AppendLine("actual wall pixels "+x+","+y+" size "+w+"x"+h);
        }
    }
    [DllImport("user32.dll",CharSet=CharSet.Unicode)]static extern int GetClassName(IntPtr h,System.Text.StringBuilder b,int n);
    string Describe(IntPtr h){
        var b=new System.Text.StringBuilder(80);GetClassName(h,b,80);
        return h+" "+b+" #"+GetWindowLong(h,-20).ToString("X");
    }
    void RunDesktopCheck(){
        test=false;
        book.Sound=false;
        if(Array.IndexOf(Environment.GetCommandLineArgs(),"--inspect")>=0){
            var summary=new System.Text.StringBuilder();
            var parent=Desktop();
            summary.AppendLine(Describe(parent));
            var top=GetWindow(parent,3);
            if(top!=IntPtr.Zero)summary.AppendLine("above desktop: "+Describe(top)+" / "+Describe(GetWindow(top,3)));
            int limit=32;
            for(var h=GetWindow(parent,5);h!=IntPtr.Zero && limit-->0;h=GetWindow(h,2)){
                int pid;
                GetWindowThreadProcessId(h,out pid);
                System.Drawing.Rectangle bounds;
                GetWindowRect(h,out bounds);
                summary.AppendLine(Describe(h)+" PID "+pid+" visible "+IsWindowVisible(h)+" at "+bounds.X+","+bounds.Y);
            }
            summary.AppendLine("first checkbox "+Describe(WindowFromPoint(new System.Drawing.Point(1853,250))));
            CheckWallOutput(parent,summary);
            File.WriteAllText(Path.Combine(Path.GetDirectoryName(Exe),"layers.log"),summary.ToString());
            Dispatcher.BeginInvoke(new Action(Quit));
            return;
        }
        string log=Path.Combine(Path.GetDirectoryName(Exe),"desktop.log");
        File.WriteAllText(log,"");
        Action<string> report=line=>File.AppendAllText(log,line+Environment.NewLine);
        try{
            book.Put(new Todo{Text="去楼下取快递",Due=today.AddDays(1).AddHours(9)});
            book.Put(new Todo{Text="买牛奶和明早的面包"});
            book.Put(new Todo{Text="把阳台的衣服收回来"});
            SyncWall();
            report("host "+Describe(wallHost));
            var child=GetWindow(wallHost,5);
            for(int i=0;child!=IntPtr.Zero && i<10;i++,child=GetWindow(child,2))report(Describe(child));
            report("ink "+Describe(inkSource.Handle)+" checks "+Describe(keysSource.Handle));
            int n=0;
            var timer=new DispatcherTimer{Interval=TimeSpan.FromMilliseconds(800)};
            timer.Tick+=(s,e)=>{
                try{
                    n++;
                    var p=keys.PointToScreen(new Point(24,29));
                    var point=new System.Drawing.Point((int)p.X,(int)p.Y);
                    var hit=WindowFromPoint(point);
                    System.Drawing.Rectangle rc;
                    GetWindowRect(keysSource.Handle,out rc);
                    var native=new System.Drawing.Point(rc.X+30,rc.Y+32);
                    report("native "+rc+" hit "+Describe(WindowFromPoint(native)));
                    report(n+" controls="+keys.Children.Count+" ink="+ink.Children.Count+" p="+point+" hit="+Describe(hit)+" dimensions="+keys.RenderSize);
                    if(n==1 || n==3){
                        var summary=new System.Text.StringBuilder();
                        CheckWallOutput(wallHost,summary);
                        report(summary.ToString());
                    }
                    if(n==2){
                        var control=(Button)keys.Children[0];
                        report("hit visual "+keys.InputHitTest(new Point(24,29)));
                        control.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                    }
                    if(n==3){
                        report("strike "+((TextBlock)ink.Children[0]).TextDecorations.Count+" history "+book.Items[0].Finished.HasValue);
                        ((Button)keys.Children[0]).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                    }
                    if(n==4){
                        report("restored "+(!book.Items[0].Finished.HasValue));
                        EndUndo();timer.Stop();Quit();
                    }
                }catch(Exception err){report(err.ToString());Quit();}
            };
            timer.Start();
        }catch(Exception ex){report(ex.ToString());throw;}
    }
 }
}
#endif
