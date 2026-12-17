using Microsoft.Data.Sqlite;

static void Check(bool ok)
{
    if (!ok) throw new Exception("Check failed");
}
static void Reject<T>(Action action) where T : Exception
{
    try { action(); }
    catch(T) { return; }
    throw new Exception("Expected " + typeof(T).Name);
}
var path = Path.GetTempFileName();
try
{
    using(var legacy=new SqliteConnection($"Data Source={path};Pooling=false"))
    {
        legacy.Open();
        using var cmd=legacy.CreateCommand();
        cmd.CommandText="""
            CREATE TABLE IF NOT EXISTS Products(
              Id INTEGER PRIMARY KEY AUTOINCREMENT,
              Sku TEXT NOT NULL UNIQUE COLLATE NOCASE CHECK(length(trim(Sku)) BETWEEN 1 AND 32),
              Brand TEXT NOT NULL CHECK(length(trim(Brand)) BETWEEN 1 AND 40),
              Model TEXT NOT NULL CHECK(length(trim(Model)) BETWEEN 1 AND 80),
              Category TEXT NOT NULL CHECK(length(trim(Category)) BETWEEN 1 AND 40),
              Price INTEGER NOT NULL CHECK(Price BETWEEN 1 AND 99999999),
              Units INTEGER NOT NULL CHECK(Units BETWEEN 0 AND 999999),
              Minimum INTEGER NOT NULL CHECK(Minimum BETWEEN 0 AND 999999),
              Revision INTEGER NOT NULL DEFAULT 0
            ) STRICT;
            INSERT INTO Products VALUES(1,'OLD','Demo','Phone','Phone',200,4,1,0);
            """;
        cmd.ExecuteNonQuery();
    }
    using(var upgrade=new Store(path))
    {
        var existing=upgrade.All().Single();
        Check(existing.Sku=="OLD" && existing.Units==4 && upgrade.Sales().Count==0);
        upgrade.Delete(existing);
        Console.WriteLine("PASS: existing inventory retained during schema upgrade");
    }
    using (var db = new Store(path))
    {
        db.Demo();
        var rows = db.All();
        Check(rows.Count == 6 && rows.Count(p=>p.Status=="Low")==2);
        Check(rows.Single(p=>Store.Matches(p,"usb-c","Sold out")).Units==0);
        Reject<ArgumentException>(()=>db.Save(rows[0] with {Id=0,Sku=" ph-103 "}));
        Reject<ArgumentException>(()=>db.Save(rows[0] with {Brand=" "}));
        Reject<SqliteException>(()=>db.Save(rows[0] with {Units=-1}));
        db.Save(new(0,"NEW","A","O'Brien","Case",500,6,1));
        var added = db.All().First();
        db.Save(added with {Units=2});
        Reject<InvalidOperationException>(()=>db.Delete(added));
    }
    using var reopened = new Store(path);
    var saved = reopened.All().First();
    Check(saved.Model=="O'Brien" && saved.Value==1000);
    reopened.Delete(saved);
    Check(reopened.All().Count==6);
    var a=reopened.All()[0]; var b=reopened.All()[1];
    Reject<InvalidOperationException>(()=>reopened.Checkout([new(a,1),new(b,9999)]));
    Check(reopened.Sales().Count==0 && reopened.All()[0]==a);
    var id=reopened.Checkout([new(a,2),new(b,1)]);
    Check(reopened.All()[0].Units==a.Units-2 && reopened.Sales().Sum(s=>s.Total)==288500);
    Reject<InvalidOperationException>(()=>reopened.Checkout([new(a,1)]));
    reopened.Delete(reopened.All()[0]);
    using var verify=new Store(path);
    Check(verify.Sales().Count(s=>s.Receipt==id)==2);
    Console.WriteLine("PASS: checkout, rollback, stale cart, stock and history");
    Console.WriteLine("PASS: create, read, search, filter, validation, update, conflict, persistence, delete");
}
finally { File.Delete(path); }
