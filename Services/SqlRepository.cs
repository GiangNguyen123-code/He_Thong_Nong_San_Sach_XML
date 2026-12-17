using Microsoft.Data.SqlClient;
using WebBanNongSanXML.Models;

namespace WebBanNongSanXML.Services;

public class SqlRepository
{
    private readonly string _connectionString;

    public SqlRepository(IConfiguration config)
    {
        _connectionString = config.GetConnectionString("DefaultConnection")
            ?? "Server=.;Database=DB_BanNongSanXML;Trusted_Connection=True;TrustServerCertificate=True;";
    }

    private SqlConnection CreateConnection() => new(_connectionString);

    // ======================== DANH MUC ========================
    public List<DanhMuc> GetAllDanhMucs()
    {
        var list = new List<DanhMuc>();
        using var conn = CreateConnection();
        conn.Open();
        using var cmd = new SqlCommand("SELECT MaDM, TenDM, ISNULL(MoTa, N'') AS MoTa FROM DanhMuc ORDER BY MaDM", conn);
        using var r = cmd.ExecuteReader();
        while (r.Read())
        {
            list.Add(new DanhMuc
            {
                MaDM = r.GetString(0),
                TenDM = r.GetString(1),
                MoTa = r.GetString(2)
            });
        }
        return list;
    }

    public DanhMuc? GetDanhMucById(string maDM)
    {
        using var conn = CreateConnection();
        conn.Open();
        using var cmd = new SqlCommand("SELECT MaDM, TenDM, ISNULL(MoTa, N'') FROM DanhMuc WHERE MaDM = @MaDM", conn);
        cmd.Parameters.AddWithValue("@MaDM", maDM);
        using var r = cmd.ExecuteReader();
        if (!r.Read()) return null;
        return new DanhMuc { MaDM = r.GetString(0), TenDM = r.GetString(1), MoTa = r.GetString(2) };
    }

    public void UpsertDanhMuc(DanhMuc dm)
    {
        using var conn = CreateConnection();
        conn.Open();
        const string sql = @"
            IF EXISTS (SELECT 1 FROM DanhMuc WHERE MaDM = @MaDM)
                UPDATE DanhMuc SET TenDM = @TenDM, MoTa = @MoTa WHERE MaDM = @MaDM
            ELSE
                INSERT INTO DanhMuc (MaDM, TenDM, MoTa) VALUES (@MaDM, @TenDM, @MoTa)";
        using var cmd = new SqlCommand(sql, conn);
        cmd.Parameters.AddWithValue("@MaDM", dm.MaDM.Trim());
        cmd.Parameters.AddWithValue("@TenDM", dm.TenDM.Trim());
        cmd.Parameters.AddWithValue("@MoTa", (object?)dm.MoTa ?? string.Empty);
        cmd.ExecuteNonQuery();
    }

    public bool DeleteDanhMuc(string maDM, out string error)
    {
        error = string.Empty;
        try
        {
            using var conn = CreateConnection();
            conn.Open();
            using var check = new SqlCommand("SELECT COUNT(*) FROM NongSan WHERE MaDM = @MaDM", conn);
            check.Parameters.AddWithValue("@MaDM", maDM);
            if ((int)check.ExecuteScalar()! > 0)
            {
                error = "Không thể xóa danh mục đang có nông sản thuộc danh mục này.";
                return false;
            }
            using var cmd = new SqlCommand("DELETE FROM DanhMuc WHERE MaDM = @MaDM", conn);
            cmd.Parameters.AddWithValue("@MaDM", maDM);
            cmd.ExecuteNonQuery();
            return true;
        }
        catch (Exception ex)
        {
            error = ex.Message;
            return false;
        }
    }

    // ======================== NONG SAN ========================
    public List<NongSan> GetAllNongSans(bool onlyActive = false)
    {
        var list = new List<NongSan>();
        using var conn = CreateConnection();
        conn.Open();
        var sql = @"
            SELECT ns.MaNS, ns.TenNS, ns.MaDM, ISNULL(dm.TenDM, N'') AS TenDM,
                   ns.DonViTinh, ns.GiaBan, ns.SoLuongTon, ns.XuatXu,
                   ISNULL(ns.MoTa, N'') AS MoTa, ISNULL(ns.HinhAnh, N'/images/products/default.svg') AS HinhAnh,
                   ns.LuotBan, ns.DangBan
            FROM NongSan ns
            LEFT JOIN DanhMuc dm ON ns.MaDM = dm.MaDM"
            + (onlyActive ? " WHERE ns.DangBan = 1" : "")
            + " ORDER BY ns.MaNS";

        using var cmd = new SqlCommand(sql, conn);
        using var r = cmd.ExecuteReader();
        while (r.Read())
        {
            list.Add(ReadNongSan(r));
        }
        return list;
    }

    public NongSan? GetNongSanById(string maNS)
    {
        using var conn = CreateConnection();
        conn.Open();
        const string sql = @"
            SELECT ns.MaNS, ns.TenNS, ns.MaDM, ISNULL(dm.TenDM, N'') AS TenDM,
                   ns.DonViTinh, ns.GiaBan, ns.SoLuongTon, ns.XuatXu,
                   ISNULL(ns.MoTa, N'') AS MoTa, ISNULL(ns.HinhAnh, N'/images/products/default.svg') AS HinhAnh,
                   ns.LuotBan, ns.DangBan
            FROM NongSan ns
            LEFT JOIN DanhMuc dm ON ns.MaDM = dm.MaDM
            WHERE ns.MaNS = @MaNS";
        using var cmd = new SqlCommand(sql, conn);
        cmd.Parameters.AddWithValue("@MaNS", maNS);
        using var r = cmd.ExecuteReader();
        return r.Read() ? ReadNongSan(r) : null;
    }

    private static NongSan ReadNongSan(SqlDataReader r) => new()
    {
        MaNS = r.GetString(0),
        TenNS = r.GetString(1),
        MaDM = r.GetString(2),
        TenDM = r.GetString(3),
        DonViTinh = r.GetString(4),
        GiaBan = r.GetDecimal(5),
        SoLuongTon = r.GetInt32(6),
        XuatXu = r.GetString(7),
        MoTa = r.GetString(8),
        HinhAnh = string.IsNullOrWhiteSpace(r.GetString(9)) ? "/images/products/default.svg" : r.GetString(9),
        LuotBan = r.GetInt32(10),
        DangBan = r.GetBoolean(11)
    };

    public void UpsertNongSan(NongSan ns)
    {
        using var conn = CreateConnection();
        conn.Open();
        const string sql = @"
            IF EXISTS (SELECT 1 FROM NongSan WHERE MaNS = @MaNS)
                UPDATE NongSan
                SET TenNS = @TenNS, MaDM = @MaDM, DonViTinh = @DonViTinh, GiaBan = @GiaBan,
                    SoLuongTon = @SoLuongTon, XuatXu = @XuatXu, MoTa = @MoTa,
                    HinhAnh = @HinhAnh, LuotBan = @LuotBan, DangBan = @DangBan
                WHERE MaNS = @MaNS
            ELSE
                INSERT INTO NongSan (MaNS, TenNS, MaDM, DonViTinh, GiaBan, SoLuongTon, XuatXu, MoTa, HinhAnh, LuotBan, DangBan)
                VALUES (@MaNS, @TenNS, @MaDM, @DonViTinh, @GiaBan, @SoLuongTon, @XuatXu, @MoTa, @HinhAnh, @LuotBan, @DangBan)";
        using var cmd = new SqlCommand(sql, conn);
        cmd.Parameters.AddWithValue("@MaNS", ns.MaNS.Trim());
        cmd.Parameters.AddWithValue("@TenNS", ns.TenNS.Trim());
        cmd.Parameters.AddWithValue("@MaDM", ns.MaDM.Trim());
        cmd.Parameters.AddWithValue("@DonViTinh", ns.DonViTinh.Trim());
        cmd.Parameters.AddWithValue("@GiaBan", ns.GiaBan);
        cmd.Parameters.AddWithValue("@SoLuongTon", ns.SoLuongTon);
        cmd.Parameters.AddWithValue("@XuatXu", ns.XuatXu.Trim());
        cmd.Parameters.AddWithValue("@MoTa", (object?)ns.MoTa ?? string.Empty);
        cmd.Parameters.AddWithValue("@HinhAnh", string.IsNullOrWhiteSpace(ns.HinhAnh) ? "/images/products/default.svg" : ns.HinhAnh.Trim());
        cmd.Parameters.AddWithValue("@LuotBan", ns.LuotBan);
        cmd.Parameters.AddWithValue("@DangBan", ns.DangBan);
        cmd.ExecuteNonQuery();
    }

    public bool DeleteNongSan(string maNS, out string error)
    {
        error = string.Empty;
        try
        {
            using var conn = CreateConnection();
            conn.Open();
            using var check = new SqlCommand("SELECT COUNT(*) FROM ChiTietDonHang WHERE MaNS = @MaNS", conn);
            check.Parameters.AddWithValue("@MaNS", maNS);
            if ((int)check.ExecuteScalar()! > 0)
            {
                error = "Không thể xóa nông sản đã tồn tại trong đơn hàng. Bạn có thể chuyển sang trạng thái 'Ngừng bán'.";
                return false;
            }
            using var cmd = new SqlCommand("DELETE FROM NongSan WHERE MaNS = @MaNS", conn);
            cmd.Parameters.AddWithValue("@MaNS", maNS);
            cmd.ExecuteNonQuery();
            return true;
        }
        catch (Exception ex)
        {
            error = ex.Message;
            return false;
        }
    }

    // ======================== TAI KHOAN ========================
    public List<TaiKhoan> GetAllTaiKhoans()
    {
        var list = new List<TaiKhoan>();
        using var conn = CreateConnection();
        conn.Open();
        using var cmd = new SqlCommand("SELECT TenDangNhap, MatKhau, HoTen, Email, SDT, ISNULL(DiaChi, N''), Quyen FROM TaiKhoan ORDER BY Quyen, TenDangNhap", conn);
        using var r = cmd.ExecuteReader();
        while (r.Read())
        {
            list.Add(new TaiKhoan
            {
                TenDangNhap = r.GetString(0),
                MatKhau = r.GetString(1),
                HoTen = r.GetString(2),
                Email = r.GetString(3),
                SDT = r.GetString(4),
                DiaChi = r.GetString(5),
                Quyen = r.GetString(6)
            });
        }
        return list;
    }

    public TaiKhoan? GetTaiKhoanByUsername(string username)
    {
        using var conn = CreateConnection();
        conn.Open();
        using var cmd = new SqlCommand("SELECT TenDangNhap, MatKhau, HoTen, Email, SDT, ISNULL(DiaChi, N''), Quyen FROM TaiKhoan WHERE TenDangNhap = @User", conn);
        cmd.Parameters.AddWithValue("@User", username);
        using var r = cmd.ExecuteReader();
        if (!r.Read()) return null;
        return new TaiKhoan
        {
            TenDangNhap = r.GetString(0),
            MatKhau = r.GetString(1),
            HoTen = r.GetString(2),
            Email = r.GetString(3),
            SDT = r.GetString(4),
            DiaChi = r.GetString(5),
            Quyen = r.GetString(6)
        };
    }

    public TaiKhoan? Authenticate(string username, string password)
    {
        var tk = GetTaiKhoanByUsername(username.Trim());
        if (tk != null && tk.MatKhau == password)
            return tk;
        return null;
    }

    public void UpsertTaiKhoan(TaiKhoan tk)
    {
        using var conn = CreateConnection();
        conn.Open();
        const string sql = @"
            IF EXISTS (SELECT 1 FROM TaiKhoan WHERE TenDangNhap = @TenDangNhap)
                UPDATE TaiKhoan
                SET MatKhau = @MatKhau, HoTen = @HoTen, Email = @Email,
                    SDT = @SDT, DiaChi = @DiaChi, Quyen = @Quyen
                WHERE TenDangNhap = @TenDangNhap
            ELSE
                INSERT INTO TaiKhoan (TenDangNhap, MatKhau, HoTen, Email, SDT, DiaChi, Quyen)
                VALUES (@TenDangNhap, @MatKhau, @HoTen, @Email, @SDT, @DiaChi, @Quyen)";
        using var cmd = new SqlCommand(sql, conn);
        cmd.Parameters.AddWithValue("@TenDangNhap", tk.TenDangNhap.Trim());
        cmd.Parameters.AddWithValue("@MatKhau", tk.MatKhau);
        cmd.Parameters.AddWithValue("@HoTen", tk.HoTen.Trim());
        cmd.Parameters.AddWithValue("@Email", tk.Email.Trim());
        cmd.Parameters.AddWithValue("@SDT", tk.SDT.Trim());
        cmd.Parameters.AddWithValue("@DiaChi", (object?)tk.DiaChi ?? string.Empty);
        cmd.Parameters.AddWithValue("@Quyen", tk.Quyen);
        cmd.ExecuteNonQuery();
    }

    public bool DeleteTaiKhoan(string username, out string error)
    {
        error = string.Empty;
        try
        {
            using var conn = CreateConnection();
            conn.Open();
            using var check = new SqlCommand("SELECT COUNT(*) FROM DonHang WHERE TenDangNhap = @User", conn);
            check.Parameters.AddWithValue("@User", username);
            if ((int)check.ExecuteScalar()! > 0)
            {
                error = "Không thể xóa tài khoản đã có đơn hàng trong hệ thống.";
                return false;
            }
            using var cmd = new SqlCommand("DELETE FROM TaiKhoan WHERE TenDangNhap = @User", conn);
            cmd.Parameters.AddWithValue("@User", username);
            cmd.ExecuteNonQuery();
            return true;
        }
        catch (Exception ex)
        {
            error = ex.Message;
            return false;
        }
    }

    // ======================== DON HANG ========================
    public List<DonHang> GetAllDonHangs(string? filterUsername = null)
    {
        var orders = new List<DonHang>();
        var orderMap = new Dictionary<string, DonHang>(StringComparer.OrdinalIgnoreCase);

        using var conn = CreateConnection();
        conn.Open();
        var sql = @"
            SELECT dh.MaDH, dh.TenDangNhap, ISNULL(tk.HoTen, dh.TenDangNhap) AS HoTenKhach,
                   dh.NgayDat, dh.TongTien, dh.DiaChiGiao, dh.TrangThai
            FROM DonHang dh
            LEFT JOIN TaiKhoan tk ON dh.TenDangNhap = tk.TenDangNhap"
            + (!string.IsNullOrWhiteSpace(filterUsername) ? " WHERE dh.TenDangNhap = @User" : "")
            + " ORDER BY dh.NgayDat DESC, dh.MaDH DESC";

        using (var cmd = new SqlCommand(sql, conn))
        {
            if (!string.IsNullOrWhiteSpace(filterUsername))
                cmd.Parameters.AddWithValue("@User", filterUsername);

            using var r = cmd.ExecuteReader();
            while (r.Read())
            {
                var dh = new DonHang
                {
                    MaDH = r.GetString(0),
                    TenDangNhap = r.GetString(1),
                    HoTenKhach = r.GetString(2),
                    NgayDat = r.GetDateTime(3),
                    TongTien = r.GetDecimal(4),
                    DiaChiGiao = r.GetString(5),
                    TrangThai = r.GetString(6)
                };
                orders.Add(dh);
                orderMap[dh.MaDH] = dh;
            }
        }

        if (orders.Count == 0) return orders;

        const string detailSql = @"
            SELECT ct.MaDH, ct.MaNS, ISNULL(ns.TenNS, ct.MaNS) AS TenNS,
                   ISNULL(ns.HinhAnh, N'/images/products/default.svg') AS HinhAnh,
                   ISNULL(ns.DonViTinh, N'') AS DonViTinh,
                   ct.SoLuong, ct.DonGia, ct.ThanhTien
            FROM ChiTietDonHang ct
            LEFT JOIN NongSan ns ON ct.MaNS = ns.MaNS
            ORDER BY ct.MaDH, ct.MaNS";
        using (var cmd = new SqlCommand(detailSql, conn))
        using (var r = cmd.ExecuteReader())
        {
            while (r.Read())
            {
                var maDH = r.GetString(0);
                if (orderMap.TryGetValue(maDH, out var dh))
                {
                    dh.ChiTietDonHangs.Add(new ChiTietDonHang
                    {
                        MaDH = maDH,
                        MaNS = r.GetString(1),
                        TenNS = r.GetString(2),
                        HinhAnh = r.GetString(3),
                        DonViTinh = r.GetString(4),
                        SoLuong = r.GetInt32(5),
                        DonGia = r.GetDecimal(6),
                        ThanhTien = r.GetDecimal(7)
                    });
                }
            }
        }

        return orders;
    }

    public DonHang? GetDonHangById(string maDH)
    {
        return GetAllDonHangs().FirstOrDefault(o => o.MaDH.Equals(maDH, StringComparison.OrdinalIgnoreCase));
    }

    public string GenerateNextMaDH()
    {
        using var conn = CreateConnection();
        conn.Open();
        using var cmd = new SqlCommand("SELECT MaDH FROM DonHang", conn);
        using var r = cmd.ExecuteReader();
        int maxNum = 0;
        while (r.Read())
        {
            var code = r.GetString(0);
            if (code.StartsWith("DH", StringComparison.OrdinalIgnoreCase) &&
                int.TryParse(code.Substring(2), out int num) && num > maxNum)
            {
                maxNum = num;
            }
        }
        return $"DH{(maxNum + 1):D3}";
    }

    public void CreateDonHangTransaction(DonHang order)
    {
        using var conn = CreateConnection();
        conn.Open();
        using var tx = conn.BeginTransaction();
        try
        {
            using (var cmd = new SqlCommand(@"
                INSERT INTO DonHang (MaDH, TenDangNhap, NgayDat, TongTien, DiaChiGiao, TrangThai)
                VALUES (@MaDH, @TenDangNhap, @NgayDat, @TongTien, @DiaChiGiao, @TrangThai)", conn, tx))
            {
                cmd.Parameters.AddWithValue("@MaDH", order.MaDH);
                cmd.Parameters.AddWithValue("@TenDangNhap", order.TenDangNhap);
                cmd.Parameters.AddWithValue("@NgayDat", order.NgayDat);
                cmd.Parameters.AddWithValue("@TongTien", order.TongTien);
                cmd.Parameters.AddWithValue("@DiaChiGiao", order.DiaChiGiao);
                cmd.Parameters.AddWithValue("@TrangThai", order.TrangThai);
                cmd.ExecuteNonQuery();
            }

            foreach (var item in order.ChiTietDonHangs)
            {
                using (var stockCmd = new SqlCommand("SELECT SoLuongTon FROM NongSan WHERE MaNS = @MaNS", conn, tx))
                {
                    stockCmd.Parameters.AddWithValue("@MaNS", item.MaNS);
                    var currentStock = Convert.ToInt32(stockCmd.ExecuteScalar() ?? 0);
                    if (currentStock < item.SoLuong)
                        throw new InvalidOperationException($"Sản phẩm {item.TenNS} ({item.MaNS}) chỉ còn {currentStock} trong kho.");
                }

                using (var ctCmd = new SqlCommand(@"
                    INSERT INTO ChiTietDonHang (MaDH, MaNS, SoLuong, DonGia, ThanhTien)
                    VALUES (@MaDH, @MaNS, @SoLuong, @DonGia, @ThanhTien)", conn, tx))
                {
                    ctCmd.Parameters.AddWithValue("@MaDH", order.MaDH);
                    ctCmd.Parameters.AddWithValue("@MaNS", item.MaNS);
                    ctCmd.Parameters.AddWithValue("@SoLuong", item.SoLuong);
                    ctCmd.Parameters.AddWithValue("@DonGia", item.DonGia);
                    ctCmd.Parameters.AddWithValue("@ThanhTien", item.ThanhTien);
                    ctCmd.ExecuteNonQuery();
                }

                using (var updCmd = new SqlCommand(@"
                    UPDATE NongSan
                    SET SoLuongTon = SoLuongTon - @SoLuong, LuotBan = LuotBan + @SoLuong
                    WHERE MaNS = @MaNS", conn, tx))
                {
                    updCmd.Parameters.AddWithValue("@SoLuong", item.SoLuong);
                    updCmd.Parameters.AddWithValue("@MaNS", item.MaNS);
                    updCmd.ExecuteNonQuery();
                }
            }

            tx.Commit();
        }
        catch
        {
            tx.Rollback();
            throw;
        }
    }

    public bool CancelOrderByCustomer(string maDH, string username, out string message)
    {
        message = string.Empty;
        using var conn = CreateConnection();
        conn.Open();
        using var tx = conn.BeginTransaction();
        try
        {
            string? status = null;
            string? owner = null;
            using (var cmd = new SqlCommand("SELECT TenDangNhap, TrangThai FROM DonHang WHERE MaDH = @MaDH", conn, tx))
            {
                cmd.Parameters.AddWithValue("@MaDH", maDH);
                using var r = cmd.ExecuteReader();
                if (r.Read())
                {
                    owner = r.GetString(0);
                    status = r.GetString(1);
                }
            }

            if (owner == null)
            {
                message = "Không tìm thấy đơn hàng.";
                return false;
            }
            if (!owner.Equals(username, StringComparison.OrdinalIgnoreCase))
            {
                message = "Bạn không có quyền hủy đơn hàng này.";
                return false;
            }
            if (!string.Equals(status, "ChoXacNhan", StringComparison.OrdinalIgnoreCase))
            {
                message = "Chỉ được hủy đơn hàng đang ở trạng thái Chờ xác nhận (ChoXacNhan).";
                return false;
            }

            using (var upd = new SqlCommand("UPDATE DonHang SET TrangThai = N'DaHuy' WHERE MaDH = @MaDH", conn, tx))
            {
                upd.Parameters.AddWithValue("@MaDH", maDH);
                upd.ExecuteNonQuery();
            }

            // Hoàn lại tồn kho và giảm lượt bán
            var items = new List<(string MaNS, int SoLuong)>();
            using (var ct = new SqlCommand("SELECT MaNS, SoLuong FROM ChiTietDonHang WHERE MaDH = @MaDH", conn, tx))
            {
                ct.Parameters.AddWithValue("@MaDH", maDH);
                using var r = ct.ExecuteReader();
                while (r.Read()) items.Add((r.GetString(0), r.GetInt32(1)));
            }

            foreach (var (maNS, qty) in items)
            {
                using var restock = new SqlCommand(@"
                    UPDATE NongSan
                    SET SoLuongTon = SoLuongTon + @Qty,
                        LuotBan = CASE WHEN LuotBan >= @Qty THEN LuotBan - @Qty ELSE 0 END
                    WHERE MaNS = @MaNS", conn, tx);
                restock.Parameters.AddWithValue("@Qty", qty);
                restock.Parameters.AddWithValue("@MaNS", maNS);
                restock.ExecuteNonQuery();
            }

            tx.Commit();
            message = $"Đã hủy thành công đơn hàng {maDH} và hoàn lại số lượng tồn kho.";
            return true;
        }
        catch (Exception ex)
        {
            tx.Rollback();
            message = "Lỗi khi hủy đơn hàng: " + ex.Message;
            return false;
        }
    }

    public void UpdateOrderStatus(string maDH, string trangThai, string? diaChiGiao = null)
    {
        using var conn = CreateConnection();
        conn.Open();
        var sql = string.IsNullOrWhiteSpace(diaChiGiao)
            ? "UPDATE DonHang SET TrangThai = @TrangThai WHERE MaDH = @MaDH"
            : "UPDATE DonHang SET TrangThai = @TrangThai, DiaChiGiao = @DiaChiGiao WHERE MaDH = @MaDH";
        using var cmd = new SqlCommand(sql, conn);
        cmd.Parameters.AddWithValue("@MaDH", maDH);
        cmd.Parameters.AddWithValue("@TrangThai", trangThai);
        if (!string.IsNullOrWhiteSpace(diaChiGiao))
            cmd.Parameters.AddWithValue("@DiaChiGiao", diaChiGiao.Trim());
        cmd.ExecuteNonQuery();
    }

    public void UpsertDonHangWithItems(DonHang order)
    {
        using var conn = CreateConnection();
        conn.Open();
        using var tx = conn.BeginTransaction();
        try
        {
            const string sql = @"
                IF EXISTS (SELECT 1 FROM DonHang WHERE MaDH = @MaDH)
                    UPDATE DonHang
                    SET TenDangNhap = @TenDangNhap, NgayDat = @NgayDat, TongTien = @TongTien,
                        DiaChiGiao = @DiaChiGiao, TrangThai = @TrangThai
                    WHERE MaDH = @MaDH
                ELSE
                    INSERT INTO DonHang (MaDH, TenDangNhap, NgayDat, TongTien, DiaChiGiao, TrangThai)
                    VALUES (@MaDH, @TenDangNhap, @NgayDat, @TongTien, @DiaChiGiao, @TrangThai)";
            using (var cmd = new SqlCommand(sql, conn, tx))
            {
                cmd.Parameters.AddWithValue("@MaDH", order.MaDH.Trim());
                cmd.Parameters.AddWithValue("@TenDangNhap", order.TenDangNhap.Trim());
                cmd.Parameters.AddWithValue("@NgayDat", order.NgayDat);
                cmd.Parameters.AddWithValue("@TongTien", order.TongTien);
                cmd.Parameters.AddWithValue("@DiaChiGiao", order.DiaChiGiao.Trim());
                cmd.Parameters.AddWithValue("@TrangThai", order.TrangThai.Trim());
                cmd.ExecuteNonQuery();
            }

            using (var del = new SqlCommand("DELETE FROM ChiTietDonHang WHERE MaDH = @MaDH", conn, tx))
            {
                del.Parameters.AddWithValue("@MaDH", order.MaDH.Trim());
                del.ExecuteNonQuery();
            }

            foreach (var ct in order.ChiTietDonHangs)
            {
                using var ins = new SqlCommand(@"
                    INSERT INTO ChiTietDonHang (MaDH, MaNS, SoLuong, DonGia, ThanhTien)
                    VALUES (@MaDH, @MaNS, @SoLuong, @DonGia, @ThanhTien)", conn, tx);
                ins.Parameters.AddWithValue("@MaDH", order.MaDH.Trim());
                ins.Parameters.AddWithValue("@MaNS", ct.MaNS.Trim());
                ins.Parameters.AddWithValue("@SoLuong", ct.SoLuong);
                ins.Parameters.AddWithValue("@DonGia", ct.DonGia);
                ins.Parameters.AddWithValue("@ThanhTien", ct.ThanhTien);
                ins.ExecuteNonQuery();
            }

            tx.Commit();
        }
        catch
        {
            tx.Rollback();
            throw;
        }
    }

    public void DeleteDonHang(string maDH)
    {
        using var conn = CreateConnection();
        conn.Open();
        using var cmd = new SqlCommand("DELETE FROM DonHang WHERE MaDH = @MaDH", conn);
        cmd.Parameters.AddWithValue("@MaDH", maDH);
        cmd.ExecuteNonQuery();
    }

    // ======================== TIN TUC ========================
    public List<TinTuc> GetAllTinTucs()
    {
        var list = new List<TinTuc>();
        using var conn = CreateConnection();
        conn.Open();
        using var cmd = new SqlCommand("SELECT MaTin, TieuDe, TomTat, NoiDung, NgayDang, ISNULL(HinhAnh, N'/images/news/tin-cong-nghe-xml.svg') FROM TinTuc ORDER BY NgayDang DESC, MaTin DESC", conn);
        using var r = cmd.ExecuteReader();
        while (r.Read())
        {
            list.Add(new TinTuc
            {
                MaTin = r.GetString(0),
                TieuDe = r.GetString(1),
                TomTat = r.GetString(2),
                NoiDung = r.GetString(3),
                NgayDang = r.GetDateTime(4),
                HinhAnh = string.IsNullOrWhiteSpace(r.GetString(5)) ? "/images/news/tin-cong-nghe-xml.svg" : r.GetString(5)
            });
        }
        return list;
    }

    public TinTuc? GetTinTucById(string maTin)
    {
        using var conn = CreateConnection();
        conn.Open();
        using var cmd = new SqlCommand("SELECT MaTin, TieuDe, TomTat, NoiDung, NgayDang, ISNULL(HinhAnh, N'/images/news/tin-cong-nghe-xml.svg') FROM TinTuc WHERE MaTin = @MaTin", conn);
        cmd.Parameters.AddWithValue("@MaTin", maTin);
        using var r = cmd.ExecuteReader();
        if (!r.Read()) return null;
        return new TinTuc
        {
            MaTin = r.GetString(0),
            TieuDe = r.GetString(1),
            TomTat = r.GetString(2),
            NoiDung = r.GetString(3),
            NgayDang = r.GetDateTime(4),
            HinhAnh = r.GetString(5)
        };
    }

    public void UpsertTinTuc(TinTuc tin)
    {
        using var conn = CreateConnection();
        conn.Open();
        const string sql = @"
            IF EXISTS (SELECT 1 FROM TinTuc WHERE MaTin = @MaTin)
                UPDATE TinTuc
                SET TieuDe = @TieuDe, TomTat = @TomTat, NoiDung = @NoiDung,
                    NgayDang = @NgayDang, HinhAnh = @HinhAnh
                WHERE MaTin = @MaTin
            ELSE
                INSERT INTO TinTuc (MaTin, TieuDe, TomTat, NoiDung, NgayDang, HinhAnh)
                VALUES (@MaTin, @TieuDe, @TomTat, @NoiDung, @NgayDang, @HinhAnh)";
        using var cmd = new SqlCommand(sql, conn);
        cmd.Parameters.AddWithValue("@MaTin", tin.MaTin.Trim());
        cmd.Parameters.AddWithValue("@TieuDe", tin.TieuDe.Trim());
        cmd.Parameters.AddWithValue("@TomTat", tin.TomTat.Trim());
        cmd.Parameters.AddWithValue("@NoiDung", tin.NoiDung.Trim());
        cmd.Parameters.AddWithValue("@NgayDang", tin.NgayDang);
        cmd.Parameters.AddWithValue("@HinhAnh", string.IsNullOrWhiteSpace(tin.HinhAnh) ? "/images/news/tin-cong-nghe-xml.svg" : tin.HinhAnh.Trim());
        cmd.ExecuteNonQuery();
    }

    public void DeleteTinTuc(string maTin)
    {
        using var conn = CreateConnection();
        conn.Open();
        using var cmd = new SqlCommand("DELETE FROM TinTuc WHERE MaTin = @MaTin", conn);
        cmd.Parameters.AddWithValue("@MaTin", maTin);
        cmd.ExecuteNonQuery();
    }
}
