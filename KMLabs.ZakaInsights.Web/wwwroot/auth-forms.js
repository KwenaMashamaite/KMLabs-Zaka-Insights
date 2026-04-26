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

window.zakaRenderGoogleSignIn = async (clientId, tokenInputId, formId, buttonContainerId, text) => {
    const tokenInput = document.getElementById(tokenInputId);
    const form = document.getElementById(formId);
    const buttonContainer = document.getElementById(buttonContainerId);

    if (!clientId || !tokenInput || !form || !buttonContainer) {
        return;
    }

    await zakaLoadGoogleIdentityScript();

    if (!window.google?.accounts?.id) {
        return;
    }

    buttonContainer.innerHTML = "";

    window.google.accounts.id.initialize({
        client_id: clientId,
        callback: (response) => {
            if (!response?.credential) {
                return;
            }

            tokenInput.value = response.credential;
            form.submit();
        }
    });

    window.google.accounts.id.renderButton(buttonContainer, {
        type: "standard",
        shape: "rectangular",
        theme: "outline",
        text: text || "signin_with",
        size: "large",
        logo_alignment: "left",
        width: 320
    });
};

function zakaLoadGoogleIdentityScript() {
    if (window.google?.accounts?.id) {
        return Promise.resolve();
    }

    const existingScript = document.querySelector("script[data-zaka-google-identity]");
    if (existingScript) {
        return new Promise((resolve) => {
            existingScript.addEventListener("load", resolve, { once: true });
            existingScript.addEventListener("error", resolve, { once: true });
        });
    }

    return new Promise((resolve) => {
        const script = document.createElement("script");
        script.src = "https://accounts.google.com/gsi/client";
        script.async = true;
        script.defer = true;
        script.dataset.zakaGoogleIdentity = "true";
        script.addEventListener("load", resolve, { once: true });
        script.addEventListener("error", resolve, { once: true });
        document.head.appendChild(script);
    });
}
