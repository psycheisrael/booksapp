// "Autofill from Open Library" on the Add Book page.
(function () {
    "use strict";

    const query = document.getElementById("olQuery");
    const button = document.getElementById("olSearch");
    const status = document.getElementById("olStatus");
    const results = document.getElementById("olResults");
    if (!query || !button) return;

    const $ = (id) => document.getElementById(id);

    async function search() {
        const q = query.value.trim();
        if (q.length < 2) { status.textContent = "Type at least 2 characters."; return; }

        status.textContent = "Searching Open Library…";
        results.replaceChildren();
        button.disabled = true;
        try {
            const res = await fetch(`/api/openlibrary/search?q=${encodeURIComponent(q)}`, { headers: { Accept: "application/json" } });
            if (!res.ok) throw new Error(res.status === 429 ? "Too many lookups — wait a minute." : "Lookup failed.");
            const books = await res.json();
            status.textContent = books.length ? "Pick the matching book:" : "No matches. You can still fill the form in by hand.";
            books.forEach((b) => results.appendChild(renderResult(b)));
        } catch (err) {
            status.textContent = err.message || "Lookup failed.";
        } finally {
            button.disabled = false;
        }
    }

    // Built with DOM APIs (not innerHTML) so API data can never inject markup.
    function renderResult(book) {
        const btn = document.createElement("button");
        btn.type = "button";
        btn.className = "ol-result";

        if (book.coverUrl) {
            const img = document.createElement("img");
            img.src = book.coverUrl.replace("-L.jpg", "-S.jpg");
            img.alt = "";
            img.loading = "lazy";
            btn.appendChild(img);
        } else {
            const ph = document.createElement("span");
            ph.className = "ol-noimg";
            btn.appendChild(ph);
        }

        const text = document.createElement("span");
        const title = document.createElement("strong");
        title.textContent = book.title;
        const meta = document.createElement("small");
        meta.className = "d-block text-muted";
        meta.textContent = [book.author, book.firstPublishYear].filter(Boolean).join(" · ");
        text.append(title, meta);
        btn.appendChild(text);

        btn.addEventListener("click", () => fill(book));
        return btn;
    }

    async function fill(book) {
        $("Title").value = book.title || "";
        $("Author").value = book.author || "";
        $("PublishedYear").value = book.firstPublishYear || "";
        $("Isbn").value = book.isbn || "";
        $("OpenLibraryKey").value = book.key || "";
        $("ExternalCoverUrl").value = book.coverUrl || "";

        const preview = $("coverPreview");
        if (book.coverUrl) { preview.src = book.coverUrl; preview.classList.remove("d-none"); }
        else { preview.classList.add("d-none"); }

        // Tick genres whose name appears in the Open Library subjects.
        const subjects = (book.subjects || []).map((s) => s.toLowerCase());
        document.querySelectorAll("input[name='CategoryIds']").forEach((cb) => {
            const label = document.querySelector(`label[for='${cb.id}']`).textContent.trim().toLowerCase();
            if (subjects.some((s) => s.includes(label))) cb.checked = true;
        });

        results.replaceChildren();
        status.textContent = "Filled in — check the details, then add the book.";

        if (book.key && !$("Description").value) {
            try {
                const res = await fetch(`/api/openlibrary/description?key=${encodeURIComponent(book.key)}`);
                if (res.ok) {
                    const data = await res.json();
                    if (data.description) $("Description").value = data.description.slice(0, 4000);
                }
            } catch { /* description is a nice-to-have */ }
        }
    }

    button.addEventListener("click", search);
    query.addEventListener("keydown", (e) => { if (e.key === "Enter") { e.preventDefault(); search(); } });
})();
