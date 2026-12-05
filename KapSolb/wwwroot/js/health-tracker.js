(function () {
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

    const tokenInput = document.querySelector('input[name="__RequestVerificationToken"]');

    // ---------------------------------------------------------
    // 1. BMI Calculator Page Logic (saves + loads from the backend)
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
    // 2. Calories Intake Page Logic (saves + loads from the backend)
    // ---------------------------------------------------------
    const calCalcBtn = document.getElementById("calCalcBtn");
    if (calCalcBtn) {
        let calUnit = null; // user must pick Metric or Imperial first

        // Gomez's backend only accepts these weekly speeds
        const speeds = {
            metric: [0.25, 0.5, 0.75, 1],     // kg a week
            imperial: [0.5, 1, 1.5, 2]        // lbs a week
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

        const bigTargetEl = document.getElementById("calBigTarget");
        const dailyBurnEl = document.getElementById("calDailyBurn");
        const energyIntakeEl = document.getElementById("calEnergyIntake");
        const foodGoalEl = document.getElementById("calFoodGoal");
        const weeklyChangeEl = document.getElementById("calWeeklyChange");
        const weeksEl = document.getElementById("calWeeksToGoal");

        const captionEl = document.getElementById("calCaption");
        const defaultCaption = captionEl ? captionEl.textContent.trim() : "";

        function updateFrequencyLabels() {
            const list = calUnit === "imperial" ? speeds.imperial : speeds.metric;
            const opts = freqSelect.options;
            for (let i = 1; i < opts.length; i++) {
                const v = list[i - 1];
                const unit = calUnit === "imperial" ? (v === 1 ? "lb" : "lbs") : "kg";
                opts[i].text = v + " " + unit + " a week";
            }
        }

        function showCalorieResult(r) {
            bigTargetEl.textContent = Number(r.dailyFoodGoal).toLocaleString();
            dailyBurnEl.textContent = Number(r.dailyBurn).toLocaleString();
            energyIntakeEl.textContent = Number(r.bmr).toLocaleString();
            foodGoalEl.textContent = Number(r.dailyFoodGoal).toLocaleString();
            weeklyChangeEl.textContent = r.goal === "Maintain" ? "0" : String(Number(r.changePerWeek));
            changeUnitTag.textContent = r.changeUnit + " a week";
            weeksEl.textContent = String(r.weeksToGoal);
            if (captionEl) captionEl.textContent = r.note || defaultCaption;
        }

        // Show the last saved result when the page opens
        async function loadLatest() {
            try {
                const res = await fetch("/HealthTracker/CaloriesLatest", { headers: { "Accept": "application/json" } });
                if (!res.ok) return;
                const data = await res.json();
                if (data) showCalorieResult(data);
            } catch (err) {
                console.error("Could not load latest calories", err);
            }
        }

        loadLatest();

        // ----- Units dropdown -----
        unitBtn.addEventListener("click", function (e) {
            e.stopPropagation();
            if (unitMenu.hasAttribute("hidden")) {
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
                    heightInput.placeholder = "5'4";
                } else {
                    unitLabel.textContent = "Metric";
                    heightUnitTag.textContent = "cm";
                    weightUnitTag.textContent = "kg";
                    goalUnitTag.textContent = "kg";
                    heightInput.placeholder = "";
                }
                updateFrequencyLabels();
                unitMenu.setAttribute("hidden", "");
            });
        });

        document.addEventListener("click", function () {
            unitMenu.setAttribute("hidden", "");
        });

        // ----- Calculate: send to backend, it calculates + saves -----
        calCalcBtn.addEventListener("click", async function () {
            if (!calUnit) {
                alert("Please choose Units first (Metric or Imperial).");
                return;
            }

            const age = parseInt(ageInput.value, 10);
            const genderInput = document.querySelector('input[name="calGender"]:checked');
            const cm = parseHeightToCm(heightInput.value, calUnit);
            const weight = parseFloat(currentWeightInput.value);
            const targetWeight = parseFloat(goalWeightInput.value);
            const activityLevel = activitySelect.value;
            const speedIndex = parseInt(freqSelect.value, 10);

            if (isNaN(age) || !genderInput || isNaN(cm) || isNaN(weight) || isNaN(targetWeight)
                || !activityLevel || isNaN(speedIndex)) {
                alert("Please complete Age, Gender, Height, Current Weight, Weight Goal, Activity Level, and Frequency.");
                return;
            }

            // Backend wants cm (Metric) or total inches (Imperial)
            const height = calUnit === "imperial" ? Math.round((cm / 2.54) * 10) / 10 : cm;
            const changePerWeek = (calUnit === "imperial" ? speeds.imperial : speeds.metric)[speedIndex - 1];

            calCalcBtn.disabled = true;
            try {
                const res = await fetch("/HealthTracker/Calories", {
                    method: "POST",
                    headers: {
                        "Content-Type": "application/json",
                        "RequestVerificationToken": tokenInput ? tokenInput.value : ""
                    },
                    body: JSON.stringify({
                        age: age,
                        sex: genderInput.value,
                        unit: calUnit === "imperial" ? "Imperial" : "Metric",
                        height: height,
                        weight: weight,
                        targetWeight: targetWeight,
                        activityLevel: activityLevel,
                        changePerWeek: changePerWeek
                    })
                });

                const data = await res.json().catch(function () { return null; });

                if (!res.ok || !data || data.dailyFoodGoal == null) {
                    alert((data && data.error) || "Something went wrong. Please log in again and retry.");
                    return;
                }

                showCalorieResult(data);
            } catch (err) {
                alert("Could not reach the server. Please try again.");
            } finally {
                calCalcBtn.disabled = false;
            }
        });

        // ----- Clear -----
        document.getElementById("calClearBtn").addEventListener("click", function () {
            ageInput.value = "";
            heightInput.value = "";
            currentWeightInput.value = "";
            goalWeightInput.value = "";
            activitySelect.value = "";
            freqSelect.value = "";
            document.querySelectorAll('input[name="calGender"]').forEach(function (r) { r.checked = false; });

            bigTargetEl.textContent = "";
            dailyBurnEl.textContent = "";
            energyIntakeEl.textContent = "";
            foodGoalEl.textContent = "";
            weeklyChangeEl.textContent = "";
            changeUnitTag.textContent = "units a week";
            weeksEl.textContent = "";
            if (captionEl) captionEl.textContent = defaultCaption;
        });
    }
})();