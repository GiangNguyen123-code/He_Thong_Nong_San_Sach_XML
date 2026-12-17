<?xml version="1.0" encoding="utf-8"?>
<xsl:stylesheet version="1.0" xmlns:xsl="http://www.w3.org/1999/XSL/Transform">
  <xsl:output method="html" encoding="utf-8" indent="yes" doctype-system="about:legacy-compat"/>

  <xsl:param name="maDH" select="''"/>
  <xsl:param name="trangThai" select="''"/>
  <xsl:param name="keyword" select="''"/>

  <xsl:variable name="upper">ABCDEFGHIJKLMNOPQRSTUVWXYZÀÁÂÃÈÉÊÌÍÒÓÔÕÙÚĂĐĨŨƠƯẠẢẤẦẨẪẬẮẰẲẴẶẸẺẼẾỀỂỄỆỈỊỌỎỐỒỔỖỘỚỜỞỠỢỤỦỨỪỬỮỰỲỴỶỸ</xsl:variable>
  <xsl:variable name="lower">abcdefghijklmnopqrstuvwxyzàáâãèéêìíòóôõùúăđĩũơưạảấầẩẫậắằẳẵặẹẻẽếềểễệỉịọỏốồổỗộớờởỡợụủứừửữựỳỵỷỹ</xsl:variable>
  <xsl:variable name="kwLower" select="translate($keyword, $upper, $lower)"/>

  <xsl:template match="/DanhSachDonHang">
    <xsl:variable name="filtered" select="DonHang[
      ($maDH = '' or MaDH = $maDH)
      and ($trangThai = '' or TrangThai = $trangThai)
      and ($kwLower = '' or contains(translate(MaDH, $upper, $lower), $kwLower)
                         or contains(translate(TenDangNhap, $upper, $lower), $kwLower)
                         or contains(translate(HoTenKhach, $upper, $lower), $kwLower)
                         or contains(translate(DiaChiGiao, $upper, $lower), $kwLower))
    ]"/>

    <html lang="vi">
      <head>
        <meta charset="utf-8"/>
        <meta name="viewport" content="width=device-width, initial-scale=1"/>
        <title>Báo Cáo Chi Tiết Đơn Hàng (XSLT) - Nhóm 15</title>
        <style>
          * { box-sizing: border-box; }
          body { font-family: 'Segoe UI', system-ui, sans-serif; margin: 0; padding: 24px; background: #f0f7f2; color: #1e293b; }
          .container { max-width: 1024px; margin: 0 auto; }
          .banner { background: linear-gradient(135deg, #14532d, #16a34a); color: #fff; padding: 26px 32px; border-radius: 16px; display: flex; justify-content: space-between; align-items: center; flex-wrap: wrap; gap: 16px; margin-bottom: 20px; }
          .banner h1 { margin: 0 0 6px; font-size: 22px; }
          .banner p { margin: 0; opacity: .9; font-size: 13.5px; }
          .btn-print { background: rgba(255,255,255,0.2); border: 1px solid rgba(255,255,255,0.5); color: #fff; padding: 9px 16px; border-radius: 10px; cursor: pointer; font-weight: 600; }
          .summary { display: grid; grid-template-columns: repeat(auto-fit, minmax(220px, 1fr)); gap: 14px; margin-bottom: 20px; }
          .sum-card { background: #fff; border-radius: 12px; padding: 16px 20px; border: 1px solid #dcfce7; box-shadow: 0 4px 12px rgba(0,0,0,0.04); }
          .sum-label { font-size: 12px; text-transform: uppercase; color: #64748b; }
          .sum-val { font-size: 22px; font-weight: 700; color: #15803d; margin-top: 4px; }
          .order-card { background: #fff; border-radius: 14px; border: 1px solid #d1fae5; margin-bottom: 22px; overflow: hidden; box-shadow: 0 6px 18px rgba(20,83,45,0.06); }
          .order-head { background: #ecfdf3; padding: 16px 22px; display: flex; justify-content: space-between; align-items: center; flex-wrap: wrap; gap: 12px; border-bottom: 1px solid #bbf7d0; }
          .order-id { font-size: 18px; font-weight: 700; color: #14532d; }
          .order-meta { padding: 14px 22px; display: grid; grid-template-columns: repeat(auto-fit, minmax(220px, 1fr)); gap: 10px; font-size: 13.5px; border-bottom: 1px dashed #e2e8f0; }
          .status { padding: 4px 12px; border-radius: 999px; font-size: 12px; font-weight: 700; }
          .st-ChoXacNhan { background: #fef3c7; color: #92400e; }
          .st-DangGiao { background: #dbeafe; color: #1e40af; }
          .st-HoanThanh { background: #dcfce7; color: #166534; }
          .st-DaHuy { background: #fee2e2; color: #991b1b; }
          table { width: 100%; border-collapse: collapse; font-size: 13.5px; }
          th { background: #f8fafc; color: #334155; text-align: left; padding: 10px 18px; border-bottom: 1px solid #e2e8f0; }
          td { padding: 10px 18px; border-bottom: 1px solid #f1f5f9; }
          .num { text-align: right; font-variant-numeric: tabular-nums; }
          .total-row { background: #f0fdf4; font-weight: 700; font-size: 15px; color: #14532d; }
          .footer { text-align: center; font-size: 12.5px; color: #475569; margin-top: 28px; padding: 16px; background: #fff; border-radius: 12px; }
          .empty { background: #fff; border-radius: 14px; padding: 48px; text-align: center; color: #64748b; }
          @media print { .btn-print { display: none; } body { background: #fff; padding: 0; } }
        </style>
      </head>
      <body>
        <div class="container">
          <div class="banner">
            <div>
              <h1>BÁO CÁO &amp; HÓA ĐƠN CHI TIẾT ĐƠN HÀNG (XSLT)</h1>
              <p>Nguồn XML: <strong>DonHang.xml</strong> | Biến đổi: <strong>ChiTietDonHang.xslt</strong>
                <xsl:if test="$maDH != ''"> | Mã ĐH: <strong><xsl:value-of select="$maDH"/></strong></xsl:if>
                <xsl:if test="$trangThai != ''"> | Trạng thái: <strong><xsl:value-of select="$trangThai"/></strong></xsl:if>
                <xsl:if test="$keyword != ''"> | Từ khóa: <strong><xsl:value-of select="$keyword"/></strong></xsl:if>
              </p>
            </div>
            <button class="btn-print" onclick="window.print()">In Hóa Đơn</button>
          </div>

          <div class="summary">
            <div class="sum-card">
              <div class="sum-label">Tổng số đơn hàng</div>
              <div class="sum-val"><xsl:value-of select="count($filtered)"/> đơn</div>
            </div>
            <div class="sum-card">
              <div class="sum-label">Tổng giá trị đơn hàng</div>
              <div class="sum-val"><xsl:value-of select="format-number(sum($filtered/TongTien), '#,##0')"/> đ</div>
            </div>
            <div class="sum-card">
              <div class="sum-label">Tổng số dòng sản phẩm</div>
              <div class="sum-val"><xsl:value-of select="count($filtered/ChiTietDonHangs/ChiTietDonHang)"/> mặt hàng</div>
            </div>
          </div>

          <xsl:choose>
            <xsl:when test="count($filtered) = 0">
              <div class="empty">Không tìm thấy đơn hàng nào khớp điều kiện lọc.</div>
            </xsl:when>
            <xsl:otherwise>
              <xsl:for-each select="$filtered">
                <xsl:sort select="NgayDat" order="descending"/>
                <div class="order-card">
                  <div class="order-head">
                    <div class="order-id">Đơn hàng #<xsl:value-of select="MaDH"/></div>
                    <span>
                      <xsl:attribute name="class">status st-<xsl:value-of select="TrangThai"/></xsl:attribute>
                      <xsl:choose>
                        <xsl:when test="TrangThai = 'ChoXacNhan'">Chờ xác nhận</xsl:when>
                        <xsl:when test="TrangThai = 'DangGiao'">Đang giao hàng</xsl:when>
                        <xsl:when test="TrangThai = 'HoanThanh'">Hoàn thành</xsl:when>
                        <xsl:when test="TrangThai = 'DaHuy'">Đã hủy</xsl:when>
                        <xsl:otherwise><xsl:value-of select="TrangThai"/></xsl:otherwise>
                      </xsl:choose>
                    </span>
                  </div>
                  <div class="order-meta">
                    <div><strong>Khách hàng:</strong> <xsl:value-of select="TenDangNhap"/><xsl:if test="HoTenKhach != ''"> (<xsl:value-of select="HoTenKhach"/>)</xsl:if></div>
                    <div><strong>Ngày đặt:</strong> <xsl:value-of select="substring(NgayDat, 1, 10)"/> lúc <xsl:value-of select="substring(NgayDat, 12, 5)"/></div>
                    <div><strong>Địa chỉ giao:</strong> <xsl:value-of select="DiaChiGiao"/></div>
                  </div>
                  <table>
                    <thead>
                      <tr>
                        <th>STT</th>
                        <th>Mã NS</th>
                        <th>Tên Nông Sản</th>
                        <th class="num">Số lượng</th>
                        <th class="num">Đơn giá</th>
                        <th class="num">Thành tiền</th>
                      </tr>
                    </thead>
                    <tbody>
                      <xsl:for-each select="ChiTietDonHangs/ChiTietDonHang">
                        <tr>
                          <td><xsl:value-of select="position()"/></td>
                          <td><code><xsl:value-of select="MaNS"/></code></td>
                          <td><xsl:choose><xsl:when test="TenNS != ''"><xsl:value-of select="TenNS"/></xsl:when><xsl:otherwise><xsl:value-of select="MaNS"/></xsl:otherwise></xsl:choose></td>
                          <td class="num"><xsl:value-of select="SoLuong"/></td>
                          <td class="num"><xsl:value-of select="format-number(DonGia, '#,##0')"/> đ</td>
                          <td class="num"><strong><xsl:value-of select="format-number(ThanhTien, '#,##0')"/> đ</strong></td>
                        </tr>
                      </xsl:for-each>
                      <tr class="total-row">
                        <td colspan="5" class="num">TỔNG CỘNG THANH TOÁN:</td>
                        <td class="num"><xsl:value-of select="format-number(TongTien, '#,##0')"/> đ</td>
                      </tr>
                    </tbody>
                  </table>
                </div>
              </xsl:for-each>
            </xsl:otherwise>
          </xsl:choose>

          <div class="footer">
            <strong>Website Bán Nông Sản Trực Tuyến</strong> — Nhóm 15 - Lớp 126CNX02 (ĐH Sư phạm Kỹ thuật - ĐH Đà Nẵng)<br/>
            Nguyễn Đỗ Hữu Giang (2415053122312) &amp; Đoàn Ngọc Tường (2415053122348) | GVHD: Thầy Ngô Lê Quân
          </div>
        </div>
      </body>
    </html>
  </xsl:template>
</xsl:stylesheet>
