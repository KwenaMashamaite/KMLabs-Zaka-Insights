(function () {
    let lastActivityAt = Date.now();
    let started = false;
    let activeDialog = null;
    let previousFocus = null;

    const activityEvents = ["pointerdown", "keydown", "mousemove", "scroll", "touchstart"];
    const recordActivity = () => {
        if (!activeDialog) {
            lastActivityAt = Date.now();
        }
    };
    const keepDialogFocused = event => {
        if (activeDialog && !activeDialog.contains(event.target)) {
            activeDialog.focus();
        }
    };

    window.zakaSessionMonitor = {
        start: function () {
            if (started) {
                return;
            }

            lastActivityAt = Date.now();
            activityEvents.forEach(eventName =>
                document.addEventListener(eventName, recordActivity, { passive: true }));
            started = true;
        },
        stop: function () {
            if (!started) {
                return;
            }

            activityEvents.forEach(eventName =>
                document.removeEventListener(eventName, recordActivity));
            document.removeEventListener("focusin", keepDialogFocused);
            document.body.classList.remove("modal-scroll-lock");
            started = false;
            activeDialog = null;
        },
        getLastActivityAt: function () {
            return lastActivityAt;
        },
        resetActivity: function () {
            lastActivityAt = Date.now();
        },
        getSessionExpiresAt: async function () {
            try {
                const response = await fetch("/auth/session", {
                    credentials: "same-origin",
                    headers: { "Accept": "application/json" }
                });

                if (!response.ok || response.redirected) {
                    return null;
                }

                const session = await response.json();
                return session.expiresAt ? Date.parse(session.expiresAt) : null;
            } catch {
                return null;
            }
        },
        refreshSession: async function () {
            try {
                const response = await fetch("/auth/refresh", {
                    method: "POST",
                    credentials: "same-origin",
                    headers: { "Accept": "application/json" }
                });

                if (!response.ok || response.redirected) {
                    return null;
                }

                return await response.json();
            } catch {
                return null;
            }
        },
        activateDialog: function (dialogId) {
            activeDialog = document.getElementById(dialogId);
            if (!activeDialog) {
                return;
            }

            previousFocus = document.activeElement;
            document.body.classList.add("modal-scroll-lock");
            document.addEventListener("focusin", keepDialogFocused);
            activeDialog.focus();
        },
        deactivateDialog: function () {
            document.removeEventListener("focusin", keepDialogFocused);
            document.body.classList.remove("modal-scroll-lock");
            activeDialog = null;

            if (previousFocus && typeof previousFocus.focus === "function") {
                previousFocus.focus();
            }

            previousFocus = null;
        },
        submitForm: function (formId) {
            const form = document.getElementById(formId);
            if (form) {
                form.requestSubmit();
            }
        }
    };
})();
