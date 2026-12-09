
(function () {

    // =========================================================
    // SHARED HELPERS
    // =========================================================

    function parseHeightToCm(raw, unitSystem) {
        const val = String(raw || "").trim();

        if (!val) return NaN;

        if (unitSystem === "imperial") {

            const ftInMatch = val.match(
                /^(\d+(?:\.\d+)?)(?:\s*(?:['′]|ft)\s*|\s+)(\d+(?:\.\d+)?)?\s*(?:["″]|in)?$/i
            );

            if (ftInMatch) {
                const feet = parseFloat(ftInMatch[1]) || 0;
                const inches = parseFloat(ftInMatch[2]) || 0;

                const totalInches = feet * 12 + inches;

                return totalInches > 0
                    ? totalInches * 2.54
                    : NaN;
            }

            const num = Number(val);

            if (!Number.isFinite(num) || num <= 0) {
                return NaN;
            }

            const totalInches = num <= 8
                ? num * 12
                : num;

            return totalInches * 2.54;
        }

        const cm = Number(val);

        return Number.isFinite(cm) && cm > 0
            ? cm
            : NaN;
    }

    // Convert height between Metric and Imperial
    function convertHeightInput(input, fromUnit, toUnit) {

        if (!fromUnit ||
            fromUnit === toUnit ||
            !input.value.trim()) {
            return;
        }

        const cm = parseHeightToCm(input.value, fromUnit);

        if (!Number.isFinite(cm) || cm <= 0) {
            input.value = "";
            return;
        }

        if (toUnit === "imperial") {

            const totalInches = Math.round(cm / 2.54);
            const feet = Math.floor(totalInches / 12);
            const inches = totalInches % 12;

            input.value = feet + "'" + inches;

        } else {

            input.value = String(Math.round(cm));

        }
    }

    // Convert weight between kilograms and pounds
    function convertWeightInput(input, fromUnit, toUnit) {

        if (!fromUnit ||
            fromUnit === toUnit ||
            !input.value.trim()) {
            return;
        }

        const weight = Number(input.value);

        if (!Number.isFinite(weight) || weight <= 0) {
            input.value = "";
            return;
        }

        const converted = toUnit === "imperial"
            ? weight / 0.45359237
            : weight * 0.45359237;

        input.value = String(Math.round(converted));
    }

    const tokenInput = document.querySelector(
        'input[name="__RequestVerificationToken"]'
    );


    // =========================================================
    // 1. BMI CALCULATOR
    // =========================================================

    const bmiCalcBtn = document.getElementById("bmiCalcBtn");

    if (bmiCalcBtn) {

        let bmiUnit = null;

        const unitBtn = document.getElementById("bmiUnitBtn");
        const unitMenu = document.getElementById("bmiUnitMenu");
        const unitLabel = document.getElementById("bmiUnitLabel");

        const heightUnitTag =
            document.getElementById("bmiHeightUnit");

        const weightUnitTag =
            document.getElementById("bmiWeightUnit");

        const ageInput = document.getElementById("bmiAge");
        const heightInput = document.getElementById("bmiHeight");
        const weightInput = document.getElementById("bmiWeight");

        const resultEl = document.getElementById("bmiResultVal");
        const statusEl = document.getElementById("bmiStatusVal");
        const dateEl = document.getElementById("bmiDateVal");

        const refItems =
            document.querySelectorAll(".ht-ref-item");

        const sumLatest =
            document.getElementById("summaryLatestBmi");

        const sumAvg =
            document.getElementById("summaryAvgBmi");

        const sumChange =
            document.getElementById("summaryChangeBmi");


        // BMI reference categories
        function getBmiCategory(bmi) {

            if (bmi < 18.5)
                return {
                    label: "Underweight",
                    color: "#4FA3D1"
                };

            if (bmi < 25)
                return {
                    label: "Normal",
                    color: "#8BC34A"
                };

            if (bmi < 30)
                return {
                    label: "Pre-obesity",
                    color: "#FF9800"
                };

            if (bmi < 35)
                return {
                    label: "Obesity",
                    color: "#E53935"
                };

            return {
                label: "Severe Obesity",
                color: "#9C27B0"
            };
        }


        // Display BMI result
        function showResult(r) {

            resultEl.textContent =
                Number(r.bmi).toFixed(1);

            statusEl.textContent = r.status;
            dateEl.textContent = r.date;

            refItems.forEach(function (card) {

                card.classList.toggle(
                    "is-active",
                    card.dataset.category === r.status
                );

            });
        }


        // Display monthly BMI statistics
        function renderMonthlyBars(months) {

            const barsContainer =
                document.getElementById("bmiMonthlyBars");

            if (!barsContainer) return;

            barsContainer.innerHTML = "";

            months.forEach(function (entry) {

                const col = document.createElement("div");
                col.className = "ht-bar-col";

                const fill = document.createElement("div");
                fill.className = "ht-bar-fill";

                if (entry.value != null) {

                    const v = Number(entry.value);
                    const cat = getBmiCategory(v);

                    fill.style.height =
                        Math.max(
                            8,
                            Math.min(100, ((v - 14) / 22) * 100)
                        ) + "%";

                    fill.style.backgroundColor = cat.color;

                    col.title =
                        entry.label + ": " +
                        v.toFixed(1) +
                        " (" + cat.label + ")";

                } else {

                    fill.style.height = "0";
                    col.title = entry.label + ": no record";

                }

                const lbl = document.createElement("span");

                lbl.className = "ht-bar-month";
                lbl.textContent = entry.label;

                col.appendChild(fill);
                col.appendChild(lbl);

                barsContainer.appendChild(col);

            });
        }


        function formatChange(n) {

            if (n == null) return "";

            return (n >= 0 ? "+ " : "- ") +
                Math.abs(n).toFixed(1);
        }


        // Load saved BMI statistics
        async function loadStats() {

            try {

                const res = await fetch(
                    "/HealthTracker/BmiStats",
                    {
                        headers: {
                            "Accept": "application/json"
                        }
                    }
                );

                if (!res.ok) return;

                const s = await res.json();

                renderMonthlyBars(s.months || []);

                sumLatest.textContent = s.latest
                    ? Number(s.latest.bmi).toFixed(1)
                    : "";

                sumAvg.textContent =
                    s.monthlyAverage != null
                        ? Number(s.monthlyAverage).toFixed(1)
                        : "";

                sumChange.textContent =
                    formatChange(s.change30Day);

                if (s.latest) {
                    showResult(s.latest);
                }

            } catch (err) {

                console.error(
                    "Could not load BMI statistics.",
                    err
                );

            }
        }

        loadStats();


        // ---------------------------------------------------------
        // BMI UNITS DROPDOWN
        // ---------------------------------------------------------

        unitBtn.addEventListener("click", function (e) {

            e.stopPropagation();

            unitMenu.hidden = !unitMenu.hidden;

            unitBtn.setAttribute(
                "aria-expanded",
                String(!unitMenu.hidden)
            );

        });

        document.querySelectorAll("#bmiUnitMenu .ht-unit-opt")
            .forEach(function (opt) {

                opt.addEventListener("click", function () {

                    const newUnit = opt.dataset.unit;

                    convertHeightInput(
                        heightInput,
                        bmiUnit,
                        newUnit
                    );

                    convertWeightInput(
                        weightInput,
                        bmiUnit,
                        newUnit
                    );

                    bmiUnit = newUnit;

                    if (bmiUnit === "imperial") {

                        unitLabel.textContent = "Imperial";
                        heightUnitTag.textContent = "ft/in";
                        weightUnitTag.textContent = "lbs";

                    } else {

                        unitLabel.textContent = "Metric";
                        heightUnitTag.textContent = "cm";
                        weightUnitTag.textContent = "kg";

                    }

                    heightInput.placeholder = "";

                    unitMenu.hidden = true;

                    unitBtn.setAttribute(
                        "aria-expanded",
                        "false"
                    );

                });

            });


        document.addEventListener("click", function () {

            unitMenu.hidden = true;

            unitBtn.setAttribute(
                "aria-expanded",
                "false"
            );

        });


        // ---------------------------------------------------------
        // BMI CALCULATE BUTTON
        // ---------------------------------------------------------

        bmiCalcBtn.addEventListener("click", async function () {

            const age = Number(ageInput.value);

            if (!Number.isInteger(age) ||
                age < 2 ||
                age > 120) {

                alert(
                    "Please enter a valid Age between 2 and 120."
                );

                ageInput.focus();
                return;
            }

            const genderInput = document.querySelector(
                'input[name="bmiGender"]:checked'
            );

            if (!genderInput) {

                alert("Please select your Gender.");
                return;

            }

            if (!bmiUnit) {

                alert(
                    "Please choose Units first (Metric or Imperial)."
                );

                return;
            }

            const cm = parseHeightToCm(
                heightInput.value,
                bmiUnit
            );

            const weight = Number(weightInput.value);

            if (!Number.isFinite(cm) ||
                cm <= 0 ||
                !Number.isFinite(weight) ||
                weight <= 0) {

                alert("Please enter a valid Height and Weight.");
                return;

            }

            const height = bmiUnit === "imperial"
                ? Math.round((cm / 2.54) * 10) / 10
                : cm;

            bmiCalcBtn.disabled = true;

            try {

                const res = await fetch(
                    "/HealthTracker/Bmi",
                    {
                        method: "POST",

                        headers: {
                            "Content-Type": "application/json",

                            "RequestVerificationToken": tokenInput
                                ? tokenInput.value
                                : ""
                        },

                        body: JSON.stringify({
                            age: age,
                            sex: genderInput.value,
                            height: height,
                            weight: weight,

                            unit: bmiUnit === "imperial"
                                ? "Imperial"
                                : "Metric"
                        })
                    }
                );

                const data = await res.json()
                    .catch(function () {
                        return null;
                    });

                if (!res.ok ||
                    !data ||
                    data.bmi == null) {

                    alert(
                        (data && data.error) ||
                        "Something went wrong. Please try again."
                    );

                    return;
                }

                showResult(data);

                await loadStats();

            } catch (err) {

                alert(
                    "Could not reach the server. Please try again."
                );

            } finally {

                bmiCalcBtn.disabled = false;

            }
        });


        // ---------------------------------------------------------
        // BMI CLEAR BUTTON
        // ---------------------------------------------------------

        document.getElementById("bmiClearBtn")
            .addEventListener("click", function () {

                ageInput.value = "";
                heightInput.value = "";
                weightInput.value = "";

                document.querySelectorAll(
                    'input[name="bmiGender"]'
                )
                    .forEach(function (radio) {
                        radio.checked = false;
                    });

                bmiUnit = null;

                unitLabel.textContent = "Units";
                heightUnitTag.textContent = "units";
                weightUnitTag.textContent = "units";

                heightInput.placeholder = "";

                unitMenu.hidden = true;

                unitBtn.setAttribute(
                    "aria-expanded",
                    "false"
                );

                // Preserve saved BMI results.

            });
    }


    // =========================================================
    // 2. CALORIES INTAKE GOAL CALCULATOR
    // =========================================================

    const calCalcBtn =
        document.getElementById("calCalcBtn");

    if (calCalcBtn) {

        let calUnit = null;

        // Prevent old requests from overwriting new results
        let requestVersion = 0;

        const speeds = {
            metric: [0.25, 0.5, 0.75, 1],
            imperial: [0.5, 1, 1.5, 2]
        };

        const unitBtn =
            document.getElementById("calUnitBtn");

        const unitMenu =
            document.getElementById("calUnitMenu");

        const unitLabel =
            document.getElementById("calUnitLabel");

        const heightUnitTag =
            document.getElementById("calHeightUnit");

        const weightUnitTag =
            document.getElementById("calWeightUnit");

        const goalUnitTag =
            document.getElementById("calGoalUnit");

        const changeUnitTag =
            document.getElementById("calChangeUnit");

        const ageInput =
            document.getElementById("calAge");

        const heightInput =
            document.getElementById("calHeight");

        const currentWeightInput =
            document.getElementById("calCurrentWeight");

        const goalWeightInput =
            document.getElementById("calGoalWeight");

        const activitySelect =
            document.getElementById("calActivity");

        const freqSelect =
            document.getElementById("calFrequency");

        const clearBtn =
            document.getElementById("calClearBtn");

        const originalFrequencyLabels = Array.from(
            freqSelect.options,
            function (option) {
                return option.text;
            }
        );


        // ---------------------------------------------------------
        // CALORIE RESULT ELEMENTS
        // ---------------------------------------------------------

        const bigTargetEl =
            document.getElementById("calBigTarget");

        const dailyBurnEl =
            document.getElementById("calDailyBurn");

        const energyIntakeEl =
            document.getElementById("calEnergyIntake");

        const foodGoalEl =
            document.getElementById("calFoodGoal");

        const weeklyChangeEl =
            document.getElementById("calWeeklyChange");

        const weeksEl =
            document.getElementById("calWeeksToGoal");

        const captionEl =
            document.getElementById("calCaption");

        const defaultCaption =
            captionEl.textContent.trim();


        // ---------------------------------------------------------
        // FE-12: BMI ASSESSMENT ELEMENTS
        // ---------------------------------------------------------

        const assessmentEl =
            document.getElementById("calAssessment");

        const currentBmiEl =
            document.getElementById("calCurrentBmi");

        const currentBmiWeightEl =
            document.getElementById("calCurrentBmiWeight");

        const currentBmiStatusEl =
            document.getElementById("calCurrentBmiStatus");

        const targetBmiEl =
            document.getElementById("calTargetBmi");

        const targetBmiWeightEl =
            document.getElementById("calTargetBmiWeight");

        const targetBmiStatusEl =
            document.getElementById("calTargetBmiStatus");

        const warningEl =
            document.getElementById("calWarning");

        const warningTitleEl =
            document.getElementById("calWarningTitle");

        const warningMessageEl =
            document.getElementById("calWarningMessage");

        const planGridEl =
            document.getElementById("calPlanGrid");

        const planUnavailableEl =
            document.getElementById("calPlanUnavailable");

        const resultSourceEl =
            document.getElementById("calResultSource");


        // =========================================================
        // MAINTAIN WEIGHT
        // =========================================================

        function isMaintainingWeight() {

            const current = Number(currentWeightInput.value);
            const target = Number(goalWeightInput.value);

            return Number.isFinite(current) &&
                Number.isFinite(target) &&
                current > 0 &&
                target > 0 &&
                Math.abs(current - target) < 0.1 - 0.000000001;
        }


        function updateFrequencyState() {

            const maintaining = isMaintainingWeight();

            if (maintaining) {

                freqSelect.value = "";

                freqSelect.disabled = true;

                freqSelect.options[0].text =
                    "Not applicable - Maintain weight";

                freqSelect.style.opacity = "0.65";

                freqSelect.style.cursor = "not-allowed";

            } else {

                freqSelect.disabled = false;

                freqSelect.options[0].text =
                    originalFrequencyLabels[0];

                freqSelect.style.opacity = "";

                freqSelect.style.cursor = "";

            }
        }


        currentWeightInput.addEventListener(
            "input",
            updateFrequencyState
        );

        goalWeightInput.addEventListener(
            "input",
            updateFrequencyState
        );

        updateFrequencyState();


        function updateFrequencyLabels() {

            const list = calUnit === "imperial"
                ? speeds.imperial
                : speeds.metric;

            const opts = freqSelect.options;

            for (let i = 1; i < opts.length; i++) {

                const v = list[i - 1];

                const unit = calUnit === "imperial"
                    ? (v === 1 ? "lb" : "lbs")
                    : "kg";

                opts[i].text = v + " " + unit + " a week";

            }
        }


        // =========================================================
        // FE-12: BMI CATEGORY COLORS
        // =========================================================

        function applyBmiStatus(element, status) {

            const classes = [
                "ht-bmi-normal",
                "ht-bmi-underweight",
                "ht-bmi-preobesity",
                "ht-bmi-obesity",
                "ht-bmi-severe"
            ];

            element.classList.remove(...classes);

            element.textContent = status || "—";

            const normalized = String(status || "")
                .trim()
                .toLowerCase();

            switch (normalized) {

                case "normal":
                    element.classList.add("ht-bmi-normal");
                    break;

                case "underweight":
                    element.classList.add("ht-bmi-underweight");
                    break;

                case "pre-obesity":
                    element.classList.add("ht-bmi-preobesity");
                    break;

                case "obesity":
                    element.classList.add("ht-bmi-obesity");
                    break;

                case "severe obesity":
                    element.classList.add("ht-bmi-severe");
                    break;
            }
        }


        function hasNumber(value) {

            return typeof value === "number" &&
                Number.isFinite(value);
        }


        function formatNumber(value) {

            return hasNumber(value)
                ? value.toLocaleString()
                : "—";
        }


        // =========================================================
        // FE-12: DISPLAY CURRENT AND TARGET BMI
        // =========================================================

        function showBmiAssessment(r) {

            const hasBmi =
                hasNumber(r.currentBmi) &&
                hasNumber(r.targetBmi);

            if (!hasBmi) {

                assessmentEl.hidden = true;

                currentBmiEl.textContent = "—";
                targetBmiEl.textContent = "—";

                currentBmiWeightEl.textContent = "—";
                targetBmiWeightEl.textContent = "—";

                applyBmiStatus(currentBmiStatusEl, null);
                applyBmiStatus(targetBmiStatusEl, null);

                return;
            }

            const weightUnit = r.weightUnit || "kg";

            currentBmiEl.textContent =
                r.currentBmi.toFixed(1);

            targetBmiEl.textContent =
                r.targetBmi.toFixed(1);

            currentBmiWeightEl.textContent =
                formatNumber(r.currentWeight) +
                " " + weightUnit;

            targetBmiWeightEl.textContent =
                formatNumber(r.targetWeight) +
                " " + weightUnit;

            applyBmiStatus(
                currentBmiStatusEl,
                r.currentBmiStatus
            );

            applyBmiStatus(
                targetBmiStatusEl,
                r.targetBmiStatus
            );

            assessmentEl.hidden = false;
        }


        // =========================================================
        // FE-12: HEALTH WARNING
        // =========================================================

        function showHealthWarning(message, title) {

            warningTitleEl.textContent =
                title || "Health Warning";

            warningMessageEl.textContent =
                message || "";

            warningEl.hidden =
                !String(message || "").trim();
        }


        function hideHealthWarning() {

            warningEl.hidden = true;

            warningTitleEl.textContent = "Health Warning";

            warningMessageEl.textContent = "";
        }


        // =========================================================
        // FE-12: CLEAR OLD CALORIE VALUES
        // =========================================================

        function clearCalorieValues() {

            bigTargetEl.textContent = "";
            dailyBurnEl.textContent = "";
            energyIntakeEl.textContent = "";
            foodGoalEl.textContent = "";
            weeklyChangeEl.textContent = "";
            weeksEl.textContent = "";

            changeUnitTag.textContent = "units a week";

            captionEl.textContent = defaultCaption;

            captionEl.hidden = false;
        }


        function resetAssessmentDisplay() {

            clearCalorieValues();

            showBmiAssessment({});

            hideHealthWarning();

            planGridEl.hidden = true;

            planUnavailableEl.hidden = true;

            resultSourceEl.hidden = true;

            resultSourceEl.textContent = "";
        }


        // =========================================================
        // FE-12: HANDLE BACKEND ASSESSMENT
        // =========================================================

        function showCalorieResult(r, fromSavedRecord) {

            if (!r) return;

            // Display current and target BMI even when
            // the backend has blocked the calorie plan.
            showBmiAssessment(r);

            clearCalorieValues();

            hideHealthWarning();

            resultSourceEl.hidden = false;

            if (fromSavedRecord) {

                resultSourceEl.textContent =
                    "Last saved assessment" +
                    (r.date ? " — " + r.date : "");

            } else if (r.planAllowed === false) {

                resultSourceEl.textContent =
                    "Current assessment — not saved";

            } else {

                resultSourceEl.textContent =
                    "Latest calculation" +
                    (r.date ? " — " + r.date : "");

            }


            // -----------------------------------------------------
            // BLOCK UNSUITABLE CALORIE PLAN
            // -----------------------------------------------------

            if (r.planAllowed === false) {

                planGridEl.hidden = true;

                planUnavailableEl.hidden = false;

                showHealthWarning(
                    r.note ||
                    r.error ||
                    "Please consult your barangay health center " +
                    "for an appropriate weight and calorie goal.",
                    "Health Warning"
                );

                return;
            }


            // Never interpret missing calorie values as zero.
            const validResult =
                r.planAllowed === true &&
                hasNumber(r.dailyFoodGoal) &&
                r.dailyFoodGoal > 0 &&
                hasNumber(r.dailyBurn) &&
                hasNumber(r.bmr) &&
                hasNumber(r.changePerWeek) &&
                hasNumber(r.weeksToGoal);

            if (!validResult) {

                showCalculationError(
                    "The server returned an incomplete assessment. " +
                    "Please try again."
                );

                return;
            }


            // -----------------------------------------------------
            // DISPLAY ALLOWED CALORIE PLAN
            // -----------------------------------------------------

            planUnavailableEl.hidden = true;

            planGridEl.hidden = false;

            bigTargetEl.textContent =
                formatNumber(r.dailyFoodGoal);

            dailyBurnEl.textContent =
                formatNumber(r.dailyBurn);

            energyIntakeEl.textContent =
                formatNumber(r.bmr);

            foodGoalEl.textContent =
                formatNumber(r.dailyFoodGoal);

            weeklyChangeEl.textContent =
                r.goal === "Maintain"
                    ? "0"
                    : formatNumber(r.changePerWeek);

            changeUnitTag.textContent =
                (r.changeUnit || "kg") + " a week";

            weeksEl.textContent =
                formatNumber(r.weeksToGoal);

            captionEl.textContent = defaultCaption;


            // Display non-blocking BMI advisories.
            if (r.note) {

                showHealthWarning(
                    r.note,
                    "Health Advisory"
                );

            }
        }


        // Display server or connection errors without
        // leaving the previous calorie recommendation visible.
        function showCalculationError(message) {

            resetAssessmentDisplay();

            showHealthWarning(
                message,
                "Calculation Unavailable"
            );
        }


        // =========================================================
        // LOAD LAST SAVED ASSESSMENT
        // =========================================================

        async function loadLatest() {

            const version = ++requestVersion;

            try {

                const res = await fetch(
                    "/HealthTracker/CaloriesLatest",
                    {
                        headers: {
                            "Accept": "application/json"
                        }
                    }
                );

                const data = await res.json()
                    .catch(function () {
                        return null;
                    });

                if (version !== requestVersion) {
                    return;
                }

                // A previously saved result can now be
                // blocked by the updated backend safeguards.
                if (res.status === 422 &&
                    data &&
                    data.planAllowed === false) {

                    showCalorieResult(data, true);
                    return;
                }

                if (!res.ok) {

                    showCalculationError(
                        (data && data.error) ||
                        "Could not load your saved assessment."
                    );

                    return;
                }

                if (data) {

                    showCalorieResult(data, true);

                }

            } catch (err) {

                if (version !== requestVersion) {
                    return;
                }

                console.error(
                    "Could not load saved calorie assessment.",
                    err
                );

                showCalculationError(
                    "Could not load your saved assessment. " +
                    "Please try again."
                );
            }
        }

        loadLatest();


        // =========================================================
        // CALORIES UNITS DROPDOWN
        // =========================================================

        unitBtn.addEventListener("click", function (e) {

            e.stopPropagation();

            unitMenu.hidden = !unitMenu.hidden;

            unitBtn.setAttribute(
                "aria-expanded",
                String(!unitMenu.hidden)
            );

        });


        document.querySelectorAll("#calUnitMenu .ht-unit-opt")
            .forEach(function (opt) {

                opt.addEventListener("click", function () {

                    const newUnit = opt.dataset.unit;

                    convertHeightInput(
                        heightInput,
                        calUnit,
                        newUnit
                    );

                    convertWeightInput(
                        currentWeightInput,
                        calUnit,
                        newUnit
                    );

                    convertWeightInput(
                        goalWeightInput,
                        calUnit,
                        newUnit
                    );

                    calUnit = newUnit;

                    if (calUnit === "imperial") {

                        unitLabel.textContent = "Imperial";

                        heightUnitTag.textContent = "ft/in";

                        weightUnitTag.textContent = "lbs";

                        goalUnitTag.textContent = "lbs";

                    } else {

                        unitLabel.textContent = "Metric";

                        heightUnitTag.textContent = "cm";

                        weightUnitTag.textContent = "kg";

                        goalUnitTag.textContent = "kg";

                    }

                    heightInput.placeholder = "";

                    updateFrequencyLabels();

                    updateFrequencyState();

                    unitMenu.hidden = true;

                    unitBtn.setAttribute(
                        "aria-expanded",
                        "false"
                    );

                });

            });


        document.addEventListener("click", function () {

            unitMenu.hidden = true;

            unitBtn.setAttribute(
                "aria-expanded",
                "false"
            );

        });


        // =========================================================
        // CALORIES CALCULATE BUTTON
        // =========================================================

        calCalcBtn.addEventListener("click", async function () {

            const age = Number(ageInput.value);

            if (!Number.isInteger(age) ||
                age < 15 ||
                age > 100) {

                alert(
                    "Please enter a valid Age between 15 and 100."
                );

                ageInput.focus();

                return;
            }


            const genderInput = document.querySelector(
                'input[name="calGender"]:checked'
            );

            if (!genderInput) {

                alert("Please select your Gender.");

                return;
            }


            if (!calUnit) {

                alert(
                    "Please choose Units first (Metric or Imperial)."
                );

                return;
            }


            const cm = parseHeightToCm(
                heightInput.value,
                calUnit
            );

            const weight =
                Number(currentWeightInput.value);

            const targetWeight =
                Number(goalWeightInput.value);

            const activityLevel = activitySelect.value;

            const speedIndex = Number(freqSelect.value);

            const maintaining = isMaintainingWeight();


            // Validate height
            if (!Number.isFinite(cm) || cm <= 0) {

                alert("Please enter a valid Height.");

                heightInput.focus();

                return;
            }


            // Validate current weight
            if (!Number.isFinite(weight) || weight <= 0) {

                alert("Please enter a valid Current Weight.");

                currentWeightInput.focus();

                return;
            }


            // Validate target weight
            if (!Number.isFinite(targetWeight) ||
                targetWeight <= 0) {

                alert("Please enter a valid Weight Goal.");

                goalWeightInput.focus();

                return;
            }


            // Activity Level is always required
            if (!activityLevel) {

                alert("Please select your Activity Level.");

                activitySelect.focus();

                return;
            }


            // Frequency required only for weight change
            if (!maintaining &&
                (!Number.isInteger(speedIndex) ||
                    speedIndex < 1 ||
                    speedIndex > 4)) {

                alert("Please select a Frequency.");

                freqSelect.focus();

                return;
            }


            const height = calUnit === "imperial"
                ? Math.round((cm / 2.54) * 10) / 10
                : cm;


            const changePerWeek = maintaining
                ? 0
                : (
                    calUnit === "imperial"
                        ? speeds.imperial
                        : speeds.metric
                )[speedIndex - 1];


            // Create a new request version.
            const version = ++requestVersion;

            // Remove previous result while calculating.
            resetAssessmentDisplay();

            calCalcBtn.disabled = true;

            clearBtn.disabled = true;


            try {

                const res = await fetch(
                    "/HealthTracker/Calories",
                    {
                        method: "POST",

                        headers: {
                            "Content-Type": "application/json",

                            "RequestVerificationToken": tokenInput
                                ? tokenInput.value
                                : ""
                        },

                        body: JSON.stringify({

                            age: age,

                            sex: genderInput.value,

                            unit: calUnit === "imperial"
                                ? "Imperial"
                                : "Metric",

                            height: height,

                            weight: weight,

                            targetWeight: targetWeight,

                            activityLevel: activityLevel,

                            changePerWeek: changePerWeek

                        })
                    }
                );


                const data = await res.json()
                    .catch(function () {
                        return null;
                    });


                if (version !== requestVersion) {
                    return;
                }


                // -------------------------------------------------
                // FE-12: BLOCKED HEALTH ASSESSMENT
                // -------------------------------------------------

                // HTTP 422 contains BMI details and health warnings.
                // Do not handle it as an ordinary alert.
                if (res.status === 422 &&
                    data &&
                    data.planAllowed === false) {

                    showCalorieResult(data, false);

                    return;
                }


                // Handle ordinary backend errors
                if (!res.ok || !data) {

                    showCalculationError(
                        (data && data.error) ||
                        "Something went wrong. Please try again."
                    );

                    return;
                }


                // Show successful BMI and calorie assessment
                showCalorieResult(data, false);


            } catch (err) {

                if (version !== requestVersion) {
                    return;
                }

                showCalculationError(
                    "Could not reach the server. Please try again."
                );

            } finally {

                calCalcBtn.disabled = false;

                clearBtn.disabled = false;

            }

        });


        // =========================================================
        // CALORIES CLEAR BUTTON
        // =========================================================

        clearBtn.addEventListener("click", function () {

            // Reset all form inputs
            ageInput.value = "";

            heightInput.value = "";

            currentWeightInput.value = "";

            goalWeightInput.value = "";


            // Reset dropdowns
            activitySelect.value = "";

            freqSelect.value = "";


            // Unselect gender
            document.querySelectorAll(
                'input[name="calGender"]'
            )
                .forEach(function (radio) {
                    radio.checked = false;
                });


            // Reset units
            calUnit = null;

            unitLabel.textContent = "Units";

            heightUnitTag.textContent = "units";

            weightUnitTag.textContent = "units";

            goalUnitTag.textContent = "units";

            heightInput.placeholder = "";


            // Close Units menu
            unitMenu.hidden = true;

            unitBtn.setAttribute(
                "aria-expanded",
                "false"
            );


            // Restore original Frequency labels
            Array.from(freqSelect.options)
                .forEach(function (option, index) {

                    option.text =
                        originalFrequencyLabels[index];

                });


            // Enable Frequency again
            updateFrequencyState();


            // Clear inputs without deleting saved records.
            // Reload the last saved assessment.
            resetAssessmentDisplay();

            loadLatest();

        });

    }

})();
