// Form thêm / sửa quảng cáo: đổi dạng, đếm ký tự, kiểm tra ảnh và xem trước.
(() => {
  const form = document.getElementById("adForm");
  if (!form) return;

  const MAX_BYTES = 2 * 1024 * 1024;
  // Kích thước mỗi ảnh được cắt khi lưu (xem AdvertisementService.SaveAsync) và ảnh tương ứng trong khung xem trước
  const IMAGES = {
    photo: { width: 1200, height: 675, ratio: "16:9", preview: ".ut-promo-img" },
    wide: { width: 1600, height: 400, ratio: "4:1", preview: ".ut-promo-wide" },
    square: { width: 1080, height: 1080, ratio: "1:1", preview: ".ut-promo-square" },
  };
  // Bề rộng thật của từng kiểu vị trí trên máy tính
  const DESKTOP_WIDTH = { side: 320, long: 768 };
  const PHONE_WIDTH = 358;

  const stage = document.querySelector(".ad-stage");
  const canvas = stage.querySelector(".ad-canvas");
  const promos = canvas.querySelector(".ut-promos");
  const slotSelect = document.getElementById("previewSlot");
  const note = document.getElementById("previewNote");
  const field = (name) => form.elements["Input." + name];
  let device = "desktop";

  const format = () => (form.querySelector('[name="Input.Format"]:checked')?.value === "2" ? "image" : "mix");

  const setText = (key, value) => {
    canvas.querySelectorAll('[data-promo="' + key + '"]').forEach((element) => { element.textContent = value; });
  };

  function render() {
    const kind = format();
    const slot = slotSelect.selectedOptions[0];
    const layout = slot.dataset.layout;
    const isPhone = device === "phone";
    const isBlocked = layout === "strip" && kind === "image";

    setText("title", field("Title").value || "Tiêu đề quảng cáo");
    setText("desc", field("Description").value || "Mô tả ngắn về chương trình");
    setText("sponsor", field("SponsorName").value || "Đơn vị quảng cáo");
    setText("cta", field("ButtonText").value || "Xem chi tiết");

    canvas.dataset.format = kind;
    promos.dataset.layout = layout;
    promos.hidden = isBlocked;

    // Vẽ đúng bề rộng thật rồi thu nhỏ cho vừa khung
    const width = isPhone ? PHONE_WIDTH : DESKTOP_WIDTH[layout] || 1152;
    const available = stage.clientWidth - 32;
    const scale = Math.min(1, available / width);
    canvas.style.width = width + "px";
    canvas.style.transform = "scale(" + scale + ")";
    canvas.style.marginLeft = Math.max(0, (available - width * scale) / 2) + "px";
    stage.style.height = canvas.offsetHeight * scale + 32 + "px";

    const isChosen = form.querySelector('[name="Input.SlotCodes"][value="' + slot.value + '"]').checked;
    note.textContent = isBlocked ? "Vị trí này là dải mỏng nên chỉ nhận dạng Ảnh và chữ."
      : !isChosen ? "Quảng cáo chưa được chọn cho vị trí này."
      : !form.querySelector('[type="checkbox"][name="Input.IsEnabled"]').checked ? "Quảng cáo đang tạm dừng nên không hiện trên trang công khai."
      : scale < 1 ? "Thu nhỏ từ bề rộng " + width + " px."
      : "Hiển thị đúng kích thước thật.";
  }

  function applyFormat() {
    const kind = format();
    form.querySelectorAll("[data-only]").forEach((element) => { element.hidden = element.dataset.only !== kind; });
    form.querySelector("[data-title-label]").textContent = kind === "image" ? "Tên quảng cáo" : "Tiêu đề";
    form.querySelectorAll('[data-strip="true"] input').forEach((input) => { input.disabled = kind === "image"; });
    // Ô đang ẩn không được bắt buộc, nếu không trình duyệt chặn gửi form
    field("Description").required = kind === "mix";
    field("ButtonText").required = kind === "mix";
    field("ImageAlt").required = kind === "image";
  }

  form.querySelectorAll("[data-count-for]").forEach((counter) => {
    const input = document.getElementById(counter.dataset.countFor);
    const update = () => { counter.textContent = input.value.length + "/" + input.maxLength; };
    input.addEventListener("input", update);
    update();
  });

  form.querySelectorAll("[data-file]").forEach((input) => {
    const key = input.dataset.file;
    const rule = IMAGES[key];
    const thumb = form.querySelector('[data-image="' + key + '"]');
    const message = form.querySelector('[data-file-note="' + key + '"]');
    const saved = thumb.getAttribute("src");
    const target = canvas.querySelector(rule.preview);
    let objectUrl;

    const show = (src) => {
      [thumb, target].forEach((image) => (src ? image.setAttribute("src", src) : image.removeAttribute("src")));
      thumb.hidden = !src;
    };

    input.addEventListener("change", () => {
      const file = input.files[0];
      if (objectUrl) URL.revokeObjectURL(objectUrl);
      objectUrl = null;
      message.textContent = "";
      if (!file) return show(saved);

      if (!["image/jpeg", "image/png", "image/webp"].includes(file.type) || file.size > MAX_BYTES) {
        message.textContent = file.size > MAX_BYTES ? "Ảnh lớn hơn 2 MB. Hãy chọn ảnh nhỏ hơn." : "Chỉ nhận ảnh JPG, PNG hoặc WebP.";
        input.value = "";
        return show(saved);
      }

      objectUrl = URL.createObjectURL(file);
      const probe = new Image();
      probe.onload = () => {
        const isOffRatio = Math.abs(probe.width / probe.height / (rule.width / rule.height) - 1) > 0.03;
        message.textContent = isOffRatio ? "Ảnh không đúng tỉ lệ " + rule.ratio + ", phần thừa sẽ bị cắt như trong khung xem trước."
          : probe.width < rule.width ? "Ảnh rộng " + probe.width + " px, nhỏ hơn mức nên dùng nên có thể bị mờ."
          : "";
      };
      probe.src = objectUrl;
      show(objectUrl);
    });
  });

  document.querySelectorAll("[data-device]").forEach((button) => {
    button.addEventListener("click", () => {
      device = button.dataset.device;
      document.querySelectorAll("[data-device]").forEach((item) => item.setAttribute("aria-pressed", String(item === button)));
      render();
    });
  });

  form.addEventListener("input", render);
  form.addEventListener("change", () => { applyFormat(); render(); });
  slotSelect.addEventListener("change", render);
  // Ảnh tải xong hoặc cửa sổ đổi cỡ thì tính lại chiều cao khung
  new ResizeObserver(render).observe(canvas);
  window.addEventListener("resize", render);

  applyFormat();
  render();
})();
