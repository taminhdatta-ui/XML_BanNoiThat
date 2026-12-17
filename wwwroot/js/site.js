// ==================== LIVE SEARCH (BÀI 8 - ĐỌC XML QUA FETCH API) ====================
(function () {
    const input = document.getElementById("headerLiveSearch");
    const dropdown = document.getElementById("headerLiveDropdown");
    if (!input || !dropdown) return;

    let timer = null;

    input.addEventListener("input", function () {
        const q = input.value.trim();
        clearTimeout(timer);
        if (!q) {
            dropdown.classList.remove("open");
            dropdown.innerHTML = "";
            return;
        }
        timer = setTimeout(async () => {
            try {
                const res = await fetch(`/Xml/TimKiem?q=${encodeURIComponent(q)}`);
                const data = await res.json();
                if (!data.items || data.items.length === 0) {
                    dropdown.innerHTML = `<div class="live-footer">Không tìm thấy sản phẩm phù hợp với "${escapeHtml(q)}"</div>`;
                    dropdown.classList.add("open");
                    return;
                }
                const rows = data.items.map(item => `
                    <a class="live-item" href="${item.url}">
                        <img src="${item.hinhAnh}" alt="${escapeHtml(item.ten)}" />
                        <div style="flex:1;min-width:0;">
                            <div class="live-item-title">${escapeHtml(item.ten)}</div>
                            <div class="live-item-meta">${escapeHtml(item.danhMuc)} • ${escapeHtml(item.chatLieu)} ${item.co3D ? "• 🧊 Có 3D" : ""}</div>
                        </div>
                        <strong style="color:#1B4332;white-space:nowrap;">${item.giaFormatted}</strong>
                    </a>
                `).join("");
                dropdown.innerHTML = rows + `<div class="live-footer">Tìm từ SanPham.xml: ${data.total} kết quả (${data.elapsedMs} ms)</div>`;
                dropdown.classList.add("open");
            } catch {
                dropdown.classList.remove("open");
            }
        }, 180);
    });

    document.addEventListener("click", function (e) {
        if (!e.target.closest(".header-search")) {
            dropdown.classList.remove("open");
        }
    });
})();

function toggleMobileNav() {
    const nav = document.getElementById("mainNavLinks");
    if (nav) nav.classList.toggle("open");
}

function escapeHtml(str) {
    return String(str ?? "")
        .replace(/&/g, "&amp;")
        .replace(/</g, "&lt;")
        .replace(/>/g, "&gt;")
        .replace(/"/g, "&quot;");
}

// ==================== AJAX ADD TO CART ====================
async function addToCartAjax(maSanPham, qtyInputId) {
    const qtyEl = qtyInputId ? document.getElementById(qtyInputId) : null;
    const soLuong = qtyEl ? parseInt(qtyEl.value || "1", 10) : 1;
    const body = new URLSearchParams({ maSanPham: String(maSanPham), soLuong: String(soLuong) });
    const res = await fetch("/GioHang/Them", {
        method: "POST",
        headers: {
            "Content-Type": "application/x-www-form-urlencoded",
            "X-Requested-With": "XMLHttpRequest"
        },
        body
    });
    const data = await res.json();
    if (data.ok) {
        const badge = document.getElementById("navCartBadge");
        if (badge) badge.textContent = data.count;
        showToast(data.message);
    }
}

function showToast(msg) {
    let el = document.getElementById("npfToast");
    if (!el) {
        el = document.createElement("div");
        el.id = "npfToast";
        el.style.cssText = "position:fixed;top:78px;right:20px;z-index:1200;background:#1B4332;color:#fff;padding:12px 18px;border-radius:10px;box-shadow:0 10px 26px rgba(0,0,0,.22);font-weight:600;font-size:14px;";
        document.body.appendChild(el);
    }
    el.textContent = msg;
    el.style.display = "block";
    clearTimeout(el._t);
    el._t = setTimeout(() => { el.style.display = "none"; }, 2600);
}
