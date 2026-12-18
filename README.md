# 🌿 Website Bán Nông Sản Trực Tuyến (Ứng dụng Công nghệ XML)

> **Đồ án môn học:** Công nghệ XML  
> **Lớp:** 126CNX02 — **Nhóm:** 15  
> **Giảng viên hướng dẫn:** Thầy Ngô Lê Quân  
> **Kho lưu trữ:** `https://github.com/GiangNguyen123-code/He_Thong_Nong_San_Sach_XML.git`

---

## 👥 Thành viên thực hiện & Phân công

| Thành viên | Vai trò | Tỷ lệ | Nhiệm vụ chính |
| :--- | :---: | :---: | :--- |
| **Nguyễn Đỗ Hữu Giang** | Nhóm trưởng | 60% | Kiến trúc ASP.NET Core MVC, SQL Server ↔ XML synchronization, XSD validation, XSLT reports, XPath engine, RSS 2.0, Chatbot XML, trang Admin & XML Studio |
| **Đoàn Ngọc Tường** | Thành viên | 40% | Thiết kế giao diện UI/UX, các trang khách hàng (Trang chủ, Chi tiết, Tin tức, Hồ sơ, Giỏ hàng), kiểm thử & viết báo cáo |

---

## 🚀 Công nghệ sử dụng

- **Backend:** ASP.NET Core MVC (C#), LINQ to XML (`XDocument`, `XElement`), `XmlSchemaSet`, `XslCompiledTransform`
- **Database:** Microsoft SQL Server
- **Công nghệ XML cốt lõi:**
  - **XML:** Lưu trữ & đồng bộ dữ liệu song song với SQL Server (`DanhMuc.xml`, `NongSan.xml`, `DonHang.xml`, `TinTuc.xml`, `TaiKhoan.xml`, `GioHang.xml`, `ChatbotFAQ.xml`)
  - **XSD (XML Schema Definition):** Kiểm định cấu trúc & ràng buộc dữ liệu (bắt lỗi chi tiết tới từng Dòng / Cột)
  - **XSLT:** Biến đổi dữ liệu XML sang báo cáo HTML & in PDF (`DanhSachNongSan.xslt`, `ChiTietDonHang.xslt`, `DanhSachTinTuc.xslt`)
  - **XPath:** Lọc và tìm kiếm sản phẩm trực tiếp trên `NongSan.xml` (hỗ trợ tìm kiếm tiếng Việt không phân biệt hoa/thường bằng `translate()`)
  - **RSS 2.0:** Cung cấp nguồn cấp tin tức & nông sản mới tại endpoint `/rss` (`application/rss+xml; charset=utf-8`)
- **Frontend:** HTML5, CSS3, JavaScript, Bootstrap, Razor Views (`.cshtml`)

---

## ✨ Các tính năng nổi bật

### 1. Dành cho Khách hàng
- **Trang chủ (`/`):** Phân loại 5 danh mục đặc sản vùng miền (`DM01`–`DM05`), thanh trượt sản phẩm bán chạy & đang bán đồng bộ từ `NongSan.xml`.
- **Danh sách Nông sản (`/NongSan`):** Tìm kiếm & lọc trực tiếp trên XML bằng **XPath**, hiển thị ngay biểu thức XPath đang thực thi.
- **Chi tiết sản phẩm (`/NongSan/Details/{id}`):** Xem tồn kho, xuất xứ, đơn vị tính và xuất nhanh phiếu **XSLT**.
- **Chatbot tư vấn cục bộ (XML-based):** Tra cứu câu hỏi thường gặp từ `ChatbotFAQ.xml` và truy vấn giá bán/tồn kho thực tế từ `NongSan.xml`.
- **Tin tức & RSS Feed (`/TinTuc`, `/TinTuc/RssFeed`, `/rss`):** Đọc tin nông nghiệp sạch từ `TinTuc.xml` và nguồn cấp chuẩn **RSS 2.0** bằng LINQ to XML.
- **Tài khoản, Giỏ hàng & Đặt hàng:**
  - Đăng ký/Đăng nhập đồng bộ `TaiKhoan.xml` đạt chuẩn XSD.
  - Giỏ hàng lưu riêng theo `TenDangNhap` trong `GioHang.xml` & Session.
  - Đặt hàng tự động kiểm định `DonHang.xsd` → lưu SQL Server → trừ tồn kho → đồng bộ `DonHang.xml`.
  - Xem & in **Hóa đơn XSLT** trực tiếp từ `DonHang.xml` qua `ChiTietDonHang.xslt`.
  - Hủy đơn ở trạng thái `ChoXacNhan` tự động hoàn lại tồn kho và đồng bộ XML.

### 2. Trung tâm XML Studio (`/XmlStudio`)
- So sánh song song nội dung file **XML** và lược đồ kiểm định **XSD**.
- **Test XSD:** Nút chèn dữ liệu XML lỗi mẫu (giá âm, rỗng mã...) để minh họa `XmlSchemaSet` bắt lỗi chi tiết theo từng **Dòng / Cột** và chặn nhập dữ liệu lỗi vào SQL Server.
- Đồng bộ toàn bộ **6 bảng** từ **SQL Server → XML** (`wwwroot/xml_data/`) chỉ với 1 cú nhấp chuột.
- Kết xuất báo cáo HTML/PDF bằng **XSLT** có truyền tham số `<xsl:param>`.

### 3. Trang Quản trị (`/Admin`)
- Dashboard thống kê tổng quan.
- Quản lý CRUD đầy đủ 5 phân hệ: **Danh mục, Nông sản, Đơn hàng, Tin tức, Tài khoản**.
- Mọi thao tác thêm/sửa/xóa trên Admin đều tự động đồng bộ ngay lập tức ra các tệp XML tương ứng.

---

## 📂 Cấu trúc thư mục chính

```text
WebBanNongSanXML/
├── Controllers/       # Các Controller MVC (Home, NongSan, TinTuc, TaiKhoan, GioHang, DonHang, XmlStudio, Admin)
├── Models/            # Entity & ViewModel
├── Services/          # Xử lý đồng bộ SQL Server ↔ XML, kiểm định XSD, XPath & XSLT
├── Views/             # Giao diện Razor (.cshtml)
├── wwwroot/
│   ├── xml_data/      # Nơi lưu trữ các tệp .xml, .xsd, .xslt
│   └── ...            # CSS, JS, hình ảnh
├── database.sql       # Script khởi tạo cơ sở dữ liệu SQL Server
└── Program.cs         # Cấu hình ứng dụng ASP.NET Core MVC
