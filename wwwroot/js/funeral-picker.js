/*
 * Admin location picker for the Add / Edit funeral home form.
 * Click the map to place the marker, drag it to adjust, or type the coordinates.
 */
(function () {
    "use strict";

    var el = document.getElementById("pickerMap");
    var latIn = document.getElementById("Latitude");
    var lngIn = document.getElementById("Longitude");
    var clearBtn = document.getElementById("clearCoords");
    if (!el || !latIn || !lngIn || !window.KabilinMap) return;

    function readInputs() {
        var lat = parseFloat(latIn.value);
        var lng = parseFloat(lngIn.value);
        return KabilinMap.isValidLatLng(lat, lng) ? { lat: lat, lng: lng } : null;
    }

    var start = readInputs();
    var map = KabilinMap.createMap(el, {
        center: start ? [start.lat, start.lng] : KabilinMap.PH_CENTER,
        zoom: start ? 15 : KabilinMap.PH_ZOOM,
        scrollWheelZoom: true
    });
    if (!map) return;

    var marker = null;

    function writeCoordinates(point) {
        // Normalise longitude in case the map was panned across the date line.
        var lng = ((point.lng + 540) % 360) - 180;
        latIn.value = point.lat.toFixed(6);
        lngIn.value = lng.toFixed(6);
        // Let the form validation (if loaded) re-check the fields.
        latIn.dispatchEvent(new Event("input", { bubbles: true }));
        lngIn.dispatchEvent(new Event("input", { bubbles: true }));
    }

    function placeMarker(point) {
        if (!marker) {
            marker = L.marker(point, { draggable: true, title: "Funeral home location" }).addTo(map);
            marker.on("dragend", function () { writeCoordinates(marker.getLatLng()); });
        } else {
            marker.setLatLng(point);
        }
    }

    function removeMarker() {
        if (marker) {
            map.removeLayer(marker);
            marker = null;
        }
    }

    if (start) placeMarker([start.lat, start.lng]);

    map.on("click", function (event) {
        placeMarker(event.latlng);
        writeCoordinates(event.latlng);
    });

    // Typing coordinates moves the marker; emptying both fields removes it.
    function syncFromInputs() {
        var both = readInputs();
        if (both) {
            placeMarker([both.lat, both.lng]);
            map.setView([both.lat, both.lng], Math.max(map.getZoom(), 15));
        } else if (latIn.value.trim() === "" && lngIn.value.trim() === "") {
            removeMarker();
        }
    }
    latIn.addEventListener("change", syncFromInputs);
    lngIn.addEventListener("change", syncFromInputs);

    if (clearBtn) {
        clearBtn.addEventListener("click", function () {
            latIn.value = "";
            lngIn.value = "";
            removeMarker();
            map.setView(KabilinMap.PH_CENTER, KabilinMap.PH_ZOOM);
            latIn.dispatchEvent(new Event("input", { bubbles: true }));
            lngIn.dispatchEvent(new Event("input", { bubbles: true }));
            latIn.focus();
        });
    }
})();
