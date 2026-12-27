using Microsoft.Data.SqlClient;
using System;
using System.Data;
using System.Drawing;
using System.Windows.Forms;

namespace YugiohShop
{
    public partial class FormCustomers : Form
    {
        private int? selectedCustomerId = null;
        private bool _isLoading = false;
        private bool _suppressSearch = false;
        public bool IsSelectMode { get; set; } = false;

        public int SelectedCustomerId { get; private set; }
        public string SelectedCustomerName { get; private set; }
        public string SelectedCustomerPhone { get; private set; }
        public int SelectedCustomerPoints { get; private set; }

        public FormCustomers()
        {
            InitializeComponent();
            InitDgvCustomers();
        }

        private void FormCustomers_Load(object sender, EventArgs e)
        {
            _suppressSearch = true;

            txtSearchCustomer.Text = "";
            txtSearchCustomer.ForeColor = Color.Black;
            txtPhone.Text = "";
            txtPhone.ForeColor = Color.Black;
            txtName.Text = "";
            txtName.ForeColor = Color.Black;

            LoadCustomers("");
            ClearCustomerInputs();

            _suppressSearch = false;

            CenterRightPanelControls(); 
            PanelRight.Resize += (s, ev) => CenterRightPanelControls();
        }

        private void CenterRightPanelControls()
        {
            Control[] controlsToCenter = { lblTitleTTKH, txtPhone, txtName, btnAddCustomer, btnEditCustomer, btnDelete };

            foreach (var ctrl in controlsToCenter)
            {
                ctrl.Left = (PanelRight.Width - ctrl.Width) / 2;
            }

            int totalPointsWidth = lblTitlePoints.Width + 10 + lblPoints.Width; // 10 là khoảng cách giữa 2 chữ
            lblTitlePoints.Left = (PanelRight.Width - totalPointsWidth) / 2;
            lblPoints.Left = lblTitlePoints.Right + 10;
        }

        private void LoadCustomers(string keyword = "")
        {
            try
            {
                _isLoading = true;

                keyword = keyword.Trim();

                string sql = @"
            SELECT CustomerId, Phone, Name, Points, CreatedAt
            FROM Customers
            WHERE 1 = 1";

                if (!string.IsNullOrWhiteSpace(keyword))
                {
                    sql += " AND (Phone LIKE @keyword OR Name LIKE @keyword)";
                }

                sql += " ORDER BY CustomerId DESC";

                DataTable dt = string.IsNullOrWhiteSpace(keyword) ? DbHelper.Query(sql)
                    : DbHelper.Query(sql, new SqlParameter("@keyword", $"%{keyword}%"));
                dgvCustomers.DataSource = dt;
                ClearCustomerInputs();
            }
            catch (Exception ex)
            {
                MessageBox.Show("Lỗi load khách hàng: " + ex.Message);
            }
            finally
            {
                _isLoading = false;
            }
        }

        private void InitDgvCustomers()
        {
            dgvCustomers.ColumnHeadersDefaultCellStyle.Font = new Font("Be Vietnam Pro", 10F, FontStyle.Bold);

            dgvCustomers.DefaultCellStyle.Font = new Font("Be Vietnam Pro", 10F, FontStyle.Regular);

            dgvCustomers.ColumnHeadersHeight = 45;
            dgvCustomers.RowTemplate.Height = 40;
        }

        private void ClearCustomerInputs()
        {
            selectedCustomerId = null;
            _suppressSearch = true;
            txtPhone.Text = "";
            txtName.Text = "";
            lblPoints.Text = "0";
            dgvCustomers.ClearSelection();
            _suppressSearch = false;
        }

        private void dgvCustomers_CellClick(object sender, DataGridViewCellEventArgs e)
        {
            if (_isLoading || e.RowIndex < 0) return;

            DataGridViewRow row = dgvCustomers.Rows[e.RowIndex];

            if (row.Cells["CustomerId"].Value == null || row.Cells["CustomerId"].Value == DBNull.Value) return;

            selectedCustomerId = Convert.ToInt32(row.Cells["CustomerId"].Value);
            txtPhone.Text = row.Cells["Phone"].Value?.ToString() ?? "";
            txtName.Text = row.Cells["Name"].Value?.ToString() ?? "";
            lblPoints.Text = row.Cells["Points"].Value?.ToString() ?? "0";
        }

        private void dgvCustomers_CellDoubleClick(object sender, DataGridViewCellEventArgs e)
        {
            if (e.RowIndex < 0) return;

            if (IsSelectMode)
            {
                dgvCustomers_CellClick(sender, e);
                SelectCurrentCustomer();
                return;
            }

            dgvCustomers_CellClick(sender, e);
        }

        private void txtSearchCustomer_TextChanged(object sender, EventArgs e)
        {
            if (_suppressSearch || _isLoading) return;
            LoadCustomers(txtSearchCustomer.Text.Trim());
        }

        private void btnEditCustomer_Click(object sender, EventArgs e)
        {
            try
            {
                if (selectedCustomerId == null)
                {
                    MessageBox.Show("Vui lòng click chọn khách hàng cần sửa!");
                    return;
                }

                string phone = txtPhone.Text.Trim();
                string name = txtName.Text.Trim();

                if (phone.Length == 0 || phone.Length > 20 || !phone.All(c => c >= '0' && c <= '9') || name.Length == 0)
                {
                    MessageBox.Show("Vui lòng nhập đầy đủ thông tin!");
                    return;
                }

                int count = Convert.ToInt32(DbHelper.Query(
                    "SELECT COUNT(*) FROM Customers WHERE Phone=@phone AND CustomerId<>@id",
                    new SqlParameter("@phone", phone), new SqlParameter("@id", selectedCustomerId.Value)
                ).Rows[0][0]);

                if (count > 0)
                {
                    MessageBox.Show("SĐT đã thuộc khách hàng khác!");
                    return;
                }

                if (DbHelper.Execute(
                    "UPDATE Customers SET Phone=@phone, Name=@name WHERE CustomerId=@id",
                    new SqlParameter("@phone", phone), new SqlParameter("@name", name),
                    new SqlParameter("@id", selectedCustomerId.Value)
                ) > 0)
                {
                    MessageBox.Show("Sửa thành công!");
                    _suppressSearch = true;
                    txtSearchCustomer.Text = "";
                    _suppressSearch = false;
                    LoadCustomers("");
                    ClearCustomerInputs();
                }
            }
            catch (Exception ex) { MessageBox.Show("Lỗi: " + ex.Message); }
        }

        private void btnAddCustomer_Click(object sender, EventArgs e)
        {
            try
            {
                string phone = txtPhone.Text.Trim();
                string name = txtName.Text.Trim();

                if (phone.Length == 0 || phone.Length > 20 || !phone.All(c => c >= '0' && c <= '9') || name.Length == 0)
                {
                    MessageBox.Show("Vui lòng nhập đầy đủ thông tin!");
                    return;
                }

                int count = Convert.ToInt32(DbHelper.Query(
                    "SELECT COUNT(*) FROM Customers WHERE Phone=@phone", new SqlParameter("@phone", phone)
                ).Rows[0][0]);

                if (count > 0) { MessageBox.Show("SĐT đã tồn tại!"); return; }

                if (DbHelper.Execute(
                    "INSERT INTO Customers(Phone,Name,Points,CreatedAt) VALUES(@phone,@name,0,GETDATE())",
                    new SqlParameter("@phone", phone), new SqlParameter("@name", name)
                ) > 0)
                {
                    MessageBox.Show("Thêm thành công!");
                    _suppressSearch = true;
                    txtSearchCustomer.Text = "";
                    _suppressSearch = false;
                    LoadCustomers("");
                    ClearCustomerInputs();
                }
            }
            catch (Exception ex) { MessageBox.Show("Lỗi: " + ex.Message); }
        }

        private void SelectCurrentCustomer()
        {
            if (selectedCustomerId == null)
            {
                MessageBox.Show("Vui lòng chọn khách hàng!");
                return;
            }

            try
            {
                var dt = DbHelper.Query("SELECT CustomerId, Phone, Name, Points FROM Customers WHERE CustomerId=@id",
                    new SqlParameter("@id", selectedCustomerId.Value));
                if (dt.Rows.Count != 1)
                {
                    MessageBox.Show("Khách hàng không còn tồn tại. Vui lòng tải lại.");
                    return;
                }
                var row = dt.Rows[0];
                SelectedCustomerId = selectedCustomerId.Value;
                SelectedCustomerPhone = row["Phone"].ToString() ?? "";
                SelectedCustomerName = row["Name"].ToString() ?? "";
                SelectedCustomerPoints = Convert.ToInt32(row["Points"]);

                this.DialogResult = DialogResult.OK;
                this.Close();
            }
            catch (Exception)
            {
                MessageBox.Show("Không thể lấy khách hàng. Hãy kiểm tra kết nối.");
            }
        }

        private void btnDelete_Click(object sender, EventArgs e)
        {
            try
            {
                if (selectedCustomerId == null)
                {
                    MessageBox.Show("Vui lòng click chọn khách hàng cần xóa!", "Thông báo", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }

                int checkHistory = Convert.ToInt32(DbHelper.Query($@"
                    SELECT COUNT(*) FROM SalesInvoices WHERE CustomerId = {selectedCustomerId.Value}
                ").Rows[0][0]);

                if (checkHistory > 0)
                {
                    MessageBox.Show("Khách hàng này đã có lịch sử mua hàng! Không thể xóa để đảm bảo toàn vẹn dữ liệu doanh thu.", "Từ chối xóa", MessageBoxButtons.OK, MessageBoxIcon.Error);
                    return;
                }

                if (MessageBox.Show($"Bạn có chắc chắn muốn xóa khách hàng '{txtName.Text}' vĩnh viễn không?", "Xác nhận xóa", MessageBoxButtons.YesNo, MessageBoxIcon.Question) == DialogResult.Yes)
                {
                    DbHelper.Execute($"DELETE FROM Customers WHERE CustomerId = {selectedCustomerId.Value}");

                    MessageBox.Show("Xóa khách hàng thành công!", "Thông báo", MessageBoxButtons.OK, MessageBoxIcon.Information);

                    _suppressSearch = true;
                    txtSearchCustomer.Text = "";
                    _suppressSearch = false;
                    LoadCustomers("");
                    ClearCustomerInputs();
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Lỗi khi xóa: " + ex.Message);
            }
        }

        private void BlockInvalidInput_KeyPress(object sender, KeyPressEventArgs e)
        {
            if (!char.IsControl(e.KeyChar) && !char.IsDigit(e.KeyChar))
            {
                e.Handled = true;
            }
        }
    }
}