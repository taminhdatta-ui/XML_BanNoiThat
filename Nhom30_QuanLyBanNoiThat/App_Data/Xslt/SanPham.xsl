<?xml version="1.0" encoding="utf-8"?>
<xsl:stylesheet version="1.0" xmlns:xsl="http://www.w3.org/1999/XSL/Transform">
  <xsl:output method="html" encoding="utf-8" indent="yes" />
  <xsl:template match="/">
    <html lang="vi">
      <head>
        <meta charset="utf-8" />
        <title>Báo cáo Danh sách Sản phẩm Nội thất - XSLT</title>
        <style>
          body { font-family: 'Segoe UI', Arial, sans-serif; background: #f3f8f5; color: #2b2b2b; margin: 24px; }
          .sheet { max-width: 1080px; margin: auto; background: #fff; padding: 28px; border-radius: 12px; border: 1px solid #d4e4da; }
          h1 { color: #1b6b42; margin: 0 0 6px; font-size: 22px; }
          .sub { color: #6d665f; font-size: 13px; margin-bottom: 18px; }
          table { width: 100%; border-collapse: collapse; font-size: 14px; }
          th { background: #1b6b42; color: #fff; text-align: left; padding: 10px 12px; }
          td { padding: 10px 12px; border-bottom: 1px solid #e3efe8; vertical-align: top; }
          tr:nth-child(even) td { background: #f8fcf9; }
          .num { text-align: right; font-variant-numeric: tabular-nums; }
          .badge { display: inline-block; padding: 2px 8px; border-radius: 999px; font-size: 12px; background: #e8f3ee; color: #245a46; }
          .badge-off { background: #fdecec; color: #a12b2b; }
        </style>
      </head>
      <body>
        <div class="sheet">
          <h1>Nội Thất Nguyễn Phát — Danh mục Sản phẩm (Xuất HTML từ XSLT)</h1>
          <div class="sub">Tổng số sản phẩm: <strong><xsl:value-of select="count(furnitures/furniture)" /></strong></div>
          <table>
            <thead>
              <tr>
                <th>Mã SP</th>
                <th>Mã DM</th>
                <th>Tên sản phẩm</th>
                <th>Mô tả</th>
                <th class="num">Giá bán (VNĐ)</th>
                <th class="num">Tồn kho</th>
                <th>Trạng thái</th>
              </tr>
            </thead>
            <tbody>
              <xsl:for-each select="furnitures/furniture">
                <tr>
                  <td>#<xsl:value-of select="@id" /></td>
                  <td><xsl:value-of select="@idDanhMuc" /></td>
                  <td><strong><xsl:value-of select="TenSanPham" /></strong></td>
                  <td><xsl:value-of select="MoTa" /></td>
                  <td class="num"><xsl:value-of select="format-number(GiaBan, '#,##0')" /> đ</td>
                  <td class="num"><xsl:value-of select="SoLuongTon" /></td>
                  <td>
                    <xsl:choose>
                      <xsl:when test="TrangThai = 1"><span class="badge">Đang bán</span></xsl:when>
                      <xsl:when test="TrangThai = 0"><span class="badge badge-off">Ẩn</span></xsl:when>
                      <xsl:otherwise><span class="badge badge-off">Ngừng bán</span></xsl:otherwise>
                    </xsl:choose>
                  </td>
                </tr>
              </xsl:for-each>
            </tbody>
          </table>
        </div>
      </body>
    </html>
  </xsl:template>
</xsl:stylesheet>
