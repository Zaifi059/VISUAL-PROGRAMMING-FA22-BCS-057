using Microsoft.Data.Sqlite;

record Product(long Id, string Sku, string Brand, string Model, string Category,
    int Price, int Units, int Minimum, long Revision = 0)
{
    public string Status => Units == 0 ? "Sold out" : Units <= Minimum ? "Low" : "In stock";
    public long Value => (long)Price * Units;
}

sealed class Store : IDisposable
{
    readonly SqliteConnection db;
    public Store(string path)
    {
        db = new(new SqliteConnectionStringBuilder { DataSource = path, Pooling = false }.ToString());
        db.Open();
        using var cmd = db.CreateCommand();
        cmd.CommandText = """
            CREATE TABLE IF NOT EXISTS Receipts(Id INTEGER PRIMARY KEY AUTOINCREMENT, Sold TEXT NOT NULL) STRICT;
            CREATE TABLE IF NOT EXISTS Lines(Receipt INTEGER NOT NULL REFERENCES Receipts(Id), Sku TEXT NOT NULL, Item TEXT NOT NULL, Price INTEGER NOT NULL, Qty INTEGER NOT NULL CHECK(Qty>0), PRIMARY KEY(Receipt,Sku)) STRICT;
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
            """;
        cmd.ExecuteNonQuery();
    }

    public List<Product> All()
    {
        using var cmd = db.CreateCommand();
        cmd.CommandText = "SELECT Id,Sku,Brand,Model,Category,Price,Units,Minimum,Revision FROM Products ORDER BY Id DESC";
        using var r = cmd.ExecuteReader();
        var rows = new List<Product>();
        while (r.Read())
            rows.Add(new(r.GetInt64(0), r.GetString(1), r.GetString(2), r.GetString(3),
                r.GetString(4), r.GetInt32(5), r.GetInt32(6), r.GetInt32(7), r.GetInt64(8)));
        return rows;
    }

    public static bool Matches(Product p, string text, string status) =>
        (status == "All stock" || status == p.Status) &&
        $"{p.Sku} {p.Brand} {p.Model} {p.Category}".Contains(text.Trim(), StringComparison.OrdinalIgnoreCase);

    public void Save(Product p, SqliteTransaction? tx = null)
    {
        if (new[]{p.Sku,p.Brand,p.Model,p.Category}.Any(string.IsNullOrWhiteSpace))
            throw new ArgumentException("Enter the SKU, brand, model and category.");
        using var cmd = db.CreateCommand();
        cmd.Transaction = tx;
        cmd.CommandText = p.Id == 0
            ? "INSERT INTO Products(Sku,Brand,Model,Category,Price,Units,Minimum) VALUES($s,$b,$m,$c,$p,$u,$n)"
            : """
              UPDATE Products SET Sku=$s,Brand=$b,Model=$m,Category=$c,Price=$p,
                Units=$u,Minimum=$n,Revision=Revision+1 WHERE Id=$id AND Revision=$rev
              """;
        cmd.Parameters.AddWithValue("$s",p.Sku.Trim().ToUpperInvariant());
        cmd.Parameters.AddWithValue("$b",p.Brand.Trim());
        cmd.Parameters.AddWithValue("$m",p.Model.Trim());
        cmd.Parameters.AddWithValue("$c",p.Category.Trim());
        cmd.Parameters.AddWithValue("$p",p.Price);
        cmd.Parameters.AddWithValue("$u",p.Units);
        cmd.Parameters.AddWithValue("$n",p.Minimum);
        try { Execute(cmd,p); }
        catch (SqliteException e) when (e.SqliteExtendedErrorCode == 2067)
        { throw new ArgumentException("That SKU already exists. Choose a unique product code."); }
    }

    public void Delete(Product p)
    {
        using var cmd = db.CreateCommand();
        cmd.CommandText = "DELETE FROM Products WHERE Id=$id AND Revision=$rev";
        Execute(cmd,p);
    }

    static void Execute(SqliteCommand cmd, Product p)
    {
        if (p.Id != 0)
        {
            cmd.Parameters.AddWithValue("$id",p.Id);
            cmd.Parameters.AddWithValue("$rev",p.Revision);
        }
        if (cmd.ExecuteNonQuery()!=1)
            throw new InvalidOperationException("Record changed elsewhere. Close the editor and refresh.");
    }

    public void Demo()
    {
        using var tx = db.BeginTransaction();
        Save(new(0,"PH-101","Samsung","Galaxy A55 • 128 GB","Phone",118000,7,2),tx);
        Save(new(0,"AC-201","Anker","USB-C cable • 1 m","Cable",1800,0,5),tx);
        Save(new(0,"PH-102","Apple","iPhone 15 • 256 GB","Phone",250000,2,3),tx);
        Save(new(0,"AC-202","Samsung","25 W adapter","Charger",4500,18,5),tx);
        Save(new(0,"AU-301","Xiaomi","Redmi Buds 5","Audio",10500,4,4),tx);
        Save(new(0,"PH-103","Google","Pixel 8 • 128 GB","Phone",139000,9,2),tx);
        tx.Commit();
    }
    public void Dispose() => db.Dispose();

    public long Checkout(IReadOnlyList<CartItem> cart)
    {
        if(cart.Count==0) throw new ArgumentException("Add products to this sale first.");
        using var tx=db.BeginTransaction();
        using var cmd=db.CreateCommand();
        cmd.Transaction=tx;
        cmd.CommandText="INSERT INTO Receipts(Sold) VALUES($time) RETURNING Id";
        cmd.Parameters.AddWithValue("$time",DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss",System.Globalization.CultureInfo.InvariantCulture));
        long id=Convert.ToInt64(cmd.ExecuteScalar());
        foreach(var line in cart)
        {
            var p=line.Product;
            if(line.Qty<=0) throw new ArgumentException("Quantity must be positive.");
            cmd.Parameters.Clear();
            cmd.Parameters.AddWithValue("$id",p.Id);
            cmd.Parameters.AddWithValue("$rev",p.Revision);
            cmd.Parameters.AddWithValue("$qty",line.Qty);
            cmd.Parameters.AddWithValue("$price",p.Price);
            cmd.CommandText="""
                UPDATE Products SET Units=Units-$qty,Revision=Revision+1
                WHERE Id=$id AND Revision=$rev AND Price=$price AND Units >= $qty
                """;
            if(cmd.ExecuteNonQuery()!=1)
                throw new InvalidOperationException($"Stock or price changed for {p.Sku}. Clear the cart and refresh.");
            cmd.Parameters.AddWithValue("$receipt",id);
            cmd.CommandText="""
                INSERT INTO Lines SELECT $receipt,Sku,Brand || ' ' || Model,Price,$qty
                FROM Products WHERE Id=$id
                """;
            cmd.ExecuteNonQuery();
        }
        tx.Commit();
        return id;
    }

    public List<Sale> Sales()
    {
        using var cmd=db.CreateCommand();
        cmd.CommandText="SELECT Receipt,Sold,Sku,Item,Price,Qty FROM Lines JOIN Receipts ON Receipt=Id ORDER BY Receipt DESC";
        using var r=cmd.ExecuteReader();
        var result=new List<Sale>();
        while(r.Read()) result.Add(new(r.GetInt64(0),r.GetString(1),r.GetString(2),r.GetString(3),r.GetInt32(4),r.GetInt32(5)));
        return result;
    }
}
record CartItem(Product Product,int Qty)
{
    public string Item=>Product.Sku+"   "+Product.Brand+" "+Product.Model;
    public int Price=>Product.Price;
    public long Total=>(long)Price*Qty;
}
record Sale(long Receipt,string Sold,string Sku,string Item,int Price,int Qty)
{
    public long Total=>(long)Price*Qty;
}
