<?xml version="1.0" encoding="utf-8"?>
<xsl:stylesheet version="1.0" xmlns:xsl="http://www.w3.org/1999/XSL/Transform">
  <xsl:output method="html" encoding="utf-8" indent="yes" />
  <xsl:template match="/">
    <html lang="vi">
      <head>
        <meta charset="utf-8" />
        <title>Danh mục Nội thất - XSLT</title>
        <style>
          body { font-family: 'Segoe UI', Arial, sans-serif; background: #f3f8f5; color: #2b2b2b; margin: 24px; }
          .sheet { max-width: 900px; margin: auto; background: #fff; padding: 28px; border-radius: 12px; border: 1px solid #d4e4da; }
          h1 { color: #1b6b42; margin: 0 0 6px; font-size: 22px; }
          .sub { color: #6d665f; font-size: 13px; margin-bottom: 18px; }
          table { width: 100%; border-collapse: collapse; font-size: 14px; }
          th { background: #2b8a57; color: #fff; text-align: left; padding: 10px 12px; }
          td { padding: 10px 12px; border-bottom: 1px solid #e3efe8; }
          tr:nth-child(even) td { background: #f8fcf9; }
        </style>
      </head>
      <body>
        <div class="sheet">
          <h1>Nội Thất Nguyễn Phát — Danh mục Sản phẩm (XSLT)</h1>
          <div class="sub">Tổng số danh mục: <strong><xsl:value-of select="count(categories/category)" /></strong></div>
          <table>
            <thead>
              <tr>
                <th>Mã DM</th>
                <th>Tên danh mục</th>
                <th>Mô tả</th>
              </tr>
            </thead>
            <tbody>
              <xsl:for-each select="categories/category">
                <tr>
                  <td>#<xsl:value-of select="@id" /></td>
                  <td><strong><xsl:value-of select="TenDanhMuc" /></strong></td>
                  <td><xsl:value-of select="MoTa" /></td>
                </tr>
              </xsl:for-each>
            </tbody>
          </table>
        </div>
      </body>
    </html>
  </xsl:template>
</xsl:stylesheet>
