(function () {
    "use strict";

    const config = window.__uefChatConfig;
    const chatApp = document.getElementById("chatApp");
    if (!config || !chatApp) {
        return;
    }

    const els = {
        searchInput: document.getElementById("chatSearchInput"),
        filterAll: document.getElementById("chatFilterAll"),
        filterUnread: document.getElementById("chatFilterUnread"),
        threadList: document.getElementById("chatThreadList"),
        emptyState: document.getElementById("chatEmptyState"),
        conversationShell: document.getElementById("chatConversationShell"),
        backBtn: document.getElementById("chatBackBtn"),
        headerAvatar: document.getElementById("chatHeaderAvatar"),
        headerName: document.getElementById("chatHeaderName"),
        headerStatus: document.getElementById("chatHeaderStatus"),
        headerJob: document.getElementById("chatHeaderJob"),
        typingIndicator: document.getElementById("chatTypingIndicator"),
        detailLink: document.getElementById("chatDetailLink"),
        alert: document.getElementById("chatAlert"),
        messagesWrap: document.getElementById("chatMessagesWrap"),
        loadMoreWrap: document.getElementById("chatLoadMoreWrap"),
        loadMoreBtn: document.getElementById("chatLoadMoreBtn"),
        messagesList: document.getElementById("chatMessagesList"),
        lockBanner: document.getElementById("chatLockBanner"),
        lockText: document.getElementById("chatLockText"),
        composerForm: document.getElementById("chatComposerForm"),
        messageInput: document.getElementById("chatMessageInput"),
        charCount: document.getElementById("chatCharCount"),
        sendBtn: document.getElementById("chatSendBtn")
    };

    const state = {
        currentUserId: String(config.currentUserId || "").toLowerCase(),
        activeApplicationId: config.activeApplicationId ? String(config.activeApplicationId) : null,
        hasMore: Boolean(config.hasMore),
        canSendMessage: Boolean(config.canSendMessage),
        maxMessageLength: Number(config.maxMessageLength) || 2000,
        unreadOnly: false,
        keyword: "",
        threads: Array.isArray(config.threads) ? config.threads.slice() : [],
        messages: new Map(),
        isLoadingHistory: false,
        isSending: false,
        typingSent: false,
        typingSendTimer: null,
        typingHideTimer: null,
        searchTimer: null,
        hubConnection: null
    };

    function getAntiforgeryToken() {
        const scoped = document.querySelector('[data-chat-token] input[name="__RequestVerificationToken"]');
        if (scoped && scoped.value) return scoped.value;
        const notifScoped = document.querySelector('[data-notif-token] input[name="__RequestVerificationToken"]');
        if (notifScoped && notifScoped.value) return notifScoped.value;
        const fallback = document.querySelector('input[name="__RequestVerificationToken"]');
        return fallback ? fallback.value : "";
    }

    function isSafeUrl(url) {
        if (typeof url !== "string" || !url.trim()) return false;
        const trimmed = url.trim();
        if (trimmed.startsWith("/") && !trimmed.startsWith("//") && !trimmed.startsWith("/\\")) {
            return true;
        }
        try {
            const parsed = new URL(trimmed);
            return parsed.protocol === "http:" || parsed.protocol === "https:";
        } catch (_) {
            return false;
        }
    }

    function isSameId(a, b) {
        return Boolean(a) && Boolean(b) && String(a).toLowerCase() === String(b).toLowerCase();
    }

    function formatBadge(count) {
        const n = Math.max(0, Number(count) || 0);
        return n > 99 ? "99+" : String(n);
    }

    function formatVnTime(iso) {
        if (!iso) return "";
        const date = new Date(iso);
        if (Number.isNaN(date.getTime())) return "";
        return new Intl.DateTimeFormat("vi-VN", {
            timeZone: "Asia/Ho_Chi_Minh",
            hour: "2-digit",
            minute: "2-digit"
        }).format(date);
    }

    function formatVnDayKey(iso) {
        if (!iso) return "";
        const date = new Date(iso);
        if (Number.isNaN(date.getTime())) return "";
        return new Intl.DateTimeFormat("en-CA", {
            timeZone: "Asia/Ho_Chi_Minh",
            year: "numeric",
            month: "2-digit",
            day: "2-digit"
        }).format(date);
    }

    function formatVnDayLabel(iso) {
        const key = formatVnDayKey(iso);
        if (!key) return "";
        const todayKey = formatVnDayKey(new Date().toISOString());
        if (key === todayKey) return "Hôm nay";
        const yesterday = new Date(Date.now() - 86400000).toISOString();
        if (key === formatVnDayKey(yesterday)) return "Hôm qua";
        return new Intl.DateTimeFormat("vi-VN", {
            timeZone: "Asia/Ho_Chi_Minh",
            day: "2-digit",
            month: "2-digit",
            year: "numeric"
        }).format(new Date(iso));
    }

    function formatThreadTime(iso) {
        if (!iso) return "";
        const date = new Date(iso);
        if (Number.isNaN(date.getTime())) return "";
        const dayKey = formatVnDayKey(iso);
        const todayKey = formatVnDayKey(new Date().toISOString());
        if (dayKey === todayKey) {
            return formatVnTime(iso);
        }
        return new Intl.DateTimeFormat("vi-VN", {
            timeZone: "Asia/Ho_Chi_Minh",
            day: "2-digit",
            month: "2-digit"
        }).format(date);
    }

    function showAlert(message) {
        if (!els.alert) return;
        els.alert.textContent = message || "Đã xảy ra lỗi. Vui lòng thử lại.";
        els.alert.classList.remove("d-none");
    }

    function clearAlert() {
        if (!els.alert) return;
        els.alert.textContent = "";
        els.alert.classList.add("d-none");
    }

    function updateTotalUnreadBadge(forcedTotal) {
        const total = typeof forcedTotal === "number"
            ? Math.max(0, forcedTotal)
            : state.threads.reduce((sum, t) => sum + (Number(t.unreadCount) || 0), 0);

        document.querySelectorAll("[data-msg-total-badge]").forEach(function (badge) {
            badge.textContent = formatBadge(total);
            badge.classList.toggle("d-none", total <= 0);
        });
    }

    function setAvatar(container, avatarUrl, name, initials) {
        if (!container) return;
        container.replaceChildren();
        if (isSafeUrl(avatarUrl)) {
            const img = document.createElement("img");
            img.src = avatarUrl;
            img.alt = name || "Avatar";
            img.addEventListener("error", function () {
                container.replaceChildren();
                const span = document.createElement("span");
                span.textContent = initials || "U";
                container.appendChild(span);
            });
            container.appendChild(img);
        } else {
            const span = document.createElement("span");
            span.textContent = initials || "U";
            container.appendChild(span);
        }
    }

    function renderThreadList() {
        if (!els.threadList) return;
        els.threadList.replaceChildren();

        if (!state.threads.length) {
            const empty = document.createElement("div");
            empty.className = "chat-sidebar-empty";
            const icon = document.createElement("i");
            icon.className = "bi bi-inbox display-6 d-block mb-2 text-muted";
            icon.setAttribute("aria-hidden", "true");
            const p = document.createElement("p");
            p.className = "small text-muted mb-0";
            p.textContent = state.keyword || state.unreadOnly
                ? "Không tìm thấy cuộc trò chuyện phù hợp."
                : "Chưa có cuộc trò chuyện nào.";
            empty.appendChild(icon);
            empty.appendChild(p);
            els.threadList.appendChild(empty);
            return;
        }

        state.threads.forEach(function (thread) {
            const btn = document.createElement("button");
            btn.type = "button";
            btn.className = "chat-thread-item";
            if (isSameId(thread.applicationId, state.activeApplicationId)) {
                btn.classList.add("active");
            }
            if ((Number(thread.unreadCount) || 0) > 0) {
                btn.classList.add("unread");
            }
            btn.dataset.applicationId = thread.applicationId;
            btn.setAttribute("role", "listitem");

            const avatar = document.createElement("span");
            avatar.className = "chat-avatar flex-shrink-0";
            setAvatar(avatar, thread.counterpartAvatarUrl, thread.counterpartName, thread.counterpartInitials);

            const body = document.createElement("span");
            body.className = "chat-thread-body";

            const topRow = document.createElement("span");
            topRow.className = "d-flex align-items-center justify-content-between gap-2";

            const nameEl = document.createElement("span");
            nameEl.className = "chat-thread-name text-truncate";
            nameEl.textContent = thread.counterpartName || "Người dùng";

            const timeEl = document.createElement("span");
            timeEl.className = "chat-thread-time flex-shrink-0";
            timeEl.textContent = formatThreadTime(thread.lastActivityAt);

            topRow.appendChild(nameEl);
            topRow.appendChild(timeEl);

            const jobEl = document.createElement("span");
            jobEl.className = "chat-thread-job text-truncate";
            jobEl.textContent = thread.jobTitle || "Tin tuyển dụng";

            const bottomRow = document.createElement("span");
            bottomRow.className = "d-flex align-items-center justify-content-between gap-2 mt-1";

            const previewEl = document.createElement("span");
            previewEl.className = "chat-thread-preview text-truncate";
            if (!thread.hasMessages) {
                previewEl.textContent = "Chưa có tin nhắn nào";
            } else {
                const rawPreview = thread.lastMessagePreview || "";
                previewEl.textContent = thread.lastMessageIsMine ? "Bạn: " + rawPreview : rawPreview;
            }

            const badge = document.createElement("span");
            const unreadCount = Number(thread.unreadCount) || 0;
            badge.className = "badge rounded-pill text-bg-danger chat-unread-badge" + (unreadCount > 0 ? "" : " d-none");
            badge.textContent = formatBadge(unreadCount);

            bottomRow.appendChild(previewEl);
            bottomRow.appendChild(badge);

            body.appendChild(topRow);
            body.appendChild(jobEl);
            body.appendChild(bottomRow);

            btn.appendChild(avatar);
            btn.appendChild(body);
            els.threadList.appendChild(btn);
        });
    }

    function createMetaNode(msg) {
        const meta = document.createElement("div");
        meta.className = "chat-msg-meta";

        const timeSpan = document.createElement("span");
        timeSpan.textContent = formatVnTime(msg.sentAt);
        meta.appendChild(timeSpan);

        if (msg.editedAt) {
            const editedSpan = document.createElement("span");
            editedSpan.className = "chat-edited-flag";
            editedSpan.textContent = "(đã sửa)";
            meta.appendChild(editedSpan);
        }

        if (msg.isMine && msg.readAt) {
            const readSpan = document.createElement("span");
            readSpan.className = "chat-read-flag text-primary";
            const icon = document.createElement("i");
            icon.className = "bi bi-check2-all me-1";
            icon.setAttribute("aria-hidden", "true");
            readSpan.appendChild(icon);
            readSpan.appendChild(document.createTextNode("Đã xem"));
            meta.appendChild(readSpan);
        }

        return meta;
    }

    function openInlineEdit(row, msg) {
        const existingBox = row.querySelector(".chat-edit-box");
        if (existingBox) return;

        const wrap = row.querySelector(".chat-bubble-wrap");
        if (!wrap) return;

        const box = document.createElement("div");
        box.className = "chat-edit-box";

        const textarea = document.createElement("textarea");
        textarea.className = "form-control form-control-sm mb-2";
        textarea.rows = Math.min(5, Math.max(2, (msg.body || "").split("\n").length));
        textarea.maxLength = state.maxMessageLength;
        textarea.value = msg.body || "";

        const btnRow = document.createElement("div");
        btnRow.className = "d-flex justify-content-end gap-1";

        const cancelBtn = document.createElement("button");
        cancelBtn.type = "button";
        cancelBtn.className = "btn btn-sm btn-outline-secondary";
        cancelBtn.textContent = "Hủy";

        const saveBtn = document.createElement("button");
        saveBtn.type = "button";
        saveBtn.className = "btn btn-sm btn-primary";
        saveBtn.textContent = "Lưu";

        cancelBtn.addEventListener("click", function () {
            box.remove();
            wrap.classList.remove("d-none");
        });

        saveBtn.addEventListener("click", async function () {
            const newBody = textarea.value.trim();
            if (!newBody) {
                showAlert("Nội dung tin nhắn không được để trống.");
                return;
            }
            saveBtn.disabled = true;
            clearAlert();
            try {
                const res = await fetch("/Messages/Edit", {
                    method: "POST",
                    headers: {
                        "Content-Type": "application/x-www-form-urlencoded; charset=UTF-8",
                        "Accept": "application/json",
                        "RequestVerificationToken": getAntiforgeryToken()
                    },
                    body: "messageId=" + encodeURIComponent(msg.id) + "&body=" + encodeURIComponent(newBody)
                });
                const data = await res.json();
                if (!res.ok || !data.ok) {
                    showAlert(data.message || "Không thể chỉnh sửa tin nhắn.");
                    saveBtn.disabled = false;
                    return;
                }
                applyMessageEdited({
                    id: data.id,
                    applicationId: msg.applicationId,
                    body: data.body,
                    editedAt: data.editedAt
                });
                box.remove();
                wrap.classList.remove("d-none");
            } catch (_) {
                showAlert("Lỗi kết nối khi sửa tin nhắn.");
                saveBtn.disabled = false;
            }
        });

        btnRow.appendChild(cancelBtn);
        btnRow.appendChild(saveBtn);
        box.appendChild(textarea);
        box.appendChild(btnRow);

        wrap.classList.add("d-none");
        row.insertBefore(box, row.querySelector(".chat-msg-meta"));
        textarea.focus();
    }

    async function handleDeleteMessage(msg) {
        if (!window.confirm("Bạn có chắc muốn xóa tin nhắn này?")) {
            return;
        }
        clearAlert();
        try {
            const res = await fetch("/Messages/Delete", {
                method: "POST",
                headers: {
                    "Content-Type": "application/x-www-form-urlencoded; charset=UTF-8",
                    "Accept": "application/json",
                    "RequestVerificationToken": getAntiforgeryToken()
                },
                body: "messageId=" + encodeURIComponent(msg.id)
            });
            const data = await res.json();
            if (!res.ok || !data.ok) {
                showAlert(data.message || "Không thể xóa tin nhắn.");
                return;
            }
            applyMessageDeleted({ id: data.id, applicationId: msg.applicationId });
        } catch (_) {
            showAlert("Lỗi kết nối khi xóa tin nhắn.");
        }
    }

    function createMessageElement(msg) {
        const row = document.createElement("div");
        row.className = "chat-msg-row " + (msg.isMine ? "mine" : "theirs");
        row.dataset.messageId = msg.id;
        row.dataset.sentAt = msg.sentAt;
        row.dataset.dayKey = formatVnDayKey(msg.sentAt);

        if (!msg.isMine) {
            const sender = document.createElement("div");
            sender.className = "chat-msg-sender";
            sender.textContent = msg.senderName || "Người dùng";
            row.appendChild(sender);
        }

        const wrap = document.createElement("div");
        wrap.className = "chat-bubble-wrap";

        const bubble = document.createElement("div");
        bubble.className = "chat-bubble";

        const textNode = document.createElement("div");
        textNode.className = "chat-bubble-text";
        textNode.textContent = msg.body || "";
        bubble.appendChild(textNode);

        if (isSafeUrl(msg.attachmentUrl)) {
            const link = document.createElement("a");
            link.className = "chat-attachment-link";
            link.href = msg.attachmentUrl;
            link.target = "_blank";
            link.rel = "noopener noreferrer";
            const clip = document.createElement("i");
            clip.className = "bi bi-paperclip";
            clip.setAttribute("aria-hidden", "true");
            link.appendChild(clip);
            link.appendChild(document.createTextNode("Xem tệp đính kèm"));
            bubble.appendChild(link);
        }

        wrap.appendChild(bubble);

        if (msg.isMine && state.canSendMessage) {
            const actions = document.createElement("div");
            actions.className = "chat-msg-actions";

            const editBtn = document.createElement("button");
            editBtn.type = "button";
            editBtn.className = "chat-msg-action-btn";
            editBtn.title = "Sửa tin nhắn";
            editBtn.setAttribute("aria-label", "Sửa tin nhắn");
            const editIcon = document.createElement("i");
            editIcon.className = "bi bi-pencil";
            editIcon.setAttribute("aria-hidden", "true");
            editBtn.appendChild(editIcon);
            editBtn.addEventListener("click", function () {
                const latest = state.messages.get(String(msg.id).toLowerCase()) || msg;
                openInlineEdit(row, latest);
            });

            const delBtn = document.createElement("button");
            delBtn.type = "button";
            delBtn.className = "chat-msg-action-btn delete";
            delBtn.title = "Xóa tin nhắn";
            delBtn.setAttribute("aria-label", "Xóa tin nhắn");
            const delIcon = document.createElement("i");
            delIcon.className = "bi bi-trash";
            delIcon.setAttribute("aria-hidden", "true");
            delBtn.appendChild(delIcon);
            delBtn.addEventListener("click", function () {
                handleDeleteMessage(msg);
            });

            actions.appendChild(editBtn);
            actions.appendChild(delBtn);
            wrap.appendChild(actions);
        }

        row.appendChild(wrap);
        row.appendChild(createMetaNode(msg));
        return row;
    }

    function renderAllMessages(items, scrollToBottom) {
        if (!els.messagesList) return;
        els.messagesList.replaceChildren();
        state.messages.clear();

        if (!items.length) {
            const empty = document.createElement("div");
            empty.className = "text-center text-muted small py-5";
            empty.dataset.emptyMessages = "1";
            empty.textContent = "Chưa có tin nhắn nào trong hồ sơ này. Hãy gửi lời chào đầu tiên!";
            els.messagesList.appendChild(empty);
            return;
        }

        let lastDayKey = "";
        items.forEach(function (msg) {
            const key = String(msg.id).toLowerCase();
            state.messages.set(key, msg);

            const dayKey = formatVnDayKey(msg.sentAt);
            if (dayKey && dayKey !== lastDayKey) {
                const divider = document.createElement("div");
                divider.className = "chat-day-divider";
                divider.dataset.dayKey = dayKey;
                const span = document.createElement("span");
                span.textContent = formatVnDayLabel(msg.sentAt);
                divider.appendChild(span);
                els.messagesList.appendChild(divider);
                lastDayKey = dayKey;
            }

            els.messagesList.appendChild(createMessageElement(msg));
        });

        if (scrollToBottom && els.messagesWrap) {
            els.messagesWrap.scrollTop = els.messagesWrap.scrollHeight;
        }
    }

    function isNearBottom() {
        if (!els.messagesWrap) return true;
        return els.messagesWrap.scrollHeight - els.messagesWrap.scrollTop - els.messagesWrap.clientHeight < 120;
    }

    function appendMessage(msg) {
        const key = String(msg.id).toLowerCase();
        if (state.messages.has(key) || !els.messagesList) {
            return;
        }

        const shouldScroll = msg.isMine || isNearBottom();
        const emptyHint = els.messagesList.querySelector("[data-empty-messages]");
        if (emptyHint) emptyHint.remove();

        const dayKey = formatVnDayKey(msg.sentAt);
        const existingRows = els.messagesList.querySelectorAll(".chat-msg-row");
        const lastRow = existingRows.length ? existingRows[existingRows.length - 1] : null;
        if (dayKey && (!lastRow || lastRow.dataset.dayKey !== dayKey)) {
            const divider = document.createElement("div");
            divider.className = "chat-day-divider";
            divider.dataset.dayKey = dayKey;
            const span = document.createElement("span");
            span.textContent = formatVnDayLabel(msg.sentAt);
            divider.appendChild(span);
            els.messagesList.appendChild(divider);
        }

        state.messages.set(key, msg);
        els.messagesList.appendChild(createMessageElement(msg));

        if (shouldScroll && els.messagesWrap) {
            els.messagesWrap.scrollTop = els.messagesWrap.scrollHeight;
        }
    }

    function prependMessages(olderItems) {
        if (!olderItems.length || !els.messagesList || !els.messagesWrap) return;

        const prevScrollHeight = els.messagesWrap.scrollHeight;
        const prevScrollTop = els.messagesWrap.scrollTop;

        const all = [];
        olderItems.forEach(function (msg) {
            const key = String(msg.id).toLowerCase();
            if (!state.messages.has(key)) {
                all.push(msg);
            }
        });
        state.messages.forEach(function (msg) {
            all.push(msg);
        });

        all.sort(function (a, b) {
            const diff = new Date(a.sentAt).getTime() - new Date(b.sentAt).getTime();
            if (diff !== 0) return diff;
            return String(a.id).localeCompare(String(b.id));
        });

        renderAllMessages(all, false);
        const newScrollHeight = els.messagesWrap.scrollHeight;
        els.messagesWrap.scrollTop = newScrollHeight - prevScrollHeight + prevScrollTop;
    }

    function applyLockState(canSend, lockReason) {
        state.canSendMessage = Boolean(canSend);
        if (canSend) {
            els.lockBanner.classList.add("d-none");
            els.composerForm.classList.remove("d-none");
        } else {
            els.lockText.textContent = lockReason || "Cuộc trò chuyện đang ở chế độ chỉ xem.";
            els.lockBanner.classList.remove("d-none");
            els.composerForm.classList.add("d-none");
        }
    }

    function applyMessageEdited(payload) {
        if (!payload || !isSameId(payload.applicationId, state.activeApplicationId)) {
            refreshThreads();
            return;
        }
        const key = String(payload.id).toLowerCase();
        const existing = state.messages.get(key);
        if (existing) {
            existing.body = payload.body;
            existing.editedAt = payload.editedAt;
        }
        const row = els.messagesList.querySelector('[data-message-id="' + payload.id + '"]');
        if (row) {
            const textEl = row.querySelector(".chat-bubble-text");
            if (textEl) textEl.textContent = payload.body;
            const meta = row.querySelector(".chat-msg-meta");
            if (meta && !meta.querySelector(".chat-edited-flag")) {
                const edited = document.createElement("span");
                edited.className = "chat-edited-flag";
                edited.textContent = "(đã sửa)";
                const readFlag = meta.querySelector(".chat-read-flag");
                meta.insertBefore(edited, readFlag || null);
            }
        }

        const thread = state.threads.find(t => isSameId(t.applicationId, payload.applicationId));
        if (thread && isSameId(thread.lastMessageId, payload.id)) {
            thread.lastMessagePreview = truncate(payload.body, 80);
            renderThreadList();
        }
    }

    function applyMessageDeleted(payload) {
        if (!payload) return;
        const thread = state.threads.find(t => isSameId(t.applicationId, payload.applicationId));

        if (isSameId(payload.applicationId, state.activeApplicationId)) {
            const key = String(payload.id).toLowerCase();
            state.messages.delete(key);
            const row = els.messagesList.querySelector('[data-message-id="' + payload.id + '"]');
            if (row) {
                const dayKey = row.dataset.dayKey;
                row.remove();
                if (dayKey && !els.messagesList.querySelector('.chat-msg-row[data-day-key="' + dayKey + '"]')) {
                    const divider = els.messagesList.querySelector('.chat-day-divider[data-day-key="' + dayKey + '"]');
                    if (divider) divider.remove();
                }
            }
            if (state.messages.size === 0) {
                renderAllMessages([], false);
            }
        }

        if (thread && isSameId(thread.lastMessageId, payload.id)) {
            refreshThreads();
        }
    }

    function applyMessagesRead(payload) {
        if (!payload) return;
        if (isSameId(payload.readerUserId, state.currentUserId)) {
            const thread = state.threads.find(t => isSameId(t.applicationId, payload.applicationId));
            if (thread) {
                thread.unreadCount = 0;
                renderThreadList();
                updateTotalUnreadBadge();
            }
            return;
        }

        if (!isSameId(payload.applicationId, state.activeApplicationId)) {
            return;
        }

        const ids = Array.isArray(payload.messageIds) ? payload.messageIds : [];
        ids.forEach(function (id) {
            const key = String(id).toLowerCase();
            const existing = state.messages.get(key);
            if (existing) {
                existing.readAt = payload.readAt;
            }
            const row = els.messagesList.querySelector('[data-message-id="' + id + '"]');
            if (row && row.classList.contains("mine")) {
                const meta = row.querySelector(".chat-msg-meta");
                if (meta && !meta.querySelector(".chat-read-flag")) {
                    const readSpan = document.createElement("span");
                    readSpan.className = "chat-read-flag text-primary";
                    const icon = document.createElement("i");
                    icon.className = "bi bi-check2-all me-1";
                    icon.setAttribute("aria-hidden", "true");
                    readSpan.appendChild(icon);
                    readSpan.appendChild(document.createTextNode("Đã xem"));
                    meta.appendChild(readSpan);
                }
            }
        });
    }

    function truncate(text, max) {
        const t = String(text || "").trim();
        return t.length <= max ? t : t.slice(0, max - 1) + "…";
    }

    function hideTyping() {
        if (state.typingHideTimer) {
            window.clearTimeout(state.typingHideTimer);
            state.typingHideTimer = null;
        }
        els.typingIndicator.textContent = "";
        els.typingIndicator.classList.add("d-none");
    }

    function showTyping(senderName) {
        els.typingIndicator.textContent = (senderName || "Đối phương") + " đang nhập...";
        els.typingIndicator.classList.remove("d-none");
        if (state.typingHideTimer) {
            window.clearTimeout(state.typingHideTimer);
        }
        state.typingHideTimer = window.setTimeout(hideTyping, 4000);
    }

    async function invokeHub(method, ...args) {
        if (!state.hubConnection || state.hubConnection.state !== signalR.HubConnectionState.Connected) {
            return;
        }
        try {
            await state.hubConnection.invoke(method, ...args);
        } catch (_) {
            // Bỏ qua lỗi hub tạm thời để không gián đoạn thao tác chat.
        }
    }

    async function postMarkRead(applicationId) {
        if (!applicationId) return;
        try {
            const res = await fetch("/Messages/MarkRead", {
                method: "POST",
                headers: {
                    "Content-Type": "application/x-www-form-urlencoded; charset=UTF-8",
                    "Accept": "application/json",
                    "RequestVerificationToken": getAntiforgeryToken()
                },
                body: "applicationId=" + encodeURIComponent(applicationId)
            });
            if (res.ok) {
                const data = await res.json();
                const thread = state.threads.find(t => isSameId(t.applicationId, applicationId));
                if (thread) thread.unreadCount = 0;
                renderThreadList();
                updateTotalUnreadBadge(typeof data.totalUnread === "number" ? data.totalUnread : undefined);
            }
        } catch (_) {
            // Bỏ qua khi mất mạng tạm thời.
        }
    }

    async function refreshThreads() {
        const params = new URLSearchParams();
        if (state.keyword) params.set("keyword", state.keyword);
        if (state.unreadOnly) params.set("unreadOnly", "true");

        try {
            const res = await fetch("/Messages/Threads?" + params.toString(), {
                headers: { "Accept": "application/json" }
            });
            if (!res.ok) return;
            const data = await res.json();
            if (data.ok && Array.isArray(data.threads)) {
                state.threads = data.threads;
                renderThreadList();
                if (!state.keyword && !state.unreadOnly) {
                    updateTotalUnreadBadge();
                }
            }
        } catch (_) {
            // Bỏ qua lỗi tạm thời.
        }
    }

    async function openConversation(applicationId) {
        if (!applicationId) return;
        clearAlert();
        hideTyping();

        const previousAppId = state.activeApplicationId;
        if (previousAppId && !isSameId(previousAppId, applicationId)) {
            sendTypingState(previousAppId, false);
            invokeHub("LeaveApplicationThread", previousAppId);
        }

        try {
            const res = await fetch("/Messages/Conversation?applicationId=" + encodeURIComponent(applicationId), {
                headers: { "Accept": "application/json" }
            });
            const data = await res.json();
            if (!res.ok || !data.ok) {
                showAlert(data.message || "Không tải được cuộc trò chuyện.");
                return;
            }

            const conv = data.conversation;
            state.activeApplicationId = conv.applicationId;
            state.hasMore = Boolean(conv.hasMore);

            els.emptyState.classList.add("d-none");
            els.conversationShell.classList.remove("d-none");
            chatApp.classList.add("chat-has-active");

            setAvatar(els.headerAvatar, conv.counterpartAvatarUrl, conv.counterpartName, conv.counterpartInitials);
            els.headerName.textContent = conv.counterpartName || "";
            els.headerStatus.textContent = conv.applicationStatusLabel || "";
            els.headerJob.textContent = conv.jobTitle || "";

            if (isSafeUrl(conv.applicationDetailUrl)) {
                els.detailLink.href = conv.applicationDetailUrl;
                els.detailLink.classList.remove("d-none");
            } else {
                els.detailLink.classList.add("d-none");
            }

            els.loadMoreWrap.classList.toggle("d-none", !state.hasMore);
            applyLockState(conv.canSendMessage, conv.lockReason);
            renderAllMessages(Array.isArray(conv.messages) ? conv.messages : [], true);

            const thread = state.threads.find(t => isSameId(t.applicationId, conv.applicationId));
            if (thread) {
                thread.unreadCount = 0;
            }
            renderThreadList();
            updateTotalUnreadBadge(typeof data.totalUnread === "number" ? data.totalUnread : undefined);

            const url = new URL(window.location.href);
            url.searchParams.set("applicationId", conv.applicationId);
            window.history.replaceState({}, "", url.toString());

            invokeHub("JoinApplicationThread", conv.applicationId);
            if (state.canSendMessage && els.messageInput) {
                els.messageInput.focus();
            }
        } catch (_) {
            showAlert("Lỗi kết nối khi mở cuộc trò chuyện.");
        }
    }

    async function loadOlderMessages() {
        if (state.isLoadingHistory || !state.activeApplicationId || !state.hasMore) {
            return;
        }
        const sorted = Array.from(state.messages.values()).sort(function (a, b) {
            return new Date(a.sentAt).getTime() - new Date(b.sentAt).getTime();
        });
        if (!sorted.length) return;

        const oldestSentAt = sorted[0].sentAt;
        const params = new URLSearchParams();
        params.set("applicationId", state.activeApplicationId);
        params.set("beforeSentAt", oldestSentAt);
        sorted.forEach(function (m) {
            if (m.sentAt === oldestSentAt) {
                params.append("excludeIds", m.id);
            }
        });

        state.isLoadingHistory = true;
        els.loadMoreBtn.disabled = true;
        try {
            const res = await fetch("/Messages/History?" + params.toString(), {
                headers: { "Accept": "application/json" }
            });
            const data = await res.json();
            if (!res.ok || !data.ok) {
                showAlert(data.message || "Không tải thêm được tin nhắn cũ.");
                return;
            }
            state.hasMore = Boolean(data.hasMore);
            els.loadMoreWrap.classList.toggle("d-none", !state.hasMore);
            prependMessages(Array.isArray(data.messages) ? data.messages : []);
        } catch (_) {
            showAlert("Lỗi kết nối khi tải tin nhắn cũ.");
        } finally {
            state.isLoadingHistory = false;
            els.loadMoreBtn.disabled = false;
        }
    }

    function autoResizeTextarea() {
        if (!els.messageInput) return;
        els.messageInput.style.height = "auto";
        els.messageInput.style.height = Math.min(130, els.messageInput.scrollHeight) + "px";
        if (els.charCount) {
            els.charCount.textContent = els.messageInput.value.length + " / " + state.maxMessageLength;
        }
    }

    function sendTypingState(applicationId, isTyping) {
        if (!applicationId) return;
        invokeHub("NotifyTyping", applicationId, isTyping);
    }

    function scheduleTypingSignal() {
        if (!state.activeApplicationId || !state.canSendMessage) return;
        if (!state.typingSent) {
            state.typingSent = true;
            sendTypingState(state.activeApplicationId, true);
        }
        if (state.typingSendTimer) {
            window.clearTimeout(state.typingSendTimer);
        }
        state.typingSendTimer = window.setTimeout(function () {
            state.typingSent = false;
            sendTypingState(state.activeApplicationId, false);
        }, 2500);
    }

    async function handleSendSubmit(event) {
        event.preventDefault();
        if (state.isSending || !state.activeApplicationId || !state.canSendMessage) {
            return;
        }

        const body = (els.messageInput.value || "").trim();
        if (!body) {
            return;
        }

        clearAlert();
        state.isSending = true;
        els.sendBtn.disabled = true;

        if (state.typingSendTimer) {
            window.clearTimeout(state.typingSendTimer);
            state.typingSendTimer = null;
        }
        state.typingSent = false;
        sendTypingState(state.activeApplicationId, false);

        try {
            const res = await fetch("/Messages/Send", {
                method: "POST",
                headers: {
                    "Content-Type": "application/x-www-form-urlencoded; charset=UTF-8",
                    "Accept": "application/json",
                    "RequestVerificationToken": getAntiforgeryToken()
                },
                body: "applicationId=" + encodeURIComponent(state.activeApplicationId) +
                    "&body=" + encodeURIComponent(body)
            });

            const data = await res.json();
            if (!res.ok || !data.ok) {
                showAlert(data.message || "Không thể gửi tin nhắn.");
                return;
            }

            els.messageInput.value = "";
            autoResizeTextarea();
            appendMessage(data.message);
            updateThreadOnIncomingMessage(data.message, true);
        } catch (_) {
            showAlert("Lỗi kết nối khi gửi tin nhắn.");
        } finally {
            state.isSending = false;
            els.sendBtn.disabled = false;
            if (els.messageInput) els.messageInput.focus();
        }
    }

    function updateThreadOnIncomingMessage(msg, isMine) {
        const index = state.threads.findIndex(t => isSameId(t.applicationId, msg.applicationId));
        if (index === -1) {
            refreshThreads();
            return;
        }

        const thread = state.threads[index];
        const isCurrentActive = isSameId(msg.applicationId, state.activeApplicationId);
        const alreadySameLast = isSameId(thread.lastMessageId, msg.id);

        thread.hasMessages = true;
        thread.lastMessageId = msg.id;
        thread.lastMessagePreview = msg.body ? truncate(msg.body, 80) : "[Tệp đính kèm]";
        thread.lastMessageIsMine = isMine;
        thread.lastMessageSentAt = msg.sentAt;
        thread.lastActivityAt = msg.sentAt;

        if (!isMine && !alreadySameLast) {
            if (!isCurrentActive || document.hidden) {
                thread.unreadCount = (Number(thread.unreadCount) || 0) + 1;
            } else {
                thread.unreadCount = 0;
            }
        }

        state.threads.splice(index, 1);
        state.threads.unshift(thread);
        renderThreadList();
        if (!state.keyword && !state.unreadOnly) {
            updateTotalUnreadBadge();
        }
    }

    function startHub() {
        if (typeof window.signalR === "undefined") {
            return;
        }

        const connection = new signalR.HubConnectionBuilder()
            .withUrl("/hubs/realtime")
            .withAutomaticReconnect([0, 2000, 5000, 10000, 30000])
            .configureLogging(signalR.LogLevel.Warning)
            .build();

        state.hubConnection = connection;

        connection.on("ReceiveMessage", function (payload) {
            if (!payload || !payload.applicationId) return;
            const isMine = isSameId(payload.senderUserId, state.currentUserId);
            const normalized = {
                id: payload.id,
                applicationId: payload.applicationId,
                senderUserId: payload.senderUserId,
                senderName: payload.senderName,
                isMine: isMine,
                body: payload.body,
                attachmentUrl: payload.attachmentUrl,
                sentAt: payload.sentAt,
                readAt: payload.readAt,
                editedAt: payload.editedAt
            };

            const isCurrentActive = isSameId(payload.applicationId, state.activeApplicationId);
            if (isCurrentActive) {
                if (!isMine) hideTyping();
                appendMessage(normalized);
                if (!isMine && !document.hidden) {
                    postMarkRead(payload.applicationId);
                }
            }

            updateThreadOnIncomingMessage(normalized, isMine);
        });

        connection.on("MessageEdited", applyMessageEdited);
        connection.on("MessageDeleted", applyMessageDeleted);
        connection.on("MessagesRead", applyMessagesRead);

        connection.on("UserTyping", function (payload) {
            if (!payload || !isSameId(payload.applicationId, state.activeApplicationId)) return;
            if (isSameId(payload.userId, state.currentUserId)) return;
            if (payload.isTyping) {
                showTyping(payload.senderName);
            } else {
                hideTyping();
            }
        });

        connection.onreconnected(function () {
            if (state.activeApplicationId) {
                invokeHub("JoinApplicationThread", state.activeApplicationId);
            }
            refreshThreads();
        });

        connection.start().then(function () {
            if (state.activeApplicationId) {
                invokeHub("JoinApplicationThread", state.activeApplicationId);
            }
        }).catch(function (err) {
            console.warn("Không kết nối được SignalR chat:", err);
        });
    }

    function bindEvents() {
        els.threadList.addEventListener("click", function (event) {
            const btn = event.target.closest(".chat-thread-item");
            if (!btn) return;
            const appId = btn.dataset.applicationId;
            if (appId) {
                openConversation(appId);
            }
        });

        els.backBtn.addEventListener("click", function () {
            chatApp.classList.remove("chat-has-active");
        });

        els.loadMoreBtn.addEventListener("click", loadOlderMessages);
        els.composerForm.addEventListener("submit", handleSendSubmit);

        els.messageInput.addEventListener("input", function () {
            autoResizeTextarea();
            scheduleTypingSignal();
        });

        els.messageInput.addEventListener("keydown", function (event) {
            if (event.key === "Enter" && !event.shiftKey && !event.isComposing) {
                event.preventDefault();
                els.composerForm.requestSubmit();
            }
        });

        els.searchInput.addEventListener("input", function () {
            state.keyword = (els.searchInput.value || "").trim();
            if (state.searchTimer) window.clearTimeout(state.searchTimer);
            state.searchTimer = window.setTimeout(refreshThreads, 250);
        });

        els.filterAll.addEventListener("click", function () {
            state.unreadOnly = false;
            els.filterAll.classList.add("btn-primary", "active");
            els.filterAll.classList.remove("btn-outline-primary");
            els.filterUnread.classList.remove("btn-primary", "active");
            els.filterUnread.classList.add("btn-outline-primary");
            refreshThreads();
        });

        els.filterUnread.addEventListener("click", function () {
            state.unreadOnly = true;
            els.filterUnread.classList.add("btn-primary", "active");
            els.filterUnread.classList.remove("btn-outline-primary");
            els.filterAll.classList.remove("btn-primary", "active");
            els.filterAll.classList.add("btn-outline-primary");
            refreshThreads();
        });

        document.addEventListener("visibilitychange", function () {
            if (!document.hidden && state.activeApplicationId) {
                const thread = state.threads.find(t => isSameId(t.applicationId, state.activeApplicationId));
                if (thread && (Number(thread.unreadCount) || 0) > 0) {
                    postMarkRead(state.activeApplicationId);
                }
            }
        });
    }

    // Khởi tạo giao diện ban đầu
    renderAllMessages(Array.isArray(config.initialMessages) ? config.initialMessages : [], true);
    renderThreadList();
    updateTotalUnreadBadge();
    autoResizeTextarea();
    bindEvents();
    startHub();
})();