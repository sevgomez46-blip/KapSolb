// ===== BarangayCare Trivia: play screen =====
(function () {
    const dataEl = document.getElementById("tvQuestions");
    if (!dataEl) return; // no questions today

    let questions = [];
    try {
        questions = JSON.parse(dataEl.textContent || "[]");
    } catch (e) {
        questions = [];
    }
    if (questions.length === 0) return;

    const tokenInput = document.querySelector('input[name="__RequestVerificationToken"]');
    const token = tokenInput ? tokenInput.value : "";

    // ----- page parts -----
    const numEl = document.getElementById("tvNum");
    const scoreEl = document.getElementById("tvScore");
    const card = document.getElementById("tvCard");
    const cardTitle = document.getElementById("tvCardTitle");
    const cardText = document.getElementById("tvCardText");
    const choicesEl = document.getElementById("tvChoices");
    const hintBox = document.getElementById("tvHint");
    const hintText = document.getElementById("tvHintText");
    const actions = document.getElementById("tvActions");
    const hintBtn = document.getElementById("tvHintBtn");
    const skipBtn = document.getElementById("tvSkipBtn");
    const submitBtn = document.getElementById("tvSubmitBtn");
    const nextWrap = document.getElementById("tvNextWrap");
    const nextBtn = document.getElementById("tvNextBtn");

    // End popup: move it out of the page content so the dark overlay stays behind it
    const endModalEl = document.getElementById("tvEndModal");
    document.body.appendChild(endModalEl);
    const endModal = new bootstrap.Modal(endModalEl);

    // ----- game state -----
    let index = 0;          // which question (0-4)
    let score = 0;
    let selected = null;    // "A".."D" or null
    const answers = [];     // sent to /Trivia/Finish at the end

    function postJson(url, body) {
        return fetch(url, {
            method: "POST",
            headers: {
                "Content-Type": "application/json",
                "RequestVerificationToken": token
            },
            body: JSON.stringify(body)
        }).then(async function (res) {
            const data = await res.json().catch(function () { return null; });
            if (!res.ok || !data) {
                throw new Error((data && data.error) || "Something went wrong. Please log in again and retry.");
            }
            return data;
        });
    }

    function setButtonsDisabled(disabled) {
        skipBtn.disabled = disabled;
        submitBtn.disabled = disabled;
        hintBtn.disabled = disabled || !questions[index].hint;
    }

    // ----- show one question -----
    function showQuestion() {
        const q = questions[index];
        selected = null;

        numEl.textContent = String(index + 1);
        card.classList.remove("is-answer");
        cardTitle.textContent = "Topic: " + (q.topic || "Health Trivia");
        cardText.textContent = "Q: " + q.question;

        hintBox.hidden = true;
        hintText.textContent = q.hint || "";

        choicesEl.innerHTML = "";
        q.choices.forEach(function (c) {
            const btn = document.createElement("button");
            btn.type = "button";
            btn.className = "tv-choice";
            btn.dataset.letter = c.letter;
            btn.setAttribute("role", "radio");
            btn.setAttribute("aria-checked", "false");

            const letter = document.createElement("span");
            letter.className = "tv-choice-letter";
            letter.textContent = c.letter + ".";

            const text = document.createElement("span");
            text.textContent = c.text;

            btn.appendChild(letter);
            btn.appendChild(text);

            btn.addEventListener("click", function () {
                selected = c.letter;
                choicesEl.querySelectorAll(".tv-choice").forEach(function (other) {
                    const on = other === btn;
                    other.classList.toggle("is-selected", on);
                    other.setAttribute("aria-checked", on ? "true" : "false");
                });
            });

            choicesEl.appendChild(btn);
        });

        actions.hidden = false;
        nextWrap.hidden = true;
        setButtonsDisabled(false);
    }

    // ----- check an answer with the server (choice = null means Skip) -----
    async function checkAnswer(choice) {
        const q = questions[index];
        setButtonsDisabled(true);

        try {
            const r = await postJson("/Trivia/Answer", { questionId: q.questionId, choice: choice });

            answers.push({ questionId: q.questionId, choice: choice });
            score += r.pointsEarned;
            scoreEl.textContent = String(score);

            // Turn the card into "Did You Know?"
            card.classList.add("is-answer");
            if (r.correct) {
                cardTitle.textContent = "Correct! +" + r.pointsEarned + " pts. Did You Know?";
            } else if (choice) {
                cardTitle.textContent = "Not quite! Did You Know?";
            } else {
                cardTitle.textContent = "Skipped! Did You Know?";
            }
            cardText.textContent = r.explanation || ("The correct answer is " + r.correctChoice + ".");

            // Show the right answer (dark brown) and your wrong pick
            choicesEl.querySelectorAll(".tv-choice").forEach(function (btn) {
                btn.disabled = true;
                if (btn.dataset.letter === r.correctChoice) {
                    btn.classList.add("is-correct");
                } else if (btn.dataset.letter === choice) {
                    btn.classList.add("is-wrong");
                }
            });

            hintBox.hidden = true;
            actions.hidden = true;
            nextWrap.hidden = false;
            nextBtn.disabled = false;
            nextBtn.textContent = index === questions.length - 1 ? "See My Score >" : "Next Question >";
            nextBtn.focus();
        } catch (err) {
            alert(err.message);
            setButtonsDisabled(false);
        }
    }

    // ----- end of the round: server scores + saves, then "Yehey!!!" -----
    async function finishGame() {
        nextBtn.disabled = true;
        try {
            const r = await postJson("/Trivia/Finish", { answers: answers });
            document.getElementById("tvEndScore").textContent = String(r.score);
            document.getElementById("tvEndHigh").textContent = String(r.highestScore);
            endModal.show();
        } catch (err) {
            alert(err.message);
            nextBtn.disabled = false;
        }
    }

    // ----- buttons -----
    hintBtn.addEventListener("click", function () {
        hintBox.hidden = !hintBox.hidden;
    });

    skipBtn.addEventListener("click", function () {
        checkAnswer(null);
    });

    submitBtn.addEventListener("click", function () {
        if (!selected) {
            alert("Please pick an answer first, or click Skip.");
            return;
        }
        checkAnswer(selected);
    });

    nextBtn.addEventListener("click", function () {
        if (index < questions.length - 1) {
            index++;
            showQuestion();
        } else {
            finishGame();
        }
    });

    // ----- start the game -----
    showQuestion();
})();