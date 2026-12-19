// Khu "Hồ sơ & CV" của sinh viên: bộ đếm ký tự cho ô mô tả và ẩn nút "Xem thêm" khi mô tả đã ngắn.
(() => {
    // <textarea data-counter="idCuaO" maxlength="..."> → hiện "120/1000"
    document.querySelectorAll("textarea[data-counter]").forEach(area => {
        const out = document.getElementById(area.dataset.counter);
        const max = Number(area.getAttribute("maxlength")) || 0;
        if (!out || !max) return;
        const update = () => {
            const used = area.value.length;
            out.textContent = `${used}/${max}`;
            out.classList.toggle("is-near", used > max * 0.9);
        };
        area.addEventListener("input", update);
        update();
    });

    // .ut-clamp chỉ cắt 4 dòng; nếu nội dung không bị cắt thì không cần nút "Xem thêm"
    const hideUnneededToggles = () => {
        document.querySelectorAll(".ws-desc").forEach(box => {
            const body = box.querySelector(".ut-clamp");
            const toggle = box.querySelector(".ut-see-more");
            if (!body || !toggle || body.classList.contains("is-open")) return;
            toggle.hidden = body.scrollHeight <= body.clientHeight + 1;
        });
    };
    hideUnneededToggles();
    window.addEventListener("resize", hideUnneededToggles);
})();

// Ô chọn tag: tối đa data-tag-limit tag, đủ thì khóa các ô còn lại
(() => {
    document.querySelectorAll("[data-tag-limit]").forEach(picker => {
        const limit = Number(picker.dataset.tagLimit) || 5;
        const boxes = [...picker.querySelectorAll('input[type="checkbox"]')];
        const update = () => {
            const full = boxes.filter(box => box.checked).length >= limit;
            boxes.forEach(box => { if (!box.checked) box.disabled = full; });
        };
        boxes.forEach(box => box.addEventListener("change", update));
        update();
    });
})();

// Ô chọn tag: chỉ hiện 5 ngành đầu (và các ngành đã chọn), phần còn lại ẩn sau nút "Xem thêm".
(() => {
    const visibleCount = 5;
    document.querySelectorAll(".ws-tag-picker").forEach(picker => {
        const options = [...picker.querySelectorAll(".ws-tag-option")];
        const extras = options.filter((option, index) =>
            index >= visibleCount && !option.querySelector('input[type="checkbox"]')?.checked);
        if (extras.length === 0) return;

        extras.forEach(option => option.classList.add("is-extra"));
        const button = document.createElement("button");
        button.type = "button";
        button.className = "ws-tag-more";
        button.setAttribute("aria-expanded", "false");
        const render = expanded => {
            picker.classList.toggle("is-expanded", expanded);
            button.setAttribute("aria-expanded", expanded ? "true" : "false");
            button.textContent = expanded ? "Thu gọn" : `Xem thêm ${extras.length} ngành`;
        };
        button.addEventListener("click", () => render(!picker.classList.contains("is-expanded")));
        picker.appendChild(button);
        render(false);
    });
})();

