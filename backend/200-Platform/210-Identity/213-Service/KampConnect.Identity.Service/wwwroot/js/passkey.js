// =====================================================================================
//  Passkeys (WebAuthn) in de browser — gebruikt door /oauth2/login en /oauth2/passkey-setup.
// -------------------------------------------------------------------------------------
//  Elke actie gaat in twee requests naar de server:
//    1. POST ...?handler=...Options → JSON-options met een challenge (server bewaart ze in een cookie)
//    2. navigator.credentials.get/create → het toestel vraagt vingerafdruk/gezicht/pincode
//    3. POST het antwoord → de server controleert de handtekening
//  WebAuthn werkt met ArrayBuffers; over HTTP gaan die als base64url-tekst. De helpers
//  hieronder zetten om in beide richtingen.
// =====================================================================================
(function () {
    "use strict";

    const supported = !!(window.PublicKeyCredential && navigator.credentials);
    const knownTransports = ["usb", "nfc", "ble", "smart-card", "hybrid", "internal"];

    // --- base64url <-> ArrayBuffer ---------------------------------------------------
    function toBuffer(base64url) {
        const base64 = base64url.replace(/-/g, "+").replace(/_/g, "/");
        const padded = base64 + "=".repeat((4 - (base64.length % 4)) % 4);
        return Uint8Array.from(atob(padded), (c) => c.charCodeAt(0)).buffer;
    }

    function toBase64url(buffer) {
        if (!buffer) return null;
        let binary = "";
        for (const byte of new Uint8Array(buffer)) binary += String.fromCharCode(byte);
        return btoa(binary).replace(/\+/g, "-").replace(/\//g, "_").replace(/=+$/, "");
    }

    // --- options van de server omzetten naar wat de browser verwacht -----------------
    function creationOptions(json) {
        return {
            ...json,
            challenge: toBuffer(json.challenge),
            user: { ...json.user, id: toBuffer(json.user.id) },
            excludeCredentials: (json.excludeCredentials || []).map((c) => ({ ...c, id: toBuffer(c.id) }))
        };
    }

    function requestOptions(json) {
        return {
            ...json,
            challenge: toBuffer(json.challenge),
            allowCredentials: (json.allowCredentials || []).map((c) => ({ ...c, id: toBuffer(c.id) }))
        };
    }

    // --- antwoord van het toestel omzetten naar JSON voor de server ------------------
    function attestationToJson(credential) {
        const r = credential.response;
        return {
            id: credential.id,
            rawId: toBase64url(credential.rawId),
            type: credential.type,
            response: {
                attestationObject: toBase64url(r.attestationObject),
                clientDataJSON: toBase64url(r.clientDataJSON),
                // Enkel waarden die de server kent (nieuwe browserwaarden zouden het inlezen doen mislukken).
                transports: (typeof r.getTransports === "function" ? r.getTransports() : [])
                    .filter((t) => knownTransports.includes(t))
            },
            clientExtensionResults: credential.getClientExtensionResults()
        };
    }

    function assertionToJson(credential) {
        const r = credential.response;
        return {
            id: credential.id,
            rawId: toBase64url(credential.rawId),
            type: credential.type,
            response: {
                authenticatorData: toBase64url(r.authenticatorData),
                clientDataJSON: toBase64url(r.clientDataJSON),
                signature: toBase64url(r.signature),
                userHandle: toBase64url(r.userHandle)
            },
            clientExtensionResults: credential.getClientExtensionResults()
        };
    }

    // --- HTTP ------------------------------------------------------------------------
    function antiforgeryToken() {
        const input = document.querySelector('input[name="__RequestVerificationToken"]');
        return input ? input.value : "";
    }

    async function post(url, body) {
        const response = await fetch(url, {
            method: "POST",
            credentials: "same-origin",
            headers: {
                "Content-Type": "application/json",
                "RequestVerificationToken": antiforgeryToken() // Razor Pages controleert dit bij elke POST
            },
            body: body === undefined ? undefined : JSON.stringify(body)
        });
        let data = null;
        try { data = await response.json(); } catch { /* geen JSON */ }
        if (!response.ok) {
            throw new Error((data && data.error) || "Er ging iets mis. Probeer opnieuw.");
        }
        return data;
    }

    // --- UI-helpers ------------------------------------------------------------------
    function showError(message) {
        const el = document.getElementById("passkey-error");
        el.textContent = message;
        el.hidden = !message;
    }

    /** Vertaalt fouten van de browser naar een begrijpelijke boodschap. */
    function browserError(err, alreadyExistsMessage) {
        switch (err && err.name) {
            case "NotAllowedError": return "Geannuleerd of de tijd is verstreken. Probeer opnieuw.";
            case "InvalidStateError": return alreadyExistsMessage;
            case "SecurityError": return "Passkeys werken niet op dit adres.";
            default: return (err && err.message) || "Er ging iets mis. Probeer opnieuw.";
        }
    }

    async function withBusyButton(button, busyText, action) {
        const original = button.textContent;
        button.disabled = true;
        button.textContent = busyText;
        try {
            await action();
        } finally {
            button.disabled = false;
            button.textContent = original;
        }
    }

    // --- Loginpagina -----------------------------------------------------------------
    function setupLogin(container) {
        if (!supported) return; // knop blijft verborgen
        container.hidden = false;

        const button = document.getElementById("passkey-button");
        button.addEventListener("click", () => withBusyButton(button, "Even geduld…", async () => {
            showError("");
            let credential;
            try {
                const options = await post(container.dataset.optionsUrl);
                credential = await navigator.credentials.get({ publicKey: requestOptions(options) });
            } catch (err) {
                showError(browserError(err, "Er ging iets mis. Probeer opnieuw."));
                return;
            }
            try {
                const result = await post(container.dataset.loginUrl, assertionToJson(credential));
                window.location.assign(result.redirectUrl);
            } catch (err) {
                showError(err.message);
            }
        }));
    }

    // --- "Passkey toevoegen" ---------------------------------------------------------
    function setupRegistration(container) {
        // Browser zonder passkeys: deze stap heeft geen zin, gewoon verder.
        if (!supported) {
            window.location.replace(container.dataset.continueUrl);
            return;
        }

        const button = document.getElementById("passkey-button");
        button.addEventListener("click", () => withBusyButton(button, "Even geduld…", async () => {
            showError("");
            let credential;
            try {
                const options = await post(container.dataset.optionsUrl);
                credential = await navigator.credentials.create({ publicKey: creationOptions(options) });
            } catch (err) {
                showError(browserError(err, "Op dit toestel staat al een passkey voor je account."));
                return;
            }
            try {
                const result = await post(container.dataset.registerUrl, attestationToJson(credential));
                window.location.assign(result.redirectUrl);
            } catch (err) {
                showError(err.message);
            }
        }));
    }

    const login = document.getElementById("passkey-login");
    if (login) setupLogin(login);

    const setup = document.getElementById("passkey-setup");
    if (setup) setupRegistration(setup);
})();
