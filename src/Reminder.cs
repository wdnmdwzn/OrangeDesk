using System;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace Orange {
 partial class App {
    Window popup;
    string ringing;
    void Alert(){
        var due=book.Pending().Where(t=>t.Ring(DateTime.Now)).ToList();
        var current=due.FirstOrDefault();
        string key=current==null?null:current.Id+"|"+current.Text+"|"+current.Due+"|"+due.Count;
        if(key==ringing)return;
        bool silent=ringing!=null;
        ringing=key;
        if(popup!=null){popup.Close();popup=null;}
        if(current==null)return;
        Render();
        var panel=new StackPanel();
        var header=Label("橘子清单   ·   "+current.Due.Value.ToString("M月d日 HH:mm")+
            (due.Count>1?"   还有 "+(due.Count-1)+" 条提醒":""),13,"#AA4D27",true);
        panel.Children.Add(header);
        var what=Label(current.Text,19,"#4B3224",true);
        what.TextWrapping=TextWrapping.Wrap;
        panel.Children.Add(new ScrollViewer{Content=what,VerticalScrollBarVisibility=ScrollBarVisibility.Auto,
            MaxHeight=170,Margin=new Thickness(0,12,0,18)});
        var controls=new DockPanel();
        var ok=ActionButton("完成","标为完成",()=>Complete(current));
        ok.Style=(Style)win.FindResource("primary");ok.Padding=new Thickness(18,8,18,8);
        DockPanel.SetDock(ok,Dock.Right);controls.Children.Add(ok);
        var later=ActionButton("10 分钟后","稍后再提醒",()=>Postpone(current,true));
        later.Background=ColorOf("#F9E6D5");later.Padding=new Thickness(10,8,10,8);controls.Children.Add(later);
        controls.Children.Add(ActionButton("知道了","本次不再提醒，保留待办",()=>Postpone(current,false)));
        panel.Children.Add(controls);
        var card=new Border{Background=ColorOf("#FFFAF1"),BorderBrush=ColorOf("#DC9A72"),BorderThickness=new Thickness(1.5),
            Padding=new Thickness(20),CornerRadius=new CornerRadius(18),Child=panel};
        popup=new Window{Title="橘子清单 · 到时间了",Content=card,Width=354,SizeToContent=SizeToContent.Height,
            WindowStyle=WindowStyle.None,ResizeMode=ResizeMode.NoResize,ShowInTaskbar=false,ShowActivated=false,Topmost=true,
            Background=Brushes.Transparent,AllowsTransparency=true,FontFamily=win.FontFamily,FontSize=14};
        popup.Resources[typeof(Button)]=win.FindResource(typeof(Button));
        popup.SizeChanged+=(s,e)=>{
            var w=(Window)s;
            w.Left=SystemParameters.WorkArea.Right-w.Width-22;
            w.Top=SystemParameters.WorkArea.Bottom-w.ActualHeight-22;
        };
        popup.Closing+=(s,e)=>{
            if(!quitting && popup==s && ringing==key){
                e.Cancel=true;
                Dispatcher.BeginInvoke(new Action(()=>{if(ringing==key)Postpone(current,false);}));
            }
        };
        if(!test){
            popup.Show();
            if(!silent && book.Sound)System.Media.SystemSounds.Asterisk.Play();
        }
    }
    void Postpone(Todo source,bool snooze){
        var t=source.Copy();
        if(snooze)t.Due=DateTime.Now.AddMinutes(10);
        t.Acknowledged=!snooze;
        if(Commit(b=>b.Put(t))){
            if(editId==t.Id)SetTime(t.Due);
            EndUndo();Render();Alert();
        }
    }
 }
}
