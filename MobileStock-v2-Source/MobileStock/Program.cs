static class Program
{
    [STAThread]
    static void Main()
    {
        ApplicationConfiguration.Initialize();
        try
        {
            string dir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"MobileStock");
            Directory.CreateDirectory(dir);
            using var store = new Store(Path.Combine(dir,"inventory.db"));
            Application.Run(new Dashboard(store));
        }
        catch(Exception ex) { MessageBox.Show(ex.Message,"MobileStock • Startup error"); }
    }
}

class ScreenBase : Form
{
    protected static readonly Color Ink = Color.FromArgb(22,40,65);
    protected static readonly Color Teal = Color.FromArgb(0,111,96);
    protected static readonly Color Red = Color.FromArgb(172,47,60);
    protected ScreenBase()
    {
        Font = new Font("Segoe UI",10);
        ForeColor = Ink;
        BackColor = Color.FromArgb(242,246,250);
        StartPosition = FormStartPosition.CenterScreen;
        AutoScaleDimensions = new SizeF(96,96);
        AutoScaleMode = AutoScaleMode.Dpi;
    }
    protected static Label Caption(string text,float size=10) => new()
    {
        Text=text, Dock=DockStyle.Fill, TextAlign=ContentAlignment.MiddleLeft,
        Font=new Font("Segoe UI",size,FontStyle.Bold)
    };
    protected static Button ActionButton(string title, Color color, Action click)
    {
        var b = new Button {Text=title,Width=122,Height=36,BackColor=color,ForeColor=Color.White,
            FlatStyle=FlatStyle.Flat,Cursor=Cursors.Hand, Margin=new Padding(0,0,9,0)};
        b.FlatAppearance.BorderSize=0;
        b.Click += (_,_)=>Guard(click);
        return b;
    }
    protected static void Guard(Action action)
    {
        try { action(); }
        catch(Exception ex) { MessageBox.Show(ex.Message,"MobileStock",MessageBoxButtons.OK,MessageBoxIcon.Warning); }
    }
}

sealed class Editor : ScreenBase
{
    public Editor(Store store, Product? p)
    {
        Text = p==null ? "Add product" : "Edit product";
        FormBorderStyle=FormBorderStyle.FixedDialog;
        MaximizeBox=MinimizeBox=false;
        StartPosition=FormStartPosition.CenterParent;
        ClientSize=new Size(490,465);
        var form = new TableLayoutPanel {Dock=DockStyle.Fill,ColumnCount=2,Padding=new Padding(24),RowCount=9};
        form.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute,165));
        form.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,100));
        Controls.Add(form);
        var header=Caption(Text,17);
        form.Controls.Add(header,0,0);
        form.SetColumnSpan(header,2);
        form.RowStyles.Add(new RowStyle(SizeType.Absolute,57));
        int row=1;
        T Field<T>(string name,T input) where T:Control
        {
            form.RowStyles.Add(new RowStyle(SizeType.Absolute,43));
            form.Controls.Add(Caption(name),0,row);
            input.Anchor=AnchorStyles.Left|AnchorStyles.Right;
            form.Controls.Add(input,1,row++);
            return input;
        }
        var sku=Field("SKU",new TextBox {Text=p?.Sku??"",MaxLength=32,CharacterCasing=CharacterCasing.Upper});
        var brand=Field("Brand",new TextBox {Text=p?.Brand??"",MaxLength=40});
        var model=Field("Model / variant",new TextBox {Text=p?.Model??"",MaxLength=80});
        var category=Field("Category",new ComboBox {MaxLength=40});
        category.Items.AddRange(new object[]{"Phone","Tablet","Audio","Charger","Cable","Case","Other"});
        category.Text=p?.Category??"Phone";
        var price=Field("Unit price (PKR)",new NumericUpDown {Maximum=99999999,Minimum=1,Value=p?.Price??1,ThousandsSeparator=true});
        var units=Field("Units on hand",new NumericUpDown {Maximum=999999,Value=p?.Units??0});
        var minimum=Field("Low stock at",new NumericUpDown {Maximum=999999,Value=p?.Minimum??3});
        var buttons=new FlowLayoutPanel {Dock=DockStyle.Fill,Padding=new Padding(0,10,0,0)};
        var save=ActionButton("Save product",Teal,()=>{
            store.Save(new(p?.Id??0,sku.Text,brand.Text,model.Text,category.Text,
                (int)price.Value,(int)units.Value,(int)minimum.Value,p?.Revision??0));
            DialogResult=DialogResult.OK;
        });
        var cancel=ActionButton("Cancel",Ink,Close);
        buttons.Controls.AddRange(new Control[]{save,cancel});
        form.Controls.Add(buttons,1,row);
        AcceptButton=save;
        CancelButton=cancel;
    }
}

sealed partial class Dashboard : ScreenBase
{
    readonly Store store;
    List<Product> products = new();
    readonly TextBox search = new() {PlaceholderText="Search SKU, brand, model or category",Width=275};
    readonly ComboBox filter = new() {DropDownStyle=ComboBoxStyle.DropDownList,Width=140};
    readonly Label count=Caption(""), units=Caption(""), value=Caption(""), alerts=Caption("");
    readonly Label footer=Caption("");
    readonly DataGridView grid=new()
    {
        Dock=DockStyle.Fill,ReadOnly=true,AllowUserToAddRows=false,AllowUserToDeleteRows=false,
        AllowUserToResizeRows=false,MultiSelect=false,RowHeadersVisible=false,
        SelectionMode=DataGridViewSelectionMode.FullRowSelect,AutoGenerateColumns=false,
        AutoSizeColumnsMode=DataGridViewAutoSizeColumnsMode.Fill,BackgroundColor=Color.White,
        BorderStyle=BorderStyle.None,CellBorderStyle=DataGridViewCellBorderStyle.SingleHorizontal,
        GridColor=Color.FromArgb(228,234,240),EnableHeadersVisualStyles=false,
        ColumnHeadersHeight=42,ColumnHeadersHeightSizeMode=DataGridViewColumnHeadersHeightSizeMode.DisableResizing
    };
    readonly Button demo;
    public Dashboard(Store db)
    {
        store=db;
        Text="MobileStock   /   Inventory management";
        MinimumSize=new Size(1024,640); WindowState=FormWindowState.Maximized;
        ClientSize=new Size(1280,740);
        var root=new TableLayoutPanel {Dock=DockStyle.Fill,Padding=new Padding(23,12,23,14),ColumnCount=1,RowCount=6};
        inventory=root;
        root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,100));
        foreach(int h in new[]{52,76,55,0,42,44})
            root.RowStyles.Add(h==0?new RowStyle(SizeType.Percent,100):new RowStyle(SizeType.Absolute,h));
        root.Controls.Add(Caption("Inventory",18),0,0);
        var stats=new TableLayoutPanel {Dock=DockStyle.Fill,ColumnCount=4,RowCount=1};
        foreach(var label in new[]{count,units,value,alerts})
        {
            stats.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,label==value?34:22));
            label.BackColor=label==value?Teal:Color.White;
            label.ForeColor=label==value?Color.White:label==alerts?Red:Ink;
            label.Padding=new Padding(12,0,0,0);
            label.Font=new Font("Segoe UI",11,FontStyle.Bold);
            stats.Controls.Add(label);
        }
        root.Controls.Add(stats,0,1);
        var bar=new FlowLayoutPanel {Dock=DockStyle.Fill,Padding=new Padding(0,12,0,0)};
        demo=ActionButton("Load demo",Ink,()=>{store.Demo();ResetView();});
        bar.Controls.AddRange(new Control[]{search,filter,ActionButton("Clear filters",Ink,ResetView),demo});
        root.Controls.Add(bar,0,2);
        filter.Items.AddRange(new object[]{"All stock","In stock","Low","Sold out"});
        filter.SelectedIndex=0;
        grid.ColumnHeadersDefaultCellStyle=new DataGridViewCellStyle {BackColor=Ink,ForeColor=Color.White,
            SelectionBackColor=Ink,Padding=new Padding(5,0,0,0)};
        grid.DefaultCellStyle=new DataGridViewCellStyle {SelectionBackColor=Color.FromArgb(206,242,235),
            SelectionForeColor=Ink,Padding=new Padding(5,0,5,0)};
        grid.RowTemplate.Height=42;
        grid.AlternatingRowsDefaultCellStyle.BackColor=Color.FromArgb(248,250,252);
        void Column(string field,string title,int weight,bool numeric=false)
        {
            var col=new DataGridViewTextBoxColumn {DataPropertyName=field,HeaderText=title,FillWeight=weight,
                SortMode=DataGridViewColumnSortMode.NotSortable};
            if(numeric) {col.DefaultCellStyle.Format="N0";col.DefaultCellStyle.Alignment=DataGridViewContentAlignment.MiddleRight;}
            grid.Columns.Add(col);
        }
        Column("Sku","SKU",95);
        Column("Brand","Brand",100);
        Column("Model","Model / variant",210);
        Column("Category","Category",104);
        Column("Price","Price (PKR)",110,true);
        Column("Units","Units",68,true);
        Column("Minimum","Min.",62,true);
        Column("Status","Status",95);
        grid.CellFormatting+=(_,e)=>{
            if(e.ColumnIndex==7 && e.CellStyle!=null)
                e.CellStyle.ForeColor=(e.Value as string) switch {"Low"=>Color.DarkGoldenrod,"Sold out"=>Red,_=>Teal};
        };
        grid.CellDoubleClick+=(_,e)=>{if(e.RowIndex>=0) Guard(()=>Edit(Current()));};
        root.Controls.Add(grid,0,3);
        root.Controls.Add(footer,0,4);
        var actions=new FlowLayoutPanel {Dock=DockStyle.Fill};
        actions.Controls.AddRange(new Control[]{
            ActionButton("+ Add product",Teal,()=>Edit(null)),
            ActionButton("Edit selected",Ink,()=>Edit(Current())),
            ActionButton("Delete",Red,()=>{
                var p=Current();
                if(MessageBox.Show(this,$"Delete {p.Sku} • {p.Model} and its {p.Units} units?","Confirm deletion",
                    MessageBoxButtons.YesNo,MessageBoxIcon.Warning,MessageBoxDefaultButton.Button2)==DialogResult.Yes)
                {store.Delete(p);Reload();}
            }),
            ActionButton("Refresh",Ink,Reload)
        });
        root.Controls.Add(actions,0,5);
        search.TextChanged+=(_,_)=>ApplyFilter();
        filter.SelectedIndexChanged+=(_,_)=>ApplyFilter();
        Setup();
        Reload();
    }

    Product Current()=>grid.CurrentRow?.DataBoundItem as Product ?? throw new InvalidOperationException("Select a product first.");
    void Edit(Product? p)
    {
        using var editor=new Editor(store,p);
        if(editor.ShowDialog(this)==DialogResult.OK) ResetView();
    }
    void ResetView()
    {
        search.Clear();
        filter.SelectedIndex=0;
        Reload();
    }
    void Reload()
    {
        products=store.All();
        demo.Visible=products.Count==0;
        count.Text=$"PRODUCTS\n{products.Count:N0}";
        units.Text=$"TOTAL UNITS\n{products.Sum(p=>(long)p.Units):N0}";
        value.Text=$"RETAIL VALUE\nPKR {products.Sum(p=>(decimal)p.Value):N0}";
        alerts.Text=$"LOW / SOLD OUT\n{products.Count(p=>p.Status=="Low")} / {products.Count(p=>p.Units==0)}";
        ApplyFilter();
    }
    void ApplyFilter()
    {
        var rows=products.Where(p=>Store.Matches(p,search.Text,filter.Text)).ToList();
        grid.DataSource=rows;
        footer.Text=products.Count==0?"Add your first product or load six sample products.":
            $"{rows.Count} of {products.Count} products    •    Double-click a row to edit    •    Totals cover all products";
    }
}
