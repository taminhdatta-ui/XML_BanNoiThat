<?xml version="1.0" encoding="utf-8"?>
<xsl:stylesheet version="1.0" xmlns:xsl="http://www.w3.org/1999/XSL/Transform">
  <xsl:output method="html" encoding="utf-8" indent="yes"/>

  <xsl:template match="/">
    <html lang="vi">
      <head>
        <meta charset="utf-8"/>
        <title>Danh sách khách hàng - Nguyên Phát Furniture</title>
        <style>
          body { font-family: 'Segoe UI', Arial, sans-serif; background: #f6f4ef; color: #1f2937; margin: 0; padding: 32px; }
          .wrap { max-width: 1000px; margin: 0 auto; background: #fff; padding: 28px; border-radius: 14px; border: 1px solid #e5dfd5; }
          h1 { color: #1B4332; margin-top: 0; border-bottom: 3px solid #1B4332; padding-bottom: 10px; }
          table { width: 100%; border-collapse: collapse; margin-top: 16px; }
          th { background: #1B4332; color: #fff; padding: 10px 12px; text-align: left; font-size: 13px; }
          td { padding: 10px 12px; border-bottom: 1px solid #ece7dc; font-size: 14px; }
          tr:nth-child(even) td { background: #faf8f4; }
        </style>
      </head>
      <body>
        <div class="wrap">
          <h1>DANH SÁCH KHÁCH HÀNG — NGUYÊN PHÁT FURNITURE</h1>
          <p>Tổng số khách hàng: <strong><xsl:value-of select="count(//KhachHang)"/></strong></p>
          <table>
            <thead>
              <tr>
                <th>Mã KH</th>
                <th>Họ tên</th>
                <th>Số điện thoại</th>
                <th>Email</th>
                <th>Địa chỉ</th>
              </tr>
            </thead>
            <tbody>
              <xsl:for-each select="//KhachHang">
                <tr>
                  <td>#<xsl:value-of select="@MaKhachHang"/><xsl:if test="not(@MaKhachHang)"><xsl:value-of select="MaKhachHang"/></xsl:if></td>
                  <td><strong><xsl:value-of select="HoTen"/></strong></td>
                  <td><xsl:value-of select="SoDienThoai"/></td>
                  <td><xsl:value-of select="Email"/></td>
                  <td><xsl:value-of select="DiaChi"/></td>
                </tr>
              </xsl:for-each>
            </tbody>
          </table>
        </div>
      </body>
    </html>
  </xsl:template>
</xsl:stylesheet>
