
(function () {
    "use strict";

    var el = document.getElementById("pickerMap");
    var latIn = document.getElementById("Latitude");
    var lngIn = document.getElementById("Longitude");
    var clearBtn = document.getElementById("clearCoords");

    if (!el || !latIn || !lngIn) return;

    if (typeof L === "undefined") {
        console.error("Leaflet did not load. Check ~/lib/leaflet/leaflet.js");
        el.innerHTML =
            '<p style="padding:20px;color:#6f4e37;">Map library failed to load. Please refresh the page.</p>';
        return;
    }

    var lat = parseFloat(latIn.value);
    var lng = parseFloat(lngIn.value);

    var hasCoordinates =
        Number.isFinite(lat) &&
        Number.isFinite(lng) &&
        Math.abs(lat) <= 90 &&
        Math.abs(lng) <= 180;

    var map = L.map(el).setView(
        hasCoordinates ? [lat, lng] : [12.8797, 121.774],
        hasCoordinates ? 15 : 6
    );

 
    L.tileLayer(
        "https://server.arcgisonline.com/ArcGIS/rest/services/World_Street_Map/MapServer/tile/{z}/{y}/{x}",
        {
            maxZoom: 19,
            attribution: "Tiles &copy; Esri"
        }
    ).addTo(map);


    var marker = null;

    function writeCoordinates(point) {
        latIn.value = point.lat.toFixed(6);
        lngIn.value = point.lng.toFixed(6);
    }

    function placeMarker(point, zoomIn) {
        if (!marker) {
            marker = L.marker(point, { draggable: true }).addTo(map);

            marker.on("dragend", function () {
                writeCoordinates(marker.getLatLng());
            });
        } else {
            marker.setLatLng(point);
        }

        if (zoomIn) {
            map.setView(point, Math.max(map.getZoom(), 15));
        }
    }

    if (hasCoordinates) {
        placeMarker([lat, lng], false);
    }

    map.on("click", function (event) {
        placeMarker(event.latlng, false);
        writeCoordinates(event.latlng);
    });

    function updateFromInputs() {
        var newLat = parseFloat(latIn.value);
        var newLng = parseFloat(lngIn.value);

        if (
            Number.isFinite(newLat) &&
            Number.isFinite(newLng) &&
            Math.abs(newLat) <= 90 &&
            Math.abs(newLng) <= 180
        ) {
            placeMarker([newLat, newLng], true);
        }
    }

    latIn.addEventListener("change", updateFromInputs);
    lngIn.addEventListener("change", updateFromInputs);

    if (clearBtn) {
        clearBtn.addEventListener("click", function () {
            latIn.value = "";
            lngIn.value = "";

            if (marker) {
                map.removeLayer(marker);
                marker = null;
            }
        });
    }

    map.on("tileerror", function (event) {
        console.error("Map tile failed to load:", event.tile.src);
    });

    function refreshMap() {
        map.invalidateSize();
    }

    window.addEventListener("resize", refreshMap);
    window.addEventListener("pageshow", refreshMap);

    setTimeout(refreshMap, 200);
})();
