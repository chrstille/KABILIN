/* KABILIN shared behaviour: navigation, toasts, confirmation dialogs,
   duplicate-submit protection, password toggles, upload hints. */
(function () {
    "use strict";

    // ---- Mobile navigation ----
    var toggle = document.querySelector("[data-nav-toggle]");
    var scrim = document.querySelector(".scrim");
    function setNav(open) {
        document.body.classList.toggle("nav-open", open);
        if (toggle) toggle.setAttribute("aria-expanded", open ? "true" : "false");
    }
    if (toggle) toggle.addEventListener("click", function () { setNav(!document.body.classList.contains("nav-open")); });
    if (scrim) scrim.addEventListener("click", function () { setNav(false); });
    document.addEventListener("keydown", function (e) { if (e.key === "Escape") setNav(false); });

    // ---- Toasts ----
    document.querySelectorAll(".toast").forEach(function (t) {
        var close = function () { t.classList.add("hide"); setTimeout(function () { t.remove(); }, 280); };
        var btn = t.querySelector("button");
        if (btn) btn.addEventListener("click", close);
        setTimeout(close, t.classList.contains("toast-error") ? 8000 : 5000);
    });

    // ---- Confirmation dialog for destructive / important actions ----
    var dialog = document.getElementById("confirmDialog");
    if (dialog && typeof dialog.showModal === "function") {
        var pendingForm = null;
        var title = dialog.querySelector("[data-confirm-title]");
        var text = dialog.querySelector("[data-confirm-text]");
        var ok = dialog.querySelector("[data-confirm-ok]");
        document.addEventListener("click", function (e) {
            var trigger = e.target.closest("[data-confirm]");
            if (!trigger) return;
            var form = trigger.closest("form");
            if (!form) return;
            e.preventDefault();
            pendingForm = form;
            title.textContent = trigger.getAttribute("data-confirm-title") || "Please confirm";
            text.textContent = trigger.getAttribute("data-confirm");
            ok.textContent = trigger.getAttribute("data-confirm-button") || "Confirm";
            ok.className = "btn " + (trigger.getAttribute("data-confirm-danger") === "false" ? "btn-primary" : "btn-danger-solid");
            dialog.showModal();
        });
        dialog.querySelector("[data-confirm-cancel]").addEventListener("click", function () { dialog.close(); pendingForm = null; });
        ok.addEventListener("click", function () {
            dialog.close();
            if (pendingForm) { pendingForm.dataset.confirmed = "1"; pendingForm.requestSubmit(); }
        });
    }

    // ---- Prevent double submission + loading state ----
    document.addEventListener("submit", function (e) {
        var form = e.target;
        if (!(form instanceof HTMLFormElement)) return;
        setTimeout(function () {
            if (e.defaultPrevented) return;            // blocked by validation
            if (form.dataset.submitting === "1") return;
            form.dataset.submitting = "1";
            form.querySelectorAll("button[type=submit], input[type=submit]").forEach(function (b) {
                b.classList.add("is-loading");
                b.setAttribute("aria-disabled", "true");
            });
        }, 0);
        if (form.dataset.submitting === "1") e.preventDefault();
    }, true);
    // Re-enable when returning via the back/forward cache
    window.addEventListener("pageshow", function (ev) {
        if (!ev.persisted) return;
        document.querySelectorAll("form[data-submitting]").forEach(function (f) { delete f.dataset.submitting; });
        document.querySelectorAll(".is-loading").forEach(function (b) { b.classList.remove("is-loading"); });
    });

    // ---- Password visibility ----
    document.addEventListener("click", function (event) {
        var btn = event.target.closest("[data-password-toggle]");
        if (!btn) return;
        var input = btn.parentElement.querySelector("input");
        var show = input.type === "password";
        input.type = show ? "text" : "password";
        btn.setAttribute("aria-label", show ? "Hide password" : "Show password");
        btn.setAttribute("aria-pressed", show ? "true" : "false");
    });

    // ---- Upload hints (client side; the server validates again) ----
    var MAX = 5 * 1024 * 1024, OK_EXT = [".pdf", ".jpg", ".jpeg", ".png"];
    document.querySelectorAll("input[type=file][data-upload]").forEach(function (input) {
        var msg = input.parentElement.querySelector("[data-upload-msg]");
        input.addEventListener("change", function () {
            var f = input.files && input.files[0];
            if (msg) { msg.textContent = ""; }
            if (!f) return;
            var ext = f.name.slice(f.name.lastIndexOf(".")).toLowerCase();
            var problem = OK_EXT.indexOf(ext) < 0 ? "Please choose a PDF, JPG or PNG file."
                        : f.size > MAX ? "This file is larger than 5 MB."
                        : f.size === 0 ? "This file is empty." : "";
            if (problem) { input.value = ""; if (msg) msg.textContent = problem; }
        });
    });
})();

/* Document preview: opens uploaded files in a centred modal instead of a new tab.
   The file is requested with the visitor's own session (same endpoints and authorisation as before). */
(function () {
    var dlg = document.getElementById("filePreview");
    if (!dlg || typeof dlg.showModal !== "function") return;
    var titleEl = dlg.querySelector("[data-fp-title]");
    var body = dlg.querySelector("[data-fp-body]");
    var download = dlg.querySelector("[data-fp-download]");
    var objectUrl = null, controller = null, token = 0;

    function cleanup() {
        token++;
        if (controller) { controller.abort(); controller = null; }
        if (objectUrl) { URL.revokeObjectURL(objectUrl); objectUrl = null; }
        body.textContent = "";
        download.hidden = true;
        download.removeAttribute("href");
        document.documentElement.style.overflow = "";
    }
    function state(heading, text) {
        body.textContent = "";
        var box = document.createElement("div");
        box.className = "fp-state";
        var s = document.createElement("strong");
        s.textContent = heading;
        box.appendChild(s);
        box.appendChild(document.createTextNode(text));
        body.appendChild(box);
    }
    function problem(status, redirected) {
        if (redirected || status === 401 || status === 403) return ["You cannot view this file", "Your session may have expired, or you do not have access to this document."];
        if (status === 404) return ["File not found", "This file is missing or was removed."];
        return ["The file could not be loaded", "Please close this window and try again."];
    }

    async function open(url, name) {
        cleanup();
        var mine = token;
        titleEl.textContent = name || "Document";
        state("Loading\u2026", "");
        dlg.showModal();
        document.documentElement.style.overflow = "hidden";
        controller = new AbortController();
        try {
            var res = await fetch(url, { credentials: "same-origin", signal: controller.signal });
            if (mine !== token) return;
            var type = (res.headers.get("content-type") || "").split(";")[0].trim().toLowerCase();
            if (!res.ok || res.redirected || type.indexOf("text/html") === 0) {
                var p = problem(res.status, res.redirected || type.indexOf("text/html") === 0);
                return state(p[0], p[1]);
            }
            var isImage = type === "image/jpeg" || type === "image/png";
            var isPdf = type === "application/pdf";
            if (!isImage && !isPdf) return state("Preview not available", "This file type cannot be previewed.");

            var blob = await res.blob();
            if (mine !== token) return;
            objectUrl = URL.createObjectURL(blob);
            body.textContent = "";
            if (isImage) {
                var img = document.createElement("img");
                img.alt = name || "Uploaded document";
                img.onerror = function () { state("The image could not be displayed", "The file may be damaged."); };
                img.src = objectUrl;
                body.appendChild(img);
            } else {
                var frame = document.createElement("iframe");
                frame.title = name || "Uploaded document";
                frame.src = objectUrl;
                body.appendChild(frame);
            }
            download.href = objectUrl;
            download.setAttribute("download", name || "document");
            download.hidden = false;
        } catch (err) {
            if (err && err.name === "AbortError") return;
            state("The file could not be loaded", "Please check your connection and try again.");
        }
    }

    document.addEventListener("click", function (e) {
        var link = e.target.closest && e.target.closest("a[data-file-preview]");
        if (!link) return;
        e.preventDefault();
        open(link.getAttribute("href"), link.getAttribute("data-file-name"));
    });
    dlg.querySelector("[data-fp-close]").addEventListener("click", function () { dlg.close(); });
    // A click on the dimmed backdrop lands on the <dialog> itself; clicks on the content never do.
    dlg.addEventListener("click", function (e) { if (e.target === dlg) dlg.close(); });
    dlg.addEventListener("close", cleanup); // also runs for the Escape key
})();
