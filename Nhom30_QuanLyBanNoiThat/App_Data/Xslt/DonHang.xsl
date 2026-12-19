<?xml version="1.0" encoding="utf-8"?>
<xsl:stylesheet version="1.0" xmlns:xsl="http://www.w3.org/1999/XSL/Transform">
  <xsl:output method="html" encoding="utf-8" indent="yes" />
  <xsl:template match="/">
    <html lang="vi">
      <head>
        <meta charset="utf-8" />
        <title>Báo cáo Đơn hàng - XSLT</title>
        <style>
          body { font-family: 'Segoe UI', Arial, sans-serif; background: #f3f8f5; color: #2b2b2b; margin: 24px; }
          .sheet { max-width: 1120px; margin: auto; background: #fff; padding: 28px; border-radius: 12px; border: 1px solid #d4e4da; }
          h1 { color: #1b6b42; margin: 0 0 6px; font-size: 22px; }
          .sub { color: #6d665f; font-size: 13px; margin-bottom: 18px; }
          table { width: 100%; border-collapse: collapse; font-size: 14px; }
          th { background: #1b6b42; color: #fff; text-align: left; padding: 10px 12px; }
          td { padding: 10px 12px; border-bottom: 1px solid #e3efe8; }
          tr:nth-child(even) td { background: #f8fcf9; }
          .num { text-align: right; }
        </style>
      </head>
      <body>
        <div class="sheet">
          <h1>Nội Thất Nguyễn Phát — Tổng hợp Đơn hàng (XSLT)</h1>
          <div class="sub">
            Tổng số đơn: <strong><xsl:value-of select="count(orders/order)" /></strong> |
            Tổng giá trị: <strong><xsl:value-of select="format-number(sum(orders/order/TongTien), '#,##0')" /> đ</strong>
          </div>
          <table>
            <thead>
              <tr>
                <th>Mã ĐH</th>
                <th>Khách hàng</th>
                <th>Người nhận</th>
                <th>Địa chỉ giao</th>
                <th>NV Giao</th>
                <th class="num">Tổng tiền</th>
                <th>Trạng thái</th>
                <th>Ngày tạo</th>
              </tr>
            </thead>
            <tbody>
              <xsl:for-each select="orders/order">
                <tr>
                  <td>#<xsl:value-of select="@id" /></td>
                  <td><xsl:value-of select="TenKhachHang" /></td>
                  <td><xsl:value-of select="TenNguoiNhan" /></td>
                  <td><xsl:value-of select="DiaChiGiaoHang" /></td>
                  <td><xsl:value-of select="TenNhanVienGiao" /></td>
                  <td class="num"><strong><xsl:value-of select="format-number(TongTien, '#,##0')" /> đ</strong></td>
                  <td>
                    <xsl:choose>
                      <xsl:when test="TrangThaiDon = 0">Chờ xác nhận</xsl:when>
                      <xsl:when test="TrangThaiDon = 1">Đã xác nhận</xsl:when>
                      <xsl:when test="TrangThaiDon = 2">Đang chuẩn bị</xsl:when>
                      <xsl:when test="TrangThaiDon = 3">Đang giao</xsl:when>
                      <xsl:when test="TrangThaiDon = 4">Hoàn thành</xsl:when>
                      <xsl:otherwise>Đã hủy</xsl:otherwise>
                    </xsl:choose>
                  </td>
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
