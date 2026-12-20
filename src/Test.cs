using System;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace Orange {
 partial class App {
    void TestWallpaper(){
        ink=new Canvas();keys=new Canvas();
        double width=2048*.26,height=1104*.77;
        LayoutWall(width,height);
        Check(ink.Children.OfType<TextBlock>().Count(t=>book.Items.Any(i=>i.Text==t.Text))==5 &&
            keys.Children.Count==5,"only pending items and checks on wallpaper");
        if(Environment.GetCommandLineArgs().Contains("--preview")){
            var cache=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
                @"Microsoft\Windows\Themes\TranscodedWallpaper");
            if(File.Exists(cache)){
                var bg=new BitmapImage();
                using(var file=File.OpenRead(cache)){
                    bg.BeginInit();bg.CacheOption=BitmapCacheOption.OnLoad;bg.DecodePixelWidth=2048;
                    bg.StreamSource=file;bg.EndInit();
                }
                var root=new Canvas{Width=2048,Height=1152,Background=new ImageBrush(bg){Stretch=Stretch.UniformToFill}};
                foreach(var pane in new[]{ink,keys}){
                    pane.Width=width;pane.Height=height;
                    At(root,pane,2048*.712,1104*.155);
                }
                root.Measure(new Size(2048,1152));root.Arrange(new Rect(0,0,2048,1152));root.UpdateLayout();
                var bitmap=new RenderTargetBitmap(2048,1152,96,96,PixelFormats.Pbgra32);
                bitmap.Render(root);
                var png=new PngBitmapEncoder();png.Frames.Add(BitmapFrame.Create(bitmap));
                using(var f=File.Create("wallpaper.png"))png.Save(f);
                root.Children.Clear();
            }
        }
        var id=book.Pending().First().Id;
        ((Button)keys.Children[0]).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        LayoutWall(width,height);
        Check(crossedId==id && ((TextBlock)ink.Children[0]).TextDecorations.Count==1 &&
              store.Read().History().Any(t=>t.Id==id),"wall click strikes and commits to history");
        crossedAt=DateTime.UtcNow.AddSeconds(-1);
        ((Button)keys.Children[0]).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        LayoutWall(width,height);
        Check(crossedId==null && book.Pending().Count()==5,"wall undo restores pending item");
        ((Button)keys.Children[0]).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        EndUndo();LayoutWall(width,height);
        Check(keys.Children.Count==4 && book.Pending().Count()==4,"expired completion clears wall");
        Restore(book.Items.Single(i=>i.Id==id));EndUndo();
        LayoutWall(345,255);
        Check(keys.Children.Count<7 && keys.Children.Count>=3,"wall overflows into pages");
        ((Button)keys.Children[keys.Children.Count-1]).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        Check(wallPage==1,"wall next page");
        wallPage=0;keys=null;ink=null;
    }
    void Snapshot(Window w,string name){
        var root=(FrameworkElement)w.Content;
        root.Measure(new Size(w.Width,double.PositiveInfinity));
        root.Arrange(new Rect(0,0,w.Width,root.DesiredSize.Height));
        root.UpdateLayout();
        var bmp=new RenderTargetBitmap((int)w.Width*2,(int)Math.Ceiling(root.DesiredSize.Height)*2,192,192,PixelFormats.Pbgra32);
        bmp.Render(root);
        var png=new PngBitmapEncoder();
        png.Frames.Add(BitmapFrame.Create(bmp));
        using(var f=File.Create(name+".png"))png.Save(f);
    }
    void Check(bool valid,string name){
        if(!valid)throw new InvalidOperationException(name);
        File.AppendAllText("test.log","PASS "+name+Environment.NewLine);
    }
    void Test(){
        File.WriteAllText("test.log","");
        Snapshot(win,"empty");
        input.Text="   ";Save();
        Check(book.Items.Count==0,"empty input rejected");
        input.Text="整理桌上的书";SetTime(today.AddHours(8));time.Text="25:70";Save();
        Check(book.Items.Count==0,"invalid time rejected");
        time.Text="00:00";Save();
        Check(book.Items.Count==0,"past time rejected");
        SetTime(null);Save();
        var task=book.Items.Single();
        Check(!task.Ring(today.AddYears(1)),"untimed item stays quiet");
        Edit(task);input.Text="去楼下取快递";Save(); task=book.Items.Single();
        Check(store.Read().Pending().Single().Text=="去楼下取快递","edit and reload");
        Complete(task);Check(!book.Pending().Any() && book.History().Count()==1,"completion");
        Undo();Check(book.Pending().Single()==task,"undo completion");
        Complete(task);Restore(book.History().Single());Check(book.Pending().Count()==1,"restore");
        Edit(book.Pending().Single());Btn("Delete").RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        Check(!book.Items.Any(),"delete");
        Undo();Check(book.Items.Count==1,"undo deletion");
        input.Text="给妈妈打电话";SetTime(today.AddDays(1).AddHours(9));Save();
        var scheduled=book.Pending().First();
        Check(scheduled.Due.HasValue && !scheduled.Ring(DateTime.Now) && scheduled.Ring(today.AddDays(2)),"scheduled order and due date");
        scheduled.Due=today.AddDays(-1).AddHours(17);
        store.Save(book);book=store.Read();Alert();
        Check(popup!=null,"missed reminder on restart");
        Snapshot(popup,"alert");
        Postpone(book.Pending().First(),true);
        Check(popup==null && book.Pending().First().Due>DateTime.Now.AddMinutes(9),"snooze");
        var before=book.Pending().First();
        Edit(before);input.Text="推迟后改名";Save();
        Check(store.Read().Pending().First().Due==before.Due,"editing preserves snoozed time");
        book.Pending().First().Due=DateTime.Now.AddMinutes(-2);
        Alert();Postpone(book.Pending().First(),false);
        Check(!store.Read().Pending().First().Ring(DateTime.Now),"acknowledgement persisted");
        book.Items.Clear();
        string[] finished={"给绿萝浇水","读完一章书","去公园散步","换床单","晒被子","洗围巾","整理照片","买水果"};
        int[] ago={0,0,1,2,2,2,4,6};
        for(int i=0;i<ago.Length;i++)book.Put(new Todo{Text=finished[i],Finished=today.AddDays(-ago[i]).AddHours(9).AddMinutes(-i*18)});
        book.Put(new Todo{Text="去楼下取快递",Due=today.AddHours(17.5)});
        book.Put(new Todo{Text="给妈妈打电话",Due=today.AddHours(20)});
        book.Put(new Todo{Text="买牛奶和明早的面包"});
        book.Put(new Todo{Text="把阳台的衣服收回来"});
        book.Put(new Todo{Text="带上体检报告",Due=today.AddDays(1).AddHours(9)});
        Render();Snapshot(win,"example");
        TestWallpaper();
        Edit(book.Pending().Last());SetTime(today.AddDays(1).AddHours(9));Snapshot(win,"editor");
        Reset();Page(true);Snapshot(win,"history");
        Check(book.History().Count()==8 && File.Exists(store.FileName+".bak"),"history and backup");
        Page(false);
        book.Items.Clear();
        for(int i=0;i<3;i++)book.Put(new Todo{Text="同时到期测试"+i,Due=today.AddMinutes(-i)});
        Alert();Complete(book.Pending().First());Complete(book.Pending().First());
        Check(popup!=null,"queued reminders");
        Complete(book.Pending().First());Check(popup==null,"queue drained");
        book.Items.Clear();
        for(int i=0;i<125;i++)book.Put(new Todo{Text="历史 "+i,Finished=today.AddDays(-i)});
        Page(true);
        var list=Ui<StackPanel>("List");
        Check(list.Children.Count==121,"history page bounded");
        ((Button)list.Children[list.Children.Count-1]).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        Check(list.Children.Count==241,"earlier history loads");
        Page(false);
        book.Put(new Todo{Text=new string('字',240)});
        Render();
        var root=(FrameworkElement)win.Content;
        root.Measure(new Size(win.Width,double.PositiveInfinity));
        Check(root.DesiredSize.Width<=win.Width && root.DesiredSize.Height<=SystemParameters.WorkArea.Height,"long entry fits");
        File.Delete(store.FileName);File.Delete(store.FileName+".bak");Directory.Delete(folder);
    }
 }
}
