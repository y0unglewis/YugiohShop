# Checklist hồi quy (Windows + SQL Server)

Dùng bản sao dữ liệu hoặc database mới từ `database/schema.sql`. Không dùng dữ liệu khách hàng thật. Các mục dưới đây cần được thực hiện trên Windows; không phải báo cáo kết quả đã chạy.

| Mục | Thao tác | Kỳ vọng |
| --- | --- | --- |
| Khởi động | Clone sạch, cấu hình kết nối, chạy app | Form login mở, icon hiển thị, không cần đường dẫn ổ D cố định |
| Đăng nhập | Sai mật khẩu; username chứa dấu nháy; tài khoản bị khóa | Không đăng nhập, không gây lỗi SQL |
| Mật khẩu | Đăng nhập tài khoản legacy rồi đổi mật khẩu | Login hợp lệ nâng cấp hash; mật khẩu cũ không còn dùng được sau đổi |
| Quyền | Đăng nhập admin và staff | Staff không mở sản phẩm, dashboard hoặc thống kê |
| Đăng xuất | Đăng nhập/đăng xuất nhiều lần | Quay lại cùng form login, không tạo thêm form ẩn |
| Variant | Thêm Common và Ultra Rare cùng sản phẩm; chọn dòng thứ hai, tăng/giảm/xóa | Chỉ biến thể đã chọn thay đổi |
| Kho | Mở hai phiên, checkout cùng variant còn 1 đơn vị | Một đơn thành công; đơn còn lại bị từ chối và không để dữ liệu dở dang |
| Giá | Đổi giá hoặc trạng thái sản phẩm sau khi đưa vào giỏ | Checkout từ chối thay vì bán theo giá cũ |
| Sản phẩm | Sửa sản phẩm đang có variant; nhập chữ, âm hoặc stock lẻ | Giữ ID của variant cũ; từ chối giá/kho không hợp lệ |
| Cạnh tranh tồn kho | Mở form sửa sản phẩm, bán hàng ở phiên khác rồi lưu form cũ | Từ chối lưu thay vì ghi đè tồn kho |
| Khách hàng | Tìm khách A, chỉnh ô số điện thoại sang B, không tìm lại | Không còn dùng điểm của A |
| Điểm | Thử đổi vượt số dư và đổi điểm ở hai phiên | Không âm điểm; cập nhật hóa đơn, kho và giao dịch điểm nhất quán |
| Giảm giá | Nhập giảm giá âm, không hợp lệ hoặc vượt tổng | Không chấp nhận checkout |
| QR | Không bật env QR; bật demo và hủy; xác nhận demo | Không có thanh toán thật; chỉ xác nhận demo mới lưu đơn gắn note QR demo |
| In | Mô phỏng máy in lỗi sau khi lưu | Đơn đã lưu một lần; có thể in lại trong lịch sử |
| Lịch sử | Tìm số hóa đơn, lọc tiền mặt, QR cũ và QR demo | Đúng đơn và đúng loại thanh toán, snapshot tên/variant hiện đúng |
| Báo cáo | Tạo hóa đơn có nhiều dòng, giảm giá và điểm | Doanh thu ngày bằng tổng cuối hóa đơn, giá vốn mỗi dòng chỉ tính một lần |
| Excel | Xuất thống kê và hóa đơn | File mở được, số tiền và khoảng ngày đúng |

Nếu test trên database legacy, không thể suy ra variant cũ từ hóa đơn chưa từng lưu thông tin đó. Kiểm tra schema, constraints và backup trước.
