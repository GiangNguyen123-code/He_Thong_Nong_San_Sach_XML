<?xml version="1.0" encoding="utf-8"?>
<xsl:stylesheet version="1.0" xmlns:xsl="http://www.w3.org/1999/XSL/Transform">
  <xsl:output method="html" encoding="utf-8" indent="yes" doctype-system="about:legacy-compat"/>

  <xsl:param name="keyword" select="''"/>
  <xsl:param name="maDM" select="''"/>
  <xsl:param name="xuatXu" select="''"/>

  <xsl:variable name="upper">ABCDEFGHIJKLMNOPQRSTUVWXYZÀÁÂÃÈÉÊÌÍÒÓÔÕÙÚĂĐĨŨƠƯẠẢẤẦẨẪẬẮẰẲẴẶẸẺẼẾỀỂỄỆỈỊỌỎỐỒỔỖỘỚỜỞỠỢỤỦỨỪỬỮỰỲỴỶỸ</xsl:variable>
  <xsl:variable name="lower">abcdefghijklmnopqrstuvwxyzàáâãèéêìíòóôõùúăđĩũơưạảấầẩẫậắằẳẵặẹẻẽếềểễệỉịọỏốồổỗộớờởỡợụủứừửữựỳỵỷỹ</xsl:variable>

  <xsl:variable name="kwLower" select="translate($keyword, $upper, $lower)"/>
  <xsl:variable name="xxLower" select="translate($xuatXu, $upper, $lower)"/>

  <xsl:template match="/DanhSachNongSan">
    <xsl:variable name="filtered" select="NongSan[
      ($kwLower = '' or contains(translate(TenNS, $upper, $lower), $kwLower)
                     or contains(translate(MaNS, $upper, $lower), $kwLower)
                     or contains(translate(XuatXu, $upper, $lower), $kwLower)
                     or contains(translate(MoTa, $upper, $lower), $kwLower))
      and ($maDM = '' or MaDM = $maDM)
      and ($xxLower = '' or contains(translate(XuatXu, $upper, $lower), $xxLower))
    ]"/>

    <html lang="vi">
      <head>
        <meta charset="utf-8"/>
        <meta name="viewport" content="width=device-width, initial-scale=1"/>
        <title>Báo Cáo Danh Mục Nông Sản (XSLT) - Nhóm 15</title>
        <style>
          * { box-sizing: border-box; }
          body { font-family: 'Segoe UI', system-ui, -apple-system, sans-serif; margin: 0; padding: 24px; background: #f0f7f2; color: #1b3022; }
          .report-wrap { max-width: 1120px; margin: 0 auto; background: #fff; border-radius: 16px; box-shadow: 0 10px 30px rgba(20, 83, 45, 0.1); overflow: hidden; }
          .header { background: linear-gradient(135deg, #14532d 0%, #15803d 60%, #22c55e 100%); color: #fff; padding: 28px 32px; display: flex; justify-content: space-between; align-items: center; flex-wrap: wrap; gap: 16px; }
          .header h1 { margin: 0 0 6px; font-size: 24px; }
          .header p { margin: 0; opacity: .9; font-size: 14px; }
          .btn-print { background: rgba(255,255,255,0.2); border: 1px solid rgba(255,255,255,0.45); color: #fff; padding: 10px 18px; border-radius: 10px; cursor: pointer; font-weight: 600; font-size: 14px; }
          .btn-print:hover { background: rgba(255,255,255,0.32); }
          .params-bar { background: #ecfdf3; padding: 14px 32px; border-bottom: 1px solid #d1fae5; display: flex; flex-wrap: wrap; gap: 12px; font-size: 13px; color: #166534; }
          .param-pill { background: #fff; border: 1px solid #86efac; padding: 4px 12px; border-radius: 999px; font-weight: 600; }
          .kpi-grid { display: grid; grid-template-columns: repeat(auto-fit, minmax(200px, 1fr)); gap: 16px; padding: 24px 32px 8px; }
          .kpi { background: #f8faf9; border: 1px solid #e2e8f0; border-left: 4px solid #16a34a; border-radius: 10px; padding: 14px 18px; }
          .kpi-label { font-size: 12px; text-transform: uppercase; letter-spacing: .5px; color: #64748b; }
          .kpi-val { font-size: 22px; font-weight: 700; color: #14532d; margin-top: 4px; }
          .table-wrap { padding: 20px 32px 32px; overflow-x: auto; }
          table { width: 100%; border-collapse: collapse; font-size: 14px; }
          th { background: #14532d; color: #fff; text-align: left; padding: 12px 14px; font-weight: 600; white-space: nowrap; }
          td { padding: 12px 14px; border-bottom: 1px solid #e5e7eb; vertical-align: middle; }
          tr:nth-child(even) td { background: #f9fdfb; }
          tr:hover td { background: #ecfdf3; }
          .price { font-weight: 700; color: #15803d; white-space: nowrap; }
          .badge { display: inline-block; padding: 3px 10px; border-radius: 999px; font-size: 12px; font-weight: 600; }
          .badge-on { background: #dcfce7; color: #166534; }
          .badge-off { background: #fee2e2; color: #991b1b; }
          .code { font-family: Consolas, monospace; font-weight: 700; color: #0f766e; }
          .empty { text-align: center; padding: 48px 20px; color: #64748b; font-size: 16px; }
          .footer { background: #f8fafc; border-top: 1px solid #e2e8f0; padding: 18px 32px; font-size: 12.5px; color: #475569; text-align: center; }
          @media print { .btn-print { display: none; } body { background: #fff; padding: 0; } .report-wrap { box-shadow: none; } }
        </style>
      </head>
      <body>
        <div class="report-wrap">
          <div class="header">
            <div>
              <h1>BÁO CÁO DANH SÁCH NÔNG SẢN SẠCH (XSLT 1.0)</h1>
              <p>Nguồn dữ liệu: <strong>NongSan.xml</strong> biến đổi qua <strong>DanhSachNongSan.xslt</strong></p>
            </div>
            <button class="btn-print" onclick="window.print()">In / Lưu PDF</button>
          </div>

          <div class="params-bar">
            <span>Tham số <code>&lt;xsl:param&gt;</code> đang áp dụng:</span>
            <span class="param-pill">Từ khóa: <xsl:choose><xsl:when test="$keyword != ''"><xsl:value-of select="$keyword"/></xsl:when><xsl:otherwise>Tất cả</xsl:otherwise></xsl:choose></span>
            <span class="param-pill">Mã danh mục: <xsl:choose><xsl:when test="$maDM != ''"><xsl:value-of select="$maDM"/></xsl:when><xsl:otherwise>Tất cả</xsl:otherwise></xsl:choose></span>
            <span class="param-pill">Xuất xứ: <xsl:choose><xsl:when test="$xuatXu != ''"><xsl:value-of select="$xuatXu"/></xsl:when><xsl:otherwise>Tất cả</xsl:otherwise></xsl:choose></span>
          </div>

          <div class="kpi-grid">
            <div class="kpi">
              <div class="kpi-label">Số nông sản phù hợp</div>
              <div class="kpi-val"><xsl:value-of select="count($filtered)"/> sản phẩm</div>
            </div>
            <div class="kpi">
              <div class="kpi-label">Tổng số lượng tồn kho</div>
              <div class="kpi-val"><xsl:value-of select="format-number(sum($filtered/SoLuongTon), '#,##0')"/></div>
            </div>
            <div class="kpi">
              <div class="kpi-label">Tổng lượt đã bán</div>
              <div class="kpi-val"><xsl:value-of select="format-number(sum($filtered/LuotBan), '#,##0')"/> lượt</div>
            </div>
            <div class="kpi">
              <div class="kpi-label">Giá trị tồn kho ước tính</div>
              <div class="kpi-val">
                <xsl:choose>
                  <xsl:when test="count($filtered) &gt; 0">
                    <xsl:value-of select="format-number(sum($filtered/GiaBan), '#,##0')"/> đ (tổng đơn giá)
                  </xsl:when>
                  <xsl:otherwise>0 đ</xsl:otherwise>
                </xsl:choose>
              </div>
            </div>
          </div>

          <div class="table-wrap">
            <xsl:choose>
              <xsl:when test="count($filtered) = 0">
                <div class="empty">Không tìm thấy nông sản nào khớp với tham số lọc đã nhập.</div>
              </xsl:when>
              <xsl:otherwise>
                <table>
                  <thead>
                    <tr>
                      <th>STT</th>
                      <th>Mã NS</th>
                      <th>Tên Nông Sản</th>
                      <th>Danh Mục</th>
                      <th>ĐVT</th>
                      <th>Giá Bán</th>
                      <th>Tồn Kho</th>
                      <th>Xuất Xứ</th>
                      <th>Lượt Bán</th>
                      <th>Trạng Thái</th>
                    </tr>
                  </thead>
                  <tbody>
                    <xsl:for-each select="$filtered">
                      <xsl:sort select="LuotBan" data-type="number" order="descending"/>
                      <tr>
                        <td><xsl:value-of select="position()"/></td>
                        <td class="code"><xsl:value-of select="MaNS"/></td>
                        <td>
                          <strong><xsl:value-of select="TenNS"/></strong>
                          <div style="font-size:12px;color:#64748b;margin-top:2px;">
                            <xsl:value-of select="substring(MoTa, 1, 90)"/>...
                          </div>
                        </td>
                        <td><xsl:value-of select="MaDM"/><xsl:if test="TenDM != ''"> - <xsl:value-of select="TenDM"/></xsl:if></td>
                        <td><xsl:value-of select="DonViTinh"/></td>
                        <td class="price"><xsl:value-of select="format-number(GiaBan, '#,##0')"/> đ</td>
                        <td><xsl:value-of select="SoLuongTon"/></td>
                        <td><xsl:value-of select="XuatXu"/></td>
                        <td><strong><xsl:value-of select="LuotBan"/></strong></td>
                        <td>
                          <xsl:choose>
                            <xsl:when test="DangBan = 'true'">
                              <span class="badge badge-on">Đang bán</span>
                            </xsl:when>
                            <xsl:otherwise>
                              <span class="badge badge-off">Ngừng bán</span>
                            </xsl:otherwise>
                          </xsl:choose>
                        </td>
                      </tr>
                    </xsl:for-each>
                  </tbody>
                </table>
              </xsl:otherwise>
            </xsl:choose>
          </div>

          <div class="footer">
            <strong>Đồ án Công nghệ XML - Website Bán Nông Sản Trực Tuyến</strong> | Nhóm 15 - Lớp 126CNX02 (ĐH Sư phạm Kỹ thuật - ĐH Đà Nẵng)<br/>
            Sinh viên: Nguyễn Đỗ Hữu Giang (2415053122312) &amp; Đoàn Ngọc Tường (2415053122348) | GVHD: Thầy Ngô Lê Quân
          </div>
        </div>
      </body>
    </html>
  </xsl:template>
</xsl:stylesheet>
