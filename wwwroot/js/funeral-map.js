(function () {
    "use strict";

    var el = document.getElementById("funeralMap");
    var dataEl = document.getElementById("funeral-data");

    if (!el || !dataEl || typeof L === "undefined") return;

    var homes = [];

    try {
        homes = JSON.parse(dataEl.textContent) || [];
    } catch (e) {
        console.error("Could not read funeral home map data.", e);
    }

    var map = L.map(el, {
        scrollWheelZoom: false,
        minZoom: 2,
        maxZoom: 19
    }).setView([12.8797, 121.774], 6);

    L.tileLayer(
        "https://server.arcgisonline.com/ArcGIS/rest/services/World_Street_Map/MapServer/tile/{z}/{y}/{x}",
        {
            maxZoom: 19,
            attribution: "Tiles &copy; Esri"
        }
    ).addTo(map);

    map.on("focus", function () {
        map.scrollWheelZoom.enable();
    });

    map.on("blur", function () {
        map.scrollWheelZoom.disable();
    });

    function popup(h) {
        var box = document.createElement("div");

        var title = document.createElement("strong");
        title.textContent = h.name || "Funeral home";
        box.appendChild(title);

        var addr = document.createElement("div");
        addr.textContent = h.address || "";
        box.appendChild(addr);

        if (h.contact) {
            var tel = document.createElement("div");
            tel.style.marginTop = "4px";

            var a = document.createElement("a");
            a.href = "tel:" + h.contact;
            a.textContent = h.contact;

            tel.appendChild(a);
            box.appendChild(tel);
        }

        if (h.url) {
            var more = document.createElement("div");
            more.style.marginTop = "6px";

            var link = document.createElement("a");
            link.href = h.url;
            link.textContent = "View details";

            more.appendChild(link);
            box.appendChild(more);
        }

        return box;
    }

    var markers = {};
    var bounds = [];

    homes.forEach(function (h) {
        if (typeof h.lat !== "number" ||
            typeof h.lng !== "number" ||
            !Number.isFinite(h.lat) ||
            !Number.isFinite(h.lng)) {
            return;
        }

        var marker = L.marker([h.lat, h.lng], {
            title: h.name || "Funeral home"
        }).addTo(map);

        marker.bindPopup(popup(h));

        markers[String(h.id)] = marker;
        bounds.push([h.lat, h.lng]);
    });

    if (bounds.length === 1) {
        map.setView(bounds[0], 15);
    } else if (bounds.length > 1) {
        map.fitBounds(bounds, {
            padding: [40, 40],
            maxZoom: 15
        });
    }

    document.querySelectorAll("[data-focus-home]").forEach(function (btn) {
        btn.addEventListener("click", function () {
            var marker = markers[String(btn.getAttribute("data-focus-home"))];

            if (!marker) return;

            map.flyTo(marker.getLatLng(), 16, {
                duration: 0.6
            });

            marker.openPopup();
            el.scrollIntoView({
                behavior: "smooth",
                block: "nearest"
            });
        });
    });

    function refreshMap() {
        map.invalidateSize();
    }

    setTimeout(refreshMap, 200);
    window.addEventListener("pageshow", refreshMap);
    window.addEventListener("resize", refreshMap);
})();
