using Microsoft.Data.SqlClient;
using System;
using System.Data;
using System.Windows.Forms;

namespace YugiohShop
{
    public partial class FormChangePassword : Form
    {
        public FormChangePassword()
        {
            InitializeComponent();
            this.StartPosition = FormStartPosition.CenterScreen;
        }

        private void FormChangePassword_Load(object sender, EventArgs e)
        {
            string pathMatNham = Path.Combine(Application.StartupPath, "icons", "visibility_off_darkgray.png");

            Control[] passBoxes = { txtOldPass, txtNewPass, txtConfirmPass };
            foreach (Guna.UI2.WinForms.Guna2TextBox txt in passBoxes)
            {
                txt.UseSystemPasswordChar = true;
                txt.PasswordChar = '\0';
                txt.IconRight = Image.FromFile(pathMatNham);
                txt.IconRightCursor = Cursors.Hand;
            }
        }

        private void TogglePassword(Guna.UI2.WinForms.Guna2TextBox txt)
        {
            string pathMatMo = Path.Combine(Application.StartupPath, "icons", "visibility_darkgray.png");
            string pathMatNham = Path.Combine(Application.StartupPath, "icons", "visibility_off_darkgray.png");

            if (txt.UseSystemPasswordChar == true)
            {
                txt.UseSystemPasswordChar = false;
                txt.PasswordChar = '\0';
                txt.IconRight = Image.FromFile(pathMatMo);
            }
            else
            {
                txt.UseSystemPasswordChar = true;
                txt.IconRight = Image.FromFile(pathMatNham);
            }
        }

        private void btnSave_Click(object sender, EventArgs e)
        {
            string oldPass = txtOldPass.Text.Trim();
            string newPass = txtNewPass.Text.Trim();
            string confirmPass = txtConfirmPass.Text.Trim();

            if (oldPass == "" || newPass == "" || confirmPass == "")
            {
                MessageBox.Show("Vui lòng nhập đầy đủ thông tin!", "Cảnh báo", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            if (newPass.Length < 8)
            {
                MessageBox.Show("Mật khẩu mới cần ít nhất 8 ký tự.");
                return;
            }

            if (newPass != confirmPass)
            {
                MessageBox.Show("Mật khẩu xác nhận không khớp!", "Lỗi", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }

            try
            {
                const string sqlCheck = "SELECT PasswordHash FROM Users WHERE UserId = @id AND IsActive = 1";
                DataTable dt = DbHelper.Query(sqlCheck, new SqlParameter("@id", CurrentUser.UserId));

                if (dt.Rows.Count > 0)
                {
                    string currentDbPass = dt.Rows[0]["PasswordHash"].ToString();

                    if (!PasswordHasher.Verify(oldPass, currentDbPass))
                    {
                        MessageBox.Show("Mật khẩu cũ không chính xác!", "Lỗi", MessageBoxButtons.OK, MessageBoxIcon.Error);
                        return;
                    }

                    const string sqlUpdate = "UPDATE Users SET PasswordHash = @hash WHERE UserId = @id AND PasswordHash = @old AND IsActive = 1";
                    if (DbHelper.Execute(sqlUpdate, new SqlParameter("@hash", PasswordHasher.Hash(newPass)),
                        new SqlParameter("@id", CurrentUser.UserId), new SqlParameter("@old", currentDbPass)) == 1)
                    {
                        MessageBox.Show("Đổi mật khẩu thành công!", "Thông báo", MessageBoxButtons.OK, MessageBoxIcon.Information);
                        this.Close();
                        return;
                    }
                }
                MessageBox.Show("Tài khoản vừa thay đổi hoặc không còn hoạt động.");
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine(ex.GetType().Name);
                MessageBox.Show("Không thể đổi mật khẩu. Kiểm tra kết nối và cấu hình cơ sở dữ liệu.", "Lỗi", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void txtOldPass_IconRightClick(object sender, EventArgs e)
        {
            TogglePassword(txtOldPass);
        }

        private void txtNewPass_IconRightClick(object sender, EventArgs e)
        {
            TogglePassword(txtNewPass);
        }

        private void txtConfirmPass_IconRightClick(object sender, EventArgs e)
        {
            TogglePassword(txtConfirmPass);
        }

        private void btnClose_Click(object sender, EventArgs e)
        {
            this.Close();
        }
    }
}