using System.ComponentModel;
using System.Drawing;
using System.Threading;

internal static class Program
{
    [STAThread]
    static void Main()
    {
        ApplicationConfiguration.Initialize();
        Application.Run(new frmMain());
    }
}

public class SupermarketProduct
{
    public string ProductId { get; set; } = "";
    public string ProductName { get; set; } = "";
    public string Category { get; set; } = "";
    public decimal Price { get; set; }
    public int Quantity { get; set; }
}

public class frmMain : Form
{
    ToolStripProgressBar progress = new ToolStripProgressBar { Minimum = 0, Maximum = 100, Value = 0, Visible = false, Width = 150 };
    ToolStripStatusLabel userLabel = new ToolStripStatusLabel("Người dùng: Admin");
    ToolStripStatusLabel stateLabel = new ToolStripStatusLabel("Sẵn sàng");
    frmProductCatalog? catalog;
    frmAsyncReport? report;

    public frmMain()
    {
        Text = "Hệ thống quản lý siêu thị - MDI";
        IsMdiContainer = true;
        WindowState = FormWindowState.Maximized;
        BuildMenu();
    }

    void BuildMenu()
    {
        var menu = new MenuStrip();
        var system = new ToolStripMenuItem("Hệ thống");
        system.DropDownItems.Add("Đăng xuất", null, (s, e) => MessageBox.Show("Đã đăng xuất (mô phỏng)."));
        system.DropDownItems.Add("Thoát", null, (s, e) => Close());

        var category = new ToolStripMenuItem("Danh mục");
        category.DropDownItems.Add("Quản lý Sản phẩm", null, (s, e) => OpenCatalog());
        category.DropDownItems.Add("Quản lý Nhập xuất", null, (s, e) => MessageBox.Show("Chức năng quản lý nhập xuất đang ở mức mô phỏng."));

        var reports = new ToolStripMenuItem("Báo cáo");
        reports.DropDownItems.Add("Thống kê Doanh thu", null, (s, e) => OpenReport());

        var windows = new ToolStripMenuItem("Cửa sổ");
        windows.DropDownItems.Add("Cascade", null, (s, e) => LayoutMdi(MdiLayout.Cascade));
        windows.DropDownItems.Add("Tile Horizontal", null, (s, e) => LayoutMdi(MdiLayout.TileHorizontal));
        windows.DropDownItems.Add("Tile Vertical", null, (s, e) => LayoutMdi(MdiLayout.TileVertical));

        menu.Items.AddRange(new ToolStripItem[] { system, category, reports, windows });
        MainMenuStrip = menu;
        Controls.Add(menu);

        var status = new StatusStrip();
        status.Items.Add(userLabel);
        status.Items.Add(new ToolStripStatusLabel { Spring = true });
        status.Items.Add(stateLabel);
        status.Items.Add(progress);
        Controls.Add(status);
    }

    void OpenCatalog()
    {
        if (catalog == null || catalog.IsDisposed)
        {
            catalog = new frmProductCatalog();
            catalog.MdiParent = this;
            catalog.FormClosed += (s, e) => catalog = null;
            catalog.Show();
        }
        else catalog.Activate();
    }

    void OpenReport()
    {
        if (report == null || report.IsDisposed)
        {
            report = new frmAsyncReport(this);
            report.MdiParent = this;
            report.FormClosed += (s, e) => report = null;
            report.Show();
        }
        else report.Activate();
    }

    public async Task RunWithProgress(Func<Task> work)
    {
        progress.Visible = true;
        progress.Style = ProgressBarStyle.Marquee;
        stateLabel.Text = "Đang xử lý...";
        try { await work(); }
        finally
        {
            progress.Style = ProgressBarStyle.Blocks;
            progress.Value = 0;
            progress.Visible = false;
            stateLabel.Text = "Sẵn sàng";
        }
    }

    public void SetBackgroundStatus(string message)
    {
        if (InvokeRequired)
            Invoke(new Action(() => stateLabel.Text = message));
        else stateLabel.Text = message;
    }
}


public class frmProductCatalog : Form
{
    BindingList<SupermarketProduct> products = new BindingList<SupermarketProduct>();
    BindingSource source = new BindingSource();
    TextBox txtName = new TextBox();
    TextBox txtPrice = new TextBox();
    NumericUpDown numQuantity = new NumericUpDown();
    ComboBox cboCategory = new ComboBox();
    DataGridView grid = new DataGridView();
    int id = 1;

    public frmProductCatalog()
    {
        Text = "Danh mục sản phẩm";
        Size = new Size(950, 600);
        BuildInterface();
        source.DataSource = products;
        grid.DataSource = source;
        products.Add(new SupermarketProduct { ProductId = "SP001", ProductName = "Laptop mẫu", Category = "Điện tử", Price = 15000000, Quantity = 5 });
        products.Add(new SupermarketProduct { ProductId = "SP002", ProductName = "Chuột không dây", Category = "Phụ kiện", Price = 250000, Quantity = 20 });
        id = 3;
        grid.SelectionChanged += GridSelectionChanged;
    }

    void BuildInterface()
    {
        var panel = new Panel { Dock = DockStyle.Top, Height = 150, Padding = new Padding(12) };
        Controls.Add(panel);
        AddField(panel, "Tên sản phẩm", txtName, 15, 15, 190);
        AddField(panel, "Loại", cboCategory, 220, 15, 150);
        AddField(panel, "Đơn giá", txtPrice, 385, 15, 150);
        AddField(panel, "Số lượng", numQuantity, 550, 15, 120);
        cboCategory.DropDownStyle = ComboBoxStyle.DropDownList;
        cboCategory.Items.AddRange(new object[] { "Điện tử", "Gia dụng", "Phụ kiện", "Khác" });
        numQuantity.Maximum = 1000000;

        var buttons = new FlowLayoutPanel { Left = 690, Top = 38, Width = 230, Height = 90 };
        panel.Controls.Add(buttons);
        var add = new Button { Text = "Thêm", Width = 95 };
        var update = new Button { Text = "Cập nhật", Width = 95 };
        var delete = new Button { Text = "Xóa", Width = 95 };
        var clear = new Button { Text = "Làm mới", Width = 95 };
        buttons.Controls.AddRange(new Control[] { add, update, delete, clear });
        add.Click += AddProduct;
        update.Click += UpdateProduct;
        delete.Click += DeleteProduct;
        clear.Click += (s, e) => ClearInput();

        grid.Dock = DockStyle.Fill;
        grid.AutoGenerateColumns = false;
        grid.ReadOnly = true;
        grid.AllowUserToAddRows = false;
        grid.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
        grid.MultiSelect = false;
        grid.RowHeadersVisible = false;
        grid.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
        grid.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = "ProductId", HeaderText = "Mã" });
        grid.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = "ProductName", HeaderText = "Tên sản phẩm" });
        grid.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = "Category", HeaderText = "Loại" });
        grid.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = "Price", HeaderText = "Đơn giá", DefaultCellStyle = new DataGridViewCellStyle { Format = "N0" } });
        grid.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = "Quantity", HeaderText = "Số lượng" });
        Controls.Add(grid);
    }

    void AddField(Control parent, string label, Control control, int x, int y, int width)
    {
        parent.Controls.Add(new Label { Text = label, Left = x, Top = y, Width = width });
        control.SetBounds(x, y + 23, width, 25);
        parent.Controls.Add(control);
    }

    bool ValidateInput(out decimal price)
    {
        price = 0;
        if (string.IsNullOrWhiteSpace(txtName.Text) || cboCategory.SelectedIndex < 0 ||
            !decimal.TryParse(txtPrice.Text, out price) || price < 0)
        {
            MessageBox.Show("Nhập tên, chọn loại và nhập đơn giá hợp lệ.");
            return false;
        }
        return true;
    }

    void AddProduct(object? sender, EventArgs e)
    {
        if (!ValidateInput(out decimal price)) return;
        products.Add(new SupermarketProduct
        {
            ProductId = "SP" + (id++).ToString("000"),
            ProductName = txtName.Text.Trim(),
            Category = cboCategory.Text,
            Price = price,
            Quantity = (int)numQuantity.Value
        });
        source.Position = products.Count - 1;
        ClearInput();
    }

    void UpdateProduct(object? sender, EventArgs e)
    {
        if (source.Current is not SupermarketProduct item || !ValidateInput(out decimal price))
        {
            if (source.Current == null) MessageBox.Show("Hãy chọn sản phẩm cần cập nhật.");
            return;
        }
        item.ProductName = txtName.Text.Trim();
        item.Category = cboCategory.Text;
        item.Price = price;
        item.Quantity = (int)numQuantity.Value;
        source.ResetItem(source.Position);
    }

    void DeleteProduct(object? sender, EventArgs e)
    {
        if (source.Current is not SupermarketProduct item) return;
        if (MessageBox.Show("Bạn chắc chắn muốn xóa sản phẩm này?", "Xác nhận", MessageBoxButtons.YesNo) == DialogResult.Yes)
            products.Remove(item);
        ClearInput();
    }

    void GridSelectionChanged(object? sender, EventArgs e)
    {
        if (source.Current is not SupermarketProduct item) return;
        txtName.Text = item.ProductName;
        cboCategory.SelectedItem = item.Category;
        txtPrice.Text = item.Price.ToString();
        numQuantity.Value = Math.Min(numQuantity.Maximum, item.Quantity);
    }

    void ClearInput()
    {
        txtName.Clear();
        cboCategory.SelectedIndex = -1;
        txtPrice.Text = "0";
        numQuantity.Value = 0;
        grid.ClearSelection();
    }
}

public class frmAsyncReport : Form
{
    frmMain parent;
    Button btnLoad = new Button();
    Label lblResult = new Label();
    Label lblLive = new Label();
    DataGridView grid = new DataGridView();
    CancellationTokenSource cancellation = new CancellationTokenSource();
    int syncCount = 0;

    public frmAsyncReport(frmMain main)
    {
        parent = main;
        Text = "Báo cáo thống kê và đồng bộ bất đồng bộ";
        Size = new Size(850, 550);
        BuildInterface();
        StartBackgroundSync();
    }

    void BuildInterface()
    {
        btnLoad.Text = "Tải Báo Cáo Doanh Thu";
        btnLoad.SetBounds(20, 20, 220, 40);
        btnLoad.Click += LoadReport;
        Controls.Add(btnLoad);

        lblResult.SetBounds(20, 75, 780, 35);
        lblResult.Text = "Chưa tải báo cáo.";
        Controls.Add(lblResult);

        lblLive.SetBounds(20, 115, 780, 30);
        lblLive.Text = "Đang chờ dữ liệu đồng bộ...";
        Controls.Add(lblLive);

        grid.SetBounds(20, 160, 790, 330);
        grid.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
        grid.Columns.Add("Time", "Thời gian");
        grid.Columns.Add("Message", "Thông tin đồng bộ");
        Controls.Add(grid);
    }

    async void LoadReport(object? sender, EventArgs e)
    {
        btnLoad.Enabled = false;
        try
        {
            await parent.RunWithProgress(async () =>
            {
                long total = await Task.Run(async () =>
                {
                    await Task.Delay(4000);
                    long sum = 0;
                    for (int i = 0; i < 3000000; i++)
                        sum += (long)(i % 97) * (i % 31);
                    return sum;
                });
                lblResult.Text = "Đã tải báo cáo. Tổng giá trị tính toán mô phỏng: " + total.ToString("N0");
            });
        }
        finally { btnLoad.Enabled = true; }
    }

    void StartBackgroundSync()
    {
        Task.Run(async () =>
        {
            while (!cancellation.Token.IsCancellationRequested)
            {
                await Task.Delay(2000, cancellation.Token).ContinueWith(t => { });
                if (cancellation.IsCancellationRequested) break;
                int current = Interlocked.Increment(ref syncCount);
                if (IsDisposed || !IsHandleCreated) break;
                Invoke(new Action(() =>
                {
                    if (IsDisposed) return;
                    string message = "Đã nhận dữ liệu mới #" + current;
                    lblLive.Text = message;
                    grid.Rows.Add(DateTime.Now.ToString("HH:mm:ss"), message);
                    parent.SetBackgroundStatus("Đồng bộ lần " + current);
                }));
            }
        });
    }

    protected override void OnFormClosed(FormClosedEventArgs e)
    {
        cancellation.Cancel();
        cancellation.Dispose();
        base.OnFormClosed(e);
    }
}
