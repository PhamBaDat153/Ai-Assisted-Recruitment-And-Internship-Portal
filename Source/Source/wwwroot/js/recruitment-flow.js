// Quy trình tuyển dụng: hộp thoại dừng hồ sơ, xác nhận trước khi gửi và ô lý do khi kết quả là Không đạt.
// Luật chuyển bước do máy chủ kiểm tra; phần này chỉ giúp thao tác dễ hơn.
(() => {
    document.querySelectorAll("[data-rf-open]").forEach(button =>
        button.addEventListener("click", () => document.getElementById(button.dataset.rfOpen)?.showModal()));

    document.querySelectorAll("[data-rf-close]").forEach(button =>
        button.addEventListener("click", () => button.closest("dialog")?.close()));

    document.querySelectorAll("[data-rf-result]").forEach(form => {
        const failBox = form.querySelector("[data-rf-fail]");
        const reason = failBox.querySelector("textarea");
        const update = () => {
            const failed = form.querySelector("input[name=outcome]:checked")?.value === "2";
            failBox.hidden = !failed;
            reason.required = failed;
            if (failed) form.dataset.rfConfirm = "Ghi kết quả Không đạt? Hồ sơ dừng tại bước Phỏng vấn và không mở lại được.";
            else delete form.dataset.rfConfirm;
        };
        form.addEventListener("change", update);
        update();
    });

    // Hỏi lại nếu cần, rồi khóa các nút của form để không gửi hai lần.
    document.querySelectorAll("form[data-rf-form]").forEach(form =>
        form.addEventListener("submit", event => {
            if (form.dataset.rfConfirm && !confirm(form.dataset.rfConfirm)) {
                event.preventDefault();
                return;
            }
            const buttons = [...form.querySelectorAll("button[type=submit]")];
            if (form.id) buttons.push(...document.querySelectorAll(`button[form="${form.id}"]`));
            buttons.forEach(button => { button.disabled = true; });
        }));

    // Quay lại bằng nút Back thì mở khóa nút.
    window.addEventListener("pageshow", event => {
        if (event.persisted) document.querySelectorAll("form[data-rf-form] button, button[form]").forEach(button => { button.disabled = false; });
    });
})();
