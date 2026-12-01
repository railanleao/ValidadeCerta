(() => {
    const leafletVersion = "1.9.4";
    const leafletCss = { href: `https://unpkg.com/leaflet@${leafletVersion}/dist/leaflet.css`, integrity: "sha256-p4NxAoJBhIIN+hmNHrzRCf9tD/miZyoHS5obTRR9BMY=" };
    const leafletJs = { src: `https://unpkg.com/leaflet@${leafletVersion}/dist/leaflet.js`, integrity: "sha256-20nQCchB9co0qIjJZRGuk2/Z9VM+kNiyxNV1lvTlZBo=" };
    const defaultCenter = [-6.0675, -49.9037];
    let leafletLoading;

    function loadLeaflet() {
        if (window.L) return Promise.resolve(window.L);
        if (leafletLoading) return leafletLoading;

        leafletLoading = new Promise((resolve, reject) => {
            const css = Object.assign(document.createElement("link"), { rel: "stylesheet", crossOrigin: "", ...leafletCss });
            document.head.appendChild(css);

            const script = Object.assign(document.createElement("script"), { crossOrigin: "", ...leafletJs });
            script.onload = () => resolve(window.L);
            script.onerror = reject;
            document.head.appendChild(script);
        });

        return leafletLoading;
    }

    function readCoordinate(value) {
        const number = Number.parseFloat(value);
        return Number.isFinite(number) ? number : null;
    }

    function setupMap(L, element) {
        if (element.dataset.ready) return;
        element.dataset.ready = "true";

        const editable = element.dataset.editable === "true";
        const latInput = editable ? document.getElementById(element.dataset.latInput) : null;
        const lngInput = editable ? document.getElementById(element.dataset.lngInput) : null;
        const lat = readCoordinate(latInput?.value ?? element.dataset.lat);
        const lng = readCoordinate(lngInput?.value ?? element.dataset.lng);
        const hasPoint = lat !== null && lng !== null;

        const map = L.map(element, { scrollWheelZoom: false }).setView(hasPoint ? [lat, lng] : defaultCenter, hasPoint ? 17 : 14);
        L.tileLayer("https://tile.openstreetmap.org/{z}/{x}/{y}.png", {
            maxZoom: 19,
            attribution: '&copy; <a href="https://www.openstreetmap.org/copyright">OpenStreetMap</a>',
        }).addTo(map);

        let marker = null;
        const place = (latlng) => {
            if (!marker) {
                marker = L.marker(latlng, { draggable: editable, keyboard: editable, title: "Localização da loja" }).addTo(map);
                if (editable) marker.on("dragend", () => save(marker.getLatLng()));
            } else {
                marker.setLatLng(latlng);
            }
            if (editable) save(latlng);
        };
        const save = (latlng) => {
            latInput.value = latlng.lat.toFixed(6);
            lngInput.value = latlng.lng.toFixed(6);
        };

        if (hasPoint) place([lat, lng]);

        if (editable) {
            map.on("click", (event) => place(event.latlng));

            const locateButton = document.querySelector(`[data-locate-for="${element.id}"]`);
            locateButton?.addEventListener("click", () => {
                if (!navigator.geolocation) return;
                navigator.geolocation.getCurrentPosition((position) => {
                    const latlng = L.latLng(position.coords.latitude, position.coords.longitude);
                    place(latlng);
                    map.setView(latlng, 17);
                });
            });
        }
    }

    function init() {
        const elements = document.querySelectorAll("[data-store-map]");
        if (elements.length === 0) return;

        loadLeaflet()
            .then((L) => elements.forEach((element) => setupMap(L, element)))
            .catch(() => elements.forEach((element) => element.classList.add("map-error")));
    }

    if (document.readyState === "loading") {
        document.addEventListener("DOMContentLoaded", init);
    } else {
        init();
    }

    window.Blazor?.addEventListener?.("enhancedload", init);
})();
