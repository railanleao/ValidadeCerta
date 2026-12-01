(() => {
    const cookieName = "vc_loc";
    const maxAgeSeconds = 24 * 60 * 60;

    document.addEventListener("click", (event) => {
        const button = event.target.closest("[data-use-location]");
        if (!button) return;

        const error = button.closest("form")?.querySelector("[data-location-error]");
        const fail = () => { if (error) error.hidden = false; };

        if (!navigator.geolocation) {
            fail();
            return;
        }

        button.disabled = true;
        navigator.geolocation.getCurrentPosition(
            (position) => {
                const lat = position.coords.latitude.toFixed(3);
                const lng = position.coords.longitude.toFixed(3);
                document.cookie = `${cookieName}=${lat}|${lng}; path=/; max-age=${maxAgeSeconds}; samesite=lax`;
                window.location.href = button.dataset.href || "/";
            },
            () => {
                button.disabled = false;
                fail();
            },
            { enableHighAccuracy: false, timeout: 10000, maximumAge: 300000 });
    });

    document.addEventListener("change", (event) => {
        const select = event.target.closest("[data-auto-submit]");
        if (!select) return;

        if (select.hasAttribute("data-location-select")) {
            if (select.value === "") return;
            document.cookie = `${cookieName}=; path=/; max-age=0; samesite=lax`;
        }

        select.form.requestSubmit();
    });

    document.addEventListener("submit", (event) => {
        const form = event.target;
        if (form.method !== "get") return;

        form.querySelectorAll("select, input").forEach((field) => {
            if (field.name && field.value === "") field.disabled = true;
        });
    });
})();
