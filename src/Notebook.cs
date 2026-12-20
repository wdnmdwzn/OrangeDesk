using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Xml.Serialization;

namespace Orange {
 public class Todo {
    public string Id = Guid.NewGuid().ToString("N");
    public string Text;
    public DateTime? Due;
    public DateTime? Finished;
    public bool Acknowledged;
    public Todo Copy() { return (Todo)MemberwiseClone(); }
    public bool Ring(DateTime now) {
        return Finished == null && !Acknowledged && Due.HasValue && Due.Value <= now;
    }
 }

 public class Notebook {
    public List<Todo> Items = new List<Todo>();
    public double? X, Y;
    public bool Sound = true;
    public bool LightInk;
    public int WallPosition;
    public IEnumerable<Todo> Pending() {
        return Items.Where(t => !t.Finished.HasValue).OrderBy(t => t.Due ?? DateTime.MaxValue);
    }
    public IEnumerable<Todo> History() {
        return Items.Where(t => t.Finished.HasValue).OrderByDescending(t => t.Finished);
    }
    public void Put(Todo item) {
        int i = Items.FindIndex(t => t.Id == item.Id);
        if (i < 0) Items.Add(item);
        else Items[i] = item;
    }
 }

 // Keep the previous transaction for recovery. Never silently reset unreadable data.
 public class Store {
    static readonly XmlSerializer Format = new XmlSerializer(typeof(Notebook));
    public readonly string FileName;
    public Store(string folder) {
        Directory.CreateDirectory(folder);
        FileName = Path.Combine(folder,"tasks.xml");
    }
    public Notebook Read() {
        if (!File.Exists(FileName)) {
            if (File.Exists(FileName + ".bak")) throw new IOException("找不到主文件，请从备份恢复。");
            return new Notebook();
        }
        using(var file = File.OpenRead(FileName)) {
            var data = (Notebook)Format.Deserialize(file);
            if (data == null || data.Items.Any(i=>i==null || string.IsNullOrWhiteSpace(i.Text)))
                throw new InvalidDataException("清单格式不正确。");
            return data;
        }
    }
    public void Save(Notebook book) {
        string temp = FileName + ".new";
        using (var file = File.Create(temp)) {
            Format.Serialize(file,book);
            file.Flush(true);
        }
        if (File.Exists(FileName)) File.Replace(temp,FileName,FileName+".bak");
        else File.Move(temp,FileName);
    }
 }
}
