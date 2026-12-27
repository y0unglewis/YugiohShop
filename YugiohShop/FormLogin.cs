using Microsoft.Data.SqlClient;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;
using System.Runtime.InteropServices;

namespace YugiohShop
{
    public partial class FormLogin : Form
    {
        [DllImport("user32.dll", CharSet = CharSet.Auto)]
        private static extern Int32 SendMessage(IntPtr hWnd, int msg, int wParam, [MarshalAs(UnmanagedType.LPWStr)] string lParam);

        private const int EM_SETCUEBANNER = 0x1501;

        public FormLogin()
        {
            InitializeComponent();
        }

        private void txtUsername_Enter(object sender, EventArgs e)
        {
            if (txtUsername.Text == "Tên đăng nhập")
            {
                txtUsername.Text = "";
                txtUsername.ForeColor = Color.Black;
            }
        }

        private void txtUsername_Leave(object sender, EventArgs e)
        {
            if (string.IsNullOrWhiteSpace(txtUsername.Text))
            {
                txtUsername.Text = "Tên đăng nhập";
                txtUsername.ForeColor = Color.Gray;
            }
        }

        private void txtPassword_Enter(object sender, EventArgs e)
        {
            if (txtPassword.Text == "Mật khẩu")
            {
                txtPassword.Text = "";
                txtPassword.ForeColor = Color.Black;
                // Bật che mật khẩu bằng dấu chấm tròn
                txtPassword.PasswordChar = '●';
                txtPassword.UseSystemPasswordChar = false;
            }
        }

        private void txtPassword_Leave(object sender, EventArgs e)
        {
            if (string.IsNullOrWhiteSpace(txtPassword.Text))
            {
                // Tắt che mật khẩu để hiện chữ mờ
                txtPassword.PasswordChar = '\0';
                txtPassword.Text = "Mật khẩu";
                txtPassword.ForeColor = Color.Gray;
            }
        }

        private void btnLogin_Click(object sender, EventArgs e)
        {
            try
            {
                string username = txtUsername.Text.Trim();
                string password = txtPassword.Text.Trim();

                if (username == "" || username == "Tên đăng nhập" || password == "" || password == "Mật khẩu")
                {
                    MessageBox.Show("Vui lòng nhập đầy đủ tên đăng nhập và mật khẩu!");
                    return;
                }

                const string sql = @"SELECT UserId, Username, Role, IsActive, PasswordHash
                                     FROM Users WHERE Username = @username";
                DataTable dt = DbHelper.Query(sql, new SqlParameter("@username", username));

                if (dt.Rows.Count != 1 ||
                    !PasswordHasher.Verify(password, dt.Rows[0]["PasswordHash"]?.ToString() ?? ""))
                {
                    MessageBox.Show("Sai tên đăng nhập hoặc mật khẩu!");
                    return;
                }

                bool isActive = Convert.ToBoolean(dt.Rows[0]["IsActive"]);

                if (isActive == false)
                {
                    MessageBox.Show("Tài khoản này đã bị khóa!");
                    return;
                }

                string stored = dt.Rows[0]["PasswordHash"]?.ToString() ?? "";
                int userId = Convert.ToInt32(dt.Rows[0]["UserId"]);
                if (PasswordHasher.IsLegacy(stored))
                {
                    int upgraded = DbHelper.Execute(
                        "UPDATE Users SET PasswordHash = @hash WHERE UserId = @id AND PasswordHash = @old AND IsActive = 1",
                        new SqlParameter("@hash", PasswordHasher.Hash(password)),
                        new SqlParameter("@id", userId), new SqlParameter("@old", stored));
                    if (upgraded != 1)
                    {
                        MessageBox.Show("Tài khoản vừa thay đổi. Vui lòng đăng nhập lại.");
                        return;
                    }
                }

                CurrentUser.UserId = userId;
                CurrentUser.Username = dt.Rows[0]["Username"].ToString();
                CurrentUser.Role = dt.Rows[0]["Role"].ToString();

                MessageBox.Show("Đăng nhập thành công!");

                using var main = new FormMain();
                Hide();
                try { main.ShowDialog(); }
                finally
                {
                    CurrentUser.Clear();
                    txtPassword.Text = "";
                    Show();
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine(ex.GetType().Name);
                MessageBox.Show("Không thể đăng nhập. Kiểm tra cấu hình ứng dụng và kết nối cơ sở dữ liệu.");
            }
        }

        private void FormLogin_Load(object sender, EventArgs e)
        {
            txtPassword.UseSystemPasswordChar = false;
            txtPassword.PasswordChar = '\0';           
            txtPassword.Text = "Mật khẩu";
            txtPassword.ForeColor = Color.Gray;

            string pathMatNham = Path.Combine(Application.StartupPath, "icons", "visibility_off_darkgray.png");
            txtPassword.IconRight = Image.FromFile(pathMatNham);
            txtPassword.IconRightCursor = Cursors.Hand;

            PanelLogin.Location = new Point(
                (this.ClientSize.Width - PanelLogin.Width) / 2,
                (this.ClientSize.Height - PanelLogin.Height) / 2

            );
            PanelLoginDepth.Location = new Point(
                (this.ClientSize.Width - PanelLogin.Width) / 2,
                (this.ClientSize.Height - PanelLogin.Height) / 2

            );
        }

        private void guna2HtmlLabel4_Click(object sender, EventArgs e)
        {

        }

        private void txtPassword_IconRightClick(object sender, EventArgs e)
        {
            if (txtPassword.Text == "Mật khẩu") return;

            string pathMatMo = Path.Combine(Application.StartupPath, "icons", "visibility_darkgray.png");
            string pathMatNham = Path.Combine(Application.StartupPath, "icons", "visibility_off_darkgray.png");

            if (txtPassword.PasswordChar == '●')
            {
                txtPassword.PasswordChar = '\0';
                txtPassword.IconRight = Image.FromFile(pathMatMo);
            }
            else
            {
                txtPassword.PasswordChar = '●';
                txtPassword.IconRight = Image.FromFile(pathMatNham);
            }
        }

        private void btnExit_Click(object sender, EventArgs e)
        {
            DialogResult result = MessageBox.Show("Bạn có chắc chắn muốn thoát hoàn toàn phần mềm?", "Xác nhận thoát", MessageBoxButtons.YesNo, MessageBoxIcon.Warning);

            if (result == DialogResult.Yes)
            {
                Application.Exit();
            }
        }
    }
}
