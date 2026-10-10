export function scrollToBottom(element) {
    if (element) {
        element.scrollTop = element.scrollHeight;
    }
}

export function saveToStorage(key, value) {
    try { sessionStorage.setItem(key, value); } catch { }
}

export function loadFromStorage(key) {
    try { return sessionStorage.getItem(key); } catch { return null; }
}

export function removeFromStorage(key) {
    try { sessionStorage.removeItem(key); } catch { }
}

export async function copyToClipboard(text) {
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

export function attachComposer(inputId, imageInputId) {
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
        const hasMessage = input.value.trim().length > 0;
        const hasImage = composer?.querySelector(".chat-selected-image") !== null;

        if (sendButton && (hasMessage || hasImage)) {
            sendButton.disabled = false;
            sendButton.click();
        }
    });

    input.addEventListener("paste", function (event) {
        const clipboard = event.clipboardData;
        const images = Array.from(clipboard?.files ?? [])
            .filter(file => file.type.startsWith("image/"));

        if (images.length === 0) {
            images.push(...Array.from(clipboard?.items ?? [])
                .filter(item => item.kind === "file" && item.type.startsWith("image/"))
                .map(item => item.getAsFile())
                .filter(file => file !== null));
        }

        if (images.length === 0) {
            return;
        }

        const imageInput = document.getElementById(imageInputId);

        if (!imageInput || imageInput.disabled) {
            return;
        }

        event.preventDefault();

        const transfer = new DataTransfer();
        for (const image of images.slice(0, 3)) {
            transfer.items.add(image);
        }
        imageInput.files = transfer.files;
        imageInput.dispatchEvent(new Event("change", { bubbles: true }));
    });
}
