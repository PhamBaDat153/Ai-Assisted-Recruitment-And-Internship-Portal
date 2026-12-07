(function () {
    "use strict";

    var isReducedMotion = window.matchMedia("(prefers-reduced-motion: reduce)").matches;
    var isFinePointer = window.matchMedia("(pointer: fine)").matches;
    if (isReducedMotion || !isFinePointer) return;

    var body = document.body;
    var bgImg = document.querySelector(".ut-auth-bg-img");
    if (!bgImg) return;

    var targetX = 0;
    var targetY = 0;
    var currentX = 0;
    var currentY = 0;
    var rafId = null;

    function animate() {
        currentX += (targetX - currentX) * 0.08;
        currentY += (targetY - currentY) * 0.08;
        bgImg.style.transform =
            "translate3d(" + currentX.toFixed(2) + "px, " + currentY.toFixed(2) + "px, 0) scale(1.04)";

        if (Math.abs(targetX - currentX) > 0.05 || Math.abs(targetY - currentY) > 0.05) {
            rafId = window.requestAnimationFrame(animate);
        } else {
            rafId = null;
        }
    }

    window.addEventListener(
        "pointermove",
        function (e) {
            var w = window.innerWidth || 1;
            var h = window.innerHeight || 1;
            var nx = e.clientX / w - 0.5;
            var ny = e.clientY / h - 0.5;

            // Dịch chuyển nhẹ tối đa ~12px để tạo chiều sâu tự nhiên
            targetX = -nx * 24;
            targetY = -ny * 18;

            body.style.setProperty("--mx", (e.clientX / w) * 100 + "%");
            body.style.setProperty("--my", (e.clientY / h) * 100 + "%");

            if (!rafId) {
                rafId = window.requestAnimationFrame(animate);
            }
        },
        { passive: true }
    );
})();