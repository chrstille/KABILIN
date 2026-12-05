/*
 * Funeral home gallery lightbox.
 * Buttons with [data-gallery-src] open the picture at its natural proportions in a dialog.
 */
(function () {
    "use strict";

    var buttons = Array.prototype.slice.call(document.querySelectorAll("[data-gallery-src]"));
    if (buttons.length === 0 || typeof HTMLDialogElement === "undefined") return;

    var dialog = document.createElement("dialog");
    dialog.className = "lightbox";
    dialog.setAttribute("aria-label", "Funeral home picture");
    dialog.innerHTML =
        '<div class="lightbox-bar">' +
        '<span class="lightbox-count" aria-live="polite"></span>' +
        '<button type="button" class="btn btn-secondary btn-sm" data-lb="close">Close</button>' +
        '</div>' +
        '<div class="lightbox-stage"><img alt="" /></div>' +
        '<div class="lightbox-nav">' +
        '<button type="button" class="btn btn-secondary btn-sm" data-lb="prev">Previous</button>' +
        '<button type="button" class="btn btn-secondary btn-sm" data-lb="next">Next</button>' +
        '</div>';
    document.body.appendChild(dialog);

    var img = dialog.querySelector("img");
    var count = dialog.querySelector(".lightbox-count");
    var index = 0;

    function show(i) {
        index = (i + buttons.length) % buttons.length;
        var b = buttons[index];
        img.src = b.getAttribute("data-gallery-src");
        img.alt = b.getAttribute("data-gallery-alt") || "Funeral home picture";
        count.textContent = (index + 1) + " of " + buttons.length;
    }

    buttons.forEach(function (b, i) {
        b.addEventListener("click", function () {
            show(i);
            dialog.showModal();
        });
    });

    dialog.addEventListener("click", function (e) {
        var action = e.target.getAttribute && e.target.getAttribute("data-lb");
        if (action === "close" || e.target === dialog) dialog.close();
        else if (action === "prev") show(index - 1);
        else if (action === "next") show(index + 1);
    });

    dialog.addEventListener("keydown", function (e) {
        if (e.key === "ArrowLeft") show(index - 1);
        if (e.key === "ArrowRight") show(index + 1);
    });

    if (buttons.length < 2) dialog.querySelector(".lightbox-nav").hidden = true;
})();
