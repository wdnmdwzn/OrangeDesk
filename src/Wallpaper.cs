using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Effects;
using System.Windows.Threading;

namespace Orange {
 partial class App {
    // On Windows 11, Explorer's no-redirection desktop can accept mouse input
    // for layered child HWNDs without compositing their pixels. Keep these two
    // independent non-activating surfaces just above the desktop instead.
    HwndSource inkSource, keysSource;
    Canvas ink, keys;
    IntPtr wallHost;
    Rect lastArea;
    double lastScale;
    int wallPage;
    bool wallDirty=true;
    string crossedId;
    DateTime crossedAt;
    DateTime retryWall;
    int wallMinute=-1;
    [DllImport("user32.dll")]static extern bool IsWindow(IntPtr h);
    [DllImport("user32.dll")]static extern bool IsIconic(IntPtr h);
    [DllImport("user32.dll")]static extern bool ShowWindow(IntPtr h,int cmd);
    [DllImport("user32.dll")]static extern uint GetDpiForSystem();
    [DllImport("user32.dll")]static extern int GetWindowLong(IntPtr h,int n);
    [DllImport("user32.dll")]static extern IntPtr GetWindow(IntPtr h,uint cmd);

    void WallChanged(){
        if(wallDirty)return;
        wallDirty=true;
        if(!test)Dispatcher.BeginInvoke(DispatcherPriority.Loaded,new Action(SyncWall));
    }
    void DetachWall(){
        wallHost=IntPtr.Zero;
        if(keysSource!=null && !keysSource.IsDisposed)keysSource.Dispose();
        if(inkSource!=null && !inkSource.IsDisposed)inkSource.Dispose();
        keysSource=inkSource=null;
        keys=ink=null;
    }
    static IntPtr NoActivate(IntPtr hwnd,int msg,IntPtr wp,IntPtr lp,ref bool handled){
        if(msg==0x21){handled=true;return new IntPtr(3);} // WM_MOUSEACTIVATE
        return IntPtr.Zero;
    }
    HwndSource Surface(bool interactive,Canvas view,int x,int y,int w,int h){
        var p=new HwndSourceParameters(interactive?"OrangeDesk.Checks":"OrangeDesk.Wallpaper",w,h);
        p.WindowStyle=unchecked((int)0x80000000); // WS_POPUP, initially hidden
        p.ExtendedWindowStyle=0x08000080 | (interactive?0:0x20);
        p.UsesPerPixelTransparency=true;
        p.TreatAsInputRoot=false;
        p.HwndSourceHook=NoActivate;
        p.SetPosition(x,y);
        var source=new HwndSource(p);
        source.SizeToContent=SizeToContent.Manual;
        source.CompositionTarget.BackgroundColor=Colors.Transparent;
        source.RootVisual=view;
        return source;
    }
    bool Alive(HwndSource src){
        return src!=null && !src.IsDisposed && IsWindow(src.Handle);
    }
    void PlaceWall(int x,int y,int w,int h){
        var a=inkSource.Handle;
        var b=keysSource.Handle;
        if(IsIconic(a))ShowWindow(a,4);
        if(IsIconic(b))ShowWindow(b,4);
        // GW_HWNDPREV is the next window towards the viewer. Ignore our own
        // windows while finding the insertion point, including after Win+D.
        var anchor=GetWindow(wallHost,3);
        for(int i=0;i<2 && (anchor==a || anchor==b);i++)anchor=GetWindow(anchor,3);
        const uint flags=0x0250; // no activation, show, leave owner order alone
        SetWindowPos(b,anchor,x,y,w,h,flags);
        SetWindowPos(a,b,x,y,w,h,flags);
    }
    void SyncWall(){
        if(quitting || test || DateTime.Now<retryWall)return;
        try {
            var host=Desktop();
            var area=SystemParameters.WorkArea;
            double scale=GetDpiForSystem()/96.0;
            if(host!=wallHost || !Alive(inkSource) || !Alive(keysSource) || lastArea!=area || lastScale!=scale){
                DetachWall();wallDirty=true;
            }
            if(host==IntPtr.Zero)return;
            if(wallMinute!=DateTime.Now.Minute){wallDirty=true;wallMinute=DateTime.Now.Minute;}
            if(!wallDirty && GetWindow(host,3)==inkSource.Handle && GetWindow(inkSource.Handle,3)==keysSource.Handle &&
                IsWindowVisible(keysSource.Handle) && IsWindowVisible(inkSource.Handle) &&
                !IsIconic(inkSource.Handle) && !IsIconic(keysSource.Handle))return;
            lastArea=area;lastScale=scale;
            double width=Math.Min(640,Math.Max(310,area.Width*.26));
            double height=Math.Max(250,area.Height*.77);
            double left=book.WallPosition==2 ? area.Left+.08*area.Width :
                book.WallPosition==1 ? area.Left+(area.Width-width)*.5 : area.Right-width-area.Width*.028;
            var origin=new System.Drawing.Point((int)Math.Round(left*scale),(int)Math.Round((area.Top+.155*area.Height)*scale));
            int w=(int)Math.Ceiling(width*scale), h=(int)Math.Ceiling(height*scale);
            if(inkSource==null){
                wallHost=host;
                ink=new Canvas();keys=new Canvas();
                inkSource=Surface(false,ink,origin.X,origin.Y,w,h);
                keysSource=Surface(true,keys,origin.X,origin.Y,w,h);
            }
            if(wallDirty)LayoutWall(width,height);
            PlaceWall(origin.X,origin.Y,w,h);
            wallDirty=false;
        } catch(Exception ex){
            DetachWall();wallDirty=true;retryWall=DateTime.Now.AddSeconds(10);
            if(tray!=null)tray.ShowBalloonTip(4000,TitleText,"桌面连接暂时不可用，稍后会重试。"+ex.Message,System.Windows.Forms.ToolTipIcon.Warning);
#if DESKTOP_CHECK
            throw;
#endif
        }
    }
    static void At(Canvas parent,UIElement item,double x,double y){
        Canvas.SetLeft(item,x);Canvas.SetTop(item,y);parent.Children.Add(item);
    }
    string WallColor {get{return book.LightInk?"#FFF6E6":"#452413";}}
    TextBlock WallText(string text,double size,string color){
        var label=Label(text,size,color,true);
        label.FontFamily=new FontFamily("Microsoft YaHei UI");
        label.Effect=new DropShadowEffect{BlurRadius=book.LightInk?6:3,Direction=270,
            ShadowDepth=1,Color=book.LightInk?Colors.Black:Colors.Bisque,Opacity=book.LightInk?.95:.42};
        return label;
    }
    Button WallControl(UIElement child,double w,double h,string hint,Action click){
        var box=new Button{Content=child,Background=ColorOf("#04000000"),Width=w,Height=h,
            Style=(Style)win.FindResource(typeof(Button)),Focusable=false,Padding=new Thickness(0),
            HorizontalContentAlignment=HorizontalAlignment.Center,Cursor=Cursors.Hand,ToolTip=hint};
        box.Click+=(s,e)=>click();
        return box;
    }
    class Line {
        public Todo Item;
        public double Height;
        public TextBlock Text,When;
    }
    Line MakeLine(Todo t,double size,double w,double available){
        bool active=t.Id!=crossedId;
        var label=WallText(t.Text,size,WallColor);
        label.TextWrapping=TextWrapping.Wrap;
        label.Width=w;
        label.MaxHeight=available-size*2.6;
        label.TextTrimming=TextTrimming.CharacterEllipsis;
        label.LineHeight=size*1.5;
        label.LineStackingStrategy=LineStackingStrategy.BlockLineHeight;
        label.Measure(new Size(w,double.PositiveInfinity));
        var line=new Line{Item=t,Text=label,Height=label.DesiredSize.Height+size*.95};
        if(!active || t.Due.HasValue){
            string note="已完成 · 再点方框撤销";
            if(active){
                DateTime d=t.Due.Value;
                string day=d.Date==today?"":d.Date==today.AddDays(1)?"明天 ":d.ToString("M月d日 ");
                note=day+d.ToString("HH:mm")+(d<=DateTime.Now?"  ·  已到时间":" 提醒");
            }
            line.When=WallText(note,size*.64,book.LightInk?"#FFEAC6":"#6B301A");
            line.Height+=size*1.08;
        }
        if(!active){
            label.TextDecorations=TextDecorations.Strikethrough;
            label.Opacity=.75;
        }
        return line;
    }
    void LayoutWall(double width,double height){
        ink.Children.Clear();keys.Children.Clear();
        double size=Math.Max(20,Math.Min(28,Math.Round(width/19)));
        double side=Math.Ceiling(size*1.8);
        double col=side+size*.32;
        var items=book.Pending().ToList();
        var struck=book.Items.FirstOrDefault(t=>t.Id==crossedId && t.Finished.HasValue);
        if(struck!=null){
            items=book.Items.Where(t=>!t.Finished.HasValue || t.Id==crossedId)
                .OrderBy(t=>t.Due??DateTime.MaxValue).ToList();
        }
        if(items.Count==0){wallPage=0;return;}
        var pages=new List<List<Line>>{new List<Line>()};
        double y=0,limit=height-52;
        foreach(var item in items){
            var row=MakeLine(item,size,width-col-10,limit);
            if(y>0 && y+row.Height>limit){pages.Add(new List<Line>());y=0;}
            pages.Last().Add(row);
            y+=row.Height;
        }
        wallPage=Math.Max(0,Math.Min(wallPage,pages.Count-1));
        y=5;
        foreach(var row in pages[wallPage]){
            var t=row.Item;
            bool done=t.Id==crossedId;
            double boxSize=Math.Round(size*.91);
            var square=new Border{Width=boxSize,Height=boxSize,HorizontalAlignment=HorizontalAlignment.Center,
                VerticalAlignment=VerticalAlignment.Center,CornerRadius=new CornerRadius(5),BorderThickness=new Thickness(2.1),
                BorderBrush=ColorOf(done?"#894024":WallColor),Background=ColorOf(done?"#984826":"#24FFF0CA")};
            if(done){
                var check=Drawing("M0,5 L5,10 L14,0","#FFF6E4",2.4);
                check.VerticalAlignment=VerticalAlignment.Center;check.HorizontalAlignment=HorizontalAlignment.Center;
                square.Child=check;
            }
            var control=WallControl(square,side,side,done?"撤销完成":"完成 · "+t.Text,()=>{
                if(done){
                    if(t.Id==crossedId && undoItem!=null && undoItem.Id==t.Id &&
                       (DateTime.UtcNow-crossedAt).TotalMilliseconds>450)Undo();
                }else if(book.Items.Contains(t) && !t.Finished.HasValue)Complete(t);
            });
            At(keys,control,0,y);
            At(ink,row.Text,col,y+(side-size*1.5)/2);
            if(row.When!=null)At(ink,row.When,col,y+row.Text.DesiredSize.Height+size*.13);
            y+=row.Height;
        }
        if(pages.Count>1){
            var back=WallText("‹",27,WallColor);back.HorizontalAlignment=HorizontalAlignment.Center;
            var next=WallText("›",27,WallColor);next.HorizontalAlignment=HorizontalAlignment.Center;
            At(keys,WallControl(back,42,40,"上一页",()=>{wallPage=(wallPage+pages.Count-1)%pages.Count;WallChanged();}),0,y);
            var num=WallText((wallPage+1)+" / "+pages.Count,16,WallColor);
            num.Width=86;num.TextAlignment=TextAlignment.Center;
            At(ink,num,42,y+10);
            At(keys,WallControl(next,42,40,"下一页",()=>{wallPage=(wallPage+1)%pages.Count;WallChanged();}),128,y);
        }
    }
 }
}
