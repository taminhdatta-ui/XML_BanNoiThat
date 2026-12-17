<?xml version="1.0" encoding="utf-8"?>
<xsl:stylesheet version="1.0" xmlns:xsl="http://www.w3.org/1999/XSL/Transform">
  <xsl:output method="html" encoding="utf-8" indent="yes"/>

  <xsl:template match="/">
    <html lang="vi">
      <head>
        <meta charset="utf-8"/>
        <title>Danh sách sản phẩm - Nguyên Phát Furniture</title>
        <style>
          body { font-family: 'Segoe UI', Arial, sans-serif; background: #f6f4ef; color: #1f2937; margin: 0; padding: 32px; }
          .header { max-width: 1120px; margin: 0 auto 24px; display: flex; justify-content: space-between; align-items: flex-end; border-bottom: 3px solid #1B4332; padding-bottom: 14px; }
          .header h1 { margin: 0; color: #1B4332; font-size: 26px; }
          .header p { margin: 4px 0 0; color: #6b7280; font-size: 14px; }
          .grid { max-width: 1120px; margin: 0 auto; display: grid; grid-template-columns: repeat(auto-fill, minmax(250px, 1fr)); gap: 20px; }
          .card { background: #fff; border-radius: 14px; overflow: hidden; border: 1px solid #e5dfd5; box-shadow: 0 6px 18px rgba(27,67,50,.08); display: flex; flex-direction: column; }
          .card img { width: 100%; height: 180px; object-fit: cover; background: #f7f5f0; }
          .card-body { padding: 16px; flex: 1; display: flex; flex-direction: column; gap: 6px; }
          .code { font-size: 12px; font-weight: 700; color: #8C6239; letter-spacing: 0.5px; }
          .name { font-size: 16px; font-weight: 700; color: #1B4332; margin: 0; }
          .meta { font-size: 13px; color: #4b5563; }
          .price { margin-top: auto; padding-top: 10px; font-size: 18px; font-weight: 800; color: #1B4332; }
          .btn-print { background: #1B4332; color: #fff; border: none; padding: 10px 18px; border-radius: 8px; cursor: pointer; font-weight: 600; }
          @media print { .btn-print { display: none; } body { background: #fff; padding: 12px; } }
        </style>
      </head>
      <body>
        <div class="header">
          <div>
            <h1>NGUYÊN PHÁT FURNITURE — CATALOGUE SẢN PHẨM</h1>
            <p>Xuất tự động từ XML bằng XslCompiledTransform (XSLT) • Tổng: <xsl:value-of select="count(//SanPham)"/> sản phẩm</p>
          </div>
          <button class="btn-print" onclick="window.print()">In danh sách</button>
        </div>
        <div class="grid">
          <xsl:for-each select="//SanPham">
            <div class="card">
              <img alt="{TenSanPham}">
                <xsl:attribute name="src"><xsl:value-of select="HinhAnh"/></xsl:attribute>
              </img>
              <div class="card-body">
                <div class="code">MÃ SP: #<xsl:value-of select="@MaSanPham"/><xsl:if test="not(@MaSanPham)"><xsl:value-of select="MaSanPham"/></xsl:if></div>
                <h3 class="name"><xsl:value-of select="TenSanPham"/></h3>
                <div class="meta">Chất liệu: <xsl:value-of select="ChatLieu"/></div>
                <div class="meta">Màu sắc: <xsl:value-of select="MauSac"/> • Tồn: <xsl:value-of select="SoLuongTon"/></div>
                <div class="price"><xsl:value-of select="format-number(GiaBan, '#,##0')"/> đ</div>
              </div>
            </div>
          </xsl:for-each>
        </div>
      </body>
    </html>
  </xsl:template>
</xsl:stylesheet>
