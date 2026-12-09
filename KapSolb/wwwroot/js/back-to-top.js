(function () {
    const backToTop = document.getElementById("backToTop");

    if (!backToTop) return;

    function toggleBackToTop() {
        backToTop.hidden = window.scrollY <= 300;
    }

    window.addEventListener(
        "scroll",
        toggleBackToTop,
        { passive: true }
    );

    backToTop.addEventListener("click", function () {
        const reduceMotion = window.matchMedia(
            "(prefers-reduced-motion: reduce)"
        ).matches;

        window.scrollTo({
            top: 0,
            behavior: reduceMotion ? "instant" : "smooth"
        });
    });

    toggleBackToTop();
})();