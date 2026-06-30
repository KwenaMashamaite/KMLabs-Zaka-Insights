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

document.addEventListener("input", (event) => {
    const input = event.target;

    if (!(input instanceof HTMLInputElement) || !input.matches("[data-otp-code-input]")) {
        return;
    }

    const maxLength = Number(input.maxLength);
    const code = input.value.replace(/\D/g, "");
    input.value = maxLength > 0 ? code.slice(0, maxLength) : code;
});

function zakaInitializeOtpTimers() {
    document.querySelectorAll("[data-otp-expires-at]").forEach((timer) => {
        const countdown = timer.querySelector("[data-otp-countdown]");
        const container = timer.closest(".auth-card") || document;
        const resendForm = container.querySelector("[data-otp-resend-form]");
        const expiresAtSeconds = Number(timer.dataset.otpExpiresAt || "0");

        if (!countdown || !resendForm || !Number.isFinite(expiresAtSeconds) || expiresAtSeconds <= 0) {
            return;
        }

        if (timer.dataset.otpTimerId) {
            clearInterval(Number(timer.dataset.otpTimerId));
        }

        const update = () => {
            const remainingSeconds = Math.max(0, Math.ceil((expiresAtSeconds * 1000 - Date.now()) / 1000));
            const minutes = Math.floor(remainingSeconds / 60).toString().padStart(2, "0");
            const seconds = (remainingSeconds % 60).toString().padStart(2, "0");
            countdown.textContent = `${minutes}:${seconds}`;

            if (remainingSeconds === 0) {
                timer.textContent = "The sign-in code has expired.";
                resendForm.hidden = false;
                clearInterval(Number(timer.dataset.otpTimerId));
                delete timer.dataset.otpTimerId;
            }

            return remainingSeconds > 0;
        };

        resendForm.hidden = true;
        if (!update()) {
            return;
        }

        if (timer.dataset.otpTimerId) {
            return;
        }

        timer.dataset.otpTimerId = window.setInterval(update, 1000).toString();
    });
}

document.addEventListener("enhancedload", zakaInitializeOtpTimers);

if (document.readyState === "loading") {
    document.addEventListener("DOMContentLoaded", zakaInitializeOtpTimers, { once: true });
} else {
    zakaInitializeOtpTimers();
}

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
