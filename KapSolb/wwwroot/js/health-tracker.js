(function () {
    // ---------------------------------------------------------
    // 1. Sidebar Health Tracker Switcher Popover
    // ---------------------------------------------------------
    const htToggle = document.getElementById("htMenuToggle");
    const htSubmenu = document.getElementById("htSubmenu");

    if (htToggle && htSubmenu) {
        htToggle.addEventListener("click", function (e) {
            e.stopPropagation();
            const isOpen = !htSubmenu.hasAttribute("hidden");
            if (isOpen) {
                htSubmenu.setAttribute("hidden", "");
                htToggle.setAttribute("aria-expanded", "false");
            } else {
                htSubmenu.removeAttribute("hidden");
                htToggle.setAttribute("aria-expanded", "true");
            }
        });

        document.addEventListener("click", function (e) {
            if (!htSubmenu.contains(e.target) && e.target !== htToggle) {
                htSubmenu.setAttribute("hidden", "");
                htToggle.setAttribute("aria-expanded", "false");
            }
        });
    }

    // Helper: Parse height in cm (metric) or ft'in / inches (imperial)
    function parseHeightToCm(raw, unitSystem) {
        const val = String(raw || "").trim();
        if (!val) return NaN;

        if (unitSystem === "imperial") {
            const ftInMatch = val.match(/^(\d+(?:\.\d+)?)\s*['ft\s]\s*(\d+(?:\.\d+)?)?/i);
            if (ftInMatch) {
                const feet = parseFloat(ftInMatch[1]) || 0;
                const inches = parseFloat(ftInMatch[2]) || 0;
                const totalInches = feet * 12 + inches;
                return totalInches > 0 ? totalInches * 2.54 : NaN;
            }
            const num = parseFloat(val);
            if (isNaN(num) || num <= 0) return NaN;
            const totalInches = num <= 8 ? num * 12 : num;
            return totalInches * 2.54;
        }

        const cm = parseFloat(val);
        return !isNaN(cm) && cm > 0 ? cm : NaN;
    }

    // ---------------------------------------------------------
    // 2. BMI Calculator Page Logic (saves + loads from the backend)
    // ---------------------------------------------------------
    const bmiCalcBtn = document.getElementById("bmiCalcBtn");
    if (bmiCalcBtn) {
        let bmiUnit = null; // user must pick Metric or Imperial first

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

        const tokenInput = document.querySelector('input[name="__RequestVerificationToken"]');

        function getBmiCategory(bmi) {
            if (bmi < 18.5) return { label: "Underweight", color: "#4FA3D1" };
            if (bmi < 25.0) return { label: "Normal", color: "#8BC34A" };
            if (bmi < 30.0) return { label: "Pre-obesity", color: "#FF9800" };
            if (bmi < 35.0) return { label: "Obesity", color: "#E53935" };
            return { label: "Severe Obesity", color: "#9C27B0" };
        }

        function showResult(r) {
            resultEl.textContent = Number(r.bmi).toFixed(1);
            statusEl.textContent = r.status;
            dateEl.textContent = r.date;
            refItems.forEach(function (card) {
                card.classList.toggle("is-active", card.dataset.category === r.status);
            });
        }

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
                    fill.style.height = Math.max(8, Math.min(100, ((v - 14) / 22) * 100)) + "%";
                    fill.style.backgroundColor = cat.color;
                    col.title = entry.label + ": " + v.toFixed(1) + " (" + cat.label + ")";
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
            return (n >= 0 ? "+ " : "- ") + Math.abs(n).toFixed(1);
        }

        async function loadStats() {
            try {
                const res = await fetch("/HealthTracker/BmiStats", { headers: { "Accept": "application/json" } });
                if (!res.ok) return;
                const s = await res.json();

                renderMonthlyBars(s.months || []);
                sumLatest.textContent = s.latest ? Number(s.latest.bmi).toFixed(1) : "";
                sumAvg.textContent = s.monthlyAverage != null ? Number(s.monthlyAverage).toFixed(1) : "";
                sumChange.textContent = formatChange(s.change30Day);

                if (s.latest) showResult(s.latest);
            } catch (err) {
                console.error("Could not load BMI stats", err);
            }
        }

        loadStats();

        // ----- Units dropdown -----
        unitBtn.addEventListener("click", function (e) {
            e.stopPropagation();
            if (unitMenu.hasAttribute("hidden")) {
                unitMenu.removeAttribute("hidden");
            } else {
                unitMenu.setAttribute("hidden", "");
            }
        });

        document.querySelectorAll("#bmiUnitMenu .ht-unit-opt").forEach(function (opt) {
            opt.addEventListener("click", function () {
                bmiUnit = opt.dataset.unit;
                if (bmiUnit === "imperial") {
                    unitLabel.textContent = "Imperial";
                    heightUnitTag.textContent = "ft/in";
                    weightUnitTag.textContent = "lbs";
                    heightInput.placeholder = "5'4";
                } else {
                    unitLabel.textContent = "Metric";
                    heightUnitTag.textContent = "cm";
                    weightUnitTag.textContent = "kg";
                    heightInput.placeholder = "";
                }
                unitMenu.setAttribute("hidden", "");
            });
        });

        document.addEventListener("click", function () {
            unitMenu.setAttribute("hidden", "");
        });

        // ----- Calculate: send to backend, it calculates + saves -----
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

            // Backend wants cm + kg (Metric) or inches + lbs (Imperial)
            const height = bmiUnit === "imperial" ? Math.round((cm / 2.54) * 10) / 10 : cm;

            bmiCalcBtn.disabled = true;
            try {
                const res = await fetch("/HealthTracker/Bmi", {
                    method: "POST",
                    headers: {
                        "Content-Type": "application/json",
                        "RequestVerificationToken": tokenInput ? tokenInput.value : ""
                    },
                    body: JSON.stringify({
                        height: height,
                        weight: weight,
                        unit: bmiUnit === "imperial" ? "Imperial" : "Metric"
                    })
                });

                const data = await res.json().catch(function () { return null; });

                if (!res.ok || !data || data.bmi == null) {
                    alert((data && data.error) || "Something went wrong. Please log in again and retry.");
                    return;
                }

                showResult(data);
                await loadStats(); // refresh chart + summary with the new record
            } catch (err) {
                alert("Could not reach the server. Please try again.");
            } finally {
                bmiCalcBtn.disabled = false;
            }
        });

        // ----- Clear -----
        document.getElementById("bmiClearBtn").addEventListener("click", function () {
            ageInput.value = "";
            heightInput.value = "";
            weightInput.value = "";
            resultEl.textContent = "";
            statusEl.textContent = "";
            dateEl.textContent = "";
            refItems.forEach(function (card) { card.classList.remove("is-active"); });
        });
    }

    // ---------------------------------------------------------
    // 3. Calories Intake Goal Calculator Page Logic
    // ---------------------------------------------------------
    const calCalcBtn = document.getElementById("calCalcBtn");
    if (calCalcBtn) {
        let calUnit = "metric";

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

        function updateFrequencyLabels() {
            const opts = freqSelect.options;
            if (calUnit === "imperial") {
                opts[1].text = "0.5 lbs a week";
                opts[2].text = "1 lb a week";
                opts[3].text = "1.5 lbs a week";
                opts[4].text = "2 lbs a week";
            } else {
                opts[1].text = "0.25 kg a week";
                opts[2].text = "0.5 kg a week";
                opts[3].text = "0.75 kg a week";
                opts[4].text = "1 kg a week";
            }
        }

        unitBtn.addEventListener("click", function (e) {
            e.stopPropagation();
            const isHidden = unitMenu.hasAttribute("hidden");
            if (isHidden) {
                unitMenu.removeAttribute("hidden");
            } else {
                unitMenu.setAttribute("hidden", "");
            }
        });

        document.querySelectorAll("#calUnitMenu .ht-unit-opt").forEach(function (opt) {
            opt.addEventListener("click", function () {
                calUnit = opt.dataset.unit;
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
                updateFrequencyLabels();
                unitMenu.setAttribute("hidden", "");
            });
        });

        document.addEventListener("click", function () {
            unitMenu.setAttribute("hidden", "");
        });

        calCalcBtn.addEventListener("click", function () {
            const age = parseFloat(ageInput.value);
            const gender = document.querySelector('input[name="calGender"]:checked')?.value || "Female";
            const cm = parseHeightToCm(heightInput.value, calUnit);
            const rawCurrent = parseFloat(currentWeightInput.value);
            const rawGoal = parseFloat(goalWeightInput.value);
            const activityFactor = parseFloat(activitySelect.value);
            const weeklyKgRate = parseFloat(freqSelect.value);

            if (isNaN(age) || isNaN(cm) || isNaN(rawCurrent) || isNaN(rawGoal) || isNaN(activityFactor) || isNaN(weeklyKgRate)) {
                alert("Please complete Age, Height, Current Weight, Weight Goal, Activity Level, and Frequency.");
                return;
            }

            const currentKg = calUnit === "imperial" ? rawCurrent * 0.45359237 : rawCurrent;
            const goalKg = calUnit === "imperial" ? rawGoal * 0.45359237 : rawGoal;

            // Mifflin-St Jeor Equation
            const bmr = gender === "Male"
                ? 10 * currentKg + 6.25 * cm - 5 * age + 5
                : 10 * currentKg + 6.25 * cm - 5 * age - 161;

            const dailyBurn = Math.round(bmr * activityFactor);
            const dailyDelta = Math.round((weeklyKgRate * 7700) / 7);

            let targetCalories = dailyBurn;
            if (goalKg < currentKg) {
                targetCalories = Math.max(1200, dailyBurn - dailyDelta);
            } else if (goalKg > currentKg) {
                targetCalories = dailyBurn + dailyDelta;
            }

            const weightDiffKg = Math.abs(currentKg - goalKg);
            const weeks = weightDiffKg === 0 ? 0 : Math.ceil(weightDiffKg / weeklyKgRate);

            const displayWeeklyRate = calUnit === "imperial"
                ? (weeklyKgRate * 2.20462).toFixed(1)
                : weeklyKgRate.toString();

            document.getElementById("calBigTarget").textContent = targetCalories.toLocaleString();
            document.getElementById("calDailyBurn").textContent = dailyBurn.toLocaleString();
            document.getElementById("calEnergyIntake").textContent = targetCalories.toLocaleString();
            document.getElementById("calFoodGoal").textContent = targetCalories.toLocaleString();
            document.getElementById("calWeeklyChange").textContent = displayWeeklyRate;
            changeUnitTag.textContent = calUnit === "imperial" ? "lbs a week" : "kg a week";
            document.getElementById("calWeeksToGoal").textContent = weeks.toString();
        });

        document.getElementById("calClearBtn").addEventListener("click", function () {
            ageInput.value = "";
            heightInput.value = "";
            currentWeightInput.value = "";
            goalWeightInput.value = "";
            activitySelect.value = "";
            freqSelect.value = "";

            document.getElementById("calBigTarget").textContent = "";
            document.getElementById("calDailyBurn").textContent = "";
            document.getElementById("calEnergyIntake").textContent = "";
            document.getElementById("calFoodGoal").textContent = "";
            document.getElementById("calWeeklyChange").textContent = "";
            changeUnitTag.textContent = "units a week";
            document.getElementById("calWeeksToGoal").textContent = "";
        });
    }
})();