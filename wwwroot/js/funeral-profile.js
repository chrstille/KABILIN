// Cover photo carousel for the funeral home profile page.
(function () {
    "use strict";

    var root = document.querySelector("[data-carousel]");
    if (!root) return;

    var track = root.querySelector(".fp-slides");
    var slides = root.querySelectorAll(".fp-slide");
    var dots = root.querySelectorAll(".fp-dot");
    var count = slides.length;
    if (!track || count < 2) return;

    var index = 0;

    function show(next) {
        index = (next + count) % count;
        track.style.transform = "translateX(-" + (index * 100) + "%)";
        dots.forEach(function (dot, i) {
            var on = i === index;
            dot.classList.toggle("is-active", on);
            dot.setAttribute("aria-current", on ? "true" : "false");
        });
        slides.forEach(function (slide, i) {
            slide.setAttribute("aria-hidden", i === index ? "false" : "true");
        });
    }

    var prev = root.querySelector("[data-prev]");
    var next = root.querySelector("[data-next]");
    if (prev) prev.addEventListener("click", function () { show(index - 1); });
    if (next) next.addEventListener("click", function () { show(index + 1); });

    dots.forEach(function (dot) {
        dot.addEventListener("click", function () {
            show(parseInt(dot.getAttribute("data-dot"), 10) || 0);
        });
    });

    root.addEventListener("keydown", function (e) {
        if (e.key === "ArrowLeft") { show(index - 1); e.preventDefault(); }
        if (e.key === "ArrowRight") { show(index + 1); e.preventDefault(); }
    });

    // Swipe on touch screens.
    var startX = null;
    root.addEventListener("touchstart", function (e) {
        startX = e.touches.length === 1 ? e.touches[0].clientX : null;
    }, { passive: true });
    root.addEventListener("touchend", function (e) {
        if (startX === null) return;
        var dx = e.changedTouches[0].clientX - startX;
        startX = null;
        if (Math.abs(dx) > 40) show(index + (dx < 0 ? 1 : -1));
    }, { passive: true });

    show(0);
})();
