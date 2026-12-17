<?xml version="1.0" encoding="utf-8"?>
<xsl:stylesheet version="1.0" xmlns:xsl="http://www.w3.org/1999/XSL/Transform">
  <xsl:output method="html" encoding="utf-8" indent="yes" doctype-system="about:legacy-compat"/>

  <xsl:param name="keyword" select="''"/>

  <xsl:variable name="upper">ABCDEFGHIJKLMNOPQRSTUVWXYZÀÁÂÃÈÉÊÌÍÒÓÔÕÙÚĂĐĨŨƠƯẠẢẤẦẨẪẬẮẰẲẴẶẸẺẼẾỀỂỄỆỈỊỌỎỐỒỔỖỘỚỜỞỠỢỤỦỨỪỬỮỰỲỴỶỸ</xsl:variable>
  <xsl:variable name="lower">abcdefghijklmnopqrstuvwxyzàáâãèéêìíòóôõùúăđĩũơưạảấầẩẫậắằẳẵặẹẻẽếềểễệỉịọỏốồổỗộớờởỡợụủứừửữựỳỵỷỹ</xsl:variable>
  <xsl:variable name="kwLower" select="translate($keyword, $upper, $lower)"/>

  <xsl:template match="/DanhSachTinTuc">
    <xsl:variable name="filtered" select="TinTuc[
      $kwLower = '' or contains(translate(TieuDe, $upper, $lower), $kwLower)
                    or contains(translate(TomTat, $upper, $lower), $kwLower)
                    or contains(translate(NoiDung, $upper, $lower), $kwLower)
                    or contains(translate(MaTin, $upper, $lower), $kwLower)
    ]"/>

    <html lang="vi">
      <head>
        <meta charset="utf-8"/>
        <meta name="viewport" content="width=device-width, initial-scale=1"/>
        <title>Bản Tin Nông Nghiệp Sạch (XSLT) - Nhóm 15</title>
        <style>
          * { box-sizing: border-box; }
          body { font-family: 'Segoe UI', system-ui, sans-serif; margin: 0; padding: 24px; background: #f0f7f2; color: #1b3022; }
          .wrap { max-width: 980px; margin: 0 auto; }
          .hero { background: linear-gradient(135deg, #14532d, #15803d, #10b981); color: #fff; padding: 28px 32px; border-radius: 16px; margin-bottom: 22px; display: flex; justify-content: space-between; align-items: center; flex-wrap: wrap; gap: 14px; }
          .hero h1 { margin: 0 0 6px; font-size: 24px; }
          .hero p { margin: 0; opacity: .92; font-size: 14px; }
          .pill { background: rgba(255,255,255,0.2); padding: 6px 14px; border-radius: 999px; font-size: 13px; font-weight: 600; }
          .article { background: #fff; border-radius: 14px; padding: 22px 26px; margin-bottom: 18px; border: 1px solid #d1fae5; box-shadow: 0 6px 18px rgba(20, 83, 45, 0.06); }
          .article-top { display: flex; justify-content: space-between; align-items: center; gap: 10px; margin-bottom: 8px; font-size: 12.5px; color: #15803d; font-weight: 600; }
          .article h2 { margin: 0 0 10px; font-size: 19px; color: #14532d; }
          .summary { background: #f0fdf4; border-left: 4px solid #22c55e; padding: 10px 14px; border-radius: 0 8px 8px 0; font-style: italic; color: #166534; margin-bottom: 12px; font-size: 14px; }
          .content { line-height: 1.7; color: #334155; font-size: 14.5px; margin: 0; }
          .empty { background: #fff; border-radius: 14px; padding: 48px; text-align: center; color: #64748b; }
          .footer { text-align: center; font-size: 12.5px; color: #475569; margin-top: 24px; padding: 16px; background: #fff; border-radius: 12px; }
        </style>
      </head>
      <body>
        <div class="wrap">
          <div class="hero">
            <div>
              <h1>BẢN TIN NÔNG NGHIỆP SẠCH VIỆT NAM (XSLT)</h1>
              <p>Biến đổi trực tiếp từ <strong>TinTuc.xml</strong> thông qua <strong>DanhSachTinTuc.xslt</strong></p>
            </div>
            <div class="pill">
              Tìm thấy <xsl:value-of select="count($filtered)"/> bài viết
              <xsl:if test="$keyword != ''"> cho từ khóa "<xsl:value-of select="$keyword"/>"</xsl:if>
            </div>
          </div>

          <xsl:choose>
            <xsl:when test="count($filtered) = 0">
              <div class="empty">Không có bài viết nào phù hợp với từ khóa đã nhập.</div>
            </xsl:when>
            <xsl:otherwise>
              <xsl:for-each select="$filtered">
                <xsl:sort select="NgayDang" order="descending"/>
                <div class="article">
                  <div class="article-top">
                    <span>Mã tin: <xsl:value-of select="MaTin"/></span>
                    <span>Ngày đăng: <xsl:value-of select="substring(NgayDang, 1, 10)"/> (<xsl:value-of select="substring(NgayDang, 12, 5)"/>)</span>
                  </div>
                  <h2><xsl:value-of select="TieuDe"/></h2>
                  <div class="summary"><xsl:value-of select="TomTat"/></div>
                  <p class="content"><xsl:value-of select="NoiDung"/></p>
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
