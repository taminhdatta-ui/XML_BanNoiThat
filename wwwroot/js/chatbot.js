// ==================== CHATBOT TƯ VẤN NỘI THẤT ====================
(function () {
    const launcher = document.getElementById("chatbotLauncher");
    const box = document.getElementById("chatbotBox");
    const closeBtn = document.getElementById("chatbotClose");
    const form = document.getElementById("chatbotForm");
    const input = document.getElementById("chatbotInput");
    const messages = document.getElementById("chatbotMessages");
    const chips = document.querySelectorAll(".chat-chip");

    if (!launcher || !box) return;

    launcher.addEventListener("click", () => {
        box.classList.toggle("open");
        if (box.classList.contains("open")) input?.focus();
    });

    closeBtn?.addEventListener("click", () => box.classList.remove("open"));

    chips.forEach(chip => {
        chip.addEventListener("click", () => {
            const text = chip.getAttribute("data-q") || chip.textContent;
            sendChat(text);
        });
    });

    form?.addEventListener("submit", (e) => {
        e.preventDefault();
        const text = (input.value || "").trim();
        if (!text) return;
        input.value = "";
        sendChat(text);
    });

    async function sendChat(text) {
        appendMsg(text, "user");
        const loadingEl = appendMsg("Đang tra cứu sản phẩm trong kho...", "bot");

        try {
            const res = await fetch("/api/chat", {
                method: "POST",
                headers: { "Content-Type": "application/json" },
                body: JSON.stringify({ message: text })
            });
            const data = await res.json();
            loadingEl.remove();
            appendBotReply(data);
        } catch {
            loadingEl.textContent = "Xin lỗi, hiện không kết nối được máy chủ tư vấn.";
        }
    }

    function appendMsg(text, role) {
        const div = document.createElement("div");
        div.className = `chat-msg ${role === "user" ? "chat-user" : "chat-bot"}`;
        div.textContent = text;
        messages.appendChild(div);
        messages.scrollTop = messages.scrollHeight;
        return div;
    }

    function appendBotReply(data) {
        const wrap = document.createElement("div");
        wrap.className = "chat-msg chat-bot";
        const formatted = escapeHtml(data.reply || "").replace(/\*\*(.+?)\*\*/g, "<strong>$1</strong>");
        wrap.innerHTML = `<div>${formatted}</div><div style="font-size:10px;color:#616E7C;margin-top:4px;">Nguồn: ${escapeHtml(data.mode || "Database")}</div>`;
        messages.appendChild(wrap);

        if (data.products && data.products.length > 0) {
            const list = document.createElement("div");
            list.className = "chat-products";
            data.products.forEach(p => {
                const a = document.createElement("a");
                a.className = "chat-prod-card";
                a.href = p.url;
                a.innerHTML = `
                    <img src="${p.hinhAnh || '/images/products/sofa-emerald.svg'}" alt="${escapeHtml(p.tenSanPham)}" />
                    <div style="flex:1;min-width:0;">
                        <div style="font-weight:700;font-size:12.5px;color:#1B4332;">${escapeHtml(p.tenSanPham)}</div>
                        <div style="font-size:11.5px;color:#616E7C;">${Number(p.giaBan).toLocaleString('vi-VN')} đ ${p.coMoHinh3D ? '• 🧊 3D' : ''}</div>
                    </div>
                `;
                list.appendChild(a);
            });
            messages.appendChild(list);
        }

        messages.scrollTop = messages.scrollHeight;
    }
})();
