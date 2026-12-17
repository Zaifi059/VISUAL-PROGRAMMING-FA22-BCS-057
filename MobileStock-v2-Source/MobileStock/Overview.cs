using System.Drawing.Drawing2D;
using System.Drawing.Text;

sealed class Overview : Control
{
    List<Product> stock=new();
    List<Sale> sales=new();
    readonly Color ink=Color.FromArgb(21,55,71),muted=Color.FromArgb(75,101,116),
        teal=Color.FromArgb(16,129,119),blue=Color.FromArgb(73,117,164),gold=Color.FromArgb(209,128,59);
    public Overview()
    {
        DoubleBuffered=true;
        ResizeRedraw=true;
    }
    public void UpdateData(List<Product> current,List<Sale> history)
    {
        stock=current;sales=history;
        Cursor=current.Count==0?Cursors.Hand:Cursors.Default;
        Invalidate();
    }
    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        if(Width<20||Height<20) return;
        var g=e.Graphics;
        g.SmoothingMode=SmoothingMode.AntiAlias;
        g.TextRenderingHint=TextRenderingHint.AntiAliasGridFit;
        float scale=Width/1000f;
        float sy=Math.Min(scale,Height/450f); g.ScaleTransform(scale,sy);
        float h=Height/sy;
        void Box(float x,float y,float w,float height,Color fill,float r=12)
        {
            using var path=new GraphicsPath();
            r=Math.Min(r,Math.Min(w,height)/2);
            if(r<=0)return;
            path.AddArc(x,y,2*r,2*r,180,90);path.AddArc(x+w-2*r,y,2*r,2*r,270,90);
            path.AddArc(x+w-2*r,y+height-2*r,2*r,2*r,0,90);path.AddArc(x,y+height-2*r,2*r,2*r,90,90);
            path.CloseFigure();
            using var b=new SolidBrush(fill);g.FillPath(b,path);
        }
        void Write(string s,float x,float y,float w,float size,Color c,bool bold=false,StringAlignment align=StringAlignment.Near)
        {
            using var f=new Font("Segoe UI",size,bold?FontStyle.Bold:FontStyle.Regular,GraphicsUnit.Pixel);
            using var b=new SolidBrush(c);
            using var fmt=new StringFormat{Trimming=StringTrimming.EllipsisCharacter,FormatFlags=StringFormatFlags.NoWrap,Alignment=align};
            g.DrawString(s,f,b,new RectangleF(x,y,w,size*1.75f),fmt);
        }
        var today=DateTime.Today;
        decimal[] revenue=new decimal[7];
        foreach(var s in sales)
        {
            int day=(DateTime.ParseExact(s.Sold[..10],"yyyy-MM-dd",System.Globalization.CultureInfo.InvariantCulture)-today).Days+6;
            if(day>=0 && day<7) revenue[day]+=s.Total;
        }
        long total=stock.Sum(p=>(long)p.Units);
        void Metric(int i,string title,string number,Color color,Color bg)
        {
            float x=i*250+5;
            Box(x,3,237,90,bg);
            Box(x+15,22,5,48,color,2);
            Write(title,x+30,16,201,15,muted,true);
            Write(number,x+30,40,203,number.Length>13?18:24,color,true);
        }
        Metric(0,"Products",stock.Count.ToString("N0"),ink,Color.White);
        Metric(1,"Units in stock",total.ToString("N0"),teal,Color.FromArgb(224,246,240));
        Metric(2,"Sales today","PKR "+revenue[6].ToString("N0"),blue,Color.FromArgb(226,239,253));
        Metric(3,"Low or sold out",stock.Count(p=>p.Units<=p.Minimum).ToString(),gold,Color.FromArgb(255,239,220));
        float mid=Math.Clamp((h-160)*.49f,168,335),bottom=mid+124;
        Box(5,107,486,mid,Color.White);
        Box(505,107,487,mid,Color.White);
        Write("Stock by category",24,121,420,19,ink,true);
        Write("Best sellers   /   Units sold",524,121,450,19,ink,true);
        var categories=stock.GroupBy(x=>x.Category,StringComparer.OrdinalIgnoreCase)
            .Select(gr=>(Name:gr.Key,N:gr.Sum(x=>(long)x.Units))).Where(v=>v.N>0).OrderByDescending(x=>x.N).ToList();
        if(categories.Count>4) categories=[..categories.Take(3),("Other categories",categories.Skip(3).Sum(x=>x.N))];
        Color[] colors=[teal,blue,Color.FromArgb(131,203,191),gold];
        float d=Math.Min(mid-60,198),cy=107+mid/2+18,cx=124,angle=-90;
        using var pale=new SolidBrush(Color.FromArgb(234,241,246));
        g.FillEllipse(pale,cx-d/2,cy-d/2,d,d);
        for(int i=0;i<categories.Count;i++)
        {
            var part=categories[i];
            float sweep=360f*part.N/total;
            using var b=new SolidBrush(colors[i]);
            g.FillPie(b,cx-d/2,cy-d/2,d,d,angle,sweep);
            angle+=sweep;
            float y=cy-13*categories.Count+i*26;
            Box(235,y+5,12,12,colors[i],5);
            Write(part.Name,255,y,145,15,muted);
            Write(part.N.ToString("N0"),395,y,78,15,ink,true,StringAlignment.Far);
        }
        g.FillEllipse(Brushes.White,cx-d*.31f,cy-d*.31f,d*.62f,d*.62f);
        Write("UNITS",cx-44,cy-10,88,14,ink,true,StringAlignment.Center);
        if(total==0) Write(stock.Count==0?"Open Inventory to add stock":"No units available",207,cy-10,279,15,teal,true);
        var top=sales.GroupBy(s=>s.Item+" · "+s.Sku).Select(gr=>(Name:gr.Key,N:gr.Sum(x=>(long)x.Qty)))
            .OrderByDescending(x=>x.N).Take(4).ToArray();
        if(top.Length==0) Write("Your first sale will appear here.",526,cy-15,440,16,muted);
        for(int i=0;i<top.Length;i++)
        {
            float y=155+i*(mid-52)/4;
            Write(top[i].Name,524,y,235,14,ink);
            Box(765,y+6,151,9,pale.Color,4);
            Box(765,y+6,151f*top[i].N/top[0].N,9,i==0?teal:blue,4);
            Write(top[i].N.ToString(),918,y,55,14,ink,true,StringAlignment.Far);
        }
        Box(5,bottom,987,h-bottom-4,Color.White);
        Write("Sales revenue   /   Last 7 days",24,bottom+12,420,18,ink,true);
        Write("PKR "+revenue.Sum().ToString("N0"),452,bottom+12,511,18,teal,true,StringAlignment.Far);
        float baseline=h-43,peak=bottom+69;
        if(baseline<=peak)return;
        using var pen=new Pen(teal,3);
        using var guide=new Pen(pale.Color,1);
        for(int i=0;i<4;i++)g.DrawLine(guide,40,baseline-i*(baseline-peak)/3,958,baseline-i*(baseline-peak)/3);
        var points=revenue.Select((v,i)=>new PointF(80+i*140,baseline-(baseline-peak)*(float)(v/Math.Max(1,revenue.Max())))).ToArray();
        using var shade=new SolidBrush(Color.FromArgb(35,teal));
        g.FillPolygon(shade,(PointF[])[new(80,baseline),..points,new(920,baseline)]);
        g.DrawLines(pen,points);
        for(int i=0;i<7;i++)
        {
            var p=points[i];
            g.FillEllipse(Brushes.White,p.X-5,p.Y-5,10,10);
            g.DrawEllipse(pen,p.X-5,p.Y-5,10,10);
            Write(today.AddDays(i-6).ToString("dd MMM"),p.X-62,baseline+10,124,14,muted,false,StringAlignment.Center);
            Write(revenue[i].ToString("N0"),p.X-68,p.Y-26,136,14,ink,true,StringAlignment.Center);
        }
    }
}
