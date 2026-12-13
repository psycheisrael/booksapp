// Site-wide behaviour. No framework needed: small, progressive enhancements.
(function () {
    "use strict";

    function toast(message) {
        const el = document.getElementById("appToast");
        if (!el || !window.bootstrap) { alert(message); return; }
        el.querySelector(".toast-body").textContent = message;
        bootstrap.Toast.getOrCreateInstance(el, { delay: 2500 }).show();
    }
    window.shelvedToast = toast;

    // Share: native share sheet on phones, copy-link fallback on desktop.
    document.addEventListener("click", async (e) => {
        const btn = e.target.closest("[data-share-url]");
        if (!btn) return;
        const url = btn.dataset.shareUrl;
        const title = btn.dataset.shareTitle || document.title;
        try {
            if (navigator.share) {
                await navigator.share({ title, text: `Check out ${title} on Shelved`, url });
            } else {
                await navigator.clipboard.writeText(url);
                toast("Link copied to clipboard");
            }
        } catch (err) {
            if (err && err.name !== "AbortError") toast("Couldn't share — copy the address bar instead.");
        }
    });

    // Confirm destructive actions: <form data-confirm="Are you sure?">
    document.addEventListener("submit", (e) => {
        const msg = e.target.dataset && e.target.dataset.confirm;
        if (msg && !confirm(msg)) e.preventDefault();
    });

    // Auto-submit filter dropdowns.
    document.querySelectorAll("[data-autosubmit]").forEach((el) =>
        el.addEventListener("change", () => el.form.submit()));

    // Live character counters: <span data-count-for="Comment">
    document.querySelectorAll("[data-count-for]").forEach((counter) => {
        const input = document.getElementById(counter.dataset.countFor);
        if (!input) return;
        const update = () => (counter.textContent = input.value.length);
        input.addEventListener("input", update);
        update();
    });

    // Preview chosen cover file before upload.
    const fileInput = document.getElementById("CoverImage");
    const preview = document.getElementById("coverPreview");
    if (fileInput && preview) {
        fileInput.addEventListener("change", () => {
            const file = fileInput.files && fileInput.files[0];
            if (!file) return;
            if (file.size > 2 * 1024 * 1024) {
                toast("That image is over 2 MB — please choose a smaller one.");
                fileInput.value = "";
                return;
            }
            preview.src = URL.createObjectURL(file);
            preview.classList.remove("d-none");
        });
    }
})();
