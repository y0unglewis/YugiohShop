using Microsoft.Data.SqlClient;

namespace YugiohShop
{
    // Database transaction shared by WinForms and the SQL Server integration tests.
    internal static class CheckoutRepository
    {
        internal static int Save(string connectionString, int userId, int? selectedCustomerId,
            string? currentCustomerName, string? currentCustomerPhone,
            IReadOnlyList<CartItem> cart, CheckoutTotals totals, bool isQR)
        {
            var (subTotal, manualDiscount, usedPoints, finalTotal, earnedPoints) = totals;
            if (cart.Count == 0 || cart.Any(item => item.Quantity <= 0 || item.SellPrice < 0 ||
                item.CostPrice < 0 || item.SellPrice != decimal.Truncate(item.SellPrice)) ||
                cart.Sum(item => item.LineTotal) != subTotal ||
                subTotal < 0 || manualDiscount < 0 || usedPoints < 0 || earnedPoints < 0 ||
                finalTotal < 0 || finalTotal != subTotal - manualDiscount - usedPoints ||
                (!selectedCustomerId.HasValue && (usedPoints != 0 || earnedPoints != 0)))
                throw new InvalidOperationException("Dữ liệu thanh toán không hợp lệ.");

            decimal pointDiscount = usedPoints;
            using var conn = new SqlConnection(connectionString);
            conn.Open();
            using var tran = conn.BeginTransaction();
            using (var userCheck = new SqlCommand("SELECT COUNT(*) FROM Users WHERE UserId=@id AND IsActive=1", conn, tran))
            {
                userCheck.Parameters.AddWithValue("@id", userId);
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
            cmdInvoice.Parameters.AddWithValue("@UserId", userId);
            cmdInvoice.Parameters.AddWithValue("@CustomerName", (object?)currentCustomerName ?? DBNull.Value);
            cmdInvoice.Parameters.AddWithValue("@CustomerPhone", (object?)currentCustomerPhone ?? DBNull.Value);
            cmdInvoice.Parameters.AddWithValue("@SubTotal", subTotal);
            cmdInvoice.Parameters.AddWithValue("@Discount", manualDiscount + pointDiscount);
            cmdInvoice.Parameters.AddWithValue("@Total", finalTotal);
            cmdInvoice.Parameters.AddWithValue("@PointsEarned", earnedPoints);
            cmdInvoice.Parameters.AddWithValue("@Note", isQR ? "Thanh toán QR demo" : "Thanh toán Tiền mặt");

            int saleId = Convert.ToInt32(cmdInvoice.ExecuteScalar());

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
                    throw new InvalidOperationException($"'{item.Name} - {item.Rarity}' không đủ tồn kho hoặc giá/trạng thái đã thay đổi! Vui lòng cập nhật giỏ.");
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
            return saleId;
        }
    }
}
