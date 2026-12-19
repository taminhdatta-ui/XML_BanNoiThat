<?xml version="1.0" encoding="utf-8"?>
<xsl:stylesheet version="1.0" xmlns:xsl="http://www.w3.org/1999/XSL/Transform">
  <xsl:output method="html" encoding="utf-8" indent="yes" />
  <xsl:template match="/">
    <html lang="vi">
      <head>
        <meta charset="utf-8" />
        <title>Danh sách Khuyến mãi - XSLT</title>
        <style>
          body { font-family: 'Segoe UI', Arial, sans-serif; background: #f3f8f5; color: #2b2b2b; margin: 24px; }
          .sheet { max-width: 960px; margin: auto; background: #fff; padding: 28px; border-radius: 12px; border: 1px solid #d4e4da; }
          h1 { color: #2b8a57; margin: 0 0 6px; font-size: 22px; }
          table { width: 100%; border-collapse: collapse; font-size: 14px; margin-top: 14px; }
          th { background: #2b8a57; color: #fff; text-align: left; padding: 10px 12px; }
          td { padding: 10px 12px; border-bottom: 1px solid #e3efe8; }
        </style>
      </head>
      <body>
        <div class="sheet">
          <h1>Nội Thất Nguyễn Phát — Chương trình Voucher &amp; Khuyến mãi (XSLT)</h1>
          <table>
            <thead>
              <tr><th>ID</th><th>Mã Code</th><th>Đối tượng KH</th><th>Mô tả</th><th>Loại giảm</th><th>Giá trị</th><th>Hạn dùng</th></tr>
            </thead>
            <tbody>
              <xsl:for-each select="vouchers/voucher">
                <tr>
                  <td>#<xsl:value-of select="@id" /></td>
                  <td><strong><xsl:value-of select="MaCode" /></strong></td>
                  <td>
                    <xsl:choose>
                      <xsl:when test="@idKhachHang">KH #<xsl:value-of select="@idKhachHang" /></xsl:when>
                      <xsl:otherwise>Dùng chung</xsl:otherwise>
                    </xsl:choose>
                  </td>
                  <td><xsl:value-of select="MoTa" /></td>
                  <td><xsl:value-of select="LoaiGiam" /></td>
                  <td><xsl:value-of select="GiaTriGiam" /></td>
                  <td><xsl:value-of select="substring(NgayKetThuc, 1, 10)" /></td>
                </tr>
              </xsl:for-each>
            </tbody>
          </table>
        </div>
      </body>
    </html>
  </xsl:template>
</xsl:stylesheet>
