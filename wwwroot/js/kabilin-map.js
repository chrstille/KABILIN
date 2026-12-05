/*
 * KABILIN shared map setup.
 * One place that defines the mapping provider (Leaflet + Esri World Street Map tiles, no API key),
 * the default Philippines view and the coordinate checks, so the funeral home profile, the admin
 * details page and the admin location picker always behave the same way.
 *
 * Load order on a page:  leaflet.js  ->  kabilin-map.js  ->  the page script.
 */
(function (global) {
    "use strict";

    var PH_CENTER = [12.8797, 121.774];
    var PH_ZOOM = 6;
    var TILE_URL = "https://server.arcgisonline.com/ArcGIS/rest/services/World_Street_Map/MapServer/tile/{z}/{y}/{x}";
    var TILE_ATTRIBUTION = "Tiles &copy; Esri &mdash; Esri, HERE, Garmin, &copy; OpenStreetMap contributors";

    function isValidLatLng(lat, lng) {
        return typeof lat === "number" && typeof lng === "number" &&
            isFinite(lat) && isFinite(lng) &&
            lat >= -90 && lat <= 90 && lng >= -180 && lng <= 180;
    }

    function showFallback(el, message) {
        el.classList.add("map-unavailable");
        el.textContent = "";
        var p = document.createElement("p");
        p.className = "map-message";
        p.textContent = message;
        el.appendChild(p);
    }

    // Leaflet guesses where its marker images live from the stylesheet; point it at the local copy instead.
    function configureIconPath() {
        if (typeof L === "undefined") return;
        var scripts = document.getElementsByTagName("script");
        for (var i = 0; i < scripts.length; i++) {
            var src = scripts[i].getAttribute("src") || "";
            var at = src.indexOf("leaflet/leaflet.js");
            if (at !== -1) {
                L.Icon.Default.imagePath = src.substring(0, at) + "leaflet/images/";
                return;
            }
        }
    }

    /**
     * Creates a Leaflet map inside `el` with the standard tile layer.
     * Returns the map, or null (after showing a message) if Leaflet is not available.
     */
    function createMap(el, options) {
        options = options || {};
        if (!el) return null;

        if (typeof L === "undefined") {
            console.error("KABILIN map: Leaflet did not load. Check that /lib/leaflet/leaflet.js is reachable.");
            showFallback(el, "The map could not be loaded. Please refresh the page.");
            return null;
        }

        configureIconPath();

        var map = L.map(el, {
            scrollWheelZoom: options.scrollWheelZoom !== undefined ? options.scrollWheelZoom : false,
            minZoom: 3,
            maxZoom: 19
        }).setView(options.center || PH_CENTER, options.zoom || PH_ZOOM);

        var tileErrors = 0;
        L.tileLayer(TILE_URL, { maxZoom: 19, attribution: TILE_ATTRIBUTION })
            .on("tileerror", function () {
                tileErrors++;
                if (tileErrors === 1) console.warn("KABILIN map: some map tiles failed to load.");
            })
            .addTo(map);

        // Keep the map correct when its container is laid out late, resized or revealed.
        var refresh = function () { map.invalidateSize(); };
        setTimeout(refresh, 0);
        setTimeout(refresh, 250);
        window.addEventListener("load", refresh);
        window.addEventListener("resize", refresh);
        window.addEventListener("pageshow", refresh);
        if (typeof ResizeObserver !== "undefined") new ResizeObserver(refresh).observe(el);

        return map;
    }

    global.KabilinMap = {
        PH_CENTER: PH_CENTER,
        PH_ZOOM: PH_ZOOM,
        isValidLatLng: isValidLatLng,
        createMap: createMap
    };
})(window);
