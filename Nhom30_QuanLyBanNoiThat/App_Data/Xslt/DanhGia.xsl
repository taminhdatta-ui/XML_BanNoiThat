<?xml version="1.0" encoding="utf-8"?>
<xsl:stylesheet version="1.0" xmlns:xsl="http://www.w3.org/1999/XSL/Transform">
  <xsl:output method="html" encoding="utf-8" indent="yes" />
  <xsl:template match="/">
    <html lang="vi">
      <head>
        <meta charset="utf-8" />
        <title>Danh sách Đánh giá - XSLT</title>
        <style>
          body { font-family: 'Segoe UI', Arial, sans-serif; background: #f3f8f5; color: #2b2b2b; margin: 24px; }
          .sheet { max-width: 960px; margin: auto; background: #fff; padding: 28px; border-radius: 12px; border: 1px solid #d4e4da; }
          h1 { color: #1b6b42; margin: 0 0 6px; font-size: 22px; }
          table { width: 100%; border-collapse: collapse; font-size: 14px; margin-top: 14px; }
          th { background: #1b6b42; color: #fff; text-align: left; padding: 10px 12px; }
          td { padding: 10px 12px; border-bottom: 1px solid #e3efe8; }
        </style>
      </head>
      <body>
        <div class="sheet">
          <h1>Nội Thất Nguyễn Phát — Đánh giá Khách hàng (XSLT)</h1>
          <table>
            <thead>
              <tr><th>ID</th><th>Mã SP</th><th>Mã KH</th><th>Mã ĐH</th><th>Số sao</th><th>Bình luận</th><th>Ngày tạo</th></tr>
            </thead>
            <tbody>
              <xsl:for-each select="comments/comment">
                <tr>
                  <td>#<xsl:value-of select="@id" /></td>
                  <td>#<xsl:value-of select="@idSanPham" /></td>
                  <td>#<xsl:value-of select="@idKhachHang" /></td>
                  <td>#<xsl:value-of select="@idDonHang" /></td>
                  <td><strong><xsl:value-of select="SoSao" /> / 5 ★</strong></td>
                  <td><xsl:value-of select="BinhLuan" /></td>
                  <td><xsl:value-of select="substring(NgayTao, 1, 10)" /></td>
                </tr>
              </xsl:for-each>
            </tbody>
          </table>
        </div>
      </body>
    </html>
  </xsl:template>
</xsl:stylesheet>
