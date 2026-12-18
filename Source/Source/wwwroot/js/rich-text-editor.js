"use strict";

(function () {
    function getCleanHtml(quill) {
        // Loại bỏ khoảng trắng và thẻ rỗng trước khi đồng bộ về textarea
        if (quill.getText().trim().length === 0) {
            return "";
        }
        if (typeof quill.getSemanticHTML === "function") {
            return quill.getSemanticHTML().trim();
        }
        return quill.root.innerHTML.trim();
    }

    function initEditor(shell) {
        var targetSelector = shell.getAttribute("data-target");
        var mountEl = shell.querySelector(".js-quill-mount");
        if (!targetSelector || !mountEl || typeof window.Quill === "undefined") {
            return;
        }

        var textarea = document.querySelector(targetSelector);
        if (!textarea) {
            return;
        }

        var placeholder = shell.getAttribute("data-placeholder") || "Nhập nội dung...";

        var toolbarOptions = [
            [{ header: [false, 2, 3] }],
            ["bold", "italic", "underline", "strike"],
            [{ list: "bullet" }, { list: "ordered" }],
            [{ indent: "-1" }, { indent: "+1" }],
            [{ align: [] }],
            ["blockquote", "link"],
            ["clean"]
        ];

        var quill = new window.Quill(mountEl, {
            theme: "snow",
            placeholder: placeholder,
            modules: {
                toolbar: toolbarOptions
            },
            // Giới hạn format để khi dán (Ctrl+V) từ Microsoft Word không kéo theo font/màu rác
            formats: [
                "header", "bold", "italic", "underline", "strike",
                "list", "indent", "align", "blockquote", "link"
            ]
        });

        // Nạp lại dữ liệu cũ (khi Edit hoặc submit bị lỗi validation)
        if (textarea.value && textarea.value.trim().length > 0) {
            quill.clipboard.dangerouslyPasteHTML(textarea.value, "silent");
        }

        function sync() {
            var html = getCleanHtml(quill);
            textarea.value = html;

            // Tắt khung đỏ ngay khi người dùng bắt đầu nhập
            if (html.length > 0) {
                shell.classList.remove("is-invalid");
            }
        }

        quill.on("text-change", sync);
        sync();

        var form = textarea.closest("form");
        if (form) {
            // Chạy ở pha capture để luôn đồng bộ TRƯỚC khi form gửi đi
            form.addEventListener("submit", sync, true);
        }

        // Bấm vào label tương ứng sẽ focus thẳng vào vùng soạn thảo
        if (textarea.id) {
            var labels = document.querySelectorAll('label[for="' + textarea.id + '"]');
            Array.prototype.forEach.call(labels, function (lbl) {
                lbl.addEventListener("click", function (ev) {
                    ev.preventDefault();
                    quill.focus();
                });
            });
        }

        // Đồng bộ trạng thái lỗi ban đầu từ ASP.NET Core ModelState
        if (textarea.classList.contains("input-validation-error")) {
            shell.classList.add("is-invalid");
        }
    }

    function boot() {
        var shells = document.querySelectorAll(".rich-editor-shell[data-target]");
        Array.prototype.forEach.call(shells, initEditor);
    }

    if (document.readyState === "loading") {
        document.addEventListener("DOMContentLoaded", boot);
    } else {
        boot();
    }
})();