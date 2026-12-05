// ===== Sidebar: Health Tracker pop-out menu (works on every resident page) =====
(function () {
    const toggle = document.getElementById("htMenuToggle");
    const menu = document.getElementById("htSubmenu");
    if (!toggle || !menu) return;

    function closeMenu() {
        menu.setAttribute("hidden", "");
        toggle.setAttribute("aria-expanded", "false");
    }

    toggle.addEventListener("click", function (e) {
        e.stopPropagation();
        if (menu.hasAttribute("hidden")) {
            menu.removeAttribute("hidden");
            toggle.setAttribute("aria-expanded", "true");
        } else {
            closeMenu();
        }
    });

    // click anywhere else closes it
    document.addEventListener("click", function (e) {
        if (!menu.contains(e.target)) closeMenu();
    });

    // Esc key closes it
    document.addEventListener("keydown", function (e) {
        if (e.key === "Escape") closeMenu();
    });
})();