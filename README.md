# Nguyên Phát Furniture — Website Bán Nội Thất 3D, Chatbot & Trung tâm XML

Project môn **Công nghệ XML** xây dựng bằng **ASP.NET Core MVC (.NET 10, C#)**, **ADO.NET thuần** (`Microsoft.Data.SqlClient`, `MySqlConnector`), **Three.js (GLB)**, **Chatbot tư vấn theo CSDL**, và **12 bài thực hành XML**.

---

## 1. Kiến trúc thư mục

- `Models/Entities.cs`: Thực thể (`DanhMuc`, `SanPham`, `KhachHang`, `DonHang`, `ChiTietDonHang`, `TaiKhoan`) và các ViewModel.
- `Data/`:
  - `DbFactories.cs`, `Db.cs`: Tầng ADO.NET thuần dùng `DbConnection`, `DbCommand`, `DataTable`, parameterized query `@param` hỗ trợ cả SQL Server và MySQL.
  - `TableDefs.cs`, `TableService.cs`: Mô tả bảng, chuyển đổi `DataTable <-> XML` bằng LINQ to XML, so sánh dữ liệu và `Upsert` trong transaction.
  - `FurnitureRepository.cs`: Toàn bộ truy vấn nghiệp vụ bán nội thất.
- `Services/`:
  - `XmlDocumentService.cs`: Bài 1 & Bài 2 (`XmlDocument`, `XPath`, CRUD XML).
  - `XDocumentService.cs`: Bài 5 & Bài 6 (`XDocument`, `XElement`, LINQ to XML trên 4 tệp XML).
  - `DataXmlServices.cs`: Bài 3, 4, 7, 8, 9, 10, 11, 12 (`FOR XML`, `DataSet.WriteXml`/`ReadXml`, `XslCompiledTransform`, Live Search, Sync SQL Server ↔ XML ↔ MySQL, Báo cáo XML + XSLT).
  - `ChatbotService.cs`: Chatbot tư vấn dựa trên dữ liệu CSDL thực tế, hỗ trợ AI API qua User Secrets.
- `Controllers/`: `HomeController`, `SanPhamController`, `GioHangController`, `DonHangController`, `AdminController`, `ChatController`, `XmlController`.
- `wwwroot/`: CSS (`css/site.css`), JS (`js/site.js`, `js/viewer3d.js`, `js/chatbot.js`), Three.js (`lib/three/`), ảnh (`images/products/`), mô hình 3D (`models/`).
- `App_Data/`: Scripts SQL (`Scripts/SqlServer.sql`, `Scripts/MySql.sql`), mẫu (`Mau/SanPhamMau.xml`), XSLT (`Xslt/*.xslt`), XML & báo cáo sinh ra (`Xml/`, `Reports/`).

---

## 2. Cấu hình & Khởi tạo Cơ sở dữ liệu

### Bước 1: Kiểm tra chuỗi kết nối trong `appsettings.json`

```json
"Database": {
  "SqlServer": "Server=.\\MINHDAT;Database=NguyenPhatFurniture_XML;Trusted_Connection=True;TrustServerCertificate=True;",
  "MySql": "Server=localhost;Port=3306;Database=nguyenphat_furniture_xml;Uid=root;Pwd=;"
}
```
> Nếu máy bạn dùng SQL Server instance khác (vd `.\SQLEXPRESS` hoặc `(localdb)\MSSQLLocalDB`) hoặc MySQL `root` có mật khẩu, hãy cập nhật lại trong `appsettings.json`.

### Bước 2: Khởi tạo CSDL
- **Cách 1 (trên web):** Chạy ứng dụng rồi vào **Trung tâm XML → Bài 12** và bấm nút **Chạy SqlServer.sql** / **Chạy MySql.sql**.
- **Cách 2 (dòng lệnh / SSMS / Workbench):** Chạy trực tiếp 2 tệp `App_Data/Scripts/SqlServer.sql` và `App_Data/Scripts/MySql.sql`.

---

## 3. Chạy project

```bash
dotnet restore
dotnet build
dotnet run
```

Truy cập trình duyệt tại địa chỉ hiển thị trên terminal (mặc định `http://localhost:5015` hoặc `https://localhost:7057`).

### Tài khoản quản trị mặc định (`/Admin/Login`)
- **Admin:** `admin` / `admin123`
- **Nhân viên:** `nhanvien` / `nv123`

---

## 4. Cấu hình nâng cao (Tùy chọn)

### A. Cấu hình API Key cho Chatbot AI (nếu muốn dùng Gemini / OpenAI)
Không lưu API Key trong code hoặc JavaScript. Dùng **User Secrets**:
```bash
dotnet user-secrets init
dotnet user-secrets set "AiSettings:Provider" "Gemini"
dotnet user-secrets set "AiSettings:Model" "gemini-2.5-flash"
dotnet user-secrets set "AiSettings:ApiKey" "YOUR_API_KEY"
```
Khi chưa cấu hình API Key hoặc API gặp lỗi, Chatbot tự động chạy ở chế độ **tư vấn thông minh theo dữ liệu SQL Server thực tế**.

### B. Thay thế mô hình 3D thật (`.glb`)
Thư mục `wwwroot/models/` đã có sẵn 8 file `.glb` chuẩn glTF 2.0 để kiểm thử ngay. Để thay bằng mô hình chi tiết hơn (từ Sketchfab / Poly Pizza / Blender), chỉ cần chép file `.glb` vào `wwwroot/models/` hoặc tải trực tiếp trong **Quản trị → Sản phẩm → Sửa sản phẩm**.

---

## 5. Hướng dẫn kiểm tra 12 bài thực hành XML (`/Xml`)

1. **Bài 1 (`/Xml/Bai1`)**: Xem thống kê cây DOM `SanPham.xml` và chạy các truy vấn XPath.
2. **Bài 2 (`/Xml/Bai2`)**: Thêm, sửa, xóa, tìm kiếm sản phẩm trực tiếp trên `SanPham.xml` bằng `XmlDocument`.
3. **Bài 3 (`/Xml/Bai3`)**: Xuất `SanPham.xml` (`FOR XML PATH`) và `DataSet_NoiThat.xml` + `.xsd` (`DataSet.WriteXml`).
4. **Bài 4 (`/Xml/Bai4`)**: Đọc XML vào `DataSet.ReadXml()` và Upsert ngược vào SQL Server.
5. **Bài 5 (`/Xml/Bai5`)**: Quản lý, lọc theo danh mục, sắp xếp theo giá bằng `XDocument` & `XElement`.
6. **Bài 6 (`/Xml/Bai6`)**: Xem 6 truy vấn LINQ to XML kết hợp 4 tệp `SanPham.xml`, `DanhMuc.xml`, `DonHang.xml`, `ChiTietDonHang.xml`.
7. **Bài 7 (`/Xml/Bai7`)**: Tạo `SanPham.html` dạng card sản phẩm & `KhachHang.html`, mở xem trên trình duyệt.
8. **Bài 8 (`/Xml/Bai8` và ô tìm kiếm Header)**: Gõ từ khóa không dấu (vd `sofa`, `go soi`) để xem Live Search đọc XML qua Fetch API.
9. **Bài 9 (`/Xml/Bai9`)**: Chọn SQL Server hoặc MySQL + tên bảng để xuất và tải tệp XML.
10. **Bài 10 (`/Xml/Bai10`)**: Kiểm tra hợp lệ `SanPhamMau.xml` (thử xóa tên hoặc đặt giá âm để xem báo lỗi từng dòng) rồi nhập vào SQL Server.
11. **Bài 11 (`/Xml/Bai11`)**: Xem trước khác biệt & đồng bộ SQL Server → XML trung gian → MySQL kèm log chi tiết.
12. **Bài 12 (`/Xml/Bai12`)**: Khởi tạo CSDL và xuất `BaoCaoBanHang.xml` → `BaoCaoBanHang.html` qua `BaoCaoTemplate.xslt` (có nút in báo cáo).
