window.NP = {
  debounce(fn, wait = 260) {
    let timer;
    return (...args) => {
      clearTimeout(timer);
      timer = setTimeout(() => fn(...args), wait);
    };
  },

  toast(message, ok = true) {
    const host = document.getElementById("np-toast-host");
    if (!host) return;
    const el = document.createElement("div");
    el.className = `alert ${ok ? "alert-success" : "alert-danger"} shadow-sm py-2 px-3 mb-2`;
    el.textContent = message;
    host.appendChild(el);
    setTimeout(() => el.remove(), 3200);
  },

  fallbackSvg(categoryName = "") {
    return window.npFallbackSvg ? window.npFallbackSvg(categoryName) : "";
  },

  async addToCart(maSanPham, soLuong = 1) {
    const res = await fetch(`/Orders/AddToCart?maSanPham=${maSanPham}&soLuong=${soLuong}`, {
      method: "POST"
    });
    const data = await res.json();
    if (data.success) {
      document.querySelectorAll(".np-cart-badge").forEach(b => (b.textContent = data.cartCount));
      this.toast(data.message, true);
    } else {
      this.toast(data.message || "Không thể thêm vào giỏ hàng.", false);
    }
  }
};
