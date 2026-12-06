(function () {

    const backButton = document.getElementById("legalBack");

    if (!(backButton instanceof HTMLAnchorElement)) {
        return;
    }

    backButton.addEventListener("click", function (event) {

        const params = new URLSearchParams(
            window.location.search
        );

        // Legal page opened in a new tab.
        if (params.get("newTab") === "1") {

            event.preventDefault();

            window.close();

            // Fallback if the browser prevents closing.
            setTimeout(function () {
                window.location.assign(backButton.href);
            }, 200);

            return;
        }

        // Legal page opened in the same tab.
        if (document.referrer && window.history.length > 1) {

            const previousPage = new URL(document.referrer);

            if (previousPage.origin === window.location.origin) {

                event.preventDefault();

                window.history.back();

            }
        }

    });

})();