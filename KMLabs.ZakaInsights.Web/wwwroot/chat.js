window.scrollToBottom = function (element) {
    if (element) {
        element.scrollTop = element.scrollHeight;
    }
};

window.chatStorage = {
    save: function (key, value) {
        try { sessionStorage.setItem(key, value); } catch { }
    },
    load: function (key) {
        try { return sessionStorage.getItem(key); } catch { return null; }
    },
    remove: function (key) {
        try { sessionStorage.removeItem(key); } catch { }
    }
};

window.chatClipboard = {
    copy: async function (text) {
        if (navigator.clipboard && window.isSecureContext) {
            await navigator.clipboard.writeText(text);
            return;
        }

        const textArea = document.createElement("textarea");
        textArea.value = text;
        textArea.style.position = "fixed";
        textArea.style.opacity = "0";
        document.body.appendChild(textArea);
        textArea.focus();
        textArea.select();
        document.execCommand("copy");
        textArea.remove();
    }
};

window.chatComposer = {
    attach: function (inputId) {
        const input = document.getElementById(inputId);

        if (!input || input.dataset.chatComposerAttached === "true") {
            return;
        }

        input.dataset.chatComposerAttached = "true";
        input.addEventListener("keydown", function (event) {
            if (event.key !== "Enter" || event.shiftKey || event.isComposing) {
                return;
            }

            event.preventDefault();

            const composer = input.closest(".chat-compose");
            const sendButton = composer?.querySelector(".chat-send-btn:not(.stop)");

            if (sendButton && !sendButton.disabled) {
                sendButton.click();
            }
        });
    }
};
