import { useEffect, useRef } from "react";

interface GoogleCredentialResponse {
  readonly credential?: string;
}

interface GoogleIdentityApi {
  initialize(options: { client_id: string; callback: (response: GoogleCredentialResponse) => void }): void;
  renderButton(element: HTMLElement, options: Record<string, string | number>): void;
}

declare global {
  interface Window {
    google?: { accounts?: { id?: GoogleIdentityApi } };
  }
}

let scriptPromise: Promise<void> | null = null;

function loadGoogleIdentity() {
  if (window.google?.accounts?.id) return Promise.resolve();
  if (scriptPromise) return scriptPromise;
  scriptPromise = new Promise((resolve) => {
    const script = document.createElement("script");
    script.src = "https://accounts.google.com/gsi/client";
    script.async = true;
    script.defer = true;
    script.dataset.zakaGoogleIdentity = "true";
    script.addEventListener("load", () => resolve(), { once: true });
    script.addEventListener("error", () => resolve(), { once: true });
    document.head.appendChild(script);
  });
  return scriptPromise;
}

export function GoogleSignInButton({ text, onCredential }: { readonly text: "signin_with" | "signup_with"; readonly onCredential: (credential: string) => void }) {
  const container = useRef<HTMLDivElement>(null);
  const credentialHandler = useRef(onCredential);
  credentialHandler.current = onCredential;
  const clientId = import.meta.env.VITE_GOOGLE_CLIENT_ID as string | undefined;

  useEffect(() => {
    if (!clientId || !container.current) return;
    let active = true;
    void loadGoogleIdentity().then(() => {
      if (!active || !container.current || !window.google?.accounts?.id) return;
      container.current.replaceChildren();
      window.google.accounts.id.initialize({
        client_id: clientId,
        callback: (response) => response.credential && credentialHandler.current(response.credential),
      });
      window.google.accounts.id.renderButton(container.current, {
        type: "standard",
        shape: "rectangular",
        theme: "outline",
        text,
        size: "large",
        logo_alignment: "left",
        width: 320,
      });
    });
    return () => { active = false; };
  }, [clientId, text]);

  if (!clientId) return null;
  return <><div className="auth-divider"><span>Or continue with</span></div><div className="google-auth-button" ref={container} /></>;
}
