<?xml version="1.0" encoding="utf-8"?>
<xsl:stylesheet version="1.0" xmlns:xsl="http://www.w3.org/1999/XSL/Transform">
  <xsl:output method="html" encoding="utf-8" indent="yes"/>

  <xsl:template match="/BaoCaoBanHang">
    <html lang="vi">
      <head>
        <meta charset="utf-8"/>
        <title>Báo Cáo Doanh Thu - Nguyên Phát Furniture</title>
        <style>
          * { box-sizing: border-box; }
          body { font-family: 'Segoe UI', Arial, sans-serif; background: #f4f1ea; color: #1f2937; margin: 0; padding: 32px; }
          .sheet { max-width: 1080px; margin: 0 auto; background: #fff; border-radius: 16px; padding: 36px; box-shadow: 0 10px 30px rgba(27,67,50,.1); border: 1px solid #e5dfd5; }
          .top { display: flex; justify-content: space-between; gap: 20px; border-bottom: 3px solid #1B4332; padding-bottom: 20px; margin-bottom: 24px; }
          .brand { font-size: 24px; font-weight: 800; color: #1B4332; letter-spacing: .4px; }
          .sub { color: #52606d; font-size: 13px; margin-top: 4px; line-height: 1.5; }
          .report-title { text-align: right; }
          .report-title h1 { margin: 0; font-size: 22px; color: #8C6239; text-transform: uppercase; }
          .report-title p { margin: 6px 0 0; font-size: 13px; color: #4b5563; }
          .kpis { display: grid; grid-template-columns: repeat(4, 1fr); gap: 16px; margin-bottom: 28px; }
          .kpi { background: #f8f6f0; border: 1px solid #e5dfd5; border-left: 4px solid #1B4332; border-radius: 10px; padding: 14px 16px; }
          .kpi-label { font-size: 12px; color: #6b7280; text-transform: uppercase; font-weight: 600; }
          .kpi-val { font-size: 20px; font-weight: 800; color: #1B4332; margin-top: 6px; }
          table { width: 100%; border-collapse: collapse; margin-top: 8px; }
          th { background: #1B4332; color: #fff; padding: 12px; font-size: 13px; text-align: left; }
          th.num, td.num { text-align: right; }
          td { padding: 11px 12px; border-bottom: 1px solid #ece7dc; font-size: 14px; }
          tr:nth-child(even) td { background: #faf8f4; }
          .bar-bg { width: 110px; height: 8px; background: #e5dfd5; border-radius: 99px; overflow: hidden; display: inline-block; vertical-align: middle; margin-right: 8px; }
          .bar-fill { height: 100%; background: linear-gradient(90deg, #1B4332, #8C6239); }
          tfoot td { background: #eef5f0 !important; font-weight: 800; color: #1B4332; border-top: 2px solid #1B4332; font-size: 15px; }
          .actions { margin-top: 26px; display: flex; justify-content: space-between; align-items: center; }
          .btn-print { background: #1B4332; color: #fff; border: none; padding: 11px 22px; border-radius: 8px; font-weight: 600; cursor: pointer; }
          .sign { text-align: right; font-size: 13px; color: #4b5563; }
          @media print {
            body { background: #fff; padding: 0; }
            .sheet { box-shadow: none; border: none; padding: 12px; }
            .btn-print { display: none; }
          }
        </style>
      </head>
      <body>
        <div class="sheet">
          <div class="top">
            <div>
              <div class="brand"><xsl:value-of select="DoanhNghiep/Ten"/></div>
              <div class="sub">
                Địa chỉ: <xsl:value-of select="DoanhNghiep/DiaChi"/><br/>
                Hotline: <xsl:value-of select="DoanhNghiep/DienThoai"/> • Website: <xsl:value-of select="DoanhNghiep/Website"/>
              </div>
            </div>
            <div class="report-title">
              <h1>Báo Cáo Thống Kê Bán Nội Thất</h1>
              <p>Ngày xuất: <strong><xsl:value-of select="NgayXuatBaoCao"/></strong></p>
              <p>Kỳ thống kê: <xsl:value-of select="KyBaoCao"/></p>
            </div>
          </div>

          <div class="kpis">
            <div class="kpi">
              <div class="kpi-label">Tổng đơn hàng</div>
              <div class="kpi-val"><xsl:value-of select="TongHop/TongDonHang"/></div>
            </div>
            <div class="kpi">
              <div class="kpi-label">Tổng số lượng bán</div>
              <div class="kpi-val"><xsl:value-of select="TongHop/TongSoLuongBan"/> sản phẩm</div>
            </div>
            <div class="kpi">
              <div class="kpi-label">Số mặt hàng phát sinh</div>
              <div class="kpi-val"><xsl:value-of select="count(DanhSachSanPham/SanPham)"/></div>
            </div>
            <div class="kpi">
              <div class="kpi-label">Tổng doanh thu</div>
              <div class="kpi-val"><xsl:value-of select="format-number(TongHop/TongDoanhThu, '#,##0')"/> đ</div>
            </div>
          </div>

          <table>
            <thead>
              <tr>
                <th>STT</th>
                <th>Mã SP</th>
                <th>Tên sản phẩm</th>
                <th>Danh mục</th>
                <th class="num">Đơn giá TB</th>
                <th class="num">SL đã bán</th>
                <th class="num">Tỷ trọng</th>
                <th class="num">Doanh thu</th>
              </tr>
            </thead>
            <tbody>
              <xsl:for-each select="DanhSachSanPham/SanPham">
                <tr>
                  <td><xsl:value-of select="position()"/></td>
                  <td>#SP<xsl:value-of select="@MaSanPham"/></td>
                  <td><strong><xsl:value-of select="TenSanPham"/></strong></td>
                  <td><xsl:value-of select="TenDanhMuc"/></td>
                  <td class="num"><xsl:value-of select="format-number(DonGia, '#,##0')"/> đ</td>
                  <td class="num"><xsl:value-of select="SoLuongDaBan"/></td>
                  <td class="num">
                    <span class="bar-bg">
                      <span class="bar-fill">
                        <xsl:attribute name="style">width: <xsl:value-of select="TyTrongPhanTram"/>%;</xsl:attribute>
                      </span>
                    </span>
                    <xsl:value-of select="TyTrongPhanTram"/>%
                  </td>
                  <td class="num"><strong><xsl:value-of select="format-number(DoanhThu, '#,##0')"/> đ</strong></td>
                </tr>
              </xsl:for-each>
            </tbody>
            <tfoot>
              <tr>
                <td colspan="5">TỔNG CỘNG DOANH THU BÁN HÀNG</td>
                <td class="num"><xsl:value-of select="TongHop/TongSoLuongBan"/></td>
                <td class="num">100%</td>
                <td class="num"><xsl:value-of select="format-number(TongHop/TongDoanhThu, '#,##0')"/> đ</td>
              </tr>
            </tfoot>
          </table>

          <div class="actions">
            <button class="btn-print" onclick="window.print()">In báo cáo</button>
            <div class="sign">
              Người lập báo cáo: <strong>Hệ thống Nguyên Phát Furniture XML</strong><br/>
              Tạo từ: <code>BaoCaoBanHang.xml</code> + <code>BaoCaoTemplate.xslt</code>
            </div>
          </div>
        </div>
      </body>
    </html>
  </xsl:template>
</xsl:stylesheet>
