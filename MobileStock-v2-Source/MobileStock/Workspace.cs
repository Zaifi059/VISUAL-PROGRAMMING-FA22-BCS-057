sealed partial class Dashboard
{
    readonly Panel pages=new(){Dock=DockStyle.Fill};
    readonly Panel inventory;
    readonly Overview overview=new(){Dock=DockStyle.Fill};
    readonly List<Button> navigation=new();
    readonly List<CartItem> cart=new();
    readonly ComboBox picker=new(){DropDownStyle=ComboBoxStyle.DropDownList,Width=360,DropDownWidth=500};
    readonly NumericUpDown qty=new(){Minimum=1,Maximum=999999,Width=90};
    readonly Label due=Caption("",16),historyTotal=Caption("",13);
    readonly DataGridView basket=Table(false),history=Table(true);
    List<Product> available=new();
    readonly Color ocean=Color.FromArgb(18,60,75);

    void Setup()
    {
        Text="MobileStock   /   Inventory & sales";
        var side=new TableLayoutPanel{Dock=DockStyle.Left,Width=207,BackColor=ocean,ColumnCount=1,
            RowCount=9,Padding=new Padding(14,12,14,18)};
        side.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,100));
        foreach(int height in new[]{74,45,52,52,52,52,0,89,77})
            side.RowStyles.Add(height==0?new RowStyle(SizeType.Percent,100):new RowStyle(SizeType.Absolute,height));
        void LabelAt(int row,string text,float size,Color color)
        {
            var c=Caption(text,size);
            c.ForeColor=color;
            c.Padding=new Padding(6,0,0,0);
            side.Controls.Add(c,0,row);
        }
        var mint=Color.FromArgb(165,228,216);
        LabelAt(0,"MobileStock",17,Color.White);
        LabelAt(1,"W O R K S P A C E",8,mint);
        LabelAt(7,"LAB FINAL\nHUZAIFA IHSAN\nFA22-BCS-057",10,Color.White);
        LabelAt(8,"INSTRUCTOR\nMUHAMMAD\nABDULLAH",9,mint);
        foreach(var title in new[]{"Dashboard","Inventory","New sale","Sales history"})
        {
            int index=navigation.Count;
            var b=ActionButton("  0"+(index+1)+"    "+title,ocean,()=>Go(index));
            b.Dock=DockStyle.Fill;
            b.Margin=new Padding(0,4,0,4);
            b.Font=new Font("Segoe UI",10,FontStyle.Bold);
            b.TextAlign=ContentAlignment.MiddleLeft;
            navigation.Add(b);
            side.Controls.Add(b,0,index+2);
        }
        var home=PageLayout(70,0);
        var header=new Panel {Dock=DockStyle.Fill};
        var titleLabel=Caption("Welcome, Huzaifa!",19);
        var sell=ActionButton("+ New sale",Teal,()=>Go(2));
        sell.Dock=DockStyle.Right;
        header.Padding=new Padding(6,10,6,12);
        header.Controls.Add(titleLabel);
        header.Controls.Add(sell);
        home.Controls.Add(header,0,0);
        home.Controls.Add(overview,0,1);
        overview.Click+=(_,_)=>{if(products.Count==0) Guard(()=>Go(1));};

        var checkout=PageLayout(65,35,55,0,61,48);
        checkout.Controls.Add(Caption("New sale",20),0,0);
        checkout.Controls.Add(Caption("Product   /   Unit price   /   Available stock                         Quantity"),0,1);
        checkout.Controls.Add(Row(picker,qty,ActionButton("+ Add to cart",Teal,AddLine)),0,2);
        checkout.Controls.Add(basket,0,3);
        checkout.Controls.Add(due,0,4);
        checkout.Controls.Add(Row(ActionButton("Complete sale",Teal,Complete),
            ActionButton("Remove item",Red,()=>{
                if(basket.CurrentRow?.DataBoundItem is CartItem item) cart.Remove(item);
                BindCart();
            }),ActionButton("Clear cart",Ink,()=>{
                if(cart.Count==0 || MessageBox.Show(this,"Remove all items?","Clear cart",MessageBoxButtons.YesNo)==DialogResult.Yes)
                {cart.Clear();RefreshPicker();}
            })),0,5);
        var ledger=PageLayout(65,55,0,48);
        ledger.Controls.Add(Caption("Sales history",20),0,0);
        ledger.Controls.Add(historyTotal,0,1);
        ledger.Controls.Add(history,0,2);
        ledger.Controls.Add(Caption("Each row is one item. Matching receipt numbers belong to the same sale.",9),0,3);
        pages.Controls.AddRange(new Control[]{home,inventory,checkout,ledger});
        Controls.Add(pages);
        Controls.Add(side);
        Go(0);
    }

    static TableLayoutPanel PageLayout(params int[] heights)
    {
        var panel=new TableLayoutPanel{ColumnCount=1,RowCount=heights.Length,Dock=DockStyle.Fill,Padding=new Padding(18,10,18,15)};
        panel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,100));
        foreach(int h in heights) panel.RowStyles.Add(h==0?new RowStyle(SizeType.Percent,100):new RowStyle(SizeType.Absolute,h));
        return panel;
    }
    static FlowLayoutPanel Row(params Control[] controls)
    {
        var row=new FlowLayoutPanel{Dock=DockStyle.Fill};
        row.Controls.AddRange(controls);
        return row;
    }
    static DataGridView Table(bool ledger)
    {
        var view=new DataGridView{Dock=DockStyle.Fill,AutoGenerateColumns=false,ReadOnly=true,
            AllowUserToAddRows=false,AllowUserToDeleteRows=false,RowHeadersVisible=false,MultiSelect=false,
            SelectionMode=DataGridViewSelectionMode.FullRowSelect,BackgroundColor=Color.White,BorderStyle=BorderStyle.None,
            EnableHeadersVisualStyles=false,ColumnHeadersHeight=44,GridColor=Color.AliceBlue,
            AutoSizeColumnsMode=DataGridViewAutoSizeColumnsMode.Fill,CellBorderStyle=DataGridViewCellBorderStyle.SingleHorizontal};
        view.ColumnHeadersDefaultCellStyle=new DataGridViewCellStyle{BackColor=Ink,ForeColor=Color.White,SelectionBackColor=Ink};
        view.RowTemplate.Height=42;
        view.DefaultCellStyle.SelectionBackColor=Color.FromArgb(213,242,235);
        view.DefaultCellStyle.SelectionForeColor=Ink;
        view.AlternatingRowsDefaultCellStyle.BackColor=Color.FromArgb(246,250,251);
        void Add(string key,string label,int weight,string format="")
        {
            var column=new DataGridViewTextBoxColumn{DataPropertyName=key,HeaderText=label,FillWeight=weight};
            column.DefaultCellStyle.Format=format;
            view.Columns.Add(column);
        }
        if(ledger){Add("Receipt","Receipt",75);Add("Sold","Date & time",170);Add("Sku","SKU",92);}
        Add("Item","Product",230);Add("Price","Price (PKR)",102,"N0");Add("Qty","Qty",50);Add("Total","Total (PKR)",115,"N0");
        return view;
    }
    void Go(int index)
    {
        Reload();
        if(index==0) overview.UpdateData(products,store.Sales());
        if(index==2) RefreshPicker();
        if(index==3)
        {
            var sales=store.Sales();
            history.DataSource=sales;
            historyTotal.Text=$"{sales.Select(x=>x.Receipt).Distinct().Count()} receipts     /     {sales.Sum(x=>(long)x.Qty):N0} units     /     PKR {sales.Sum(x=>(decimal)x.Total):N0}";
        }
        for(int i=0;i<navigation.Count;i++)
        {
            navigation[i].BackColor=i==index?Color.FromArgb(194,239,231):ocean;
            navigation[i].ForeColor=i==index?ocean:Color.White;
            pages.Controls[i].Visible=i==index;
        }
    }
    void RefreshPicker()
    {
        available=store.All().Where(x=>x.Units>0).ToList();
        picker.Items.Clear();
        foreach(var p in available) picker.Items.Add($"{p.Sku} • {p.Brand} {p.Model}  /  PKR {p.Price:N0}  /  {p.Units} left");
        if(available.Count>0) picker.SelectedIndex=0;
        qty.Value=1;
        BindCart();
    }
    void BindCart()
    {
        basket.DataSource=cart.ToList();
        due.Text=available.Count==0 && cart.Count==0?"Add stock in Inventory to start selling.":$"Amount due     PKR {cart.Sum(x=>(decimal)x.Total):N0}";
    }
    void AddLine()
    {
        if(picker.SelectedIndex<0) throw new ArgumentException("Choose an available product first.");
        var p=available[picker.SelectedIndex];
        var old=cart.Find(x=>x.Product.Id==p.Id);
        if(old!=null && old.Product!=p) throw new ArgumentException("Product changed. Remove the old line first.");
        int n=(old?.Qty??0)+(int)qty.Value;
        if(n>p.Units) throw new ArgumentException($"Only {p.Units} units available, including any already in the cart.");
        if(old!=null) cart.Remove(old);
        cart.Add(new(p,n));
        BindCart();
        qty.Value=1;
    }
    void Complete()
    {
        if(cart.Count==0) throw new ArgumentException("Add a product first.");
        if(MessageBox.Show(this,$"Record PKR {cart.Sum(x=>(decimal)x.Total):N0} and deduct {cart.Sum(x=>(long)x.Qty)} units?",
            "Confirm sale",MessageBoxButtons.YesNo,MessageBoxIcon.Question,MessageBoxDefaultButton.Button2)!=DialogResult.Yes) return;
        var id=store.Checkout(cart);
        cart.Clear();
        RefreshPicker();
        Go(3);
        MessageBox.Show(this,$"Receipt #{id} saved. Inventory updated.","Sale complete");
    }
}
