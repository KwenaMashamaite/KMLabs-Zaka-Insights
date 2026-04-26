document.addEventListener("submit", (event) => {
    const form = event.target;

    if (!(form instanceof HTMLFormElement) || !form.matches("[data-loading-form]")) {
        return;
    }

    if (form.dataset.submitting === "true") {
        event.preventDefault();
        return;
    }

    form.dataset.submitting = "true";
    form.classList.add("is-submitting");

    const loadingText = form.dataset.loadingText || "Working...";
    const submitButtons = form.querySelectorAll('button[type="submit"]');

    submitButtons.forEach((button) => {
        button.disabled = true;
        button.dataset.originalText = button.textContent?.trim() || "";
        button.innerHTML = `<span class="auth-submit-spinner" aria-hidden="true"></span><span>${loadingText}</span>`;
    });
});
