-- ============================================================================
-- ĐỒ ÁN MÔN CÔNG NGHỆ XML: WEBSITE BÁN NÔNG SẢN TRỰC TUYẾN
-- Nhóm 15 - Lớp 126CNX02 (Trường ĐH Sư phạm Kỹ thuật - ĐH Đà Nẵng)
-- Thành viên: Nguyễn Đỗ Hữu Giang (2415053122312) & Đoàn Ngọc Tường (2415053122348)
-- GVHD: Thầy Ngô Lê Quân
-- ============================================================================

IF NOT EXISTS (SELECT name FROM sys.databases WHERE name = N'DB_BanNongSanXML')
BEGIN
    CREATE DATABASE [DB_BanNongSanXML];
END
GO

USE [DB_BanNongSanXML];
GO

-- 1. Bảng DanhMuc
IF OBJECT_ID(N'dbo.DanhMuc', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.DanhMuc (
        MaDM NVARCHAR(20) PRIMARY KEY,
        TenDM NVARCHAR(100) NOT NULL,
        MoTa NVARCHAR(500) NULL
    );
END
GO

-- 2. Bảng NongSan
IF OBJECT_ID(N'dbo.NongSan', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.NongSan (
        MaNS NVARCHAR(20) PRIMARY KEY,
        TenNS NVARCHAR(150) NOT NULL,
        MaDM NVARCHAR(20) NOT NULL,
        DonViTinh NVARCHAR(50) NOT NULL,
        GiaBan DECIMAL(18, 0) NOT NULL CHECK (GiaBan > 0),
        SoLuongTon INT NOT NULL CHECK (SoLuongTon >= 0),
        XuatXu NVARCHAR(100) NOT NULL,
        MoTa NVARCHAR(MAX) NULL,
        HinhAnh NVARCHAR(300) NULL,
        LuotBan INT NOT NULL DEFAULT 0 CHECK (LuotBan >= 0),
        DangBan BIT NOT NULL DEFAULT 1,
        CONSTRAINT FK_NongSan_DanhMuc FOREIGN KEY (MaDM) REFERENCES dbo.DanhMuc(MaDM)
    );
END
GO

-- 3. Bảng TaiKhoan
IF OBJECT_ID(N'dbo.TaiKhoan', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.TaiKhoan (
        TenDangNhap NVARCHAR(50) PRIMARY KEY,
        MatKhau NVARCHAR(100) NOT NULL,
        HoTen NVARCHAR(120) NOT NULL,
        Email NVARCHAR(120) NOT NULL,
        SDT NVARCHAR(20) NOT NULL,
        DiaChi NVARCHAR(300) NULL,
        Quyen NVARCHAR(20) NOT NULL DEFAULT N'KhachHang' CHECK (Quyen IN (N'Admin', N'KhachHang'))
    );
END
GO

-- 4. Bảng DonHang
IF OBJECT_ID(N'dbo.DonHang', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.DonHang (
        MaDH NVARCHAR(20) PRIMARY KEY,
        TenDangNhap NVARCHAR(50) NOT NULL,
        NgayDat DATETIME NOT NULL DEFAULT GETDATE(),
        TongTien DECIMAL(18, 0) NOT NULL CHECK (TongTien >= 0),
        DiaChiGiao NVARCHAR(300) NOT NULL,
        TrangThai NVARCHAR(30) NOT NULL DEFAULT N'ChoXacNhan'
            CHECK (TrangThai IN (N'ChoXacNhan', N'DangGiao', N'HoanThanh', N'DaHuy')),
        CONSTRAINT FK_DonHang_TaiKhoan FOREIGN KEY (TenDangNhap) REFERENCES dbo.TaiKhoan(TenDangNhap)
    );
END
GO

-- 5. Bảng ChiTietDonHang
IF OBJECT_ID(N'dbo.ChiTietDonHang', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.ChiTietDonHang (
        MaDH NVARCHAR(20) NOT NULL,
        MaNS NVARCHAR(20) NOT NULL,
        SoLuong INT NOT NULL CHECK (SoLuong > 0),
        DonGia DECIMAL(18, 0) NOT NULL CHECK (DonGia > 0),
        ThanhTien DECIMAL(18, 0) NOT NULL CHECK (ThanhTien > 0),
        CONSTRAINT PK_ChiTietDonHang PRIMARY KEY (MaDH, MaNS),
        CONSTRAINT FK_ChiTietDonHang_DonHang FOREIGN KEY (MaDH) REFERENCES dbo.DonHang(MaDH) ON DELETE CASCADE,
        CONSTRAINT FK_ChiTietDonHang_NongSan FOREIGN KEY (MaNS) REFERENCES dbo.NongSan(MaNS)
    );
END
GO

-- 6. Bảng TinTuc
IF OBJECT_ID(N'dbo.TinTuc', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.TinTuc (
        MaTin NVARCHAR(20) PRIMARY KEY,
        TieuDe NVARCHAR(250) NOT NULL,
        TomTat NVARCHAR(500) NOT NULL,
        NoiDung NVARCHAR(MAX) NOT NULL,
        NgayDang DATETIME NOT NULL DEFAULT GETDATE(),
        HinhAnh NVARCHAR(300) NULL
    );
END
GO

-- ============================================================================
-- DỮ LIỆU MẪU PHONG PHÚ VỀ NÔNG SẢN VIỆT NAM (CHỈ CHÈN KHI BẢNG TRỐNG)
-- ============================================================================

IF NOT EXISTS (SELECT 1 FROM dbo.DanhMuc)
BEGIN
    INSERT INTO dbo.DanhMuc (MaDM, TenDM, MoTa) VALUES
    (N'DM01', N'Rau củ Đà Lạt', N'Rau củ quả sạch canh tác chuẩn VietGAP & hữu cơ tại cao nguyên Đà Lạt - Lâm Đồng.'),
    (N'DM02', N'Trái cây miền Tây', N'Trái cây miệt vườn tươi ngon chín cây từ Tiền Giang, Bến Tre, Cần Thơ, Vĩnh Long.'),
    (N'DM03', N'Gạo & Ngũ cốc đặc sản', N'Các loại gạo thơm thượng hạng Việt Nam như Gạo ST25 Sóc Trăng, Gạo nếp cái hoa vàng.'),
    (N'DM04', N'Cà phê & Trà Tây Nguyên', N'Cà phê hạt rang mộc nguyên chất Cầu Đất, Buôn Ma Thuột và trà Ô Long Bảo Lộc.'),
    (N'DM05', N'Đặc sản vùng miền & Mật ong', N'Mật ong hoa cà phê nguyên chất Đắk Lắk, hạt điều rang củi Bình Phước, macca Đắk Nông.');
END
GO

IF NOT EXISTS (SELECT 1 FROM dbo.NongSan)
BEGIN
    INSERT INTO dbo.NongSan (MaNS, TenNS, MaDM, DonViTinh, GiaBan, SoLuongTon, XuatXu, MoTa, HinhAnh, LuotBan, DangBan) VALUES
    (N'NS01', N'Dâu Tây New Zealand Đà Lạt', N'DM01', N'Hộp 500g', 165000, 45, N'Đà Lạt, Lâm Đồng',
     N'Dâu tây giống New Zealand trồng giá thể trong nhà kính chuẩn VietGAP tại Đà Lạt. Quả to đều, màu đỏ tươi, vị ngọt thanh giòn mọng, thu hoạch sáng sớm mỗi ngày.',
     N'/images/products/dau-tay-dalat.svg', 312, 1),

    (N'NS02', N'Cà Chua Bi Hữu Cơ Đà Lạt', N'DM01', N'Hộp 500g', 48000, 80, N'Đà Lạt, Lâm Đồng',
     N'Cà chua bi chùm chín mọng trồng hoàn toàn bằng phân hữu cơ vi sinh, không thuốc bảo vệ thực vật, thích hợp ăn sống, làm salad và ép nước.',
     N'/images/products/ca-chua-bi.svg', 195, 1),

    (N'NS03', N'Bông Cải Xanh Baby Đà Lạt', N'DM01', N'Kg', 55000, 65, N'Đơn Dương, Lâm Đồng',
     N'Bông cải xanh tươi giòn, giàu vitamin C và chất xơ, thu hoạch tại nông trại Đơn Dương và bảo quản lạnh xuyên suốt đến tay người tiêu dùng.',
     N'/images/products/bong-cai-xanh.svg', 160, 1),

    (N'NS04', N'Khoai Lang Mật Tà Nung', N'DM01', N'Kg', 38000, 120, N'Tà Nung, Đà Lạt',
     N'Khoai lang mật trồng trên đất đỏ bazan Tà Nung, khi nướng chảy mật vàng óng, vị ngọt đậm và bùi thơm đặc trưng.',
     N'/images/products/khoai-lang-mat.svg', 240, 1),

    (N'NS05', N'Sầu Riêng Ri6 Cơm Vàng Hạt Lép', N'DM02', N'Kg', 145000, 35, N'Cai Lậy, Tiền Giang',
     N'Sầu riêng Ri6 chín cây tự nhiên tại vườn Cai Lậy - Tiền Giang. Múi to dày cơm, màu vàng nghệ bắt mắt, vị ngọt béo đậm đà, hương thơm ngào ngạt.',
     N'/images/products/sau-rieng-ri6.svg', 428, 1),

    (N'NS06', N'Xoài Cát Hòa Lộc Loại 1', N'DM02', N'Kg', 85000, 70, N'Cái Bè, Tiền Giang',
     N'Xoài cát Hòa Lộc chính gốc Cái Bè, trọng lượng 450-600g/quả. Thịt xoài vàng tươi, mịn không xơ, hương thơm dịu và ngọt đậm.',
     N'/images/products/xoai-cat-hoa-loc.svg', 275, 1),

    (N'NS07', N'Bưởi Da Xanh Ruột Hồng Bến Tre', N'DM02', N'Quả (1.3-1.5kg)', 72000, 90, N'Châu Thành, Bến Tre',
     N'Bưởi da xanh Bến Tre đạt chuẩn xuất khẩu, vỏ mỏng, tép bưởi hồng đều mọng nước, vị ngọt thanh không hạt, giàu dinh dưỡng.',
     N'/images/products/buoi-da-xanh.svg', 310, 1),

    (N'NS08', N'Dừa Xiêm Xanh Gọt Trọc Bến Tre', N'DM02', N'Chục (10 quả)', 135000, 50, N'Giồng Trôm, Bến Tre',
     N'Dừa xiêm xanh Bến Tre chính hiệu, nước ngọt mát tự nhiên, đã được gọt sẵn sạch sẽ tiện lợi để bảo quản lạnh.',
     N'/images/products/dua-xiem-xanh.svg', 188, 1),

    (N'NS09', N'Gạo ST25 Ông Cua Chính Hãng', N'DM03', N'Túi 5kg', 195000, 150, N'Sóc Trăng',
     N'Gạo ST25 giống lúa thơm đặc sản Sóc Trăng từng đạt giải Gạo ngon nhất thế giới. Hạt gạo dài trắng trong, cơm dẻo thơm hương lá dứa và cốm non, để nguội vẫn mềm.',
     N'/images/products/gao-st25.svg', 520, 1),

    (N'NS10', N'Gạo Nếp Cái Hoa Vàng Kinh Môn', N'DM03', N'Túi 2kg', 78000, 85, N'Hải Dương',
     N'Gạo nếp cái hoa vàng vụ mùa, hạt tròn mẩy, nấu xôi dẻo bóng thơm lừng, rất thích hợp cho các dịp lễ Tết và món ăn truyền thống.',
     N'/images/products/gao-nep.svg', 142, 1),

    (N'NS11', N'Cà Phê Arabica Cầu Đất Rang Mộc', N'DM04', N'Gói 500g', 185000, 60, N'Cầu Đất, Lâm Đồng',
     N'100% hạt Arabica tuyển chọn độ cao 1.600m tại Cầu Đất, chế biến ướt (Washed) và rang mộc mức vừa, mang hương hoa trái cây và hậu vị ngọt thanh.',
     N'/images/products/caphe-arabica.svg', 265, 1),

    (N'NS12', N'Cà Phê Robusta Honey Buôn Ma Thuột', N'DM04', N'Gói 500g', 140000, 95, N'Buôn Ma Thuột, Đắk Lắk',
     N'Cà phê Robusta chín đỏ hái lựa tay, sơ chế mật ong (Honey Process) giữ trọn độ đậm đà, hậu vị sô-cô-la caramel chuẩn gu pha phin Việt Nam.',
     N'/images/products/caphe-robusta.svg', 340, 1),

    (N'NS13', N'Trà Ô Long Thượng Hạng Bảo Lộc', N'DM04', N'Hộp 200g', 160000, 55, N'Bảo Lộc, Lâm Đồng',
     N'Búp trà Ô Long 1 tôm 2 lá thu hái buổi sớm trên cao nguyên Bảo Lộc, nước trà vàng xanh trong trẻo, hương lan thoang thoảng và hậu vị ngọt sâu.',
     N'/images/products/tra-olong.svg', 178, 1),

    (N'NS14', N'Mật Ong Hoa Cà Phê Nguyên Chất', N'DM05', N'Chai 500ml', 155000, 75, N'Krông Pắc, Đắk Lắk',
     N'Mật ong nguyên chất 100% thu hoạch đúng mùa hoa cà phê nở rộ tại Tây Nguyên, màu vàng hổ phách, sánh đặc, không pha đường và không chất bảo quản.',
     N'/images/products/mat-ong-tay-nguyen.svg', 290, 1),

    (N'NS15', N'Hạt Điều Rang Củi Vỏ Lụa Bình Phước', N'DM05', N'Hộp 500g', 175000, 60, N'Bù Đăng, Bình Phước',
     N'Hạt điều loại A+ cỡ đại trồng tại Bình Phước, rang củi thủ công cùng muối biển tạo độ giòn rụm, vị béo bùi tự nhiên.',
     N'/images/products/hat-dieu.svg', 215, 1);
END
GO

IF NOT EXISTS (SELECT 1 FROM dbo.TaiKhoan)
BEGIN
    INSERT INTO dbo.TaiKhoan (TenDangNhap, MatKhau, HoTen, Email, SDT, DiaChi, Quyen) VALUES
    (N'admin', N'123456', N'Nguyễn Đỗ Hữu Giang', N'giang.ndh@ute.udn.vn', N'0905122312', N'48 Cao Thắng, Hải Châu, Đà Nẵng', N'Admin'),
    (N'admin2', N'123456', N'Đoàn Ngọc Tường', N'tuong.dn@ute.udn.vn', N'0905122348', N'48 Cao Thắng, Hải Châu, Đà Nẵng', N'Admin'),
    (N'khachhang1', N'123456', N'Trần Minh Anh', N'minhanh.tran@gmail.com', N'0914567890', N'120 Nguyễn Văn Linh, Hải Châu, Đà Nẵng', N'KhachHang'),
    (N'khachhang2', N'123456', N'Lê Quốc Bảo', N'quocbao.le@gmail.com', N'0935678901', N'25 Ngô Quyền, Sơn Trà, Đà Nẵng', N'KhachHang');
END
GO

IF NOT EXISTS (SELECT 1 FROM dbo.DonHang)
BEGIN
    INSERT INTO dbo.DonHang (MaDH, TenDangNhap, NgayDat, TongTien, DiaChiGiao, TrangThai) VALUES
    (N'DH001', N'khachhang1', '2026-11-28T09:15:00', 555000, N'120 Nguyễn Văn Linh, Hải Châu, Đà Nẵng', N'HoanThanh'),
    (N'DH002', N'khachhang2', '2026-12-01T14:30:00', 485000, N'25 Ngô Quyền, Sơn Trà, Đà Nẵng', N'DangGiao'),
    (N'DH003', N'khachhang1', '2026-12-04T10:20:00', 360000, N'120 Nguyễn Văn Linh, Hải Châu, Đà Nẵng', N'ChoXacNhan'),
    (N'DH004', N'khachhang2', '2026-12-02T16:45:00', 175000, N'25 Ngô Quyền, Sơn Trà, Đà Nẵng', N'DaHuy');
END
GO

IF NOT EXISTS (SELECT 1 FROM dbo.ChiTietDonHang)
BEGIN
    INSERT INTO dbo.ChiTietDonHang (MaDH, MaNS, SoLuong, DonGia, ThanhTien) VALUES
    (N'DH001', N'NS09', 2, 195000, 390000),
    (N'DH001', N'NS01', 1, 165000, 165000),
    (N'DH002', N'NS05', 2, 145000, 290000),
    (N'DH002', N'NS09', 1, 195000, 195000),
    (N'DH003', N'NS11', 1, 185000, 185000),
    (N'DH003', N'NS15', 1, 175000, 175000),
    (N'DH004', N'NS15', 1, 175000, 175000);
END
GO

IF NOT EXISTS (SELECT 1 FROM dbo.TinTuc)
BEGIN
    INSERT INTO dbo.TinTuc (MaTin, TieuDe, TomTat, NoiDung, NgayDang, HinhAnh) VALUES
    (N'TIN01',
     N'Gạo ST25 Sóc Trăng tiếp tục khẳng định vị thế gạo ngon hàng đầu thế giới',
     N'Giống gạo thơm đặc sản do kỹ sư Hồ Quang Cua lai tạo tiếp tục chinh phục người tiêu dùng trong và ngoài nước nhờ quy trình canh tác lúa - tôm bền vững.',
     N'Gạo ST25 là kết tinh của hơn 20 năm nghiên cứu lai tạo tại vùng đất Sóc Trăng. Nhờ được canh tác luân canh trên nền đất nuôi tôm sinh thái, cây lúa hấp thụ nguồn dinh dưỡng tự nhiên dồi dào và hạn chế tối đa phân bón hóa học. Hạt gạo ST25 dài, trắng trong, không bạc bụng; khi nấu tỏa hương thơm dịu nhẹ của lá dứa hòa quyện cốm non, hạt cơm dẻo ráo và giữ được độ mềm ngon ngay cả khi để nguội. Tại hệ thống Nông Sản Việt XML, mỗi túi gạo đều có mã truy xuất nguồn gốc rõ ràng và được đồng bộ minh bạch qua chuẩn dữ liệu XML.',
     '2026-12-01T08:00:00', N'/images/news/tin-gao-st25.svg'),

    (N'TIN02',
     N'Hành trình rau củ sạch Đà Lạt đạt chuẩn VietGAP từ nông trại đến bàn ăn',
     N'Quy trình trồng trọt trong nhà kính công nghệ cao kết hợp tưới nhỏ giọt Israel giúp rau củ Đà Lạt giữ trọn độ tươi giòn và an toàn tuyệt đối.',
     N'Đà Lạt với khí hậu ôn hòa quanh năm là thủ phủ rau củ chất lượng cao của Việt Nam. Hiện nay, các hợp tác xã liên kết với chúng tôi đã áp dụng đồng bộ hệ thống cảm biến độ ẩm, giá thể sạch và kiểm soát dư lượng nghiêm ngặt trước khi thu hoạch. Toàn bộ dâu tây, cà chua bi và bông cải xanh được cắt hái vào sáng sớm, sơ chế trong phòng mát và vận chuyển bằng xe lạnh chuyên dụng, đảm bảo giữ nguyên hàm lượng vitamin và độ giòn ngọt tự nhiên khi giao tới gia đình bạn.',
     '2026-12-02T09:30:00', N'/images/news/tin-rau-dalat.svg'),

    (N'TIN03',
     N'Mùa thu hoạch sầu riêng Ri6 miền Tây: Bí quyết chọn trái chín cây chuẩn vị',
     N'Hướng dẫn nhận biết sầu riêng Ri6 chín tự nhiên không nhúng thuốc qua gai, cuống, âm thanh gõ và mùi thơm đặc trưng của vùng miệt vườn Tiền Giang.',
     N'Sầu riêng Ri6 nổi tiếng với lớp cơm vàng ươm, hạt lép và vị ngọt béo đậm đà không ngấy. Để chọn được trái sầu riêng chín cây đúng chuẩn, người tiêu dùng nên quan sát phần cuống còn tươi xanh, gai nở đều và hơi cùn ở đầu gai. Khi gõ nhẹ vào vỏ sẽ nghe tiếng "bộp bộp" chắc nịch thay vì tiếng "boong boong" của trái còn non. Đặc biệt, sầu riêng chín cây luôn tỏa mùi thơm nồng ấm tự nhiên từ phần eo trái mà không cần bổ ra.',
     '2026-12-03T11:15:00', N'/images/news/tin-sau-rieng.svg'),

    (N'TIN04',
     N'Cà phê Tây Nguyên rang mộc và xu hướng thưởng thức nông sản đặc sản nguyên bản',
     N'Nông dân Cầu Đất và Buôn Ma Thuột đang chuyển mạnh sang thu hái trái chín 100% kết hợp phương pháp sơ chế Honey và Washed nâng tầm giá trị hạt cà phê Việt.',
     N'Thay vì thu hoạch xô lẫn quả xanh như trước đây, các nông hộ cà phê đặc sản tại Cầu Đất (Lâm Đồng) và Buôn Ma Thuột (Đắk Lắk) hiện chỉ hái những trái cà phê chín mọng đỏ tươi trên cành. Sau đó hạt được phơi giàn cao dưới ánh nắng tự nhiên và rang mộc hoàn toàn không tẩm bơ hay hương liệu. Nhờ vậy, mỗi tách cà phê Arabica hay Robusta Honey đều lưu giữ trọn vẹn hương hoa, trái cây chín và hậu vị ngọt thanh tự nhiên của đất đỏ bazan Tây Nguyên.',
     '2026-12-04T15:00:00', N'/images/news/tin-caphe-taynguyen.svg'),

    (N'TIN05',
     N'Ứng dụng công nghệ XML, XSD, XSLT và RSS trong truy xuất & số hóa nông sản sạch',
     N'Mô hình kết hợp SQL Server với chuẩn trao đổi dữ liệu XML giúp chuẩn hóa thông tin nông sản, kiểm định chất lượng dữ liệu tự động và xuất báo cáo đa nền tảng.',
     N'Trong chuyển đổi số nông nghiệp, khả năng trao đổi dữ liệu liên thông giữa nông trại, hợp tác xã và sàn thương mại điện tử đóng vai trò then chốt. Bằng việc sử dụng XML làm định dạng trung gian, kết hợp lược đồ XSD để kiểm định chặt chẽ ràng buộc giá bán, xuất xứ, tồn kho và XSLT để trình diễn báo cáo trực quan, hệ thống Website Bán Nông Sản Trực Tuyến (Nhóm 15 - Lớp 126CNX02) đảm bảo tính minh bạch, nhất quán dữ liệu và hỗ trợ cập nhật tin tức nông sản tự động qua nguồn cấp RSS 2.0.',
     '2026-12-05T07:45:00', N'/images/news/tin-cong-nghe-xml.svg');
END
GO
