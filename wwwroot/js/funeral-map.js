/*
 * Read-only funeral home map (user profile page and admin details page).
 * Expects:  <div id="funeralMap">  and  <script type="application/json" id="funeral-data">[...]</script>
 * Each item: { id, name, address, contact, lat, lng, url }
 */
(function () {
    "use strict";

    var el = document.getElementById("funeralMap");
    var dataEl = document.getElementById("funeral-data");
    if (!el || !dataEl || !window.KabilinMap) return;

    var homes = [];
    try {
        homes = JSON.parse(dataEl.textContent) || [];
    } catch (e) {
        console.error("KABILIN map: could not read the funeral home data.", e);
    }

    var located = homes.filter(function (h) { return KabilinMap.isValidLatLng(h.lat, h.lng); });
    if (located.length === 0) {
        el.hidden = true;
        return;
    }

    var map = KabilinMap.createMap(el);
    if (!map) return;

    // Scroll-wheel zoom only once the map has been clicked, so the page can still scroll.
    map.on("focus", function () { map.scrollWheelZoom.enable(); });
    map.on("blur", function () { map.scrollWheelZoom.disable(); });

    function popupContent(h) {
        var box = document.createElement("div");

        var title = document.createElement("strong");
        title.textContent = h.name || "Funeral home";
        box.appendChild(title);

        if (h.address) {
            var addr = document.createElement("div");
            addr.textContent = h.address;
            box.appendChild(addr);
        }
        if (h.contact) {
            var tel = document.createElement("div");
            var a = document.createElement("a");
            a.href = "tel:" + h.contact;
            a.textContent = h.contact;
            tel.appendChild(a);
            box.appendChild(tel);
        }
        if (h.url) {
            var more = document.createElement("div");
            var link = document.createElement("a");
            link.href = h.url;
            link.textContent = "View details";
            more.appendChild(link);
            box.appendChild(more);
        }
        return box;
    }

    var points = [];
    located.forEach(function (h) {
        L.marker([h.lat, h.lng], { title: h.name || "Funeral home" })
            .addTo(map)
            .bindPopup(popupContent(h));
        points.push([h.lat, h.lng]);
    });

    if (points.length === 1) {
        map.setView(points[0], 15);
    } else {
        map.fitBounds(points, { padding: [40, 40], maxZoom: 15 });
    }
})();
