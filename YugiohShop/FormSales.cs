using Microsoft.Data.SqlClient;
using Microsoft.VisualBasic;
using ZXing;
using ZXing.Common;
using System.Drawing.Imaging;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;
using YugiohShop;
using static System.Windows.Forms.VisualStyles.VisualStyleElement.TextBox;
using System.Drawing.Printing;

namespace YugiohShop
{
    public partial class FormSales : Form
    {
        private List<CartItem> cart = new List<CartItem>();

        private int? selectedCartVariantId = null;
        private int? selectedCustomerId = null;
        private int currentCustomerPoints = 0;
        private string currentCustomerName = "";
        private string currentCustomerPhone = "";

        private bool isRefreshing = false;

        public FormSales()
        {
            InitializeComponent();
        }

        private void FormSales_Load(object sender, EventArgs e)
        {
            SetupCartGrid();
            txtCustomerPhone.TextChanged += (_, _) =>
            {
                if (selectedCustomerId != null && txtCustomerPhone.Text.Trim() != currentCustomerPhone)
                    ResetCustomerInfo();
            };
            LoadSalesProducts();
            LoadAllFilters();
            ResetCustomerInfo();
            UpdateCartSummary();

            StyleCartButtons();
        }

        private void SetupCartGrid()
        {
            dgvCart.Columns.Clear();
            dgvCart.AutoGenerateColumns = false;
            dgvCart.AllowUserToAddRows = false;
            dgvCart.AllowUserToDeleteRows = false;
            dgvCart.ReadOnly = true;
            dgvCart.MultiSelect = false;
            dgvCart.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
            dgvCart.RowHeadersVisible = false;
            dgvCart.BackgroundColor = Color.White;
            dgvCart.BorderStyle = BorderStyle.None;
            dgvCart.CellBorderStyle = DataGridViewCellBorderStyle.SingleHorizontal;
            dgvCart.EnableHeadersVisualStyles = false;
            dgvCart.ColumnHeadersBorderStyle = DataGridViewHeaderBorderStyle.None;
            dgvCart.ColumnHeadersHeight = 38;
            dgvCart.RowTemplate.Height = 34;
            dgvCart.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;

            dgvCart.ColumnHeadersDefaultCellStyle.BackColor = Color.FromArgb(47, 128, 237);
            dgvCart.ColumnHeadersDefaultCellStyle.ForeColor = Color.White;
            dgvCart.ColumnHeadersDefaultCellStyle.Font = new Font("Be Vietnam Pro", 10, FontStyle.Bold);
            dgvCart.ColumnHeadersDefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleCenter;

            dgvCart.DefaultCellStyle.Font = new Font("Be Vietnam Pro", 10);
            dgvCart.DefaultCellStyle.SelectionBackColor = Color.FromArgb(220, 235, 255);
            dgvCart.DefaultCellStyle.SelectionForeColor = Color.Black;
            dgvCart.DefaultCellStyle.BackColor = Color.White;
            dgvCart.DefaultCellStyle.ForeColor = Color.Black;
            dgvCart.AlternatingRowsDefaultCellStyle.BackColor = Color.FromArgb(248, 250, 252);

            dgvCart.Columns.Add(new DataGridViewTextBoxColumn
            {
                Name = "ProductId",
                DataPropertyName = "ProductId",
                Visible = false
            });

            dgvCart.Columns.Add(new DataGridViewTextBoxColumn
            {
                Name = "ProductName",
                HeaderText = "Sản phẩm",
                DataPropertyName = "Name",
                FillWeight = 40
            });

            dgvCart.Columns.Add(new DataGridViewTextBoxColumn
            {
                Name = "VariantId",
                DataPropertyName = "VariantId",
                Visible = false
            });

            dgvCart.Columns.Add(new DataGridViewTextBoxColumn
            {
                Name = "Rarity",
                HeaderText = "Độ hiếm",
                DataPropertyName = "Rarity",
                FillWeight = 20
            });

            dgvCart.Columns.Add(new DataGridViewTextBoxColumn
            {
                Name = "Price",
                HeaderText = "Giá bán",
                DataPropertyName = "SellPrice",
                FillWeight = 20,
                DefaultCellStyle = new DataGridViewCellStyle
                {
                    Format = "N0",
                    Alignment = DataGridViewContentAlignment.MiddleRight
                }
            });

            dgvCart.Columns.Add(new DataGridViewTextBoxColumn
            {
                Name = "Qty",
                HeaderText = "SL",
                DataPropertyName = "Quantity",
                FillWeight = 10,
                DefaultCellStyle = new DataGridViewCellStyle
                {
                    Alignment = DataGridViewContentAlignment.MiddleCenter
                }
            });

            dgvCart.Columns.Add(new DataGridViewTextBoxColumn
            {
                Name = "Total",
                HeaderText = "Thành tiền",
                DataPropertyName = "LineTotal",
                FillWeight = 25,
                DefaultCellStyle = new DataGridViewCellStyle
                {
                    Format = "N0",
                    Alignment = DataGridViewContentAlignment.MiddleRight
                }
            });

            dgvCart.CellClick -= dgvCart_CellClick;
            dgvCart.CellClick += dgvCart_CellClick;

            dgvCart.SelectionChanged -= dgvCart_SelectionChanged;
            dgvCart.SelectionChanged += dgvCart_SelectionChanged;

            dgvCart.CellDoubleClick -= dgvCart_CellDoubleClick;
            dgvCart.CellDoubleClick += dgvCart_CellDoubleClick;

        }

        private void dgvCart_CellClick(object sender, DataGridViewCellEventArgs e)
        {
            if (e.RowIndex < 0) return;

            selectedCartVariantId = Convert.ToInt32(
                dgvCart.Rows[e.RowIndex].Cells["VariantId"].Value
            );
        }

        private void dgvCart_SelectionChanged(object sender, EventArgs e)
        {
            if (dgvCart.SelectedRows.Count > 0)
            {
                selectedCartVariantId = Convert.ToInt32(
                    dgvCart.SelectedRows[0].Cells["VariantId"].Value
                );
            }
            else selectedCartVariantId = null;
        }

        private void LoadAllFilters()
        {
            cbSalesCategoryFilter.Items.Clear();
            cbSalesCategoryFilter.Items.Add("Tất cả");
            cbSalesCategoryFilter.Items.Add("SingleCard");
            cbSalesCategoryFilter.Items.Add("Pack");
            cbSalesCategoryFilter.Items.Add("FullBox");
            cbSalesCategoryFilter.SelectedIndex = 0;

            cbRarityFilter.Items.Clear();
            cbRarityFilter.Items.Add("Tất cả");
            cbRarityFilter.Items.Add("Common");
            cbRarityFilter.Items.Add("Rare");
            cbRarityFilter.Items.Add("Super Rare");
            cbRarityFilter.Items.Add("Ultra Rare");
            cbRarityFilter.Items.Add("Secret Rare");
            cbRarityFilter.Items.Add("Prismatic Secret Rare");
            cbRarityFilter.SelectedIndex = 0;

            cbAttributeFilter.Items.Clear();
            cbAttributeFilter.Items.Add("Tất cả");
            cbAttributeFilter.Items.Add("DARK");
            cbAttributeFilter.Items.Add("LIGHT");
            cbAttributeFilter.Items.Add("FIRE");
            cbAttributeFilter.Items.Add("WATER");
            cbAttributeFilter.Items.Add("EARTH");
            cbAttributeFilter.Items.Add("WIND");
            cbAttributeFilter.Items.Add("DIVINE");
            cbAttributeFilter.SelectedIndex = 0;

            cbCardTypeFilter.Items.Clear();
            cbCardTypeFilter.Items.Add("Tất cả");
            cbCardTypeFilter.Items.Add("Monster");
            cbCardTypeFilter.Items.Add("Spell");
            cbCardTypeFilter.Items.Add("Trap");
            cbCardTypeFilter.SelectedIndex = 0;
        }

        private void LoadSalesProducts(
    string keyword = "",
    string category = "Tất cả",
    string rarity = "Tất cả",
    string attribute = "Tất cả",
    string cardType = "Tất cả")
        {
            try
            {
                flpSalesProducts.Controls.Clear();

                using var conn = new SqlConnection(AppConfiguration.ConnectionString);
                conn.Open();

                string sql = @"
            SELECT DISTINCT
                p.ProductId, p.Code, p.CardCode, p.Name, p.Category, p.ImagePath,
                ISNULL(SUM(v.Stock), 0) AS TotalStock,
                ISNULL(MIN(v.SellPrice), 0) AS MinPrice
            FROM Products p
            INNER JOIN ProductVariants v ON p.ProductId = v.ProductId
            WHERE p.IsActive = 1
            AND v.Stock > 0
            AND (p.Name LIKE @keyword OR p.CardCode LIKE @keyword OR p.Code LIKE @keyword)";

                if (category != "Tất cả")
                    sql += " AND p.Category = @category";

                if (rarity != "Tất cả")
                    sql += " AND v.Rarity = @rarity";

                if (attribute != "Tất cả")
                    sql += " AND p.Attribute = @attribute";

                if (cardType != "Tất cả")
                    sql += " AND p.CardType = @cardType";

                sql += @" GROUP BY p.ProductId, p.Code, p.CardCode, p.Name, p.Category, p.ImagePath
                  ORDER BY p.Name";

                using var cmd = new SqlCommand(sql, conn);
                cmd.Parameters.AddWithValue("@keyword", $"%{keyword}%");

                if (category != "Tất cả") cmd.Parameters.AddWithValue("@category", category);
                if (rarity != "Tất cả") cmd.Parameters.AddWithValue("@rarity", rarity);
                if (attribute != "Tất cả") cmd.Parameters.AddWithValue("@attribute", attribute);
                if (cardType != "Tất cả") cmd.Parameters.AddWithValue("@cardType", cardType);

                var dt = new DataTable();
                new SqlDataAdapter(cmd).Fill(dt);

                foreach (DataRow row in dt.Rows)
                {
                    int productId = Convert.ToInt32(row["ProductId"]);
                    string code = row["Code"].ToString();
                    string cardCode = row["CardCode"].ToString();
                    string name = row["Name"].ToString();
                    string cardCat = row["Category"].ToString();
                    decimal minPrice = Convert.ToDecimal(row["MinPrice"]);
                    int totalStock = Convert.ToInt32(row["TotalStock"]);
                    string imagePath = row["ImagePath"] == DBNull.Value ? "" : row["ImagePath"].ToString();

                    flpSalesProducts.Controls.Add(
                        CreateSalesProductCard(productId, code, cardCode, name, cardCat, minPrice, totalStock, imagePath)
                    );
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Lỗi load sản phẩm bán hàng: " + ex.Message);
            }
        }

        private Panel CreateSalesProductCard(
    int productId, string code, string cardCode, string name, string category,
    decimal minPrice, int totalStock, string imagePath)
        {
            Panel card = new Panel();
            card.Width = 180;
            card.Height = 270;
            card.BorderStyle = BorderStyle.FixedSingle;
            card.Margin = new Padding(10);
            card.BackColor = Color.White;
            card.Tag = productId;

            PictureBox pic = new PictureBox();
            pic.Width = 160;
            pic.Height = 140;
            pic.Location = new Point(10, 10);
            pic.SizeMode = PictureBoxSizeMode.Zoom;
            pic.BackColor = Color.Gainsboro;

            string fullPath = Path.Combine(Application.StartupPath, imagePath ?? "");
            if (!string.IsNullOrEmpty(imagePath) && File.Exists(fullPath))
            {
                pic.Image = Image.FromFile(fullPath);
            }

            Label lblName = new Label();
            lblName.Text = name;
            lblName.Location = new Point(10, 160);
            lblName.Size = new Size(160, 35);
            lblName.Font = new Font("Be Vietnam Pro", 10, FontStyle.Bold);

            Label lblCode = new Label();
            lblCode.Text = string.IsNullOrWhiteSpace(cardCode) ? category : cardCode;
            lblCode.Location = new Point(10, 195);
            lblCode.Size = new Size(160, 20);
            lblCode.ForeColor = Color.DimGray;

            Label lblPrice = new Label();
            lblPrice.Text = "Từ: " + minPrice.ToString("N0") + " đ";
            lblPrice.Location = new Point(10, 218);
            lblPrice.Size = new Size(160, 20);
            lblPrice.ForeColor = Color.Red;
            lblPrice.Font = new Font("Be Vietnam Pro", 9, FontStyle.Bold);

            Label lblStock = new Label();
            lblStock.Text = "Tồn: " + totalStock + " (tất cả loại)";
            lblStock.Location = new Point(10, 240);
            lblStock.Size = new Size(160, 20);

            card.Controls.Add(pic);
            card.Controls.Add(lblName);
            card.Controls.Add(lblCode);
            card.Controls.Add(lblPrice);
            card.Controls.Add(lblStock);

            card.Click += SalesProductCard_Click;
            pic.Click += SalesProductCard_Click;
            lblName.Click += SalesProductCard_Click;
            lblCode.Click += SalesProductCard_Click;
            lblPrice.Click += SalesProductCard_Click;
            lblStock.Click += SalesProductCard_Click;

            return card;
        }

        private void SalesProductCard_Click(object sender, EventArgs e)
        {
            Control c = sender as Control;
            Panel card = c is Panel ? (Panel)c : c.Parent as Panel;
            if (card == null) return;

            int productId = (int)card.Tag;
            ShowVariantPicker(productId);
        }

        private bool ShowVariantPicker(int productId, bool respectRarityFilter = true)
        {
            try
            {
                using var conn = new SqlConnection(AppConfiguration.ConnectionString);
                conn.Open();

                string sql = @"
            SELECT v.VariantId, v.Rarity, v.SellPrice, v.CostPrice, v.Stock,
                   p.Name, p.Code, p.CardCode
            FROM ProductVariants v
            INNER JOIN Products p ON p.ProductId = v.ProductId
            WHERE v.ProductId = @productId AND p.IsActive = 1 AND v.Stock > 0
            ORDER BY v.SellPrice";

                if (respectRarityFilter && cbRarityFilter.SelectedIndex > 0)
                    sql = sql.Replace("ORDER BY v.SellPrice", "AND v.Rarity = @rarity ORDER BY v.SellPrice");
                using var cmd = new SqlCommand(sql, conn);
                cmd.Parameters.AddWithValue("@productId", productId);
                if (respectRarityFilter && cbRarityFilter.SelectedIndex > 0)
                    cmd.Parameters.AddWithValue("@rarity", cbRarityFilter.Text);

                var dt = new DataTable();
                new SqlDataAdapter(cmd).Fill(dt);

                if (dt.Rows.Count == 0)
                {
                    MessageBox.Show("Không còn variant phù hợp có tồn kho.");
                    return false;
                }

                if (dt.Rows.Count == 1)
                {
                    var r = dt.Rows[0];
                    return AddToCart(new CartItem
                    {
                        ProductId = productId,
                        VariantId = Convert.ToInt32(r["VariantId"]),
                        Rarity = r["Rarity"].ToString(),
                        Name = r["Name"].ToString(),
                        Code = r["Code"].ToString(),
                        CardCode = r["CardCode"].ToString(),
                        SellPrice = Convert.ToDecimal(r["SellPrice"]),
                        CostPrice = Convert.ToDecimal(r["CostPrice"]),
                        Stock = Convert.ToInt32(r["Stock"]),
                        Quantity = 1
                    }, 1);
                }

                using Form popup = new Form();
                popup.Text = "Chọn độ hiếm";
                popup.Size = new Size(360, 80 + dt.Rows.Count * 46);
                popup.StartPosition = FormStartPosition.CenterParent;
                popup.FormBorderStyle = FormBorderStyle.FixedDialog;
                popup.MaximizeBox = false;

                int y = 12;
                foreach (DataRow row in dt.Rows)
                {
                    int variantId = Convert.ToInt32(row["VariantId"]);
                    string rarity = row["Rarity"].ToString();
                    decimal sellPrice = Convert.ToDecimal(row["SellPrice"]);
                    decimal costPrice = Convert.ToDecimal(row["CostPrice"]);
                    int stock = Convert.ToInt32(row["Stock"]);
                    string name = row["Name"].ToString();
                    string code = row["Code"].ToString();
                    string cardCode = row["CardCode"].ToString();

                    Button btn = new Button();
                    btn.Text = $"{rarity}  —  {sellPrice:N0} đ  (Tồn: {stock})";
                    btn.Location = new Point(12, y);
                    btn.Size = new Size(320, 38);
                    btn.Font = new Font("Be Vietnam Pro", 10);
                    btn.FlatStyle = FlatStyle.Flat;
                    btn.BackColor = Color.FromArgb(235, 242, 255);
                    btn.ForeColor = Color.RoyalBlue;
                    btn.FlatAppearance.BorderColor = Color.RoyalBlue;

                    btn.Click += (s, ev) =>
                    {
                        bool added = AddToCart(new CartItem
                        {
                            ProductId = productId,
                            VariantId = variantId,
                            Rarity = rarity,
                            Name = name,
                            Code = code,
                            CardCode = cardCode,
                            SellPrice = sellPrice,
                            CostPrice = costPrice,
                            Stock = stock,
                            Quantity = 1
                        }, 1);
                        if (added) popup.DialogResult = DialogResult.OK;
                    };

                    popup.Controls.Add(btn);
                    y += 46;
                }

                return popup.ShowDialog(this) == DialogResult.OK;
            }
            catch (Exception ex)
            {
                MessageBox.Show("Lỗi chọn variant: " + ex.Message);
                return false;
            }
        }

        private bool AddToCart(CartItem product, int quantity)
        {
            if (quantity <= 0) return false;

            var existing = cart.FirstOrDefault(x => x.VariantId == product.VariantId);

            if (existing != null)
            {
                if (existing.SellPrice != product.SellPrice || existing.CostPrice != product.CostPrice)
                {
                    MessageBox.Show("Giá đã thay đổi. Hãy xóa dòng cũ khỏi giỏ và thêm lại.");
                    return false;
                }
                if ((long)existing.Quantity + quantity > product.Stock)
                {
                    MessageBox.Show("Số lượng vượt quá tồn kho!");
                    return false;
                }

                existing.Stock = product.Stock;
                existing.Quantity += quantity;
            }
            else
            {
                if (quantity > product.Stock)
                {
                    MessageBox.Show("Số lượng vượt quá tồn kho!");
                    return false;
                }

                cart.Add(new CartItem
                {
                    ProductId = product.ProductId,
                    VariantId = product.VariantId,
                    Rarity = product.Rarity,
                    Code = product.Code,
                    CardCode = product.CardCode,
                    Name = product.Name,
                    SellPrice = product.SellPrice,
                    CostPrice = product.CostPrice,
                    Quantity = quantity,
                    Stock = product.Stock
                });
            }

            BindCart();
            return true;
        }

        private void BindCart()
        {
            int? previousVariantId = selectedCartVariantId;
            dgvCart.DataSource = null;
            dgvCart.DataSource = cart.Select(x => new
            {
                x.ProductId,
                x.VariantId,
                x.Name,
                x.Rarity,
                x.SellPrice,
                x.Quantity,
                x.LineTotal
            }).ToList();

            if (dgvCart.Rows.Count > 0)
            {
                dgvCart.ClearSelection();
                var row = dgvCart.Rows.Cast<DataGridViewRow>()
                    .FirstOrDefault(r => Convert.ToInt32(r.Cells["VariantId"].Value) == previousVariantId)
                    ?? dgvCart.Rows[0];
                row.Selected = true;
                selectedCartVariantId = Convert.ToInt32(row.Cells["VariantId"].Value);
            }
            else
            {
                selectedCartVariantId = null;
            }

            UpdateCartSummary();
        }

        private void txtSearchSalesProduct_TextChanged(object sender, EventArgs e)
        {
            ApplySalesFilter();
        }

        private void cbSalesCategoryFilter_SelectedIndexChanged(object sender, EventArgs e)
        {
            ApplySalesFilter();
        }

        private void btnRefreshSalesProducts_Click(object sender, EventArgs e)
        {
            isRefreshing = true;

            txtSearchSalesProduct.Text = "";
            cbSalesCategoryFilter.SelectedIndex = 0;
            cbRarityFilter.SelectedIndex = 0;
            cbAttributeFilter.SelectedIndex = 0;
            cbCardTypeFilter.SelectedIndex = 0;

            isRefreshing = false;

            ApplySalesFilter();
        }

        private void btnIncreaseQty_Click(object sender, EventArgs e)
        {
            var item = GetSelectedCartItem();

            if (item == null)
            {
                MessageBox.Show("Vui lòng chọn sản phẩm trong giỏ!");
                return;
            }

            if (item.Quantity + 1 > item.Stock)
            {
                MessageBox.Show("Số lượng vượt quá tồn kho!");
                return;
            }

            item.Quantity++;
            BindCart();
        }

        private void btnDecreaseQty_Click(object sender, EventArgs e)
        {
            var item = GetSelectedCartItem();

            if (item == null)
            {
                MessageBox.Show("Vui lòng chọn sản phẩm trong giỏ!");
                return;
            }

            item.Quantity--;

            if (item.Quantity <= 0)
            {
                cart.Remove(item);
            }

            BindCart();
        }

        private void btnRemoveCartItem_Click(object sender, EventArgs e)
        {
            var item = GetSelectedCartItem();

            if (item == null)
            {
                MessageBox.Show("Vui lòng chọn sản phẩm trong giỏ!");
                return;
            }

            cart.Remove(item);
            BindCart();
        }

        private void btnClearCart_Click(object sender, EventArgs e)
        {
            if (cart.Count == 0) return;

            if (MessageBox.Show("Xóa toàn bộ giỏ hàng?", "Xác nhận",
                MessageBoxButtons.YesNo, MessageBoxIcon.Question) == DialogResult.Yes)
            {
                cart.Clear();
                selectedCartVariantId = null;
                BindCart();
            }
        }

        private void ResetCustomerInfo()
        {
            selectedCustomerId = null;
            currentCustomerPoints = 0;
            currentCustomerName = "";
            currentCustomerPhone = "";

            lblCustomerName.Text = "Tên: Khách lẻ";
            lblCustomerPoints.Text = "Điểm hiện tại: 0";

            txtUsePoints.Text = "0";
            txtUsePoints.Enabled = false;

            UpdateCartSummary();
        }

        private void btnFindCustomer_Click(object sender, EventArgs e)
        {
            string phone = txtCustomerPhone.Text.Trim();

            if (phone == "")
            {
                ResetCustomerInfo();
                MessageBox.Show("Để trống số điện thoại sẽ tính là khách lẻ.");
                return;
            }

            try
            {
                ResetCustomerInfo();
                const string sql = @"SELECT CustomerId, Name, Points FROM Customers WHERE Phone = @phone";
                DataTable dt = DbHelper.Query(sql, new SqlParameter("@phone", phone));

                if (dt.Rows.Count > 0)
                {
                    selectedCustomerId = Convert.ToInt32(dt.Rows[0]["CustomerId"]);
                    currentCustomerPoints = Convert.ToInt32(dt.Rows[0]["Points"]);
                    currentCustomerName = dt.Rows[0]["Name"].ToString();
                    currentCustomerPhone = phone;

                    lblCustomerName.Text = "Tên: " + dt.Rows[0]["Name"].ToString();
                    lblCustomerPoints.Text = "Điểm hiện tại: " + currentCustomerPoints;

                    txtUsePoints.Enabled = true;
                }
                else
                {
                    DialogResult result = MessageBox.Show(
                        "Không tìm thấy khách. Bạn có muốn mở danh sách khách để thêm/chọn khách không?",
                        "Thông báo",
                        MessageBoxButtons.YesNo,
                        MessageBoxIcon.Question
                    );

                    if (result == DialogResult.Yes)
                    {
                        OpenCustomerSelection();
                    }
                    else
                    {
                        ResetCustomerInfo();
                    }
                }

                UpdateCartSummary();
            }
            catch (Exception ex)
            {
                MessageBox.Show("Lỗi tìm khách: " + ex.Message);
            }
        }

        private void OpenCustomerSelection(string phone = "")
        {
            using (FormCustomers f = new FormCustomers())
            {
                f.IsSelectMode = true;
                f.ShowDialog();

                if (f.DialogResult == DialogResult.OK)
                {
                    selectedCustomerId = f.SelectedCustomerId;
                    currentCustomerPoints = f.SelectedCustomerPoints;
                    currentCustomerName = f.SelectedCustomerName;
                    currentCustomerPhone = f.SelectedCustomerPhone;

                    txtCustomerPhone.Text = f.SelectedCustomerPhone;
                    lblCustomerName.Text = "Tên: " + f.SelectedCustomerName;
                    lblCustomerPoints.Text = "Điểm hiện tại: " + currentCustomerPoints;

                    txtUsePoints.Enabled = true;
                    txtUsePoints.Text = "0";

                    UpdateCartSummary();
                }
            }
        }

        private void UpdateCartSummary()
        {
            var totals = CalculateTotals();
            if (!txtUsePoints.Focused && txtUsePoints.Text != totals.UsedPoints.ToString())
                txtUsePoints.Text = totals.UsedPoints.ToString();
            lblSubTotalValue.Text = totals.SubTotal.ToString("N0") + " đ";
            lblFinalTotalValue.Text = totals.Total.ToString("N0") + " đ";
            lblEarnedPointsValue.Text = totals.EarnedPoints.ToString();
        }

        private CheckoutTotals CalculateTotals()
        {
            decimal.TryParse(txtDiscount.Text.Trim(), out decimal discount);
            int.TryParse(txtUsePoints.Text.Trim(), out int points);
            return CheckoutTotals.Calculate(cart.Sum(x => x.LineTotal), discount, points,
                currentCustomerPoints, selectedCustomerId.HasValue);
        }

        private void txtDiscount_TextChanged(object sender, EventArgs e)
        {
            UpdateCartSummary();
        }

        private void dgvCart_CellDoubleClick(object sender, DataGridViewCellEventArgs e)
        {
            if (e.RowIndex < 0) return;

            int variantId = Convert.ToInt32(dgvCart.Rows[e.RowIndex].Cells["VariantId"].Value);
            var item = cart.FirstOrDefault(x => x.VariantId == variantId);

            if (item == null) return;

            string input = Microsoft.VisualBasic.Interaction.InputBox(
                "Nhập số lượng mới:",
                "Sửa số lượng",
                item.Quantity.ToString());

            if (int.TryParse(input, out int newQty))
            {
                if (newQty < 0)
                {
                    MessageBox.Show("Số lượng không được âm.");
                    return;
                }
                if (newQty == 0)
                {
                    cart.Remove(item);
                }
                else if (newQty > item.Stock)
                {
                    MessageBox.Show("Số lượng vượt quá tồn kho!");
                    return;
                }
                else
                {
                    item.Quantity = newQty;
                }

                BindCart();
            }
        }

        private CartItem? GetSelectedCartItem()
        {
            if (selectedCartVariantId == null)
                return null;

            return cart.FirstOrDefault(x => x.VariantId == selectedCartVariantId.Value);
        }

        private void lblDiscountText_Click(object sender, EventArgs e)
        {

        }

        private void txtUsePoints_TextChanged(object sender, EventArgs e)
        {
            UpdateCartSummary();
        }

        private void cbRarityFilter_SelectedIndexChanged(object sender, EventArgs e)
        {
            ApplySalesFilter();
        }

        private void cbCardTypeFilter_SelectedIndexChanged(object sender, EventArgs e)
        {
            ApplySalesFilter();
        }

        private void cbAttributeFilter_SelectedIndexChanged(object sender, EventArgs e)
        {
            ApplySalesFilter();
        }

        private void ApplySalesFilter()
        {
            if (isRefreshing) return;

            string keyword = txtSearchSalesProduct.Text.Trim();
            string category = cbSalesCategoryFilter.SelectedIndex <= 0 ? "Tất cả" : cbSalesCategoryFilter.Text;
            string rarity = cbRarityFilter.SelectedIndex <= 0 ? "Tất cả" : cbRarityFilter.Text;
            string attribute = cbAttributeFilter.SelectedIndex <= 0 ? "Tất cả" : cbAttributeFilter.Text;
            string cardType = cbCardTypeFilter.SelectedIndex <= 0 ? "Tất cả" : cbCardTypeFilter.Text;

            LoadSalesProducts(keyword, category, rarity, attribute, cardType);
        }

        private void btnBarcode_Click(object sender, EventArgs e)
        {
            ShowBarcodeScanPopup();
        }

        private void ShowBarcodeScanPopup()
        {
            Form popup = new Form();
            popup.Text = "Quét barcode";
            popup.Size = new Size(400, 220);
            popup.StartPosition = FormStartPosition.CenterParent;
            popup.FormBorderStyle = FormBorderStyle.FixedDialog;
            popup.MaximizeBox = false;
            popup.MinimizeBox = false;

            Label lblIcon = new Label();
            lblIcon.Text = "📷";
            lblIcon.Font = new Font("Be Vietnam Pro", 28);
            lblIcon.Location = new Point(160, 15);
            lblIcon.Size = new Size(60, 50);
            lblIcon.TextAlign = ContentAlignment.MiddleCenter;

            Label lblStatus = new Label();
            lblStatus.Text = "Đang chờ quét mã...";
            lblStatus.Font = new Font("Be Vietnam Pro", 11);
            lblStatus.ForeColor = Color.RoyalBlue;
            lblStatus.Location = new Point(20, 75);
            lblStatus.Size = new Size(350, 25);
            lblStatus.TextAlign = ContentAlignment.MiddleCenter;

            TextBox txtScan = new TextBox();
            txtScan.Location = new Point(-500, -500);
            txtScan.Size = new Size(1, 1);

            Label lblResult = new Label();
            lblResult.Font = new Font("Be Vietnam Pro", 10);
            lblResult.Location = new Point(20, 105);
            lblResult.Size = new Size(350, 45);
            lblResult.TextAlign = ContentAlignment.MiddleCenter;

            Button btnClose = new Button();
            btnClose.Text = "Đóng";
            btnClose.Location = new Point(140, 155);
            btnClose.Size = new Size(100, 35);
            btnClose.FlatStyle = FlatStyle.Flat;
            btnClose.Click += (s, ev) => popup.Close();

            txtScan.KeyDown += (s, ev) =>
            {
                if (ev.KeyCode != Keys.Enter) return;
                ev.Handled = true;
                ev.SuppressKeyPress = true;

                string barcode = txtScan.Text.Trim();
                txtScan.Clear();
                if (string.IsNullOrEmpty(barcode)) return;

                try
                {
                    using var conn = new SqlConnection(AppConfiguration.ConnectionString);
                    conn.Open();

                    string sql = @"
                SELECT DISTINCT p.ProductId, p.Name
                FROM Products p
                INNER JOIN ProductVariants v ON p.ProductId = v.ProductId
                WHERE p.IsActive = 1 AND v.Stock > 0
                AND (p.CardCode = @barcode OR p.Code = @barcode)";

                    using var cmd = new SqlCommand(sql, conn);
                    cmd.Parameters.AddWithValue("@barcode", barcode);

                    var dt = new DataTable();
                    new SqlDataAdapter(cmd).Fill(dt);

                    if (dt.Rows.Count == 0)
                    {
                        lblIcon.Text = "❌";
                        lblStatus.Text = $"Không tìm thấy: {barcode}";
                        lblStatus.ForeColor = Color.Red;
                        lblResult.Text = "Sản phẩm không có trong hệ thống";
                        lblResult.ForeColor = Color.Red;

                        var timers = new System.Windows.Forms.Timer();
                        timers.Interval = 2000;
                        timers.Tick += (ts, te) =>
                        {
                            timers.Stop();
                            timers.Dispose();
                            if (popup.IsDisposed) return;
                            lblIcon.Text = "📷";
                            lblStatus.Text = "Đang chờ quét mã...";
                            lblStatus.ForeColor = Color.RoyalBlue;
                            lblResult.Text = "";
                            txtScan.Focus();
                        };
                        timers.Start();
                        return;
                    }

                    if (dt.Rows.Count > 1)
                    {
                        lblStatus.Text = "Mã trùng nhiều sản phẩm. Hãy chọn trực tiếp trong danh sách.";
                        lblStatus.ForeColor = Color.Red;
                        return;
                    }
                    int productId = Convert.ToInt32(dt.Rows[0]["ProductId"]);
                    string productName = dt.Rows[0]["Name"].ToString();

                    lblIcon.Text = "✅";
                    lblStatus.Text = $"Tìm thấy: {productName}";
                    lblStatus.ForeColor = Color.Green;
                    bool added = ShowVariantPicker(productId, respectRarityFilter: false);
                    lblResult.Text = added ? "Đã thêm vào giỏ!" : "Chưa thêm vào giỏ.";
                    lblResult.ForeColor = added ? Color.SeaGreen : Color.DimGray;

                    var timer = new System.Windows.Forms.Timer();
                    timer.Interval = 1500;
                    timer.Tick += (ts, te) =>
                    {
                        timer.Stop();
                        timer.Dispose();
                        if (popup.IsDisposed) return;
                        lblIcon.Text = "📷";
                        lblStatus.Text = "Đang chờ quét mã...";
                        lblStatus.ForeColor = Color.RoyalBlue;
                        lblResult.Text = "";
                        txtScan.Focus(); 
                    };
                    timer.Start();
                }
                catch (Exception ex)
                {
                    lblStatus.Text = "Lỗi: " + ex.Message;
                    lblStatus.ForeColor = Color.Red;
                }

                ev.Handled = true;
                ev.SuppressKeyPress = true;
            };

            popup.Controls.Add(lblIcon);
            popup.Controls.Add(lblStatus);
            popup.Controls.Add(lblResult);
            popup.Controls.Add(txtScan);
            popup.Controls.Add(btnClose);

            popup.Shown += (s, ev) => txtScan.Focus();
            popup.ShowDialog(this);
        }

        private bool ShowDemoQrPaymentPopup(decimal amount)
        {
            if (!AppConfiguration.DemoQrEnabled)
            {
                MessageBox.Show("Thanh toán QR thật đã được tắt vì đây là đồ án demo. "
                    + "Để thử mô phỏng QR, xem README.");
                return false;
            }

            using var popup = new Form
            {
                Text = "Mô phỏng thanh toán QR — không chuyển tiền",
                Size = new Size(410, 460),
                StartPosition = FormStartPosition.CenterParent,
                FormBorderStyle = FormBorderStyle.FixedDialog,
                MaximizeBox = false,
                MinimizeBox = false,
                BackColor = Color.White
            };
            // This is NOT a bank QR code and never leaves this machine.
            var writer = new BarcodeWriterPixelData
            {
                Format = BarcodeFormat.QR_CODE,
                Options = new EncodingOptions { Width = 220, Height = 220, Margin = 2 }
            };
            var pixels = writer.Write($"YUGIOHSHOP-DEMO:{Guid.NewGuid():N}");
            using var bitmap = new Bitmap(pixels.Width, pixels.Height, PixelFormat.Format32bppRgb);
            var data = bitmap.LockBits(new Rectangle(0, 0, bitmap.Width, bitmap.Height),
                ImageLockMode.WriteOnly, bitmap.PixelFormat);
            try { System.Runtime.InteropServices.Marshal.Copy(pixels.Pixels, 0, data.Scan0, pixels.Pixels.Length); }
            finally { bitmap.UnlockBits(data); }

            popup.Controls.Add(new PictureBox
            {
                Image = bitmap, SizeMode = PictureBoxSizeMode.Zoom, Location = new Point(86, 15), Size = new Size(220, 220)
            });
            popup.Controls.Add(new Label
            {
                Text = $"DEMO — {amount:N0} đ\nKhông chuyển tiền thật. Chỉ lưu đơn thử nghiệm.",
                TextAlign = ContentAlignment.MiddleCenter, Location = new Point(10, 245),
                Size = new Size(375, 70), ForeColor = Color.DarkRed
            });
            var confirm = new Button { Text = "Xác nhận mô phỏng", DialogResult = DialogResult.OK,
                Location = new Point(25, 335), Size = new Size(175, 40) };
            var cancel = new Button { Text = "Hủy", DialogResult = DialogResult.Cancel,
                Location = new Point(215, 335), Size = new Size(150, 40) };
            popup.Controls.Add(confirm);
            popup.Controls.Add(cancel);
            popup.CancelButton = cancel;
            return popup.ShowDialog(this) == DialogResult.OK;
        }

        private bool isProcessingOrder;

        private void btnQR_Click(object sender, EventArgs e) => ProcessOrder(true);
        private void btnCash_Click(object sender, EventArgs e) => ProcessOrder(false);

        private void ProcessOrder(bool isQR)
        {
            if (isProcessingOrder) return;
            isProcessingOrder = true;
            try { ProcessOrderCore(isQR); }
            catch (Exception) { MessageBox.Show("Không thể hoàn tất thao tác. Kiểm tra lịch sử đơn trước khi thử lại."); }
            finally { isProcessingOrder = false; }
        }

        private void ProcessOrderCore(bool isQR)
        {
            if (cart.Count == 0)
            {
                MessageBox.Show("Giỏ hàng đang trống!");
                return;
            }
            if (CurrentUser.UserId <= 0)
            {
                MessageBox.Show("Vui lòng đăng nhập lại.");
                return;
            }
            if (!decimal.TryParse(string.IsNullOrWhiteSpace(txtDiscount.Text) ? "0" : txtDiscount.Text.Trim(), out decimal inputDiscount) ||
                inputDiscount < 0 || inputDiscount > cart.Sum(x => x.LineTotal) ||
                inputDiscount != decimal.Truncate(inputDiscount))
            {
                MessageBox.Show("Giảm giá phải là số tiền VNĐ hợp lệ, không vượt quá tạm tính.");
                return;
            }
            if (selectedCustomerId.HasValue &&
                (!int.TryParse(string.IsNullOrWhiteSpace(txtUsePoints.Text) ? "0" : txtUsePoints.Text.Trim(), out int inputPoints) ||
                 inputPoints < 0 || inputPoints > currentCustomerPoints ||
                 inputPoints > cart.Sum(x => x.LineTotal) - inputDiscount))
            {
                MessageBox.Show("Điểm sử dụng không hợp lệ.");
                return;
            }
            var totals = CalculateTotals();
            decimal subTotal = totals.SubTotal;
            decimal manualDiscount = totals.ManualDiscount;
            int usedPoints = totals.UsedPoints;
            decimal pointDiscount = usedPoints;
            decimal finalTotal = totals.Total;
            int earnedPoints = totals.EarnedPoints;

            if (cart.Any(item => item.Quantity <= 0 || item.SellPrice < 0 || item.CostPrice < 0 ||
                item.SellPrice != decimal.Truncate(item.SellPrice)))
            {
                MessageBox.Show("Giỏ hàng có số lượng hoặc giá không hợp lệ. Vui lòng kiểm tra lại.");
                return;
            }

            if (isQR)
            {
                if (!ShowDemoQrPaymentPopup(finalTotal)) return;
            }
            else if (MessageBox.Show($"Xác nhận thanh toán tiền mặt {finalTotal:N0} đ?",
                "Xác nhận", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes)
                return;

            int saleId;
            try
            {
                using var conn = new SqlConnection(AppConfiguration.ConnectionString);
                conn.Open();
                using var tran = conn.BeginTransaction();
                using (var userCheck = new SqlCommand("SELECT COUNT(*) FROM Users WHERE UserId=@id AND IsActive=1", conn, tran))
                {
                    userCheck.Parameters.AddWithValue("@id", CurrentUser.UserId);
                    if (Convert.ToInt32(userCheck.ExecuteScalar()) != 1)
                        throw new InvalidOperationException("Tài khoản không còn hoạt động.");
                }
                int actualPoints = 0;
                if (selectedCustomerId.HasValue)
                {
                    using var checkCustomer = new SqlCommand(
                        "SELECT Points FROM Customers WITH (UPDLOCK, HOLDLOCK) WHERE CustomerId = @id", conn, tran);
                    checkCustomer.Parameters.AddWithValue("@id", selectedCustomerId.Value);
                    var result = checkCustomer.ExecuteScalar();
                    if (result == null || result == DBNull.Value)
                        throw new InvalidOperationException("Khách hàng không còn tồn tại. Vui lòng chọn lại.");
                    actualPoints = Convert.ToInt32(result);
                    if (actualPoints < usedPoints)
                        throw new InvalidOperationException("Điểm khách hàng đã thay đổi. Vui lòng tìm lại khách hàng.");
                }

                string sqlInvoice = @"
                                    INSERT INTO SalesInvoices
                                    (SaleDate, CustomerId, CustomerName, CustomerPhone, UserId, SubTotal, Discount, Total, PointsEarned, Note)
                                    VALUES
                                    (GETDATE(), @CustomerId, @CustomerName, @CustomerPhone, @UserId, @SubTotal, @Discount, @Total, @PointsEarned, @Note);
                                    SELECT SCOPE_IDENTITY();";

                using SqlCommand cmdInvoice = new SqlCommand(sqlInvoice, conn, tran);
                cmdInvoice.Parameters.AddWithValue("@CustomerId", (object?)selectedCustomerId ?? DBNull.Value);
                cmdInvoice.Parameters.AddWithValue("@UserId", CurrentUser.UserId);
                cmdInvoice.Parameters.AddWithValue("@CustomerName", (object?)currentCustomerName ?? DBNull.Value);
                cmdInvoice.Parameters.AddWithValue("@CustomerPhone", (object?)currentCustomerPhone ?? DBNull.Value);
                cmdInvoice.Parameters.AddWithValue("@SubTotal", subTotal);
                cmdInvoice.Parameters.AddWithValue("@Discount", manualDiscount + pointDiscount);
                cmdInvoice.Parameters.AddWithValue("@Total", finalTotal);
                cmdInvoice.Parameters.AddWithValue("@PointsEarned", earnedPoints);
                cmdInvoice.Parameters.AddWithValue("@Note", isQR ? "Thanh toán QR demo" : "Thanh toán Tiền mặt");

                saleId = Convert.ToInt32(cmdInvoice.ExecuteScalar());

                foreach (var item in cart)
                {
                    string sqlDetail = @"
                                    INSERT INTO SalesDetails
                                    (SaleId, ProductId, VariantId, ProductName, Rarity, Qty, UnitSellPrice, UnitCostPrice, LineTotal)
                                    VALUES
                                    (@SaleId, @ProductId, @VariantId, @ProductName, @Rarity, @Qty, @UnitSellPrice, @UnitCostPrice, @LineTotal)";

                    using SqlCommand cmdDetail = new SqlCommand(sqlDetail, conn, tran);
                    cmdDetail.Parameters.AddWithValue("@SaleId", saleId);
                    cmdDetail.Parameters.AddWithValue("@ProductId", item.ProductId);
                    cmdDetail.Parameters.AddWithValue("@VariantId", item.VariantId);
                    cmdDetail.Parameters.AddWithValue("@ProductName", item.Name);
                    cmdDetail.Parameters.AddWithValue("@Rarity", item.Rarity);
                    cmdDetail.Parameters.AddWithValue("@Qty", item.Quantity);
                    cmdDetail.Parameters.AddWithValue("@UnitSellPrice", item.SellPrice);
                    cmdDetail.Parameters.AddWithValue("@UnitCostPrice", item.CostPrice);
                    cmdDetail.Parameters.AddWithValue("@LineTotal", item.LineTotal);
                    cmdDetail.ExecuteNonQuery();

                    string sqlStock = @"
                                    UPDATE ProductVariants
                                    SET Stock = Stock - @Qty
                                    WHERE VariantId = @VariantId AND ProductId = @ProductId AND Stock >= @Qty
                                      AND SellPrice = @SellPrice AND CostPrice = @CostPrice
                                      AND EXISTS (SELECT 1 FROM Products p WHERE p.ProductId = @ProductId AND p.IsActive = 1)";

                    using SqlCommand cmdStock = new SqlCommand(sqlStock, conn, tran);
                    cmdStock.Parameters.AddWithValue("@Qty", item.Quantity);
                    cmdStock.Parameters.AddWithValue("@VariantId", item.VariantId);
                    cmdStock.Parameters.AddWithValue("@ProductId", item.ProductId);
                    cmdStock.Parameters.AddWithValue("@SellPrice", item.SellPrice);
                    cmdStock.Parameters.AddWithValue("@CostPrice", item.CostPrice);

                    int stockUpdated = cmdStock.ExecuteNonQuery();
                    if (stockUpdated != 1)
                    {
                        throw new Exception($"'{item.Name} - {item.Rarity}' không đủ tồn kho hoặc giá/trạng thái đã thay đổi! Vui lòng cập nhật giỏ.");
                    }
                }

                if (selectedCustomerId != null)
                {
                    int newBalance = checked(actualPoints - usedPoints + earnedPoints);

                    string sqlUpdateCustomer = @"
                                                UPDATE Customers
                                                SET Points = @NewPoints
                                                WHERE CustomerId = @CustomerId";

                    using SqlCommand cmdUpdateCustomer = new SqlCommand(sqlUpdateCustomer, conn, tran);
                    cmdUpdateCustomer.Parameters.AddWithValue("@NewPoints", newBalance);
                    cmdUpdateCustomer.Parameters.AddWithValue("@CustomerId", selectedCustomerId.Value);
                    if (cmdUpdateCustomer.ExecuteNonQuery() != 1) throw new InvalidOperationException("Không thể cập nhật điểm.");

                    if (usedPoints > 0)
                    {
                        string sqlRedeem = @"
                                            INSERT INTO PointTransactions
                                            (CustomerId, SaleId, TxnDate, Type, PointsChange, BalanceAfter, Note)
                                            VALUES
                                            (@CustomerId, @SaleId, GETDATE(), @Type, @PointsChange, @BalanceAfter, @Note)";

                        using SqlCommand cmdRedeem = new SqlCommand(sqlRedeem, conn, tran);
                        cmdRedeem.Parameters.AddWithValue("@CustomerId", selectedCustomerId.Value);
                        cmdRedeem.Parameters.AddWithValue("@SaleId", saleId);
                        cmdRedeem.Parameters.AddWithValue("@Type", "Redeem");
                        cmdRedeem.Parameters.AddWithValue("@PointsChange", -usedPoints);
                        cmdRedeem.Parameters.AddWithValue("@BalanceAfter", actualPoints - usedPoints);
                        cmdRedeem.Parameters.AddWithValue("@Note", "Sử dụng điểm để giảm giá hóa đơn");
                        cmdRedeem.ExecuteNonQuery();
                    }

                    if (earnedPoints > 0)
                    {
                        string sqlEarn = @"
                                        INSERT INTO PointTransactions
                                        (CustomerId, SaleId, TxnDate, Type, PointsChange, BalanceAfter, Note)
                                        VALUES
                                        (@CustomerId, @SaleId, GETDATE(), @Type, @PointsChange, @BalanceAfter, @Note)";

                        using SqlCommand cmdEarn = new SqlCommand(sqlEarn, conn, tran);
                        cmdEarn.Parameters.AddWithValue("@CustomerId", selectedCustomerId.Value);
                        cmdEarn.Parameters.AddWithValue("@SaleId", saleId);
                        cmdEarn.Parameters.AddWithValue("@Type", "Earn");
                        cmdEarn.Parameters.AddWithValue("@PointsChange", earnedPoints);
                        cmdEarn.Parameters.AddWithValue("@BalanceAfter", newBalance);
                        cmdEarn.Parameters.AddWithValue("@Note", "Tích điểm từ hóa đơn bán hàng");
                        cmdEarn.ExecuteNonQuery();
                    }
                }

                tran.Commit();
            }
            catch (Exception ex)
            {
                // Disposing an uncommitted transaction rolls back invoice, stock and points together.
                MessageBox.Show("Không thể xác nhận lưu đơn. Kiểm tra lịch sử trước khi thử lại.\n" + ex.Message, "Lỗi");
                return;
            }

            // Print errors must never roll back a committed invoice or cause a duplicate checkout.
            try
            {
                if (MessageBox.Show("Đã lưu đơn hàng. Bạn có muốn in hóa đơn không?",
                    "In hóa đơn", MessageBoxButtons.YesNo, MessageBoxIcon.Question) == DialogResult.Yes)
                    PrintReceipt(saleId, finalTotal, manualDiscount + pointDiscount, earnedPoints, isQR);
            }
            catch (Exception)
            {
                MessageBox.Show($"Đơn #{saleId} đã được lưu, nhưng in thất bại. Hãy in lại từ lịch sử hóa đơn.");
            }
            finally
            {
                cart.Clear();
                selectedCartVariantId = null;
                txtDiscount.Text = "0";
                txtUsePoints.Text = "0";
                txtCustomerPhone.Text = "";
                ResetCustomerInfo();
                BindCart();
                ApplySalesFilter();
            }
        }

        private void PrintReceipt(int saleId, decimal finalTotal, decimal totalDiscount, int earnedPoints, bool isDemo)
        {
            using PrintDocument pd = new PrintDocument();

            pd.DefaultPageSettings.PaperSize = new PaperSize("POS Receipt", 315, 600);

            var printItems = cart.ToList();
            string custName = currentCustomerName == "" ? "Khách lẻ" : currentCustomerName;
            DateTime printDate = DateTime.Now;

            pd.PrintPage += (sender, e) =>
            {
                Graphics g = e.Graphics;
                Font fontTitle = new Font("Courier New", 14, FontStyle.Bold);
                Font fontRegular = new Font("Courier New", 9, FontStyle.Regular);
                Font fontBold = new Font("Courier New", 9, FontStyle.Bold);
                Brush brush = Brushes.Black;

                int y = 10;
                int left = 10;
                int center = pd.DefaultPageSettings.PaperSize.Width / 2;

                StringFormat formatCenter = new StringFormat { Alignment = StringAlignment.Center };
                g.DrawString("VUATROICHO - YUGIOH SHOP", fontTitle, brush, center, y, formatCenter);
                y += 25;
                g.DrawString("ĐC: TP.Hồ Chí Minh", fontRegular, brush, center, y, formatCenter);
                y += 20;
                g.DrawString(isDemo ? "HÓA ĐƠN DEMO - KHÔNG CHUYỂN TIỀN" : "HÓA ĐƠN BÁN HÀNG", fontBold, brush, center, y, formatCenter);
                y += 25;

                g.DrawString($"Mã HĐ: {saleId}", fontRegular, brush, left, y);
                y += 15;
                g.DrawString($"Ngày : {printDate:dd/MM/yyyy HH:mm}", fontRegular, brush, left, y);
                y += 15;
                g.DrawString($"Khách: {custName}", fontRegular, brush, left, y);
                y += 20;

                g.DrawString("---------------------------------", fontRegular, brush, left, y);
                y += 15;

                foreach (var item in printItems)
                {
                    string name = item.Name.Length > 20 ? item.Name.Substring(0, 20) + "..." : item.Name;
                    g.DrawString(name, fontBold, brush, left, y);
                    y += 15;

                    string qtyPrice = $"{item.Quantity} x {item.SellPrice:N0}";
                    g.DrawString(qtyPrice, fontRegular, brush, left, y);

                    string lineTotal = item.LineTotal.ToString("N0");
                    g.DrawString(lineTotal, fontRegular, brush, pd.DefaultPageSettings.PaperSize.Width - 15, y, new StringFormat { Alignment = StringAlignment.Far });
                    y += 20;
                }

                g.DrawString("---------------------------------", fontRegular, brush, left, y);
                y += 20;

                g.DrawString("Giảm giá:", fontRegular, brush, left, y);
                g.DrawString("-" + totalDiscount.ToString("N0"), fontRegular, brush, pd.DefaultPageSettings.PaperSize.Width - 15, y, new StringFormat { Alignment = StringAlignment.Far });
                y += 20;

                g.DrawString("TỔNG CỘNG:", fontTitle, brush, left, y);
                g.DrawString(finalTotal.ToString("N0"), fontTitle, brush, pd.DefaultPageSettings.PaperSize.Width - 15, y, new StringFormat { Alignment = StringAlignment.Far });
                y += 30;

                if (earnedPoints > 0)
                {
                    g.DrawString($"Điểm tích lũy được: {earnedPoints}", fontRegular, brush, center, y, formatCenter);
                    y += 20;
                }

                g.DrawString("Cảm ơn quý khách và hẹn gặp lại!", fontRegular, brush, center, y, formatCenter);
            };

            try
            {
                PrintPreviewDialog ppd = new PrintPreviewDialog();
                ppd.Document = pd;
                ppd.ShowDialog();
            }
            catch (Exception ex)
            {
                MessageBox.Show("Lỗi in hóa đơn: " + ex.Message);
            }
        }

        private void StyleCartButtons()
        {
            Guna.UI2.WinForms.Guna2Button[] btns = { btnIncreaseQty, btnDecreaseQty, btnRemoveCartItem, btnClearCart };

            int spacing = 10; 
            int totalSpacing = spacing * (btns.Length - 1);
            int btnWidth = (dgvCart.Width - totalSpacing) / btns.Length;

            int startX = dgvCart.Location.X;

            for (int i = 0; i < btns.Length; i++)
            {
                btns[i].Width = btnWidth;
                btns[i].Height = 40; 
                btns[i].BorderRadius = 6; 
                btns[i].Font = new Font("Be Vietnam Pro", 9.5F, FontStyle.Bold);
                btns[i].ForeColor = Color.White;
                btns[i].Cursor = Cursors.Hand;

                btns[i].Left = startX + (btnWidth + spacing) * i;
            }

            btnIncreaseQty.FillColor = Color.FromArgb(16, 185, 129);    
            btnDecreaseQty.FillColor = Color.FromArgb(245, 158, 11);    
            btnRemoveCartItem.FillColor = Color.FromArgb(239, 68, 68);  
            btnClearCart.FillColor = Color.FromArgb(185, 28, 28);        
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
