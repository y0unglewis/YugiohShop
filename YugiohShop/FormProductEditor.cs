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
using System.Globalization;
using ZXing;
using ZXing.Common;
using System.Drawing.Imaging;

namespace YugiohShop
{
    public partial class FormProductEditor : Form
    {
        private int? editingProductId = null;
        private readonly Dictionary<int, int> originalStocks = new();

        public FormProductEditor()
        {
            InitializeComponent();
        }

        public FormProductEditor(int productId)
        {
            InitializeComponent();
            editingProductId = productId;
        }

        private void FormProductEditor_Load(object sender, EventArgs e)
        {
            cbCategory.Items.Clear();
            cbCategory.Items.Add("SingleCard");
            cbCategory.Items.Add("Pack");
            cbCategory.Items.Add("FullBox");
            cbCategory.SelectedIndex = 0;

            cbAttribute.Items.AddRange(new[] { "DARK", "LIGHT", "FIRE", "WATER", "EARTH", "WIND", "DIVINE" });
            cbAttribute.SelectedIndex = -1;

            cbCardType.Items.AddRange(new[] { "Monster", "Spell", "Trap" });
            cbCardType.SelectedIndex = -1;

            cbRarity.Items.AddRange(new[] {
                "Common", "Rare", "Super Rare", "Ultra Rare",
                "Secret Rare", "Prismatic Secret Rare"
            });
            cbRarity.SelectedIndex = -1;

            SetupVariantGrid();

            chkIsActive.Checked = true;

            dgvVariants.BringToFront();

            if (editingProductId != null)
            {
                this.Text = "Sửa sản phẩm";
                LoadProductForEdit();
            }
            else
            {
                this.Text = "Thêm sản phẩm";
            }
        }

        private void btnBrowseImage_Click(object sender, EventArgs e)
        {
            OpenFileDialog ofd = new OpenFileDialog();
            ofd.Filter = "Image Files|*.jpg;*.jpeg;*.png;*.webp";

            if (ofd.ShowDialog() == DialogResult.OK)
            {
                txtImagePath.Text = ofd.FileName;

                var oldImage = picProduct.Image;
                picProduct.Image = null;
                oldImage?.Dispose();

                using var source = Image.FromFile(ofd.FileName);
                picProduct.Image = new Bitmap(source);
                picProduct.SizeMode = PictureBoxSizeMode.Zoom;
            }
        }

        private void btnSave_Click(object sender, EventArgs e)
        {
            try
            {
                if (!dgvVariants.EndEdit()) return;

                string code = txtCode.Text.Trim();
                string cardCode = txtCardCode.Text.Trim();
                string name = txtName.Text.Trim();
                string category = cbCategory.Text;
                bool isSingle = category == "SingleCard";
                string attribute = isSingle ? cbAttribute.Text : "";
                string cardType = isSingle ? cbCardType.Text : "";
                string imagePath = txtImagePath.Text.Trim();
                string note = txtNote.Text.Trim();

                if (code.Length == 0 || name.Length == 0 || !new[] { "SingleCard", "Pack", "FullBox" }.Contains(category))
                {
                    MessageBox.Show("Vui lòng nhập mã, tên và loại sản phẩm hợp lệ!");
                    return;
                }

                var variants = new List<(int? Id, string Rarity, decimal Sell, decimal Cost, int Stock)>();
                var rarities = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                foreach (DataGridViewRow row in dgvVariants.Rows)
                {
                    if (row.IsNewRow) continue;
                    string rarity = row.Cells["Rarity"].Value?.ToString() ?? "";
                    if (string.IsNullOrWhiteSpace(rarity) || !rarities.Add(rarity) ||
                        (isSingle && rarity == "Default") || (!isSingle && rarity != "Default") ||
                        !decimal.TryParse(row.Cells["SellPrice"].Value?.ToString(), out decimal sell) ||
                        !decimal.TryParse(row.Cells["CostPrice"].Value?.ToString(), out decimal cost) ||
                        !int.TryParse(row.Cells["Stock"].Value?.ToString(), out int stock) ||
                        sell < 0 || cost < 0 || stock < 0 || sell != decimal.Truncate(sell) || cost != decimal.Truncate(cost))
                    {
                        MessageBox.Show("Variant, độ hiếm, giá VNĐ hoặc tồn kho không hợp lệ.");
                        return;
                    }
                    int? id = int.TryParse(row.Cells["VariantId"].Value?.ToString(), out int parsedId) ? parsedId : null;
                    variants.Add((id, rarity, sell, cost, stock));
                }
                if (variants.Count == 0)
                {
                    MessageBox.Show("Vui lòng thêm ít nhất 1 variant!");
                    return;
                }

                using var connection = new SqlConnection(AppConfiguration.ConnectionString);
                connection.Open();
                using var transaction = connection.BeginTransaction();
                bool isNew = !editingProductId.HasValue;
                using var product = new SqlCommand(isNew ? @"
                    INSERT INTO Products (Code, CardCode, Name, Category, Attribute, CardType, IsActive, CreatedAt, ImagePath, Note)
                    OUTPUT INSERTED.ProductId
                    VALUES (@code, @cardCode, @name, @category, @attribute, @cardType, @active, GETDATE(), @imagePath, @note)"
                    : @"UPDATE Products SET Code=@code, CardCode=@cardCode, Name=@name, Category=@category,
                    Attribute=@attribute, CardType=@cardType, IsActive=@active, ImagePath=@imagePath, Note=@note
                    WHERE ProductId=@productId", connection, transaction);
                product.Parameters.AddWithValue("@code", code);
                product.Parameters.AddWithValue("@cardCode", cardCode);
                product.Parameters.AddWithValue("@name", name);
                product.Parameters.AddWithValue("@category", category);
                product.Parameters.AddWithValue("@attribute", attribute);
                product.Parameters.AddWithValue("@cardType", cardType);
                product.Parameters.AddWithValue("@active", chkIsActive.Checked);
                product.Parameters.AddWithValue("@imagePath", imagePath);
                product.Parameters.AddWithValue("@note", note);
                int productId;
                if (isNew) productId = Convert.ToInt32(product.ExecuteScalar());
                else
                {
                    productId = editingProductId!.Value;
                    product.Parameters.AddWithValue("@productId", productId);
                    if (product.ExecuteNonQuery() != 1)
                        throw new InvalidOperationException("Sản phẩm không còn tồn tại.");
                }

                // Reuse stored variant IDs and refuse to overwrite inventory changed since form opened.
                var kept = variants.Where(v => v.Id.HasValue).Select(v => v.Id!.Value).ToHashSet();
                foreach (var original in originalStocks.Where(pair => !kept.Contains(pair.Key)))
                {
                    using var delete = new SqlCommand(
                        "DELETE FROM ProductVariants WHERE VariantId=@id AND ProductId=@productId AND Stock=0 AND Stock=@originalStock",
                        connection, transaction);
                    delete.Parameters.AddWithValue("@id", original.Key);
                    delete.Parameters.AddWithValue("@productId", productId);
                    delete.Parameters.AddWithValue("@originalStock", original.Value);
                    if (delete.ExecuteNonQuery() != 1)
                        throw new InvalidOperationException("Chỉ được xóa variant đã hết hàng và chưa bị thay đổi. Vui lòng tải lại.");
                }

                foreach (var v in variants)
                {
                    using var cmd = new SqlCommand(v.Id.HasValue
                        ? @"UPDATE ProductVariants SET Rarity=@rarity, SellPrice=@sell, CostPrice=@cost, Stock=@stock
                            WHERE VariantId=@id AND ProductId=@productId AND Stock=@originalStock"
                        : @"INSERT INTO ProductVariants (ProductId, Rarity, SellPrice, CostPrice, Stock)
                            VALUES (@productId, @rarity, @sell, @cost, @stock)", connection, transaction);
                    cmd.Parameters.AddWithValue("@productId", productId);
                    cmd.Parameters.AddWithValue("@rarity", v.Rarity);
                    cmd.Parameters.AddWithValue("@sell", v.Sell);
                    cmd.Parameters.AddWithValue("@cost", v.Cost);
                    cmd.Parameters.AddWithValue("@stock", v.Stock);
                    if (v.Id.HasValue)
                    {
                        cmd.Parameters.AddWithValue("@id", v.Id.Value);
                        cmd.Parameters.AddWithValue("@originalStock", originalStocks[v.Id.Value]);
                    }
                    if (cmd.ExecuteNonQuery() != 1)
                        throw new InvalidOperationException("Tồn kho hoặc variant đã thay đổi. Hãy đóng và mở lại sản phẩm.");
                }
                transaction.Commit();

                MessageBox.Show(editingProductId == null ? "Thêm thành công!" : "Sửa thành công!");
                this.DialogResult = DialogResult.OK;
                this.Close();
            }
            catch (Exception ex)
            {
                MessageBox.Show("Lỗi: " + ex.Message);
            }
        }

        private void btnCancel_Click(object sender, EventArgs e)
        {
            this.Close();
        }

        private void LoadProductForEdit()
        {
            try
            {
                string sql = $@"
            SELECT *
            FROM Products
            WHERE ProductId = {editingProductId}";

                DataTable dt = DbHelper.Query(sql);

                if (dt.Rows.Count == 0)
                {
                    MessageBox.Show("Không tìm thấy sản phẩm!");
                    this.Close();
                    return;
                }

                DataRow row = dt.Rows[0];

                txtCode.Text = row["Code"].ToString();
                txtCardCode.Text = row["CardCode"].ToString();
                txtName.Text = row["Name"].ToString();
                cbCategory.Text = row["Category"].ToString();
                txtNote.Text = row["Note"] == DBNull.Value ? "" : row["Note"].ToString();
                chkIsActive.Checked = Convert.ToBoolean(row["IsActive"]);

                cbAttribute.Text = row["Attribute"] == DBNull.Value ? "" : row["Attribute"].ToString();
                cbCardType.Text = row["CardType"] == DBNull.Value ? "" : row["CardType"].ToString();

                txtImagePath.Text = row["ImagePath"].ToString();

                string imagePath = row["ImagePath"].ToString();
                string fullPath = Path.Combine(Application.StartupPath, imagePath);

                if (!string.IsNullOrEmpty(imagePath) && File.Exists(fullPath))
                {
                    using var source = Image.FromFile(fullPath);
                    picProduct.Image = new Bitmap(source);
                    picProduct.SizeMode = PictureBoxSizeMode.Zoom;
                }

                DataTable dtV = DbHelper.Query($"SELECT * FROM ProductVariants WHERE ProductId = {editingProductId} ORDER BY VariantId");
                foreach (DataRow v in dtV.Rows)
                {
                    originalStocks[Convert.ToInt32(v["VariantId"])] = Convert.ToInt32(v["Stock"]);
                    dgvVariants.Rows.Add(v["VariantId"], v["Rarity"], v["SellPrice"], v["CostPrice"], v["Stock"]);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Lỗi load dữ liệu sản phẩm: " + ex.Message);
            }
        }

        private void btnRemoveImage_Click(object sender, EventArgs e)
        {
            txtImagePath.Text = "";
            picProduct.Image = null;
        }

        private void txtCardCode_TextChanged(object sender, EventArgs e)
        {
            string cardCode = txtCardCode.Text.Trim();

            if (string.IsNullOrEmpty(cardCode))
            {
                picBarcode.Image = null;
                return;
            }

            try
            {
                picBarcode.Image = GenerateBarcode(cardCode);
                picBarcode.SizeMode = PictureBoxSizeMode.Zoom;
            }
            catch { }
        }

        private Bitmap GenerateBarcode(string content)
        {
            var writer = new BarcodeWriterPixelData
            {
                Format = BarcodeFormat.CODE_128,
                Options = new EncodingOptions
                {
                    Height = 80,
                    Width = 300,
                    Margin = 4,
                    PureBarcode = false 
                }
            };

            var pixelData = writer.Write(content);

            var bitmap = new Bitmap(pixelData.Width, pixelData.Height,
                PixelFormat.Format32bppRgb);

            var bitmapData = bitmap.LockBits(
                new Rectangle(0, 0, pixelData.Width, pixelData.Height),
                System.Drawing.Imaging.ImageLockMode.WriteOnly,
                bitmap.PixelFormat);

            System.Runtime.InteropServices.Marshal.Copy(
                pixelData.Pixels, 0, bitmapData.Scan0, pixelData.Pixels.Length);

            bitmap.UnlockBits(bitmapData);
            return bitmap;
        }

        private void btnSaveBarcode_Click(object sender, EventArgs e)
        {
            string cardCode = txtCardCode.Text.Trim();

            if (string.IsNullOrEmpty(cardCode) || picBarcode.Image == null)
            {
                MessageBox.Show("Vui lòng nhập CardCode trước!");
                return;
            }

            try
            {
                if (cardCode.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0)
                {
                    MessageBox.Show("Mã sản phẩm chứa ký tự không hợp lệ cho tên file.");
                    return;
                }
                string barcodeDir = Path.Combine(AppConfiguration.DataDirectory, "barcodes");
                Directory.CreateDirectory(barcodeDir);

                string fileName = $"barcode_{cardCode}.png";
                string fullPath = Path.Combine(barcodeDir, fileName);

                picBarcode.Image.Save(fullPath, ImageFormat.Png);

                MessageBox.Show($"Đã lưu barcode!\nĐường dẫn: {fullPath}",
                    "Thành công", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show("Lỗi lưu barcode: " + ex.Message);
            }
        }

        private void SetupVariantGrid()
        {
            dgvVariants.AllowUserToAddRows = false;
            dgvVariants.Columns.Clear();
            dgvVariants.Columns.Add(new DataGridViewTextBoxColumn
            {
                Name = "VariantId",
                HeaderText = "ID",
                Visible = false
            });

            dgvVariants.Columns.Add(new DataGridViewTextBoxColumn
            {
                Name = "Rarity",
                HeaderText = "Độ hiếm",
                Width = 160,
                ReadOnly = true
            });

            dgvVariants.Columns.Add(new DataGridViewTextBoxColumn
            {
                Name = "SellPrice",
                HeaderText = "Giá bán",
                Width = 120
            });

            dgvVariants.Columns.Add(new DataGridViewTextBoxColumn
            {
                Name = "CostPrice",
                HeaderText = "Giá vốn",
                Width = 120
            });

            dgvVariants.Columns.Add(new DataGridViewTextBoxColumn
            {
                Name = "Stock",
                HeaderText = "Tồn kho",
                Width = 90
            });

            dgvVariants.ClearSelection();

            dgvVariants.CellValidating -= dgvVariants_CellValidating;
            dgvVariants.CellValidating += dgvVariants_CellValidating;
        }

        private void dgvVariants_CellValidating(object sender, DataGridViewCellValidatingEventArgs e)
        {
            if (dgvVariants.Rows[e.RowIndex].IsNewRow) return;

            string colName = dgvVariants.Columns[e.ColumnIndex].Name;

            if (colName == "Stock" || colName == "SellPrice" || colName == "CostPrice")
            {
                if (!decimal.TryParse(e.FormattedValue?.ToString(), out decimal val) || val < 0 || val != decimal.Truncate(val)
                    || (colName == "Stock" && val > int.MaxValue))
                {
                    MessageBox.Show("Vui lòng nhập số nguyên không âm hợp lệ.", "Cảnh báo", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    e.Cancel = true; 
                }
            }
        }

        private void btnAddVariant_Click(object sender, EventArgs e)
        {
            string category = cbCategory.Text.Trim();
            bool needRarity = category == "SingleCard";

            string rarity = cbRarity.SelectedIndex == -1 ? "" : cbRarity.Text.Trim();

            if (needRarity && string.IsNullOrWhiteSpace(rarity))
            {
                MessageBox.Show("SingleCard phải chọn độ hiếm trước!");
                return;
            }

            if (!needRarity && string.IsNullOrWhiteSpace(rarity))
            {
                rarity = "Default";
            }

            foreach (DataGridViewRow r in dgvVariants.Rows)
            {
                if (r.IsNewRow) continue;

                string existingRarity = r.Cells["Rarity"].Value?.ToString() ?? "";
                if (existingRarity == rarity)
                {
                    MessageBox.Show($"Đã có variant '{rarity}' rồi!");
                    return;
                }
            }

            dgvVariants.Rows.Add(null, rarity, 0, 0, 0);
            cbRarity.SelectedIndex = -1;
        }

        private void btnDeleteVariant_Click(object sender, EventArgs e)
        {
            if (dgvVariants.Rows.Count == 0 || dgvVariants.CurrentRow == null || dgvVariants.CurrentRow.Index < 0)
            {
                MessageBox.Show("Chưa có dòng nào để xóa!");
                return;
            }

            dgvVariants.Rows.RemoveAt(dgvVariants.CurrentRow.Index);
        }

        private void cbCategory_SelectedIndexChanged(object sender, EventArgs e)
        {
            bool isSingleCard = cbCategory.Text == "SingleCard";

            cbRarity.Enabled = isSingleCard;
            cbAttribute.Enabled = isSingleCard;
            cbCardType.Enabled = isSingleCard;

            if (!isSingleCard)
            {
                cbRarity.SelectedIndex = -1;
                cbAttribute.SelectedIndex = -1;
                cbCardType.SelectedIndex = -1;
            }
        }
    }
}
