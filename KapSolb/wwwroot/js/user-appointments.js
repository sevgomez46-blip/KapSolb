// Booking modal: clicking a card fills the category + its services, then opens the modal
(function () {
    const services = {
        CheckUp: {
            label: "Check-Ups & Consultations",
            options: ["General Check-Up", "Prenatal Care", "Senior Citizen Monitoring", "Dental Schedule"]
        },
        MaternalChild: {
            label: "Maternal & Child Health",
            options: ["Prenatal Tracking", "Family Planning Counseling", "Nutrition Program (Operation Timbang)", "Deworming"]
        },
        Vaccination: {
            label: "Vaccination & Immunization",
            options: ["Infant / Child Vaccine", "Booster Shot", "Flu / Pneumonia Shot", "Anti-Rabies (Animal Bite)"]
        },
        DiseaseScreening: {
            label: "Disease Screening & Prevention",
            options: ["BP / Blood Sugar Monitoring", "TB-DOTS Screening", "Dengue / Seasonal Diseases"]
        }
    };

    const modalEl = document.getElementById("bookModal");
    if (!modalEl) return;
    document.body.appendChild(modalEl); // move out of .user-main so the dark overlay stays behind it
    const modal = new bootstrap.Modal(modalEl);

    const catHidden = document.getElementById("bkCategory");
    const catLabel = document.getElementById("bkCategoryLabel");
    const serviceSelect = document.getElementById("bkService");
    const dateInput = document.getElementById("bkDate");

    // No past dates
    const today = new Date();
    today.setMinutes(today.getMinutes() - today.getTimezoneOffset());
    dateInput.min = today.toISOString().split("T")[0];

    document.querySelectorAll(".js-book").forEach(function (btn) {
        btn.addEventListener("click", function () {
            const key = btn.dataset.category;
            const s = services[key];
            if (!s) return;

            catHidden.value = key;
            catLabel.value = s.label;

            serviceSelect.innerHTML = "";
            s.options.forEach(function (o) {
                serviceSelect.add(new Option(o, o));
            });

            modal.show();
        });
    });

    // Request Assistance modal
    const reqModalEl = document.getElementById("requestModal");
    if (reqModalEl) {
        document.body.appendChild(reqModalEl);
        const reqModal = new bootstrap.Modal(reqModalEl);

        const reqDateInput = document.getElementById("reqClaimDate");
        if (reqDateInput) {
            reqDateInput.min = today.toISOString().split("T")[0];
        }

        document.querySelectorAll(".js-request").forEach(function (btn) {
            btn.addEventListener("click", function () {
                reqModal.show();
            });
        });
    }

    // Directory modal
    const dirModalEl = document.getElementById("directoryModal");
    if (dirModalEl) {
        document.body.appendChild(dirModalEl);
        const dirModal = new bootstrap.Modal(dirModalEl);

        document.querySelectorAll(".js-directory").forEach(function (btn) {
            btn.addEventListener("click", function () {
                dirModal.show();
            });
        });
    }
})();

// View Details modal (My Appointments)
const detailsModalEl = document.getElementById("detailsModal");
if (detailsModalEl) {
    document.body.appendChild(detailsModalEl);
    const detailsModal = new bootstrap.Modal(detailsModalEl);
    const detailsBody = document.getElementById("detailsModalBody");

    document.querySelectorAll(".js-details").forEach(btn => {
        btn.addEventListener("click", async () => {
            const url = btn.dataset.detailsUrl;
            detailsBody.innerHTML = `<p class="text-center fw-bold mb-0">Loading details...</p>`;
            detailsModal.show();

            try {
                const res = await fetch(url, { headers: { "X-Requested-With": "XMLHttpRequest" } });
                if (res.ok) {
                    detailsBody.innerHTML = await res.text();
                    return;
                }
            } catch (_) {
                // Fall back to card data attributes below
            }

            detailsBody.innerHTML = `
                <div class="details-card">
                    <div class="details-top">
                        <span class="mine-code">#${btn.dataset.code || ""}</span>
                        <span class="mine-status mine-status--pending">${btn.dataset.status || ""}</span>
                    </div>
                    <div class="details-grid">
                        <div class="details-row">
                            <span class="details-label">Service</span>
                            <span class="details-value">${btn.dataset.title || ""}</span>
                        </div>
                        <div class="details-row">
                            <span class="details-label">Date</span>
                            <span class="details-value">${btn.dataset.date || ""}</span>
                        </div>
                        <div class="details-row">
                            <span class="details-label">Time / Pickup</span>
                            <span class="details-value">${btn.dataset.time || ""}</span>
                        </div>
                    </div>
                    <div class="details-notes">
                        <span class="details-label">Notes / Request Details</span>
                        <p class="details-notes-box">${btn.dataset.summary || "No additional notes provided."}</p>
                    </div>
                </div>`;
        });
    });
}

// Cancel Confirmation modal (My Appointments)
const cancelModalEl = document.getElementById("cancelModal");
if (cancelModalEl) {
    document.body.appendChild(cancelModalEl);
    const cancelModal = new bootstrap.Modal(cancelModalEl);
    const cancelCodeText = document.getElementById("cancelCodeText");
    const cancelForm = document.getElementById("cancelForm");

    document.querySelectorAll(".js-cancel").forEach(btn => {
        btn.addEventListener("click", () => {
            if (cancelCodeText) cancelCodeText.textContent = "#" + (btn.dataset.code || "");
            if (cancelForm) cancelForm.action = btn.dataset.cancelUrl || "";
            cancelModal.show();
        });
    });
}