// Đếm lượt xem quảng cáo: tính khi ít nhất nửa quảng cáo nằm trên màn hình, mỗi quảng cáo một lần cho mỗi lần mở trang.
(() => {
  const url = document.currentScript.dataset.url;
  const promos = document.querySelectorAll("[data-promo-id]");
  if (!promos.length || !("IntersectionObserver" in window) || !navigator.sendBeacon) return;

  let seen = [];
  let timer;

  const send = () => {
    clearTimeout(timer);
    if (!seen.length) return;
    navigator.sendBeacon(url, new URLSearchParams(seen.map((id) => ["id", id])));
    seen = [];
  };

  const observer = new IntersectionObserver((entries) => {
    entries.filter((entry) => entry.isIntersecting).forEach((entry) => {
      observer.unobserve(entry.target);
      seen.push(entry.target.dataset.promoId);
    });
    // Gom các quảng cáo hiện gần nhau vào một lần gửi
    clearTimeout(timer);
    timer = setTimeout(send, 1000);
  }, { threshold: 0.5 });

  promos.forEach((promo) => observer.observe(promo));
  document.addEventListener("visibilitychange", () => {
    if (document.visibilityState === "hidden") send();
  });
})();
