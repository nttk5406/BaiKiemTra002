using System.ComponentModel;
using System.Drawing;
using System.Globalization;
using System.Text;
using System.Text.Json;

internal static class Program
{
    [STAThread]
    static void Main()
    {
        ApplicationConfiguration.Initialize();
        Application.Run(new frmInventoryManager());
    }
}

public class Product
{
    public string ProductId { get; set; } = "";
    public string ProductName { get; set; } = "";
    public string Category { get; set; } = "";
    public decimal Price { get; set; }
    public int Quantity { get; set; }
    public string ImagePath { get; set; } = "";
}

public class frmInventoryManager : Form
{
    BindingList<Product> products = new BindingList<Product>();
    BindingSource source = new BindingSource();
    ErrorProvider errors = new ErrorProvider();
    TextBox txtId = new TextBox();
    TextBox txtName = new TextBox();
    ComboBox cboCategory = new ComboBox();
    TextBox txtPrice = new TextBox();
    NumericUpDown numQuantity = new NumericUpDown();
    TextBox txtImagePath = new TextBox();
    PictureBox picProductImage = new PictureBox();
    DataGridView grid = new DataGridView();
    ToolStripStatusLabel statusCount = new ToolStripStatusLabel();
    ToolStripStatusLabel statusValue = new ToolStripStatusLabel();
    ToolStripStatusLabel statusTime = new ToolStripStatusLabel();
    System.Windows.Forms.Timer clock = new System.Windows.Forms.Timer();
    bool isClearing = false;
    int nextId = 1;
    TableLayoutPanel mainLayout = new TableLayoutPanel();
    MenuStrip menuStrip = new MenuStrip();
    ToolStrip toolStrip = new ToolStrip();
    StatusStrip statusStrip = new StatusStrip();
    Panel inputPanel = new Panel();

    public frmInventoryManager()
    {
        Text = "Phần mềm quản lý kho và xuất báo cáo";
        StartPosition = FormStartPosition.CenterScreen;
        Size = new Size(1200, 760);
        MinimumSize = new Size(1000, 650);

        errors.ContainerControl = this;

        BuildMenu();
        BuildInterface();
        ConfigureGrid();

        mainLayout.Dock = DockStyle.Fill;
        mainLayout.ColumnCount = 1;
        mainLayout.RowCount = 5;
        mainLayout.Margin = new Padding(0);
        mainLayout.Padding = new Padding(0);

        mainLayout.ColumnStyles.Add(
            new ColumnStyle(SizeType.Percent, 100));

        mainLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 27));
        mainLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 35));
        mainLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 255));
        mainLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        mainLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 27));

        mainLayout.Controls.Add(menuStrip, 0, 0);
        mainLayout.Controls.Add(toolStrip, 0, 1);
        mainLayout.Controls.Add(inputPanel, 0, 2);
        mainLayout.Controls.Add(grid, 0, 3);
        mainLayout.Controls.Add(statusStrip, 0, 4);

        Controls.Add(mainLayout);

        source.DataSource = products;
        grid.DataSource = source;

        products.ListChanged += (s, e) => UpdateStatus();

        grid.SelectionChanged += GridSelectionChanged;

        clock.Interval = 1000;
        clock.Tick += (s, e) =>
        {
            statusTime.Text = "Thời gian: " +
                DateTime.Now.ToString("dd/MM/yyyy HH:mm:ss");
        };

        clock.Start();
        UpdateStatus();
        ClearInput();
    }

    void BuildMenu()
    {
        var system = new ToolStripMenuItem("System");

        system.DropDownItems.Add("Open File", null,
            (s, e) => ImportCsv());

        system.DropDownItems.Add("Save Report", null,
            (s, e) => ExportCsv());

        system.DropDownItems.Add("Save JSON", null,
            (s, e) => ExportJson());

        system.DropDownItems.Add("Open JSON", null,
            (s, e) => ImportJson());

        system.DropDownItems.Add(new ToolStripSeparator());

        system.DropDownItems.Add("Exit", null,
            (s, e) => Close());

        var tools = new ToolStripMenuItem("Tools");

        tools.DropDownItems.Add("Import CSV", null,
            (s, e) => ImportCsv());

        tools.DropDownItems.Add("Export CSV", null,
            (s, e) => ExportCsv());

        menuStrip.Items.Add(system);
        menuStrip.Items.Add(tools);

        menuStrip.Dock = DockStyle.Fill;

        MainMenuStrip = menuStrip;

        toolStrip.Dock = DockStyle.Fill;
        toolStrip.GripStyle = ToolStripGripStyle.Hidden;
        toolStrip.ImageScalingSize = new Size(20, 20);

        ToolStripButton btnAddTool = new ToolStripButton(
            "Thêm",
            SystemIcons.Application.ToBitmap(),
            (s, e) => AddProduct());

        ToolStripButton btnDeleteTool = new ToolStripButton(
            "Xóa",
            SystemIcons.Error.ToBitmap(),
            (s, e) => DeleteProduct());

        ToolStripButton btnImportTool = new ToolStripButton(
            "Nhập CSV",
            SystemIcons.Information.ToBitmap(),
            (s, e) => ImportCsv());

        ToolStripButton btnExportTool = new ToolStripButton(
            "Xuất CSV",
            SystemIcons.Shield.ToBitmap(),
            (s, e) => ExportCsv());

        btnAddTool.DisplayStyle = ToolStripItemDisplayStyle.ImageAndText;
        btnDeleteTool.DisplayStyle = ToolStripItemDisplayStyle.ImageAndText;
        btnImportTool.DisplayStyle = ToolStripItemDisplayStyle.ImageAndText;
        btnExportTool.DisplayStyle = ToolStripItemDisplayStyle.ImageAndText;

        toolStrip.Items.Add(btnAddTool);
        toolStrip.Items.Add(btnDeleteTool);
        toolStrip.Items.Add(new ToolStripSeparator());
        toolStrip.Items.Add(btnImportTool);
        toolStrip.Items.Add(btnExportTool);

        statusCount.Text = "Tổng số lượng: 0";
        statusValue.Text = "Tổng giá trị kho: 0 VNĐ";
        statusTime.Text = "Thời gian:";

        statusStrip.Items.Add(statusCount);

        statusStrip.Items.Add(
            new ToolStripStatusLabel { Spring = true });

        statusStrip.Items.Add(statusValue);

        statusStrip.Items.Add(
            new ToolStripStatusLabel { Spring = true });

        statusStrip.Items.Add(statusTime);

        statusStrip.Dock = DockStyle.Fill;
    }

    void BuildInterface()
    {
        inputPanel.Dock = DockStyle.Fill;
        inputPanel.Padding = new Padding(12);

        AddField(inputPanel, "Mã sản phẩm",
            txtId, 15, 10, 180);

        AddField(inputPanel, "Tên sản phẩm",
            txtName, 220, 10, 230);

        AddField(inputPanel, "Loại sản phẩm",
            cboCategory, 475, 10, 200);

        AddField(inputPanel, "Đơn giá",
            txtPrice, 700, 10, 180);

        AddField(inputPanel, "Số lượng",
            numQuantity, 900, 10, 150);

        txtId.ReadOnly = true;

        cboCategory.DropDownStyle =
            ComboBoxStyle.DropDownList;

        cboCategory.Items.AddRange(new object[]
        {
        "Điện tử",
        "Gia dụng",
        "Phụ kiện",
        "Văn phòng phẩm",
        "Khác"
        });

        numQuantity.Maximum = 1000000;

        Label imageLabel = new Label
        {
            Text = "Ảnh sản phẩm",
            Left = 15,
            Top = 75,
            Width = 150
        };

        inputPanel.Controls.Add(imageLabel);

        picProductImage.SetBounds(15, 100, 140, 115);
        picProductImage.SizeMode = PictureBoxSizeMode.Zoom;
        picProductImage.BorderStyle = BorderStyle.FixedSingle;

        inputPanel.Controls.Add(picProductImage);

        Button btnChooseImage = new Button
        {
            Text = "Chọn ảnh",
            Left = 170,
            Top = 100,
            Width = 100,
            Height = 32
        };

        btnChooseImage.Click += ChooseImage;
        inputPanel.Controls.Add(btnChooseImage);

        txtImagePath.SetBounds(280, 103, 480, 27);
        txtImagePath.ReadOnly = true;

        inputPanel.Controls.Add(txtImagePath);

        FlowLayoutPanel buttons = new FlowLayoutPanel
        {
            Left = 780,
            Top = 95,
            Width = 390,
            Height = 90,
            WrapContents = true
        };

        inputPanel.Controls.Add(buttons);

        Button btnAdd = new Button
        {
            Text = "Thêm mới",
            Width = 90,
            Height = 35
        };

        Button btnUpdate = new Button
        {
            Text = "Cập nhật",
            Width = 90,
            Height = 35
        };

        Button btnDelete = new Button
        {
            Text = "Xóa",
            Width = 90,
            Height = 35
        };

        Button btnClear = new Button
        {
            Text = "Làm mới",
            Width = 90,
            Height = 35
        };

        btnAdd.Click += (s, e) => AddProduct();
        btnUpdate.Click += (s, e) => UpdateProduct();
        btnDelete.Click += (s, e) => DeleteProduct();
        btnClear.Click += (s, e) => ClearInput();

        buttons.Controls.Add(btnAdd);
        buttons.Controls.Add(btnUpdate);
        buttons.Controls.Add(btnDelete);
        buttons.Controls.Add(btnClear);
    }

    void AddField(Control parent, string label, Control control, int x, int y, int width)
    {
        parent.Controls.Add(new Label { Text = label, Left = x, Top = y, Width = width, Height = 20 });
        control.SetBounds(x, y + 23, width, 25);
        parent.Controls.Add(control);
    }

    void ConfigureGrid()
    {
        grid.AutoGenerateColumns = false;
        grid.ReadOnly = true;
        grid.AllowUserToAddRows = false;
        grid.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
        grid.MultiSelect = false;
        grid.RowHeadersVisible = false;
        grid.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
        grid.ColumnHeadersHeightSizeMode =
            DataGridViewColumnHeadersHeightSizeMode.AutoSize;
        grid.RowTemplate.Height = 30;
        grid.Dock = DockStyle.Fill;

        grid.Columns.Clear();

        grid.Columns.Add(new DataGridViewTextBoxColumn
        {
            HeaderText = "Mã SP",
            DataPropertyName = "ProductId",
            FillWeight = 65
        });

        grid.Columns.Add(new DataGridViewTextBoxColumn
        {
            HeaderText = "Tên sản phẩm",
            DataPropertyName = "ProductName",
            FillWeight = 150
        });

        grid.Columns.Add(new DataGridViewTextBoxColumn
        {
            HeaderText = "Loại sản phẩm",
            DataPropertyName = "Category",
            FillWeight = 100
        });

        grid.Columns.Add(new DataGridViewTextBoxColumn
        {
            HeaderText = "Đơn giá",
            DataPropertyName = "Price",
            FillWeight = 100,
            DefaultCellStyle = new DataGridViewCellStyle
            {
                Format = "N0"
            }
        });

        grid.Columns.Add(new DataGridViewTextBoxColumn
        {
            HeaderText = "Số lượng",
            DataPropertyName = "Quantity",
            FillWeight = 65
        });

        grid.Columns.Add(new DataGridViewTextBoxColumn
        {
            HeaderText = "Đường dẫn ảnh",
            DataPropertyName = "ImagePath",
            FillWeight = 150
        });
    }

    void ChooseImage(object? sender, EventArgs e)
    {
        using var dialog = new OpenFileDialog { Title = "Chọn ảnh sản phẩm", Filter = "Image files (*.jpg;*.png;*.bmp)|*.jpg;*.png;*.bmp" };
        if (dialog.ShowDialog() != DialogResult.OK) return;
        try
        {
            using var image = Image.FromFile(dialog.FileName);
            picProductImage.Image?.Dispose();
            picProductImage.Image = new Bitmap(image);
            txtImagePath.Text = dialog.FileName;
        }
        catch
        {
            MessageBox.Show("Không thể mở ảnh đã chọn.");
        }
    }

    bool ValidateInput()
    {
        errors.Clear();
        bool valid = true;
        if (string.IsNullOrWhiteSpace(txtName.Text)) { errors.SetError(txtName, "Nhập tên sản phẩm."); valid = false; }
        if (cboCategory.SelectedIndex < 0) { errors.SetError(cboCategory, "Chọn loại sản phẩm."); valid = false; }
        if (!decimal.TryParse(txtPrice.Text, NumberStyles.Number, CultureInfo.CurrentCulture, out decimal price) || price < 0)
        { errors.SetError(txtPrice, "Đơn giá không hợp lệ."); valid = false; }
        return valid;
    }

    Product ReadInput(string id) => new Product
    {
        ProductId = id, ProductName = txtName.Text.Trim(), Category = cboCategory.Text,
        Price = decimal.Parse(txtPrice.Text, CultureInfo.CurrentCulture), Quantity = (int)numQuantity.Value,
        ImagePath = txtImagePath.Text
    };

    void AddProduct()
    {
        if (!ValidateInput())
            return;

        string newId = "SP" + nextId.ToString("000");

        Product p = ReadInput(newId);

        products.Add(p);

        nextId++;

        source.Position = -1;
        grid.ClearSelection();

        ClearInput();
    }

    void UpdateProduct()
    {
        if (source.Current is not Product old || !ValidateInput()) return;
        Product updated = ReadInput(old.ProductId);
        int index = products.IndexOf(old);
        products[index] = updated;
        source.ResetBindings(false);
    }

    void DeleteProduct()
    {
        if (source.Current is not Product item) return;
        if (MessageBox.Show("Bạn chắc chắn muốn xóa sản phẩm này?", "Xác nhận", MessageBoxButtons.YesNo) == DialogResult.Yes)
            products.Remove(item);
        ClearInput();
    }

    void GridSelectionChanged(object? sender, EventArgs e)
    {
        if (isClearing)
            return;
        if (source.Current is not Product p) return;
        txtId.Text = p.ProductId;
        txtName.Text = p.ProductName;
        cboCategory.SelectedItem = p.Category;
        txtPrice.Text = p.Price.ToString(CultureInfo.CurrentCulture);
        numQuantity.Value = Math.Min(numQuantity.Maximum, p.Quantity);
        txtImagePath.Text = p.ImagePath;
        picProductImage.Image?.Dispose();
        picProductImage.Image = null;
        if (File.Exists(p.ImagePath))
        {
            try { using var image = Image.FromFile(p.ImagePath); picProductImage.Image = new Bitmap(image); } catch { }
        }
    }

    void ClearInput()
    {
        txtId.Text = "SP" + nextId.ToString("000");

        txtName.Clear();
        cboCategory.SelectedIndex = -1;
        txtPrice.Text = "0";
        numQuantity.Value = 0;

        txtImagePath.Clear();

        picProductImage.Image?.Dispose();
        picProductImage.Image = null;

        errors.Clear();

        grid.ClearSelection();
    }

    void UpdateStatus()
    {
        statusCount.Text =
            "Tổng số sản phẩm: " + products.Count +
            " | Tổng số lượng: " +
            products.Sum(p => p.Quantity);

        statusValue.Text =
            "Tổng giá trị kho: " +
            products.Sum(p => p.Price * p.Quantity).ToString("N0") +
            " VNĐ";
    }

    void ExportCsv()
    {
        using var dialog = new SaveFileDialog { Filter = "CSV files (*.csv)|*.csv", DefaultExt = "csv", FileName = "BaoCaoKho.csv" };
        if (dialog.ShowDialog() != DialogResult.OK) return;
        var lines = new List<string> { "ProductId,ProductName,Category,Price,Quantity,ImagePath" };
        foreach (var p in products)
            lines.Add(string.Join(",", new[] { p.ProductId, p.ProductName, p.Category, p.Price.ToString(CultureInfo.InvariantCulture), p.Quantity.ToString(), p.ImagePath }.Select(CsvEscape)));
        File.WriteAllLines(dialog.FileName, lines, new UTF8Encoding(true));
        MessageBox.Show("Đã xuất báo cáo CSV.");
    }

    string CsvEscape(string value) => "\"" + value.Replace("\"", "\"\"") + "\"";

    void ImportCsv()
    {
        using var dialog = new OpenFileDialog { Filter = "CSV files (*.csv)|*.csv", Title = "Chọn dữ liệu CSV" };
        if (dialog.ShowDialog() != DialogResult.OK) return;
        try
        {
            var lines = File.ReadAllLines(dialog.FileName, Encoding.UTF8);
            products.Clear();
            foreach (string line in lines.Skip(1))
            {
                if (string.IsNullOrWhiteSpace(line)) continue;
                var fields = ParseCsvLine(line);
                if (fields.Count < 6) continue;
                if (!decimal.TryParse(fields[3], NumberStyles.Number, CultureInfo.InvariantCulture, out decimal price)) continue;
                if (!int.TryParse(fields[4], out int quantity)) continue;
                products.Add(new Product { ProductId = fields[0], ProductName = fields[1], Category = fields[2], Price = price, Quantity = quantity, ImagePath = fields[5] });
            }
            nextId = products.Count + 1;
            source.ResetBindings(false);
            MessageBox.Show("Đã nhập dữ liệu CSV.");
        }
        catch (Exception ex) { MessageBox.Show("Lỗi đọc CSV: " + ex.Message); }
    }

    List<string> ParseCsvLine(string line)
    {
        var result = new List<string>();
        var value = new StringBuilder();
        bool quoted = false;
        for (int i = 0; i < line.Length; i++)
        {
            char c = line[i];
            if (c == '"')
            {
                if (quoted && i + 1 < line.Length && line[i + 1] == '"') { value.Append('"'); i++; }
                else quoted = !quoted;
            }
            else if (c == ',' && !quoted) { result.Add(value.ToString()); value.Clear(); }
            else value.Append(c);
        }
        result.Add(value.ToString());
        return result;
    }

    void ExportJson()
    {
        using var dialog = new SaveFileDialog { Filter = "JSON files (*.json)|*.json", DefaultExt = "json", FileName = "KhoHang.json" };
        if (dialog.ShowDialog() != DialogResult.OK) return;
        File.WriteAllText(dialog.FileName, JsonSerializer.Serialize(products.ToList(), new JsonSerializerOptions { WriteIndented = true }));
        MessageBox.Show("Đã lưu JSON.");
    }

    void ImportJson()
    {
        using var dialog = new OpenFileDialog { Filter = "JSON files (*.json)|*.json" };
        if (dialog.ShowDialog() != DialogResult.OK) return;
        try
        {
            var data = JsonSerializer.Deserialize<List<Product>>(File.ReadAllText(dialog.FileName)) ?? new List<Product>();
            products.Clear();
            foreach (var p in data) products.Add(p);
            source.ResetBindings(false);
            nextId = products.Count + 1;
        }
        catch (Exception ex) { MessageBox.Show("Lỗi đọc JSON: " + ex.Message); }
    }

    protected override void OnFormClosing(FormClosingEventArgs e)
    {
        if (MessageBox.Show("Bạn có chắc chắn muốn thoát?", "Xác nhận thoát", MessageBoxButtons.YesNo, MessageBoxIcon.Question) == DialogResult.No)
            e.Cancel = true;
        base.OnFormClosing(e);
    }
}
