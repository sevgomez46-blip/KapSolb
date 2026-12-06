(function () {
    // =========================================================
    // SHARED HELPERS
    // =========================================================

    function parseHeightToCm(raw, unitSystem) {
        const val = String(raw || "").trim();

        if (!val) return NaN;

        if (unitSystem === "imperial") {
            const ftInMatch = val.match(/^(\d+(?:\.\d+)?)(?:\s*(?:['′]|ft)\s*|\s+)(\d+(?:\.\d+)?)?\s*(?:["″]|in)?$/i);

            if (ftInMatch) {
                const feet = parseFloat(ftInMatch[1]) || 0;
                const inches = parseFloat(ftInMatch[2]) || 0;
                const totalInches = feet * 12 + inches;

                return totalInches > 0
                    ? totalInches * 2.54
                    : NaN;
            }

            const num = parseFloat(val);

            if (isNaN(num) || num <= 0) return NaN;

            const totalInches = num <= 8 ? num * 12 : num;

            return totalInches * 2.54;
        }

        const cm = parseFloat(val);

        return !isNaN(cm) && cm > 0 ? cm : NaN;
    }

    // Convert height between Metric and Imperial
    function convertHeightInput(input, fromUnit, toUnit) {
        if (!fromUnit || fromUnit === toUnit || !input.value.trim()) return;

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
            input.value = String(Math.round(cm * 100) / 100);
        }
    }

    // Convert weight between kilograms and pounds
    function convertWeightInput(input, fromUnit, toUnit) {
        if (!fromUnit || fromUnit === toUnit || !input.value.trim()) return;

        const weight = Number(input.value);

        if (!Number.isFinite(weight) || weight <= 0) {
            input.value = "";
            return;
        }

        const converted = toUnit === "imperial"
            ? weight / 0.45359237
            : weight * 0.45359237;

        input.value = String(
            toUnit === "imperial"
                ? Math.round(converted)
                : Math.round(converted * 100) / 100
        );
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

        const heightUnitTag = document.getElementById("bmiHeightUnit");
        const weightUnitTag = document.getElementById("bmiWeightUnit");

        const ageInput = document.getElementById("bmiAge");
        const heightInput = document.getElementById("bmiHeight");
        const weightInput = document.getElementById("bmiWeight");

        const resultEl = document.getElementById("bmiResultVal");
        const statusEl = document.getElementById("bmiStatusVal");
        const dateEl = document.getElementById("bmiDateVal");

        const refItems = document.querySelectorAll(".ht-ref-item");

        const sumLatest = document.getElementById("summaryLatestBmi");
        const sumAvg = document.getElementById("summaryAvgBmi");
        const sumChange = document.getElementById("summaryChangeBmi");

        // BMI reference categories
        function getBmiCategory(bmi) {
            if (bmi < 18.5)
                return { label: "Underweight", color: "#4FA3D1" };

            if (bmi < 25.0)
                return { label: "Normal", color: "#8BC34A" };

            if (bmi < 30.0)
                return { label: "Pre-obesity", color: "#FF9800" };

            if (bmi < 35.0)
                return { label: "Obesity", color: "#E53935" };

            return { label: "Severe Obesity", color: "#9C27B0" };
        }

        // Display the saved BMI result
        function showResult(r) {
            resultEl.textContent = Number(r.bmi).toFixed(1);
            statusEl.textContent = r.status;
            dateEl.textContent = r.date;

            refItems.forEach(function (card) {
                card.classList.toggle(
                    "is-active",
                    card.dataset.category === r.status
                );
            });
        }

        // Display monthly BMI chart
        function renderMonthlyBars(months) {
            const barsContainer = document.getElementById("bmiMonthlyBars");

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
                        v.toFixed(1) + " (" +
                        cat.label + ")";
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
                const res = await fetch("/HealthTracker/BmiStats", {
                    headers: {
                        "Accept": "application/json"
                    }
                });

                if (!res.ok) return;

                const s = await res.json();

                renderMonthlyBars(s.months || []);

                sumLatest.textContent = s.latest
                    ? Number(s.latest.bmi).toFixed(1)
                    : "";

                sumAvg.textContent = s.monthlyAverage != null
                    ? Number(s.monthlyAverage).toFixed(1)
                    : "";

                sumChange.textContent = formatChange(s.change30Day);

                if (s.latest) showResult(s.latest);

            } catch (err) {
                console.error("Could not load BMI stats", err);
            }
        }

        loadStats();

        // ---------------------------------------------------------
        // BMI UNITS DROPDOWN
        // ---------------------------------------------------------

        unitBtn.addEventListener("click", function (e) {
            e.stopPropagation();

            if (unitMenu.hasAttribute("hidden")) {
                unitMenu.removeAttribute("hidden");
            } else {
                unitMenu.setAttribute("hidden", "");
            }
        });

        document.querySelectorAll("#bmiUnitMenu .ht-unit-opt")
            .forEach(function (opt) {

                opt.addEventListener("click", function () {
                    const newUnit = opt.dataset.unit;

                    convertHeightInput(heightInput, bmiUnit, newUnit);
                    convertWeightInput(weightInput, bmiUnit, newUnit);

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

                    // No automatic placeholder
                    heightInput.placeholder = "";

                    unitMenu.setAttribute("hidden", "");
                });
            });

        document.addEventListener("click", function () {
            unitMenu.setAttribute("hidden", "");
        });

        // ---------------------------------------------------------
        // BMI CALCULATE BUTTON
        // ---------------------------------------------------------

        bmiCalcBtn.addEventListener("click", async function () {
            if (!bmiUnit) {
                alert("Please choose Units first (Metric or Imperial).");
                return;
            }

            const cm = parseHeightToCm(heightInput.value, bmiUnit);
            const weight = parseFloat(weightInput.value);

            if (isNaN(cm) || isNaN(weight) || weight <= 0) {
                alert("Please enter a valid Height and Weight.");
                return;
            }

            const height = bmiUnit === "imperial"
                ? Math.round((cm / 2.54) * 10) / 10
                : cm;

            bmiCalcBtn.disabled = true;

            try {
                const res = await fetch("/HealthTracker/Bmi", {
                    method: "POST",

                    headers: {
                        "Content-Type": "application/json",
                        "RequestVerificationToken": tokenInput
                            ? tokenInput.value
                            : ""
                    },

                    body: JSON.stringify({
                        height: height,
                        weight: weight,
                        unit: bmiUnit === "imperial"
                            ? "Imperial"
                            : "Metric"
                    })
                });

                const data = await res.json().catch(function () {
                    return null;
                });

                if (!res.ok || !data || data.bmi == null) {
                    alert(
                        (data && data.error) ||
                        "Something went wrong. Please log in again and retry."
                    );

                    return;
                }

                showResult(data);
                await loadStats();

            } catch (err) {
                alert("Could not reach the server. Please try again.");
            } finally {
                bmiCalcBtn.disabled = false;
            }
        });

        // ---------------------------------------------------------
        // BMI CLEAR BUTTON
        // ---------------------------------------------------------

        document.getElementById("bmiClearBtn")
            .addEventListener("click", function () {

                // Clear all text inputs
                ageInput.value = "";
                heightInput.value = "";
                weightInput.value = "";

                // Find the BMI calculator container
                let calculator = ageInput.parentElement;

                while (calculator && !calculator.contains(bmiCalcBtn)) {
                    calculator = calculator.parentElement;
                }

                // Unselect gender
                if (calculator) {
                    calculator.querySelectorAll('input[type="radio"]')
                        .forEach(function (radio) {
                            radio.checked = false;
                        });
                }

                // Reset unit selection
                bmiUnit = null;
                unitLabel.textContent = "Units";
                heightUnitTag.textContent = "";
                weightUnitTag.textContent = "";

                // Remove placeholder
                heightInput.placeholder = "";

                // Close units dropdown
                unitMenu.setAttribute("hidden", "");

                // Keep the saved BMI result, status,
                // date, chart and reference highlight.
            });
    }

    // =========================================================
    // 2. CALORIES INTAKE GOAL CALCULATOR
    // =========================================================

    const calCalcBtn = document.getElementById("calCalcBtn");

    if (calCalcBtn) {
        let calUnit = null;

        // Existing backend-supported options
        const speeds = {
            metric: [0.25, 0.5, 0.75, 1],
            imperial: [0.5, 1, 1.5, 2]
        };

        const unitBtn = document.getElementById("calUnitBtn");
        const unitMenu = document.getElementById("calUnitMenu");
        const unitLabel = document.getElementById("calUnitLabel");

        const heightUnitTag = document.getElementById("calHeightUnit");
        const weightUnitTag = document.getElementById("calWeightUnit");
        const goalUnitTag = document.getElementById("calGoalUnit");
        const changeUnitTag = document.getElementById("calChangeUnit");

        const ageInput = document.getElementById("calAge");
        const heightInput = document.getElementById("calHeight");
        const currentWeightInput = document.getElementById("calCurrentWeight");
        const goalWeightInput = document.getElementById("calGoalWeight");

        const activitySelect = document.getElementById("calActivity");
        const freqSelect = document.getElementById("calFrequency");

        // Store original frequency labels
        const originalFrequencyLabels = Array.from(
            freqSelect.options,
            function (option) {
                return option.text;
            }
        );

        const bigTargetEl = document.getElementById("calBigTarget");
        const dailyBurnEl = document.getElementById("calDailyBurn");
        const energyIntakeEl = document.getElementById("calEnergyIntake");
        const foodGoalEl = document.getElementById("calFoodGoal");
        const weeklyChangeEl = document.getElementById("calWeeklyChange");
        const weeksEl = document.getElementById("calWeeksToGoal");

        const captionEl = document.getElementById("calCaption");

        const defaultCaption = captionEl
            ? captionEl.textContent.trim()
            : "";

        // Update frequency labels according to selected units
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

        // Display saved result
        function showCalorieResult(r) {
            bigTargetEl.textContent =
                Number(r.dailyFoodGoal).toLocaleString();

            dailyBurnEl.textContent =
                Number(r.dailyBurn).toLocaleString();

            energyIntakeEl.textContent =
                Number(r.bmr).toLocaleString();

            foodGoalEl.textContent =
                Number(r.dailyFoodGoal).toLocaleString();

            weeklyChangeEl.textContent =
                r.goal === "Maintain"
                    ? "0"
                    : String(Number(r.changePerWeek));

            changeUnitTag.textContent = r.changeUnit + " a week";

            weeksEl.textContent = String(r.weeksToGoal);

            if (captionEl) {
                captionEl.textContent = r.note || defaultCaption;
            }
        }

        // Load the last saved result
        async function loadLatest() {
            try {
                const res = await fetch("/HealthTracker/CaloriesLatest", {
                    headers: {
                        "Accept": "application/json"
                    }
                });

                if (!res.ok) return;

                const data = await res.json();

                if (data) showCalorieResult(data);

            } catch (err) {
                console.error("Could not load latest calories", err);
            }
        }

        loadLatest();

        // ---------------------------------------------------------
        // CALORIES UNITS DROPDOWN
        // ---------------------------------------------------------

        unitBtn.addEventListener("click", function (e) {
            e.stopPropagation();

            if (unitMenu.hasAttribute("hidden")) {
                unitMenu.removeAttribute("hidden");
            } else {
                unitMenu.setAttribute("hidden", "");
            }
        });

        document.querySelectorAll("#calUnitMenu .ht-unit-opt")
            .forEach(function (opt) {

                opt.addEventListener("click", function () {
                    const newUnit = opt.dataset.unit;

                    // Convert height
                    convertHeightInput(
                        heightInput,
                        calUnit,
                        newUnit
                    );

                    // Convert current weight
                    convertWeightInput(
                        currentWeightInput,
                        calUnit,
                        newUnit
                    );

                    // Convert weight goal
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

                    // No automatic placeholder
                    heightInput.placeholder = "";

                    updateFrequencyLabels();

                    unitMenu.setAttribute("hidden", "");
                });
            });

        document.addEventListener("click", function () {
            unitMenu.setAttribute("hidden", "");
        });

        // ---------------------------------------------------------
        // CALORIES CALCULATE BUTTON
        // ---------------------------------------------------------

        calCalcBtn.addEventListener("click", async function () {
            if (!calUnit) {
                alert("Please choose Units first (Metric or Imperial).");
                return;
            }

            const age = parseInt(ageInput.value, 10);

            const genderInput = document.querySelector(
                'input[name="calGender"]:checked'
            );

            const cm = parseHeightToCm(heightInput.value, calUnit);

            const weight = parseFloat(currentWeightInput.value);
            const targetWeight = parseFloat(goalWeightInput.value);
            const activityLevel = activitySelect.value;
            const speedIndex = parseInt(freqSelect.value, 10);

            if (
                isNaN(age) ||
                !genderInput ||
                isNaN(cm) ||
                isNaN(weight) ||
                isNaN(targetWeight) ||
                !activityLevel ||
                isNaN(speedIndex)
            ) {
                alert(
                    "Please complete Age, Gender, Height, " +
                    "Current Weight, Weight Goal, Activity Level, and Frequency."
                );

                return;
            }

            const height = calUnit === "imperial"
                ? Math.round((cm / 2.54) * 10) / 10
                : cm;

            const changePerWeek = (
                calUnit === "imperial"
                    ? speeds.imperial
                    : speeds.metric
            )[speedIndex - 1];

            calCalcBtn.disabled = true;

            try {
                const res = await fetch("/HealthTracker/Calories", {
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
                });

                const data = await res.json().catch(function () {
                    return null;
                });

                if (!res.ok || !data || data.dailyFoodGoal == null) {
                    alert(
                        (data && data.error) ||
                        "Something went wrong. Please log in again and retry."
                    );

                    return;
                }

                showCalorieResult(data);

            } catch (err) {
                alert("Could not reach the server. Please try again.");
            } finally {
                calCalcBtn.disabled = false;
            }
        });

        // ---------------------------------------------------------
        // CALORIES CLEAR BUTTON
        // ---------------------------------------------------------

        document.getElementById("calClearBtn")
            .addEventListener("click", function () {

                // Clear all text inputs
                ageInput.value = "";
                heightInput.value = "";
                currentWeightInput.value = "";
                goalWeightInput.value = "";

                // Reset dropdown selections
                activitySelect.value = "";
                freqSelect.value = "";

                // Unselect gender
                document.querySelectorAll('input[name="calGender"]')
                    .forEach(function (radio) {
                        radio.checked = false;
                    });

                // Reset unit selection
                calUnit = null;
                unitLabel.textContent = "Units";
                heightUnitTag.textContent = "";
                weightUnitTag.textContent = "";
                goalUnitTag.textContent = "";

                // Remove placeholder
                heightInput.placeholder = "";

                // Close units dropdown
                unitMenu.setAttribute("hidden", "");

                // Restore original frequency labels
                Array.from(freqSelect.options)
                    .forEach(function (option, index) {
                        option.text = originalFrequencyLabels[index];
                    });

                // Keep the saved calorie results visible.
            });
    }
})();