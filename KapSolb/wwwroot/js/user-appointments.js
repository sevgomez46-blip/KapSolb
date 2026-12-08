(function () {

    const today = new Date();

    today.setMinutes(
        today.getMinutes() - today.getTimezoneOffset()
    );

    const minDate = today.toISOString().split("T")[0];

    // Normalize equivalent category names.
    function normalizeCategory(category) {

        const value = (category || "")
            .replace(/&amp;/g, "&")
            .replace(/\s+/g, " ")
            .trim()
            .toLowerCase();

        if (value === "immunization & vaccination") {
            return "vaccination & immunization";
        }

        if (value === "disease screening & prevention") {
            return "disease screening";
        }

        return value;
    }

    // 1. Book Appointment modal

    const modalEl = document.getElementById("bookModal");

    if (modalEl) {

        document.body.appendChild(modalEl);

        const modal = new bootstrap.Modal(modalEl);

        const catLabel =
            document.getElementById("bkCategoryLabel");

        const serviceSelect =
            document.getElementById("bkService");

        const dateInput =
            document.getElementById("bkDate");

        if (dateInput instanceof HTMLInputElement) {
            dateInput.min = minDate;
        }

        const allServiceOptions =
            serviceSelect instanceof HTMLSelectElement
                ? Array.from(serviceSelect.options)
                : [];

        document.querySelectorAll(".js-book")
            .forEach(function (btn) {

                if (!(btn instanceof HTMLElement)) {
                    return;
                }

                btn.addEventListener("click", function () {

                    const category = btn.dataset.category || "";

                    if (catLabel instanceof HTMLInputElement) {
                        catLabel.value = category;
                    }

                    if (serviceSelect instanceof HTMLSelectElement) {

                        const matching =
                            allServiceOptions.filter(function (opt) {

                                return opt.value !== "" &&
                                    normalizeCategory(opt.dataset.category) ===
                                    normalizeCategory(category);

                            });

                        serviceSelect.innerHTML = "";
                        serviceSelect.required = true;

                        if (matching.length > 0) {

                            matching.forEach(function (opt) {

                                serviceSelect.appendChild(
                                    opt.cloneNode(true)
                                );

                            });

                            serviceSelect.selectedIndex = 0;

                        } else {

                            const emptyOption = new Option(
                                "No available services for this category",
                                "",
                                true,
                                true
                            );

                            emptyOption.disabled = true;

                            serviceSelect.appendChild(emptyOption);
                        }

                        modalEl
                            .querySelectorAll('button[type="submit"], input[type="submit"]')
                            .forEach(function (submitButton) {

                                if (
                                    submitButton instanceof HTMLButtonElement ||
                                    submitButton instanceof HTMLInputElement
                                ) {
                                    submitButton.disabled =
                                        matching.length === 0;
                                }

                            });

                    }

                    modal.show();

                });

            });

    }

    // 2. Request Assistance modal

    const reqModalEl =
        document.getElementById("requestModal");

    if (reqModalEl) {

        document.body.appendChild(reqModalEl);

        const reqModal =
            new bootstrap.Modal(reqModalEl);

        const reqDateInput =
            document.getElementById("reqClaimDate");

        if (reqDateInput instanceof HTMLInputElement) {
            reqDateInput.min = minDate;
        }

        document.querySelectorAll(".js-request")
            .forEach(function (btn) {

                btn.addEventListener("click", function () {
                    reqModal.show();
                });

            });

    }

    // 3. Directory modal

    const dirModalEl =
        document.getElementById("directoryModal");

    if (dirModalEl) {

        document.body.appendChild(dirModalEl);

        const dirModal =
            new bootstrap.Modal(dirModalEl);

        document.querySelectorAll(".js-directory")
            .forEach(function (btn) {

                btn.addEventListener("click", function () {
                    dirModal.show();
                });

            });

    }

    // 4. View Details modal

    const detailsModalEl =
        document.getElementById("detailsModal");

    if (detailsModalEl) {

        document.body.appendChild(detailsModalEl);

        const detailsModal =
            new bootstrap.Modal(detailsModalEl);

        const detailsBody =
            document.getElementById("detailsModalBody");

        document.querySelectorAll(".js-details")
            .forEach(function (btn) {

                btn.addEventListener("click", async function () {

                    const url = btn.dataset.detailsUrl;

                    detailsBody.innerHTML =
                        '<p class="text-center fw-bold mb-0">Loading details...</p>';

                    detailsModal.show();

                    try {

                        const res = await fetch(url, {
                            headers: {
                                "X-Requested-With": "XMLHttpRequest"
                            }
                        });

                        if (res.ok) {

                            detailsBody.innerHTML = await res.text();

                            return;
                        }

                    } catch (_) {

                        // Fall back to card data attributes below.

                    }

                    detailsBody.innerHTML =
                        '<div class="details-card">' +

                        '<div class="details-top">' +

                        '<span class="mine-code">#' +
                        (btn.dataset.code || "") +
                        '</span>' +

                        '<span class="mine-status mine-status--pending">' +
                        (btn.dataset.status || "") +
                        '</span>' +

                        '</div>' +

                        '<div class="details-grid">' +

                        '<div class="details-row">' +
                        '<span class="details-label">Service</span>' +
                        '<span class="details-value">' +
                        (btn.dataset.title || "") +
                        '</span></div>' +

                        '<div class="details-row">' +
                        '<span class="details-label">Date</span>' +
                        '<span class="details-value">' +
                        (btn.dataset.date || "") +
                        '</span></div>' +

                        '<div class="details-row">' +
                        '<span class="details-label">Time / Pickup</span>' +
                        '<span class="details-value">' +
                        (btn.dataset.time || "") +
                        '</span></div>' +

                        '</div>' +

                        '<div class="details-notes">' +

                        '<span class="details-label">' +
                        'Notes / Request Details' +
                        '</span>' +

                        '<p class="details-notes-box">' +
                        (btn.dataset.summary ||
                            "No additional notes provided.") +
                        '</p>' +

                        '</div>' +

                        '</div>';

                });

            });

    }

    // 5. Cancel Confirmation modal

    const cancelModalEl =
        document.getElementById("cancelModal");

    if (cancelModalEl) {

        document.body.appendChild(cancelModalEl);

        const cancelModal =
            new bootstrap.Modal(cancelModalEl);

        const cancelCodeText =
            document.getElementById("cancelCodeText");

        const cancelForm =
            document.getElementById("cancelForm");

        document.querySelectorAll(".js-cancel")
            .forEach(function (btn) {

                btn.addEventListener("click", function () {

                    if (cancelCodeText) {

                        cancelCodeText.textContent =
                            "#" + (btn.dataset.code || "");

                    }

                    if (cancelForm) {

                        cancelForm.action =
                            btn.dataset.cancelUrl || "";

                    }

                    cancelModal.show();

                });

            });

    }

})();