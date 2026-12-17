<?xml version="1.0" encoding="utf-8"?>
<xsl:stylesheet version="1.0" xmlns:xsl="http://www.w3.org/1999/XSL/Transform">
  <xsl:output method="html" encoding="utf-8" indent="yes" />
  <xsl:template match="/">
    <html lang="vi">
      <head>
        <meta charset="utf-8" />
        <title>Hóa đơn #<xsl:value-of select="invoice/@id" /> - XSLT</title>
        <style>
          body { font-family: 'Segoe UI', Arial, sans-serif; background: #f3f8f5; color: #2b2b2b; margin: 24px; }
          .invoice-box { max-width: 820px; margin: auto; background: #fff; padding: 32px; border-radius: 12px; border: 1px solid #d4e4da; }
          .header { display: flex; justify-content: space-between; align-items: flex-start; border-bottom: 2px solid #1b6b42; padding-bottom: 16px; margin-bottom: 20px; }
          h1 { margin: 0; color: #1b6b42; font-size: 22px; }
          .meta { font-size: 14px; line-height: 1.6; }
          table { width: 100%; border-collapse: collapse; margin-top: 18px; font-size: 14px; }
          th { background: #1b6b42; color: #fff; padding: 10px 12px; text-align: left; }
          td { padding: 10px 12px; border-bottom: 1px solid #e3efe8; }
          .num { text-align: right; }
          .total { margin-top: 18px; text-align: right; font-size: 18px; color: #2b8a57; font-weight: 700; }
          @media print { body { background: #fff; margin: 0; } .invoice-box { border: none; } }
        </style>
      </head>
      <body>
        <div class="invoice-box">
          <div class="header">
            <div>
              <h1>NỘI THẤT NGUYỄN PHÁT</h1>
              <div>Hóa đơn điện tử (Render từ XML + XSLT)</div>
            </div>
            <div class="meta" style="text-align:right">
              <div><strong>Mã đơn: #<xsl:value-of select="invoice/@id" /></strong></div>
              <div>Trạng thái: <xsl:value-of select="invoice/@statusLabel" /></div>
              <div>Ngày tạo: <xsl:value-of select="substring(invoice/createdAt, 1, 10)" /></div>
            </div>
          </div>
          <div class="meta">
            <div><strong>Người nhận:</strong> <xsl:value-of select="invoice/customer/receiverName" /> — <xsl:value-of select="invoice/customer/phone" /></div>
            <div><strong>Địa chỉ giao hàng:</strong> <xsl:value-of select="invoice/customer/address" /></div>
            <div><strong>Nhân viên giao:</strong> <xsl:value-of select="invoice/shipper" /> | <strong>Voucher:</strong> <xsl:value-of select="invoice/voucher" /></div>
          </div>
          <table>
            <thead>
              <tr><th>Mã SP</th><th>Sản phẩm</th><th class="num">SL</th><th class="num">Đơn giá</th><th class="num">Thành tiền</th></tr>
            </thead>
            <tbody>
              <xsl:for-each select="invoice/items/item">
                <tr>
                  <td>#<xsl:value-of select="@MaSanPham" /></td>
                  <td><xsl:value-of select="TenSanPham" /></td>
                  <td class="num"><xsl:value-of select="SoLuong" /></td>
                  <td class="num"><xsl:value-of select="format-number(DonGia, '#,##0')" /> đ</td>
                  <td class="num"><strong><xsl:value-of select="format-number(ThanhTien, '#,##0')" /> đ</strong></td>
                </tr>
              </xsl:for-each>
            </tbody>
          </table>
          <div class="total">Tổng thanh toán: <xsl:value-of select="format-number(invoice/totalAmount, '#,##0')" /> đ</div>
        </div>
      </body>
    </html>
  </xsl:template>
</xsl:stylesheet>
