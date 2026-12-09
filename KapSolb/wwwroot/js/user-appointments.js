(function () {

    // Philippine date and time
    function philippineNow() {
        return new Date(Date.now() + 8 * 60 * 60 * 1000);
    }

    function getToday() {
        return philippineNow().toISOString().split("T")[0];
    }

    function getCurrentMinutes() {
        const now = philippineNow();
        return now.getUTCHours() * 60 + now.getUTCMinutes();
    }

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

    // Match backend time slot cutoffs
    function getSlotEndMinutes(value) {

        const text = String(value || "")
            .trim()
            .toLowerCase();

        if (text.startsWith("morning")) {
            return 11 * 60;
        }

        if (text.startsWith("afternoon")) {
            return 16 * 60;
        }

        return null;
    }

    function escapeHtml(value) {

        const div = document.createElement("div");
        div.textContent = String(value ?? "");

        return div.innerHTML;
    }

    // ==========================================
    // 1. BOOK APPOINTMENT MODAL
    // ==========================================

    const modalEl = document.getElementById("bookModal");

    if (modalEl) {

        document.body.appendChild(modalEl);

        const modal = new bootstrap.Modal(modalEl);

        const form = document.getElementById("bkForm");

        const catLabel =
            document.getElementById("bkCategoryLabel");

        const serviceSelect =
            document.getElementById("bkService");

        const dateInput =
            document.getElementById("bkDate");

        const timeSelect =
            document.getElementById("bkTime");

        const patientType =
            document.getElementById("bkPatientType");

        const nameInput =
            document.getElementById("bkName");

        const nameHelp =
            document.getElementById("bkNameHelp");

        const healthIdInput =
            document.getElementById("bkHealthId");

        const relationshipWrap =
            document.getElementById("bkRelationshipWrap");

        const relationshipInput =
            document.getElementById("bkRelationship");

        const notesInput =
            document.getElementById("bkNotes");

        const confirmBtn =
            document.getElementById("bkConfirmBtn");

        const slotMessage =
            document.getElementById("bkSlotMessage");

        const ownerName = form.dataset.ownerName || "";
        const ownerHealthId = form.dataset.ownerHealthId || "";

        const allServiceOptions =
            Array.from(serviceSelect.options)
                .filter(opt => opt.value !== "")
                .map(opt => opt.cloneNode(true));

        const allTimeOptions =
            Array.from(timeSelect.options)
                .filter(opt => opt.value !== "")
                .map(opt => opt.cloneNode(true));

        let currentCategory =
            form.dataset.selectedCategory || "";

        // ==========================================
        // FE-19, FE-20, FE-21: Patient information
        // ==========================================

        function updatePatientFields(clearOther) {

            const isOther = patientType.value === "Other";

            // Health ID always belongs to account owner.
            healthIdInput.value = ownerHealthId;
            healthIdInput.readOnly = true;

            if (isOther) {

                nameInput.readOnly = false;

                if (clearOther) {
                    nameInput.value = "";
                    relationshipInput.value = "";
                }

                nameHelp.textContent =
                    "Enter the full name of the patient.";

                relationshipWrap.hidden = false;
                relationshipInput.disabled = false;
                relationshipInput.required = true;

            } else {

                nameInput.value = ownerName;
                nameInput.readOnly = true;

                nameHelp.textContent =
                    "Your registered account name.";

                relationshipWrap.hidden = true;
                relationshipInput.value = "";
                relationshipInput.disabled = true;
                relationshipInput.required = false;
            }

            updateConfirmButton();
        }

        // ==========================================
        // Validate Confirm button
        // ==========================================

        function updateConfirmButton() {

            const serviceOption =
                serviceSelect.options[
                serviceSelect.selectedIndex
                ];

            const timeOption =
                timeSelect.options[
                timeSelect.selectedIndex
                ];

            const validService =
                serviceOption &&
                serviceOption.value !== "" &&
                !serviceOption.disabled;

            const validTime =
                timeOption &&
                timeOption.value !== "" &&
                !timeOption.disabled;

            const validDate =
                dateInput.value !== "" &&
                dateInput.value >= getToday();

            const validName =
                nameInput.value.trim() !== "";

            const validHealthId =
                ownerHealthId.trim() !== "";

            const validRelationship =
                patientType.value !== "Other" ||
                relationshipInput.value.trim() !== "";

            confirmBtn.disabled =
                !validService ||
                !validTime ||
                !validDate ||
                !validName ||
                !validHealthId ||
                !validRelationship;
        }

        // ==========================================
        // Load services for selected category
        // ==========================================

        function loadServices(category, selectedService) {

            catLabel.value = category;

            const matching =
                allServiceOptions.filter(function (opt) {

                    return normalizeCategory(
                        opt.dataset.category
                    ) === normalizeCategory(category);
                });

            serviceSelect.innerHTML = "";

            if (matching.length > 0) {

                matching.forEach(function (opt) {

                    serviceSelect.appendChild(
                        opt.cloneNode(true)
                    );
                });

                serviceSelect.selectedIndex = 0;

                if (selectedService) {

                    const exists = matching.some(function (opt) {
                        return opt.value === String(selectedService);
                    });

                    if (exists) {
                        serviceSelect.value = String(selectedService);
                    }
                }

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

            updateConfirmButton();
        }

        // ==========================================
        // FE-22: Disable expired time slots
        // ==========================================

        function updateTimeSlots() {

            const today = getToday();

            dateInput.min = today;

            const selectedDate = dateInput.value;
            const previousTime = timeSelect.value;
            const currentMinutes = getCurrentMinutes();

            timeSelect.innerHTML = "";

            let availableCount = 0;

            const placeholder = new Option(
                "Select preferred time",
                "",
                true,
                true
            );

            placeholder.disabled = true;

            timeSelect.appendChild(placeholder);

            allTimeOptions.forEach(function (original) {

                const opt = original.cloneNode(true);

                const endMinutes =
                    getSlotEndMinutes(original.value) ??
                    getSlotEndMinutes(original.textContent);

                const pastDate =
                    !selectedDate || selectedDate < today;

                const expired =
                    selectedDate === today &&
                    endMinutes !== null &&
                    currentMinutes >= endMinutes;

                opt.disabled =
                    original.disabled ||
                    pastDate ||
                    expired;

                if (expired) {

                    opt.textContent =
                        original.textContent.trim() +
                        " (Unavailable)";
                }

                if (!opt.disabled) {
                    availableCount++;
                }

                timeSelect.appendChild(opt);
            });

            const previousOption =
                Array.from(timeSelect.options)
                    .find(function (opt) {

                        return opt.value === previousTime &&
                            opt.value !== "" &&
                            !opt.disabled;
                    });

            timeSelect.value = previousOption
                ? previousTime
                : "";

            if (availableCount === 0) {

                placeholder.textContent =
                    "No available time slots";

                slotMessage.textContent =
                    "No remaining time slots. Please select another date.";

                slotMessage.hidden = false;

            } else {

                slotMessage.textContent = "";
                slotMessage.hidden = true;
            }

            updateConfirmButton();
        }

        // ==========================================
        // Clear validation messages
        // ==========================================

        function clearValidation() {

            // Reset unobtrusive validation when available.
            if (window.jQuery) {

                const validator =
                    window.jQuery(form).data("validator");

                if (validator) {
                    validator.resetForm();
                }
            }

            modalEl
                .querySelectorAll(".input-validation-error")
                .forEach(function (el) {

                    el.classList.remove(
                        "input-validation-error"
                    );
                });

            modalEl
                .querySelectorAll(".field-validation-error")
                .forEach(function (el) {

                    el.textContent = "";

                    el.classList.remove(
                        "field-validation-error"
                    );

                    el.classList.add(
                        "field-validation-valid"
                    );
                });

            modalEl
                .querySelectorAll(".validation-summary-errors")
                .forEach(function (el) {

                    const list = el.querySelector("ul");

                    if (list) {
                        list.innerHTML = "";
                    }

                    el.classList.remove(
                        "validation-summary-errors"
                    );

                    el.classList.add(
                        "validation-summary-valid"
                    );
                });
        }

        // ==========================================
        // FE-23: Cancel resets booking form
        // ==========================================

        function resetBookingForm() {

            form.reset();

            patientType.value = "Self";

            nameInput.value = ownerName;

            healthIdInput.value = ownerHealthId;

            relationshipInput.value = "";

            notesInput.value = "";

            dateInput.min = getToday();

            dateInput.value = getToday();

            loadServices(currentCategory);

            timeSelect.value = "";

            updatePatientFields(false);

            updateTimeSlots();

            clearValidation();
        }

        // ==========================================
        // Open booking modal
        // ==========================================

        document.querySelectorAll(".js-book")
            .forEach(function (btn) {

                btn.addEventListener("click", function () {

                    currentCategory =
                        btn.dataset.category || "";

                    resetBookingForm();

                    modal.show();
                });
            });

        patientType.addEventListener(
            "change",
            function () {

                updatePatientFields(true);

                if (patientType.value === "Other") {
                    nameInput.focus();
                }
            }
        );

        dateInput.addEventListener(
            "change",
            updateTimeSlots
        );

        serviceSelect.addEventListener(
            "change",
            updateConfirmButton
        );

        timeSelect.addEventListener(
            "change",
            updateConfirmButton
        );

        nameInput.addEventListener(
            "input",
            updateConfirmButton
        );

        relationshipInput.addEventListener(
            "input",
            updateConfirmButton
        );

        // Refresh availability every 30 seconds.

        let slotTimer = null;

        modalEl.addEventListener(
            "shown.bs.modal",
            function () {

                updateTimeSlots();

                clearInterval(slotTimer);

                slotTimer = setInterval(
                    updateTimeSlots,
                    30000
                );
            }
        );

        modalEl.addEventListener(
            "hidden.bs.modal",
            function () {

                clearInterval(slotTimer);

                slotTimer = null;

                resetBookingForm();
            }
        );

        // Validate immediately before submission.

        form.addEventListener("submit", function (e) {

            updateTimeSlots();

            updatePatientFields(false);

            if (confirmBtn.disabled ||
                !form.checkValidity()) {

                e.preventDefault();

                form.reportValidity();

                alert(
                    "Please complete the required fields " +
                    "and select an available time slot."
                );
            }
        });

        // Restore submitted information when server
        // validation returns an error.

        if (form.dataset.reopen === "true") {

            loadServices(
                currentCategory,
                form.dataset.selectedService
            );

            updatePatientFields(false);

            updateTimeSlots();

            modal.show();

        } else {

            resetBookingForm();
        }
    }

    // ==========================================
    // 2. REQUEST ASSISTANCE MODAL
    // ==========================================

    const reqModalEl =
        document.getElementById("requestModal");

    if (reqModalEl) {

        document.body.appendChild(reqModalEl);

        const reqModal =
            new bootstrap.Modal(reqModalEl);

        const reqDateInput =
            document.getElementById("reqClaimDate");

        if (reqDateInput instanceof HTMLInputElement) {
            reqDateInput.min = getToday();
        }

        document.querySelectorAll(".js-request")
            .forEach(function (btn) {

                btn.addEventListener("click", function () {

                    if (reqDateInput instanceof HTMLInputElement) {

                        reqDateInput.min = getToday();

                        if (!reqDateInput.value ||
                            reqDateInput.value < getToday()) {

                            reqDateInput.value = getToday();
                        }
                    }

                    reqModal.show();
                });
            });
    }

    // ==========================================
    // 3. DIRECTORY MODAL
    // ==========================================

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

    // ==========================================
    // 4. VIEW DETAILS MODAL
    // ==========================================

    const detailsModalEl =
        document.getElementById("detailsModal");

    if (detailsModalEl) {

        document.body.appendChild(detailsModalEl);

        const detailsModal =
            new bootstrap.Modal(detailsModalEl);

        const detailsBody =
            document.getElementById("detailsModalBody");

        let detailsRequest = 0;

        document.querySelectorAll(".js-details")
            .forEach(function (btn) {

                btn.addEventListener("click", async function () {

                    const requestId = ++detailsRequest;

                    const url = btn.dataset.detailsUrl;

                    detailsBody.innerHTML =
                        '<p class="text-center fw-bold mb-0">' +
                        'Loading details...</p>';

                    detailsModal.show();

                    try {

                        if (url) {

                            const res = await fetch(url, {

                                headers: {
                                    "X-Requested-With":
                                        "XMLHttpRequest"
                                }
                            });

                            if (res.ok) {

                                const html = await res.text();

                                if (requestId === detailsRequest) {
                                    detailsBody.innerHTML = html;
                                }

                                return;
                            }
                        }

                    } catch (_) {

                        // Fall back to card information.
                    }

                    if (requestId !== detailsRequest) return;

                    detailsBody.innerHTML =

                        '<div class="details-card">' +

                        '<div class="details-top">' +

                        '<span class="mine-code">#' +
                        escapeHtml(btn.dataset.code) +
                        '</span>' +

                        '<span class="mine-status mine-status--pending">' +
                        escapeHtml(btn.dataset.status) +
                        '</span>' +

                        '</div>' +

                        '<div class="details-grid">' +

                        '<div class="details-row">' +
                        '<span class="details-label">Service</span>' +
                        '<span class="details-value">' +
                        escapeHtml(btn.dataset.title) +
                        '</span></div>' +

                        '<div class="details-row">' +
                        '<span class="details-label">Date</span>' +
                        '<span class="details-value">' +
                        escapeHtml(btn.dataset.date) +
                        '</span></div>' +

                        '<div class="details-row">' +
                        '<span class="details-label">Time / Pickup</span>' +
                        '<span class="details-value">' +
                        escapeHtml(btn.dataset.time) +
                        '</span></div>' +

                        '</div>' +

                        '<div class="details-notes">' +

                        '<span class="details-label">' +
                        'Notes / Request Details' +
                        '</span>' +

                        '<p class="details-notes-box">' +
                        escapeHtml(
                            btn.dataset.summary ||
                            "No additional notes provided."
                        ) +
                        '</p>' +

                        '</div>' +

                        '</div>';
                });
            });
    }

    // ==========================================
    // 5. CANCEL CONFIRMATION MODAL
    // ==========================================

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