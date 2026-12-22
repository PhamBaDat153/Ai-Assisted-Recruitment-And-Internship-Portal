(function () {
    "use strict";

    if (window.__uefNotificationsInitialized) {
        return;
    }
    window.__uefNotificationsInitialized = true;

    const TYPE_META = {
        application_submitted: { icon: "bi-file-earmark-arrow-up", accent: "primary" },
        application_status_changed: { icon: "bi-arrow-repeat", accent: "info" },
        interview_slots_offered: { icon: "bi-calendar-plus", accent: "success" },
        interview_scheduled: { icon: "bi-calendar-check", accent: "success" },
        interview_rescheduled: { icon: "bi-calendar2-event", accent: "warning" },
        interview_cancelled: { icon: "bi-calendar-x", accent: "danger" },
        interview_completed: { icon: "bi-clipboard-check", accent: "secondary" },
        interview_no_show: { icon: "bi-person-x", accent: "danger" },
        new_message: { icon: "bi-chat-dots", accent: "primary" },
        system: { icon: "bi-bell", accent: "secondary" }
    };

    function getAntiforgeryToken() {
        const scoped = document.querySelector('[data-notif-token] input[name="__RequestVerificationToken"]');
        if (scoped && scoped.value) {
            return scoped.value;
        }
        const fallback = document.querySelector('input[name="__RequestVerificationToken"]');
        return fallback ? fallback.value : "";
    }

    function isAuthenticatedPage() {
        return document.querySelector("[data-notif-token]") !== null;
    }

    function isSafeLocalUrl(url) {
        return typeof url === "string"
            && url.startsWith("/")
            && !url.startsWith("//")
            && !url.startsWith("/\\");
    }

    function formatBadge(count) {
        const num = Number(count) || 0;
        return num > 99 ? "99+" : String(num);
    }

    function updateBadges(count) {
        const num = Math.max(0, Number(count) || 0);
        document.querySelectorAll("[data-notif-badge]").forEach(function (badge) {
            badge.textContent = formatBadge(num);
            badge.classList.toggle("d-none", num <= 0);
        });
    }

    function formatRelativeFromIso(iso) {
        if (!iso) {
            return "Vừa xong";
        }
        const date = new Date(iso);
        if (Number.isNaN(date.getTime())) {
            return "";
        }
        const diffSec = Math.floor((Date.now() - date.getTime()) / 1000);
        if (diffSec < 60) return "Vừa xong";
        if (diffSec < 3600) return Math.max(1, Math.floor(diffSec / 60)) + " phút trước";
        if (diffSec < 86400) return Math.floor(diffSec / 3600) + " giờ trước";
        if (diffSec < 172800) return "Hôm qua";
        return new Intl.DateTimeFormat("vi-VN", {
            timeZone: "Asia/Ho_Chi_Minh",
            day: "2-digit",
            month: "2-digit",
            year: "numeric"
        }).format(date);
    }

    async function postMarkRead(id) {
        const token = getAntiforgeryToken();
        if (!token || !id) {
            return null;
        }
        const response = await fetch("/Notifications/MarkRead", {
            method: "POST",
            headers: {
                "Content-Type": "application/x-www-form-urlencoded; charset=UTF-8",
                "Accept": "application/json",
                "RequestVerificationToken": token
            },
            body: "id=" + encodeURIComponent(id),
            keepalive: true
        });
        if (!response.ok) {
            return null;
        }
        const data = await response.json();
        if (typeof data.unreadCount === "number") {
            updateBadges(data.unreadCount);
        }
        return data;
    }

    async function postMarkAllRead() {
        const token = getAntiforgeryToken();
        if (!token) {
            return false;
        }
        const response = await fetch("/Notifications/MarkAllRead", {
            method: "POST",
            headers: {
                "Accept": "application/json",
                "RequestVerificationToken": token
            }
        });
        if (!response.ok) {
            return false;
        }
        updateBadges(0);
        document.querySelectorAll(".notif-dropdown-item.unread").forEach(function (el) {
            el.classList.remove("unread");
            const dot = el.querySelector(".notif-unread-dot");
            if (dot) dot.remove();
        });
        return true;
    }

    function createDropdownItem(item) {
        const meta = TYPE_META[item.type] || TYPE_META.system;
        const iconClass = item.iconClass || meta.icon;
        const accentClass = item.accentClass || meta.accent;

        const btn = document.createElement("button");
        btn.type = "button";
        btn.className = "notif-dropdown-item" + (item.isRead ? "" : " unread");
        btn.dataset.notifId = item.id || "";

        const iconWrap = document.createElement("span");
        iconWrap.className = "notif-icon-wrap flex-shrink-0 bg-" + accentClass + "-subtle text-" + accentClass;
        const icon = document.createElement("i");
        icon.className = "bi " + iconClass;
        icon.setAttribute("aria-hidden", "true");
        iconWrap.appendChild(icon);

        const content = document.createElement("div");
        content.className = "flex-grow-1 min-w-0";

        const titleRow = document.createElement("div");
        titleRow.className = "d-flex align-items-center justify-content-between gap-2 mb-1";

        const title = document.createElement("span");
        title.className = "small text-truncate " + (item.isRead ? "fw-medium" : "fw-semibold");
        title.textContent = item.title || "Thông báo";
        titleRow.appendChild(title);

        if (!item.isRead) {
            const dot = document.createElement("span");
            dot.className = "notif-unread-dot";
            dot.setAttribute("aria-label", "Chưa đọc");
            titleRow.appendChild(dot);
        }

        const body = document.createElement("div");
        body.className = "small text-muted notif-clamp-2 mb-1";
        body.textContent = item.body || "";

        const time = document.createElement("div");
        time.className = "text-muted";
        time.style.fontSize = "0.75rem";
        time.textContent = item.relativeTime || formatRelativeFromIso(item.createdAt);

        content.appendChild(titleRow);
        content.appendChild(body);
        content.appendChild(time);

        btn.appendChild(iconWrap);
        btn.appendChild(content);

        btn.addEventListener("click", async function () {
            if (!item.isRead && item.id) {
                try {
                    await postMarkRead(item.id);
                } catch (_) {
                    // Tiếp tục điều hướng kể cả khi request cập nhật bị gián đoạn.
                }
            }
            const target = isSafeLocalUrl(item.linkUrl) ? item.linkUrl : "/Notifications";
            window.location.href = target;
        });

        return btn;
    }

    function renderEmptyMessage(container, text) {
        container.replaceChildren();
        const div = document.createElement("div");
        div.className = "text-center text-muted small py-4 px-3";
        div.textContent = text;
        container.appendChild(div);
    }

    async function loadRecentIntoDropdown(dropdown) {
        const listEl = dropdown.querySelector("[data-notif-list]");
        if (!listEl) {
            return;
        }
        try {
            const response = await fetch("/Notifications/Recent?take=8", {
                headers: { "Accept": "application/json" }
            });
            if (!response.ok) {
                renderEmptyMessage(listEl, "Không tải được thông báo.");
                return;
            }
            const data = await response.json();
            if (typeof data.unreadCount === "number") {
                updateBadges(data.unreadCount);
            }
            const items = Array.isArray(data.items) ? data.items : [];
            if (items.length === 0) {
                renderEmptyMessage(listEl, "Chưa có thông báo nào.");
                return;
            }
            listEl.replaceChildren();
            items.forEach(function (item) {
                listEl.appendChild(createDropdownItem(item));
            });
            listEl.dataset.loaded = "1";
        } catch (_) {
            renderEmptyMessage(listEl, "Không thể kết nối máy chủ.");
        }
    }

    function ensureToastContainer() {
        let container = document.querySelector(".notif-toast-container");
        if (!container) {
            container = document.createElement("div");
            container.className = "notif-toast-container";
            container.setAttribute("aria-live", "polite");
            document.body.appendChild(container);
        }
        return container;
    }

    function showToast(payload) {
        const container = ensureToastContainer();
        const toast = document.createElement("div");
        toast.className = "notif-toast";

        const titleRow = document.createElement("div");
        titleRow.className = "d-flex align-items-center justify-content-between gap-2 mb-1";

        const title = document.createElement("strong");
        title.className = "small";
        title.textContent = payload.title || "Thông báo mới";

        const closeBtn = document.createElement("button");
        closeBtn.type = "button";
        closeBtn.className = "btn-close btn-close-sm";
        closeBtn.style.fontSize = "0.65rem";
        closeBtn.setAttribute("aria-label", "Đóng");
        closeBtn.addEventListener("click", function (e) {
            e.stopPropagation();
            toast.remove();
        });

        titleRow.appendChild(title);
        titleRow.appendChild(closeBtn);

        const body = document.createElement("div");
        body.className = "small text-muted notif-clamp-2";
        body.textContent = payload.body || "";

        toast.appendChild(titleRow);
        toast.appendChild(body);

        toast.addEventListener("click", async function () {
            if (payload.id) {
                try {
                    await postMarkRead(payload.id);
                } catch (_) {
                    // Bỏ qua lỗi mạng tạm thời khi chuyển trang.
                }
            }
            window.location.href = isSafeLocalUrl(payload.linkUrl) ? payload.linkUrl : "/Notifications";
        });

        container.appendChild(toast);
        window.setTimeout(function () {
            if (toast.isConnected) {
                toast.remove();
            }
        }, 6000);
    }

    function bindDropdowns() {
        document.querySelectorAll("[data-notif-dropdown]").forEach(function (dropdown) {
            dropdown.addEventListener("show.bs.dropdown", function () {
                loadRecentIntoDropdown(dropdown);
            });

            const markAllBtn = dropdown.querySelector("[data-notif-mark-all]");
            if (markAllBtn) {
                markAllBtn.addEventListener("click", async function () {
                    markAllBtn.disabled = true;
                    try {
                        await postMarkAllRead();
                    } finally {
                        markAllBtn.disabled = false;
                    }
                });
            }
        });
    }

    async function syncUnreadCount() {
        try {
            const response = await fetch("/Notifications/UnreadCount", {
                headers: { "Accept": "application/json" }
            });
            if (response.ok) {
                const data = await response.json();
                if (typeof data.unreadCount === "number") {
                    updateBadges(data.unreadCount);
                }
            }
        } catch (_) {
            // Bỏ qua khi mất mạng tạm thời.
        }
    }

    function startRealtime() {
        if (typeof window.signalR === "undefined") {
            return;
        }

        const connection = new signalR.HubConnectionBuilder()
            .withUrl("/hubs/realtime")
            .withAutomaticReconnect([0, 2000, 5000, 10000, 30000])
            .configureLogging(signalR.LogLevel.Warning)
            .build();

        connection.on("NotificationCountUpdated", function (count) {
            updateBadges(count);
        });

        connection.on("ReceiveNotification", function (payload) {
            if (payload && typeof payload.unreadCount === "number") {
                updateBadges(payload.unreadCount);
            }

            if (payload) {
                showToast(payload);

                document.querySelectorAll("[data-notif-list]").forEach(function (listEl) {
                    if (listEl.dataset.loaded === "1") {
                        listEl.prepend(createDropdownItem({
                            id: payload.id,
                            type: payload.type,
                            title: payload.title,
                            body: payload.body,
                            linkUrl: payload.linkUrl,
                            isRead: false,
                            createdAt: payload.createdAt
                        }));
                    }
                });

                window.dispatchEvent(new CustomEvent("uef:notification-received", { detail: payload }));
            }
        });

        connection.onreconnected(function () {
            syncUnreadCount();
        });

        connection.start().catch(function (err) {
            console.warn("Không kết nối được SignalR thông báo:", err);
        });
    }

    document.addEventListener("DOMContentLoaded", function () {
        if (!isAuthenticatedPage()) {
            return;
        }
        bindDropdowns();
        startRealtime();
    });
})();