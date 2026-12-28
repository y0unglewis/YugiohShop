# Yugioh Shop Management System

Đồ án cá nhân đầu tiên có giao diện của mình, thực hiện trong môn **Lập trình Windows**.
Ứng dụng WinForms mô phỏng hệ thống quản lý cửa hàng thẻ bài: từ quản lý tồn kho đến bán hàng và theo dõi doanh thu.

Đây là dự án học tập, không phải phần mềm thanh toán hoặc hệ thống POS production. Giao diện WinForms gốc được giữ lại trong đợt bảo trì.

## Tính năng

- Đăng nhập, đổi mật khẩu, phân quyền admin/staff trên giao diện.
- Dashboard: doanh thu, đơn hàng, lượng tồn, khách hàng mới và cảnh báo tồn kho thấp.
- Quản lý sản phẩm, phân loại và variant theo độ hiếm; tạo barcode CODE-128.
- Quản lý khách hàng, tích điểm và đổi điểm khi thanh toán.
- Giỏ hàng, thanh toán tiền mặt; mô phỏng QR không dùng tài khoản thanh toán thật.
- Lịch sử hóa đơn, in/in lại hóa đơn, thống kê doanh thu/lợi nhuận và xuất Excel.

## Công nghệ

| Thành phần | Công nghệ |
| --- | --- |
| Desktop | C#, .NET 8, Windows Forms, Guna UI2 |
| Database | Microsoft SQL Server (Microsoft.Data.SqlClient) |
| Biểu đồ | ScottPlot |
| Excel | ClosedXML |
| Barcode / QR demo | ZXing.Net |

## Cài đặt và chạy thử

### 1. Chuẩn bị

- Windows 10/11, Visual Studio 2022 với workload **.NET desktop development** và .NET 8 SDK.
- SQL Server 2017+ (có thể dùng Express/LocalDB phù hợp) và công cụ chạy SQL, ví dụ SSMS.
- Font Be Vietnam Pro là tùy chọn để hiển thị gần thiết kế gốc.

### 2. Khởi tạo database

Clone repo và mở `YugiohShop.sln`. Tạo database **mới, riêng để demo**, ví dụ `YugiohShopDemo`. Chọn đúng database rồi chạy [database/schema.sql](database/schema.sql) để tạo bảng và một ít sản phẩm giả lập.

Nếu đã có database của đồ án cũ, **sao lưu rồi thử trên bản sao** trước; không chạy schema mới đè lên dữ liệu. Kiểm tra [database/migrate-existing.sql](database/migrate-existing.sql) để bổ sung snapshot của variant khi bán và mở rộng cột mật khẩu nếu cần. Schema được dựng lại từ source hiện có, không phải bản dump gốc; các database cũ có thể cần điều chỉnh riêng.

### 3. Cấu hình kết nối và tạo admin

Trong Windows PowerShell (chỉ ví dụ cho SQL Server Express cục bộ, xác thực Windows):

```powershell
$env:YUGIOHSHOP_CONNECTION_STRING = 'Server=.\SQLEXPRESS;Database=YugiohShopDemo;Integrated Security=True;Encrypt=True;TrustServerCertificate=True'
.\scripts\New-DemoAdmin.ps1 -Username admin
```

Script yêu cầu nhập mật khẩu cục bộ, không có mật khẩu mặc định trong repo. Đổi tên instance/database cho phù hợp. Chỉ dùng `TrustServerCertificate=True` với môi trường phát triển cục bộ mà bạn tin cậy; triển khai khác cần chứng chỉ hợp lệ. Không commit chuỗi kết nối thực tế.

Từ **cùng cửa sổ PowerShell**:

```powershell
dotnet restore YugiohShop.sln
dotnet run --project YugiohShop/YugiohShop.csproj
```

Hoặc cấu hình biến môi trường cho phiên chạy Visual Studio và mở solution. `DbConfig.cs` cũ đã được thay thế bằng cấu hình từ biến môi trường; file local cũ vẫn được ignore.

### 4. Mô phỏng QR (tùy chọn)

Mặc định QR bị tắt. Chỉ trên database demo:

```powershell
$env:YUGIOHSHOP_ENABLE_DEMO_QR = '1'
dotnet run --project YugiohShop/YugiohShop.csproj
```

QR chỉ chứa mã demo ngẫu nhiên, không phải QR ngân hàng. Xác nhận mô phỏng vẫn ghi dữ liệu hóa đơn và trừ kho/điểm trên database được cấu hình; dùng database thử nghiệm riêng. Không kết nối PayOS, không cần key và không gọi dịch vụ QR bên ngoài. Đơn demo được đánh dấu trong lịch sử và hóa đơn.

## Kiểm thử

```powershell
dotnet run --project tests/LogicTests/LogicTests.csproj
dotnet build YugiohShop.sln -c Release
# Yêu cầu SQL Server Express LocalDB (MSSQLLocalDB).
dotnet run --project tests/DatabaseTests/DatabaseTests.csproj -c Release
```

Các kiểm thử logic không cần SQL Server: tính tổng/điểm/giảm giá, xác minh hash mật khẩu.

Database integration tests chạy trên SQL Server Express LocalDB, dùng database ngẫu nhiên riêng rồi tự dọn dẹp; không sử dụng connection string của cửa hàng. Bộ test bao gồm schema/seed, ràng buộc, checkout thật, rollback, cạnh tranh tồn kho, lưu lịch sử variant và migration lặp lại trên schema legacy giả lập. Windows CI chạy cả hai bộ test và build ứng dụng. Đây không phải kiểm thử GUI hay xác nhận migration trên bản backup gốc. Xem [checklist kiểm thử thủ công](docs/manual-test-checklist.md) cho WinForms + SQL Server.

## Bảo mật và giới hạn

- Mật khẩu mới được hash bằng PBKDF2-SHA256 với salt ngẫu nhiên. Tài khoản plaintext cũ được nâng cấp khi đăng nhập thành công; đổi mật khẩu cũ, đặc biệt nếu đã dùng ở nơi khác.
- Không cung cấp dữ liệu khách hàng thật, chuỗi kết nối hay khóa thanh toán trong repo.
- Các key thanh toán từng tồn tại trong lịch sử Git cần được thu hồi/thay mới tại nhà cung cấp. Xem [SECURITY.md](SECURITY.md).
- Phân quyền WinForms là hỗ trợ nghiệp vụ demo, không phải lớp bảo mật cho máy khách không đáng tin cậy. Ứng dụng kết nối trực tiếp SQL Server, không nên phơi database hoặc dùng cho thanh toán thật.
- Doanh thu/lợi nhuận báo cáo là tổng sau giảm giá trừ giá vốn; chưa bao gồm các chi phí vận hành. Dữ liệu demo được tính cùng dữ liệu bán hàng nên chỉ dùng DB riêng.

## Ghi chú

Dự án cá nhân phục vụ học tập. Yugioh và tài sản thương hiệu tương ứng thuộc về chủ sở hữu của chúng; repo không phải sản phẩm chính thức.
