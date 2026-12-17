THƯ MỤC MÔ HÌNH 3D (GLB / glTF) - NGUYÊN PHÁT FURNITURE
=========================================================

Các file .glb hiện có trong thư mục này là mô hình 3D định dạng chuẩn glTF 2.0 nhị phân (.glb)
được Three.js (GLTFLoader + OrbitControls) nạp trực tiếp trên trang chi tiết sản phẩm.

Danh sách file mẫu:
- sofa-goc-l.glb
- ban-an-go-soi.glb
- giuong-ngu-go-oc-cho.glb
- ke-tivi-bac-au.glb
- ban-lam-viec-minimal.glb
- ghe-thu-gian-eames.glb
- tu-quan-ao-canh-lua.glb
- ban-tra-tron-doi.glb

Hướng dẫn thay thế bằng file .glb thật chi tiết cao:
1. Tải mô hình nội thất định dạng .glb (từ Sketchfab, Poly Pizza, Blender hoặc tự xuất).
2. Chép đè file .glb vào thư mục wwwroot/models/ với tên tương ứng, hoặc tải lên trong trang Quản trị -> Sản phẩm.
3. Trong CSDL bảng SanPham, cột Model3D lưu đường dẫn dạng: /models/ten-file.glb
4. Nếu cột Model3D để trống (NULL), trang chi tiết sẽ hiển thị thông báo "Sản phẩm này chưa có mô hình 3D".
