using System;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Shapes;
using System.Windows.Automation;

namespace Orange {
 partial class App {
    static TextBlock Label(string text,double size,string color,bool bold=false) {
        return new TextBlock{Text=text,FontSize=size,Foreground=ColorOf(color),
            FontWeight=bold?FontWeights.DemiBold:FontWeights.Normal,VerticalAlignment=VerticalAlignment.Center};
    }
    static Button ActionButton(object content, string hint, Action onClick){
        var btn=new Button{Content=content,ToolTip=hint,Padding=new Thickness(6)};
        AutomationProperties.SetName(btn,hint);
        btn.Click+=(s,e)=>onClick();return btn;
    }
    static Path Drawing(string data,string color,double weight){
        return new Path{Data=Geometry.Parse(data),Stroke=ColorOf(color),StrokeThickness=weight,
            StrokeStartLineCap=PenLineCap.Round,StrokeEndLineCap=PenLineCap.Round,StrokeLineJoin=PenLineJoin.Round};
    }
    int historyLimit=60;
    void Page(bool showHistory){
        historyLimit=60;
        history=showHistory;
        ShowPart("Composer",!history);
        ShowPart("Summary",history);
        ShowPart("Foot",!history || undoItem!=null);
        foreach(var name in new[]{"Tasks","History"}){
            bool selected=history==(name=="History");
            Btn(name).Foreground=ColorOf(selected?"#9F4323":"#806659");
            Btn(name).Background=ColorOf(selected?"#FCEBDD":"#00FFFFFF");
            Btn(name).FontWeight=selected?FontWeights.DemiBold:FontWeights.Normal;
        }
        Render();Ui<ScrollViewer>("Scroll").ScrollToTop();
    }
    void Fit(){
        var scroll=Ui<ScrollViewer>("Scroll");
        double extra=history ? 115+(undoItem!=null?60:0) :
            (Scheduled?94:0)+(editId!=null?38:0)+(Ui<TextBlock>("Warning").Visibility==Visibility.Visible?42:0);
        scroll.MaxHeight=Math.Max(76,Math.Min(history?390:410,SystemParameters.WorkArea.Height-348-extra));
        scroll.Margin=new Thickness(14,9,14,history && undoItem==null?18:0);
    }
    void UpdateProgress(){
        int done=book.History().Count(t=>t.Finished.Value.Date==today);
        int open=book.Items.Count(t=>!t.Finished.HasValue);
        Ui<TextBlock>("Done").Text="今日完成 "+done+" 件";
        Ui<TextBlock>("LeftCount").Text="共完成 "+book.History().Count()+" 件";
        Ui<Border>("Fill").Width=Ui<Border>("Track").ActualWidth*done/Math.Max(1,done+open);
        Ui<Border>("Track").ToolTip="今天完成 "+done+" 件，清单还剩 "+open+" 件";
    }
    void Render(){
        today=DateTime.Today;
        Ui<TextBlock>("Day").Text=today.ToString("M月d日");
        Ui<TextBlock>("Week").Text="星期"+"日一二三四五六"[(int)today.DayOfWeek];
        var list=Ui<StackPanel>("List");
        list.Children.Clear();
        var pending=book.Pending().ToList();
        Ui<TextBlock>("Count").Text=pending.Count.ToString();
        UpdateProgress();Fit();
        if(history){
            var done=book.History().ToList();
            Summary();
            var totals=done.GroupBy(t=>t.Finished.Value.Date).ToDictionary(g=>g.Key,g=>g.Count());
            foreach(var group in done.Take(historyLimit).GroupBy(t=>t.Finished.Value.Date)){
                var title=Label(group.Key.ToString("yyyy 年 M 月 d 日")+"   ·   "+totals[group.Key]+" 件",13,"#94664E",true);
                title.Margin=new Thickness(11,11,0,3);
                list.Children.Add(title);
                foreach(var t in group)list.Children.Add(Row(t));
            }
            if(done.Count>historyLimit)
                list.Children.Add(ActionButton("查看更早的记录","再显示 60 条",()=>{historyLimit+=60;Render();}));
        } else foreach(var t in pending)list.Children.Add(Row(t));
        if(list.Children.Count==0){
            var empty=new StackPanel{HorizontalAlignment=HorizontalAlignment.Center,Margin=new Thickness(0,20,0,21)};
            string line=history?"还没有完成记录":book.Items.Count>0?"都做完啦，歇一会儿吧":"今天想做点什么？";
            var title=Label(line,16,"#79513C",true);
            title.HorizontalAlignment=HorizontalAlignment.Center;
            empty.Children.Add(title);
            var hint=Label(history?"勾掉的待办会按日期保存在这里":book.Items.Count>0?"完成的事都收在「完成记录」里了":"输入后按回车添加，点时钟设置提醒",13,"#90705E");
            hint.Margin=new Thickness(0,7,0,0);empty.Children.Add(hint);
            list.Children.Add(empty);
        }
    }
    FrameworkElement Row(Todo t){
        var grid=new DockPanel{MinHeight=52,LastChildFill=true};
        var row=new Border{Tag=t.Id,Child=grid,BorderBrush=ColorOf("#F1E6DC"),BorderThickness=new Thickness(0,0,0,1),
            Margin=new Thickness(5,0,5,0),Padding=new Thickness(0,3,0,3)};
        if(t.Finished.HasValue){
            var stamp=Label(t.Finished.Value.ToString("HH:mm"),12,"#92705D");
            stamp.Margin=new Thickness(7,0,12,0);grid.Children.Add(stamp);
            var back=ActionButton("恢复","放回待办",()=>Restore(t));
            back.FontSize=13;back.Foreground=ColorOf("#A54C2A");DockPanel.SetDock(back,Dock.Right);grid.Children.Add(back);
            var text=Label(t.Text,15,"#614D41");
            text.TextWrapping=TextWrapping.Wrap;text.Margin=new Thickness(0,6,6,6);
            grid.Children.Add(text);
            return row;
        }
        var square=new Border{Width=20,Height=20,CornerRadius=new CornerRadius(6),BorderThickness=new Thickness(1.6),
            BorderBrush=ColorOf("#C28E6E"),Background=ColorOf("#FFFEFB")};
        var tick=ActionButton(square,"完成 · "+t.Text,()=>Complete(t));tick.Width=36;tick.Padding=new Thickness(0);
        tick.MouseEnter+=(s,e)=>square.Child=Drawing("M0,5 L4,9 L11,1","#BD5B36",1.7);
        tick.MouseLeave+=(s,e)=>square.Child=null;
        grid.Children.Add(tick);
        var pen=ActionButton(Drawing("M2,11 L11,2 Q12,1 13,2 L15,4 Q16,5 15,6 L6,15 L1,16 Z M10,3 L14,7","#AD7C62",1.45),"编辑或删除",()=>Edit(t));
        DockPanel.SetDock(pen,Dock.Right);grid.Children.Add(pen);
        if(t.Due.HasValue){
            DateTime d=t.Due.Value;
            string day=d.Date==today?"":d.Date==today.AddDays(1)?"明天 ":d.ToString(d.Year==today.Year?"M/d ":"yy/M/d ");
            bool past=d<=DateTime.Now;
            var data=new StackPanel{Orientation=Orientation.Horizontal};
            var stroke=past?"#A03520":"#A5522D";
            var clock=Drawing("M6,1 A5,5 0 1 1 5.99,1 M6,3 L6,6 L8,7",stroke,1.2);
            clock.VerticalAlignment=VerticalAlignment.Center;clock.Margin=new Thickness(0,0,4,0);
            data.Children.Add(clock);
            data.Children.Add(Label(day+d.ToString("HH:mm"),12,stroke,true));
            var when=ActionButton(data,(past?"已到时间 · ":"提醒 · ")+d.ToString("yyyy/M/d HH:mm"),()=>Edit(t));
            when.Background=ColorOf(past?"#FBDAD0":"#FAEADB");when.VerticalAlignment=VerticalAlignment.Center;
            when.Padding=new Thickness(7,4,7,4);DockPanel.SetDock(when,Dock.Right);grid.Children.Add(when);
        }
        var name=Label(t.Text,16,"#472E23");
        name.TextWrapping=TextWrapping.Wrap;
        var edit=ActionButton(name,"编辑 · "+t.Text,()=>Edit(t));
        edit.HorizontalContentAlignment=HorizontalAlignment.Stretch;
        edit.Padding=new Thickness(5,7,6,7);
        grid.Children.Add(edit);
        return row;
    }
    void Summary(){
        var panel=Ui<StackPanel>("Summary");
        panel.Children.Clear();
        var days=book.History().GroupBy(t=>t.Finished.Value.Date).ToDictionary(g=>g.Key,g=>g.Count());
        var stats=Label("累计完成 "+days.Values.Sum()+" 件    ·    有记录的日子 "+days.Count+" 天",14,"#6D4734",true);
        stats.Margin=new Thickness(3,0,0,8);panel.Children.Add(stats);
        var week=new System.Windows.Controls.Primitives.UniformGrid{Rows=1,Columns=7};
        var dates=Enumerable.Range(-6,7).Select(n=>today.AddDays(n)).ToArray();
        var values=dates.Select(d=>days.ContainsKey(d)?days[d]:0).ToArray();
        for(int i=0;i<7;i++){
            var col=new StackPanel{HorizontalAlignment=HorizontalAlignment.Center,VerticalAlignment=VerticalAlignment.Bottom};
            var count=Label(values[i].ToString(),12,"#8E482B");count.HorizontalAlignment=HorizontalAlignment.Center;
            col.Children.Add(count);
            col.Children.Add(new Border{Width=21,Height=4+30.0*values[i]/Math.Max(1,values.Max()),
              CornerRadius=new CornerRadius(3),Background=ColorOf(values[i]==0?"#E8D5C4":"#D78659"),Margin=new Thickness(0,3,0,4)});
            var day=Label(i==6?"今天":dates[i].ToString("M/d"),12,"#7F5E4A");day.HorizontalAlignment=HorizontalAlignment.Center;
            col.Children.Add(day);week.Children.Add(col);
        }
        panel.Children.Add(new Border{Child=week,CornerRadius=new CornerRadius(12),Background=ColorOf("#FCF0E3"),Padding=new Thickness(3,9,3,9)});
    }
 }
}
