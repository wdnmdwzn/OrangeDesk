using System;
using System.Globalization;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;

namespace Orange {
 partial class App {
    TextBox input, time;
    DatePicker date;
    string editId;
    Todo undoItem;
    bool Scheduled {get{return Ui<Border>("When").Visibility==Visibility.Visible;}}
    DispatcherTimer undoTimer=new DispatcherTimer{Interval=TimeSpan.FromSeconds(8)};

    void BindEditor(){
        input=Ui<TextBox>("Input");time=Ui<TextBox>("Time");date=Ui<DatePicker>("Date");
        input.TextChanged+=(s,e)=>{ShowPart("Hint",input.Text.Length==0);Warn(null);};
        input.GotKeyboardFocus+=(s,e)=>Ui<Border>("InputBox").BorderBrush=ColorOf("#CD7950");
        input.LostKeyboardFocus+=(s,e)=>Ui<Border>("InputBox").BorderBrush=ColorOf("#E8CDB8");
        foreach(var box in new[]{input,time})
            box.KeyDown+=(s,e)=>{if(e.Key==Key.Enter){e.Handled=true;Save();}};
        date.DateValidationError+=(s,e)=>{e.ThrowException=false;date.SelectedDate=null;Warn("请从日历中选择日期。");};
        time.TextChanged+=(s,e)=>Warn(null);
        Click("Submit",Save);
        Click("Schedule",()=>{
            if(Scheduled)SetTime(null);
            else {SetTime(DateTime.Now.AddHours(1));time.Focus();time.SelectAll();}
        });
        Click("Soon",()=>SetTime(DateTime.Now.AddMinutes(10)));
        Click("Later",()=>SetTime(DateTime.Now.AddHours(1)));
        Click("Tomorrow",()=>SetTime(DateTime.Today.AddDays(1).AddHours(9)));
        Click("ClearTime",()=>SetTime(null));
        Click("Cancel",Reset);
        Click("Delete",()=>{
            var t=book.Items.FirstOrDefault(i=>i.Id==editId);
            if(t!=null && Commit(b=>b.Items.Remove(t))){
                Reset();Render();Feedback(t,"已删除");Alert();
            }
        });
        undoTimer.Tick+=(s,e)=>EndUndo();
    }
    void Warn(string message){
        ShowPart("Warning",message!=null);
        Ui<TextBlock>("Warning").Text=message??"";
        Fit();
    }
    void SetTime(DateTime? when){
        ShowPart("When",when!=null);
        Ui<System.Windows.Shapes.Path>("Clock").Stroke=ColorOf(when!=null?"#B94420":"#896652");
        Btn("Schedule").Background=ColorOf(when!=null?"#FAE4D1":"#00FFFFFF");
        Btn("Schedule").ToolTip=when!=null?"取消提醒时间":"设置提醒时间";
        if(when.HasValue){
            date.SelectedDate=when.Value.Date;
            time.Text=when.Value.ToString("HH:mm",CultureInfo.InvariantCulture);
        }
        Warn(null);
    }
    void Edit(Todo t){
        if((editId!=null && editId!=t.Id) || (editId==null && input.Text.Trim().Length>0)){
            Warn("请先保存或清空正在输入的内容。");return;
        }
        if(editId==t.Id){input.Focus();return;}
        editId=t.Id;
        input.Text=t.Text;
        ShowPart("EditBar",true);
        SetTime(t.Due);
        SubmitIcon(true);
        input.Focus();input.SelectAll();
    }
    void SubmitIcon(bool edit){
        Btn("Submit").ToolTip=edit?"保存修改  Enter":"添加待办  Enter";
        Ui<System.Windows.Shapes.Path>("SubmitShape").Data=Geometry.Parse(edit?"M0,7 L6,13 L16,1":"M0,8 L16,8 M8,0 L8,16");
    }
    void Reset(){
        editId=null; input.Clear();
        ShowPart("EditBar",false);
        SetTime(null);SubmitIcon(false);
    }
    void Save(){
        var value=input.Text.Trim();
        if(value.Length==0){Warn("先写下要做的事吧。");input.Focus();return;}
        var before=book.Items.FirstOrDefault(t=>t.Id==editId);
        var item=before==null?new Todo():before.Copy();
        item.Text=value;
        DateTime? due=null;
        if(Scheduled){
            DateTime parsed;
            if(!date.SelectedDate.HasValue || !DateTime.TryParseExact(time.Text.Trim().Replace('：',':'),
                new[]{"H:mm","HH:mm","HHmm","Hmm"},CultureInfo.InvariantCulture,DateTimeStyles.None,out parsed)){
                Warn("请选择日期，时间请写成 09:30 或 18:00。");return;
            }
            due=date.SelectedDate.Value.Date+parsed.TimeOfDay;
            // A snooze records seconds. Preserve them when only the text was edited.
            if(item.Due.HasValue && due.Value.Ticks/TimeSpan.TicksPerMinute==item.Due.Value.Ticks/TimeSpan.TicksPerMinute)
                due=item.Due;
            if(due!=item.Due && due<=DateTime.Now){
                Warn("这个时间已经过去了，请选一个将来的时间。");return;
            }
        }
        if(due!=item.Due)item.Acknowledged=false;
        item.Due=due;
        if(!Commit(b=>b.Put(item)))return;
        EndUndo();Reset();Render();Alert();
        if(!test)Dispatcher.BeginInvoke(DispatcherPriority.Loaded,new Action(()=>{
            foreach(FrameworkElement row in Ui<StackPanel>("List").Children)
                if((string)row.Tag==item.Id)row.BringIntoView();
        }));
        input.Focus();
    }
    void Complete(Todo item){
        var changed=item.Copy();changed.Finished=DateTime.Now;
        if(!Commit(b=>b.Put(changed)))return;
        if(editId==item.Id)Reset();
        Render();Feedback(item,"已完成");Alert();
    }
    void Restore(Todo item){
        var changed=item.Copy();changed.Finished=null;
        if(changed.Due<=DateTime.Now){changed.Due=null;changed.Acknowledged=false;}
        if(!Commit(b=>b.Put(changed)))return;
        Render();Feedback(item,"已放回待办");
    }
    void Feedback(Todo item,string text){
        undoItem=item;
        crossedId=book.Items.Any(t=>t.Id==item.Id && t.Finished.HasValue)?item.Id:null;
        crossedAt=DateTime.UtcNow;
        WallChanged();
        Ui<TextBlock>("Feedback").Text=text+" · "+item.Text;
        undoTimer.Stop();undoTimer.Start();ShowPart("Foot",true);
        ShowPart("UndoBar",true);ShowPart("Progress",false);
        Fit();
    }
    void EndUndo(){
        crossedId=null;WallChanged();
        undoItem=null;undoTimer.Stop();ShowPart("Foot",!history);
        ShowPart("UndoBar",false);ShowPart("Progress",true);Fit();
    }
    void Undo(){
        if(undoItem!=null && Commit(b=>b.Put(undoItem))){
            if(undoItem.Id==editId)Reset();
            EndUndo();Render();Alert();
        }
    }
 }
}
