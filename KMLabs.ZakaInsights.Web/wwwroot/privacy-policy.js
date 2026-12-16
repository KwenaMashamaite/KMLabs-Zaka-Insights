// Delegation also works after Blazor enhanced navigation replaces page content.
document.addEventListener("click", (event) => {
    if (!(event.target instanceof Element)) {
        return;
    }

    const trigger = event.target.closest("[data-privacy-policy-open]");
    if (trigger) {
        const dialog = document.getElementById(trigger.getAttribute("aria-controls"));
        if (dialog instanceof HTMLDialogElement) {
            event.preventDefault();
            if (!dialog.open) {
                dialog.addEventListener("close", () => trigger.focus(), { once: true });
                dialog.showModal();
            }
        }
        return;
    }

    const close = event.target.closest("[data-privacy-policy-close]");
    const dialog = close?.closest("dialog");
    if (dialog instanceof HTMLDialogElement && dialog.open) {
        dialog.close();
    }
});
