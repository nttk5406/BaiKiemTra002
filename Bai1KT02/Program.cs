using System.ComponentModel;
using System.Drawing;
using System.Globalization;

internal static class Program
{
    [STAThread]
    static void Main()
    {
        ApplicationConfiguration.Initialize();
        Application.Run(new frmDeviceManager());
    }
}

public class Device
{
    public string DeviceId { get; set; } = "";
    public string DeviceName { get; set; } = "";
    public string Category { get; set; } = "";
    public decimal Price { get; set; }
    public int Quantity { get; set; }
}

public class frmDeviceManager : Form
{
    BindingList<Device> devices = new BindingList<Device>();
    BindingSource source = new BindingSource();
    ErrorProvider errors = new ErrorProvider();
    TextBox txtDeviceId = new TextBox();
    TextBox txtDeviceName = new TextBox();
    ComboBox cboCategory = new ComboBox();
    TextBox txtPrice = new TextBox();
    NumericUpDown numQuantity = new NumericUpDown();
    DataGridView dgvDevices = new DataGridView();
    Button btnAdd = new Button();
    Button btnUpdate = new Button();
    Button btnDelete = new Button();
    Button btnClear = new Button();
    int nextId = 1;

    public frmDeviceManager()
    {
        Text = "Quản lý danh mục thiết bị điện tử";
        StartPosition = FormStartPosition.CenterScreen;
        Size = new Size(1050, 650);
        MinimumSize = new Size(850, 550);
        errors.ContainerControl = this;
        BuildInterface();
        ConfigureGrid();
        source.DataSource = devices;
        dgvDevices.DataSource = source;
        dgvDevices.SelectionChanged += GridSelectionChanged;
        devices.ListChanged += (s, e) => UpdateTitle();
        ClearInput();
    }

    void BuildInterface()
    {
        var input = new GroupBox { Text = "Thông tin thiết bị", Dock = DockStyle.Top, Height = 180, Padding = new Padding(12) };
        Controls.Add(input);

        AddField(input, "Mã thiết bị", txtDeviceId, 20, 28, 210);
        AddField(input, "Tên thiết bị", txtDeviceName, 270, 28, 250);
        AddField(input, "Loại thiết bị", cboCategory, 560, 28, 220);
        AddField(input, "Đơn giá", txtPrice, 20, 95, 210);
        AddField(input, "Số lượng tồn", numQuantity, 270, 95, 250);

        cboCategory.DropDownStyle = ComboBoxStyle.DropDownList;
        cboCategory.Items.AddRange(new object[] { "Laptop", "Điện thoại", "Máy tính bảng", "Linh kiện", "Thiết bị khác" });
        numQuantity.Minimum = 0;
        numQuantity.Maximum = 1000000;

        var buttons = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 55, Padding = new Padding(12, 8, 0, 0) };
        Controls.Add(buttons);
        SetupButton(btnAdd, "Thêm mới", buttons);
        SetupButton(btnUpdate, "Cập nhật", buttons);
        SetupButton(btnDelete, "Xóa", buttons);
        SetupButton(btnClear, "Làm mới / Hủy", buttons);
        btnAdd.Click += AddDevice;
        btnUpdate.Click += UpdateDevice;
        btnDelete.Click += DeleteDevice;
        btnClear.Click += (s, e) => ClearInput();

        dgvDevices.Dock = DockStyle.Fill;
        Controls.Add(dgvDevices);
        Controls.Add(buttons);
        Controls.Add(input);
        txtDeviceId.ReadOnly = true;
    }

    void AddField(Control parent, string label, Control control, int x, int y, int width)
    {
        var title = new Label { Text = label, Left = x, Top = y, Width = width, Height = 22 };
        control.Left = x;
        control.Top = y + 25;
        control.Width = width;
        parent.Controls.Add(title);
        parent.Controls.Add(control);
    }

    void SetupButton(Button button, string text, Control parent)
    {
        button.Text = text;
        button.Width = 125;
        button.Height = 34;
        parent.Controls.Add(button);
    }

    void ConfigureGrid()
    {
        dgvDevices.AutoGenerateColumns = false;
        dgvDevices.AllowUserToAddRows = false;
        dgvDevices.ReadOnly = true;
        dgvDevices.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
        dgvDevices.MultiSelect = false;
        dgvDevices.RowHeadersVisible = false;
        dgvDevices.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
        dgvDevices.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = "DeviceId", HeaderText = "Mã thiết bị", FillWeight = 15 });
        dgvDevices.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = "DeviceName", HeaderText = "Tên thiết bị", FillWeight = 27 });
        dgvDevices.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = "Category", HeaderText = "Loại thiết bị", FillWeight = 20 });
        dgvDevices.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = "Price", HeaderText = "Đơn giá", FillWeight = 20, DefaultCellStyle = new DataGridViewCellStyle { Format = "N0" } });
        dgvDevices.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = "Quantity", HeaderText = "Số lượng", FillWeight = 15 });
    }

    bool ValidateInput()
    {
        errors.Clear();
        bool valid = true;
        if (string.IsNullOrWhiteSpace(txtDeviceName.Text))
        {
            errors.SetError(txtDeviceName, "Tên thiết bị không được để trống.");
            valid = false;
        }
        if (cboCategory.SelectedIndex < 0)
        {
            errors.SetError(cboCategory, "Vui lòng chọn loại thiết bị.");
            valid = false;
        }
        if (!decimal.TryParse(txtPrice.Text.Trim(), NumberStyles.Number, CultureInfo.CurrentCulture, out decimal price) || price < 0)
        {
            errors.SetError(txtPrice, "Đơn giá phải là số hợp lệ và không nhỏ hơn 0.");
            valid = false;
        }
        return valid;
    }

    void AddDevice(object? sender, EventArgs e)
    {
        if (!ValidateInput()) return;
        var device = new Device
        {
            DeviceId = "TB" + nextId.ToString("000"),
            DeviceName = txtDeviceName.Text.Trim(),
            Category = cboCategory.Text,
            Price = decimal.Parse(txtPrice.Text.Trim(), CultureInfo.CurrentCulture),
            Quantity = (int)numQuantity.Value
        };
        nextId++;
        devices.Add(device);
        source.Position = devices.Count - 1;
        ClearInput();
    }

    void UpdateDevice(object? sender, EventArgs e)
    {
        if (!ValidateInput()) return;
        if (source.Current is not Device device)
        {
            MessageBox.Show("Hãy chọn thiết bị cần cập nhật.");
            return;
        }
        device.DeviceName = txtDeviceName.Text.Trim();
        device.Category = cboCategory.Text;
        device.Price = decimal.Parse(txtPrice.Text.Trim(), CultureInfo.CurrentCulture);
        device.Quantity = (int)numQuantity.Value;
        int position = source.Position;
        source.ResetItem(position);
    }

    void DeleteDevice(object? sender, EventArgs e)
    {
        if (source.Current is not Device device) return;
        if (MessageBox.Show("Bạn có chắc chắn muốn xóa thiết bị này?", "Xác nhận", MessageBoxButtons.YesNo, MessageBoxIcon.Question) == DialogResult.Yes)
        {
            devices.Remove(device);
            ClearInput();
        }
    }

    void GridSelectionChanged(object? sender, EventArgs e)
    {
        if (source.Current is not Device device) return;
        txtDeviceId.Text = device.DeviceId;
        txtDeviceName.Text = device.DeviceName;
        cboCategory.SelectedItem = device.Category;
        txtPrice.Text = device.Price.ToString(CultureInfo.CurrentCulture);
        numQuantity.Value = Math.Min(numQuantity.Maximum, Math.Max(numQuantity.Minimum, device.Quantity));
        errors.Clear();
    }

    void ClearInput()
    {
        errors.Clear();
        txtDeviceId.Text = "TB" + nextId.ToString("000");
        txtDeviceName.Clear();
        cboCategory.SelectedIndex = -1;
        txtPrice.Text = "0";
        numQuantity.Value = 0;
        dgvDevices.ClearSelection();
        txtDeviceName.Focus();
    }

    void UpdateTitle()
    {
        Text = "Quản lý danh mục thiết bị điện tử - " + devices.Count + " thiết bị";
    }
}
