// =========================================================================
// 1. Horizontal Auto-Sliding Product Carousels (Tự trượt ngang, dừng khi hover)
// =========================================================================
(function () {
    document.querySelectorAll('[data-product-carousel]').forEach(wrap => {
        const track = wrap.querySelector('.product-carousel-track');
        const prevBtn = wrap.querySelector('.carousel-nav-prev');
        const nextBtn = wrap.querySelector('.carousel-nav-next');
        if (!track) return;

        const step = 286; // card width (268) + gap (18)
        let paused = false;

        function slideNext() {
            const maxScroll = track.scrollWidth - track.clientWidth;
            if (maxScroll <= 4) return;
            if (track.scrollLeft >= maxScroll - 12) {
                track.scrollTo({ left: 0, behavior: 'smooth' });
            } else {
                track.scrollBy({ left: step, behavior: 'smooth' });
            }
        }

        function slidePrev() {
            const maxScroll = track.scrollWidth - track.clientWidth;
            if (maxScroll <= 4) return;
            if (track.scrollLeft <= 12) {
                track.scrollTo({ left: maxScroll, behavior: 'smooth' });
            } else {
                track.scrollBy({ left: -step, behavior: 'smooth' });
            }
        }

        if (nextBtn) nextBtn.addEventListener('click', slideNext);
        if (prevBtn) prevBtn.addEventListener('click', slidePrev);

        wrap.addEventListener('mouseenter', () => paused = true);
        wrap.addEventListener('mouseleave', () => paused = false);
        wrap.addEventListener('focusin', () => paused = true);
        wrap.addEventListener('focusout', () => paused = false);
        wrap.addEventListener('touchstart', () => paused = true, { passive: true });
        wrap.addEventListener('touchend', () => setTimeout(() => paused = false, 2000), { passive: true });

        const intervalMs = parseInt(wrap.getAttribute('data-interval') || '3200', 10);
        setInterval(() => {
            if (!paused && !document.hidden) {
                slideNext();
            }
        }, intervalMs);
    });
})();

// =========================================================================
// 2. Admin Image Picker: Thư viện ảnh sẵn / Kéo thả / Dán Ctrl+V / File
// =========================================================================
window.selectGalleryImg = function (prefix, imgPath) {
    const preview = document.getElementById(prefix + 'ImgPreview');
    const pathInput = document.getElementById(prefix + 'ImgPath');
    const b64Input = document.getElementById(prefix + 'ImageBase64');
    const fileInput = document.getElementById(prefix + 'FileInput');
    if (preview) preview.src = imgPath;
    if (pathInput) pathInput.value = imgPath;
    if (b64Input) b64Input.value = '';
    if (fileInput) fileInput.value = '';
};

window.initAdminImagePicker = function (prefix) {
    const preview = document.getElementById(prefix + 'ImgPreview');
    const pathInput = document.getElementById(prefix + 'ImgPath');
    const b64Input = document.getElementById(prefix + 'ImageBase64');
    const dropZone = document.getElementById(prefix + 'DropZone');
    const fileInput = document.getElementById(prefix + 'FileInput');

    function readFileToBase64(file) {
        if (!file || !file.type.startsWith('image/')) return;
        const reader = new FileReader();
        reader.onload = function (ev) {
            if (preview) preview.src = ev.target.result;
            if (b64Input) b64Input.value = ev.target.result;
            if (pathInput) pathInput.value = '[Ảnh mới: ' + (file.name || 'clipboard.png') + ']';
        };
        reader.readAsDataURL(file);
    }

    if (pathInput && preview) {
        pathInput.addEventListener('input', () => {
            const v = pathInput.value.trim();
            if (v && !v.startsWith('[')) {
                preview.src = v;
                if (b64Input) b64Input.value = '';
            }
        });
    }

    if (fileInput) {
        fileInput.addEventListener('change', () => {
            if (fileInput.files && fileInput.files[0]) {
                readFileToBase64(fileInput.files[0]);
            }
        });
    }

    if (dropZone) {
        dropZone.addEventListener('dragover', e => {
            e.preventDefault();
            dropZone.classList.add('drag-over');
        });
        dropZone.addEventListener('dragleave', () => dropZone.classList.remove('drag-over'));
        dropZone.addEventListener('drop', e => {
            e.preventDefault();
            dropZone.classList.remove('drag-over');
            const f = e.dataTransfer?.files?.[0];
            if (f) readFileToBase64(f);
        });
        dropZone.addEventListener('paste', e => {
            const items = e.clipboardData?.items || [];
            for (let i = 0; i < items.length; i++) {
                if (items[i].type.startsWith('image/')) {
                    e.preventDefault();
                    readFileToBase64(items[i].getAsFile());
                    break;
                }
            }
        });
    }
};

// =========================================================================
// 3. Chatbot Tư Vấn Khách Hàng (đọc ChatbotFAQ.xml & NongSan.xml)
// =========================================================================
(function () {
    const fab = document.getElementById('chatbotFab');
    const panel = document.getElementById('chatbotPanel');
    const closeBtn = document.getElementById('chatbotClose');
    const body = document.getElementById('chatbotBody');
    const input = document.getElementById('chatbotInput');
    const sendBtn = document.getElementById('chatbotSend');
    const chipsContainer = document.getElementById('chatbotChips');

    if (!fab || !panel) return;

    function toggleChat() {
        panel.classList.toggle('open');
        if (panel.classList.contains('open') && input) {
            input.focus();
        }
    }

    fab.addEventListener('click', toggleChat);
    if (closeBtn) closeBtn.addEventListener('click', () => panel.classList.remove('open'));

    function escapeHtml(str) {
        return (str || '').replace(/[&<>"']/g, m => ({
            '&': '&amp;', '<': '&lt;', '>': '&gt;', '"': '&quot;', "'": '&#39;'
        }[m]));
    }

    function formatBold(str) {
        return escapeHtml(str).replace(/\*\*(.+?)\*\*/g, '<strong>$1</strong>').replace(/\n/g, '<br/>');
    }

    function appendMessage(html, isUser) {
        const div = document.createElement('div');
        div.className = 'chat-msg ' + (isUser ? 'chat-user' : 'chat-bot');
        div.innerHTML = html;
        body.appendChild(div);
        body.scrollTop = body.scrollHeight;
    }

    function renderSuggestions(list) {
        if (!chipsContainer || !Array.isArray(list)) return;
        chipsContainer.innerHTML = '';
        list.forEach(text => {
            const btn = document.createElement('button');
            btn.type = 'button';
            btn.className = 'chat-chip';
            btn.textContent = text;
            btn.addEventListener('click', () => sendMessage(text));
            chipsContainer.appendChild(btn);
        });
    }

    async function sendMessage(overrideText) {
        const msg = (overrideText ?? input.value).trim();
        if (!msg) return;
        if (!overrideText) input.value = '';

        appendMessage(escapeHtml(msg), true);

        try {
            const res = await fetch('/api/chatbot/ask', {
                method: 'POST',
                headers: { 'Content-Type': 'application/json' },
                body: JSON.stringify({ message: msg })
            });
            const data = await res.json();

            let html = `<div>${formatBold(data.reply)}</div>`;
            if (Array.isArray(data.products) && data.products.length > 0) {
                data.products.forEach(p => {
                    const priceStr = Number(p.giaBan).toLocaleString('vi-VN');
                    html += `<a class="chat-prod-item" href="/NongSan/Details/${encodeURIComponent(p.maNS)}">
                        <div class="d-flex justify-content-between align-items-center">
                            <strong>${escapeHtml(p.tenNS)}</strong>
                            <span class="text-success fw-bold">${priceStr}đ</span>
                        </div>
                        <div class="text-muted" style="font-size:0.75rem;">
                            ${escapeHtml(p.donViTinh)} • ${escapeHtml(p.xuatXu)} • Còn: <strong>${p.soLuongTon}</strong>
                        </div>
                    </a>`;
                });
            }
            if (data.source) {
                html += `<div class="chat-source-tag"><i class="bi bi-filetype-xml me-1"></i>Nguồn: ${escapeHtml(data.source)}</div>`;
            }

            appendMessage(html, false);
            if (data.suggestions) renderSuggestions(data.suggestions);
        } catch (err) {
            appendMessage('Không thể kết nối tới dịch vụ Chatbot XML lúc này.', false);
        }
    }

    if (sendBtn) sendBtn.addEventListener('click', () => sendMessage());
    if (input) {
        input.addEventListener('keydown', e => {
            if (e.key === 'Enter') {
                e.preventDefault();
                sendMessage();
            }
        });
    }

    document.querySelectorAll('#chatbotChips .chat-chip').forEach(btn => {
        btn.addEventListener('click', () => sendMessage(btn.textContent));
    });
})();
