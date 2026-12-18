
// ===== BarangayCare Trivia: Daily Game =====
(function () {

    const dataEl = document.getElementById("tvQuestions");
    const stateEl = document.getElementById("tvDailyState");

    if (!dataEl || !stateEl) return;

    let questions;
    let dailyState;

    try {
        questions = JSON.parse(dataEl.textContent || "[]");
        dailyState = JSON.parse(stateEl.textContent || "null");
    } catch {
        alert("Unable to load trivia. Please reload the page.");
        return;
    }

    if (!Array.isArray(questions) || questions.length === 0) return;

    if (!dailyState || !dailyState.playDay) {
        alert("Unable to load today's game. Please reload.");
        return;
    }

    const tokenInput = document.querySelector(
        'input[name="__RequestVerificationToken"]'
    );

    const token = tokenInput ? tokenInput.value : "";

    // ==========================================
    // PAGE ELEMENTS
    // ==========================================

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

    const exitLink = document.querySelector(".tv-play .tv-exit");

    // ==========================================
    // RESTORE SAVED DAILY PROGRESS
    // ==========================================

    const playDay = dailyState.playDay;

    let score = Number(dailyState.score) || 0;

    const savedAnswers = Array.isArray(dailyState.answers)
        ? dailyState.answers
        : [];

    const answerMap = new Map(
        savedAnswers.map(function (answer) {
            return [answer.questionId, answer];
        })
    );

    let index = questions.findIndex(function (q) {
        return !answerMap.has(q.questionId);
    });

    // All questions answered, but game not finalized yet.
    if (index === -1) {
        index = questions.length - 1;
    }

    let selected = null;
    let answered = false;
    let answerPending = false;
    let finishPending = false;
    let gameFinished = false;
    let exitOpen = false;
    let exitConfirmed = false;

    scoreEl.textContent = String(score);

    // ==========================================
    // END GAME POPUP
    // ==========================================

    const endModalEl = document.getElementById("tvEndModal");

    document.body.appendChild(endModalEl);

    const endModal = new bootstrap.Modal(endModalEl);

    // ==========================================
    // EXIT CONFIRMATION POPUP
    // ==========================================

    const exitModalEl = document.createElement("div");

    exitModalEl.className = "modal fade tv-modal";
    exitModalEl.id = "tvExitModal";
    exitModalEl.tabIndex = -1;

    exitModalEl.setAttribute("aria-hidden", "true");
    exitModalEl.setAttribute("aria-labelledby", "tvExitTitle");
    exitModalEl.setAttribute("aria-describedby", "tvExitDescription");

    exitModalEl.innerHTML = `
        <div class="modal-dialog modal-dialog-centered">
            <div class="modal-content"
                 style="background: var(--u-cream);
                        text-align: center;">

                <div style="color: var(--u-red);
                            margin-bottom: 12px;">

                    <svg width="65"
                         height="65"
                         viewBox="0 0 24 24"
                         fill="none"
                         stroke="currentColor"
                         stroke-width="1.8"
                         stroke-linecap="round"
                         stroke-linejoin="round"
                         aria-hidden="true">

                        <path d="M10.3 3.9 2.4 18a2 2 0 0 0 1.7 3h15.8a2 2 0 0 0 1.7-3L13.7 3.9a2 2 0 0 0-3.4 0Z"></path>

                        <line x1="12" y1="9"
                              x2="12" y2="13"></line>

                        <line x1="12" y1="17"
                              x2="12.01" y2="17"></line>

                    </svg>

                </div>

                <h2 id="tvExitTitle"
                    style="color: var(--u-red);">
                    Exit Game?
                </h2>

                <p id="tvExitDescription"
                   style="font-size: 1.3rem;
                          margin: 0 0 12px;">
                    Are you sure you want to exit the game?
                </p>

                <p style="font-size: 1.05rem;
                          line-height: 1.5;
                          margin: 0 0 16px;">
                    Your earned score will be saved.
                    Exiting will end your daily trivia attempt.
                    You can play again tomorrow.
                </p>

                <p style="font-size: 1.2rem;
                          font-weight: 700;
                          margin-bottom: 24px;">
                    Current Score:
                    <span id="tvExitScore"
                          style="color: var(--u-red);">
                        0
                    </span>
                    pts
                </p>

                <div style="display: flex;
                            flex-wrap: wrap;
                            justify-content: center;
                            gap: 16px;">

                    <button type="button"
                            class="tv-btn tv-btn--gray"
                            id="tvCancelExitBtn"
                            data-bs-dismiss="modal">
                        Cancel
                    </button>

                    <button type="button"
                            class="tv-btn tv-btn--red"
                            id="tvConfirmExitBtn">
                        Exit Game
                    </button>

                </div>

            </div>
        </div>
    `;

    document.body.appendChild(exitModalEl);

    const exitModal = new bootstrap.Modal(
        exitModalEl,
        {
            backdrop: "static",
            keyboard: true
        }
    );

    const confirmExitBtn =
        document.getElementById("tvConfirmExitBtn");

    const cancelExitBtn =
        document.getElementById("tvCancelExitBtn");

    const exitScoreEl =
        document.getElementById("tvExitScore");

    if (exitLink) {
        exitLink.setAttribute("aria-haspopup", "dialog");
        exitLink.setAttribute("aria-controls", "tvExitModal");
    }

    // ==========================================
    // SERVER REQUESTS
    // ==========================================

    async function postJson(url, body) {

        const response = await fetch(url, {

            method: "POST",

            credentials: "same-origin",

            headers: {
                "Content-Type": "application/json",
                "RequestVerificationToken": token,
                "X-Trivia-Play-Day": playDay
            },

            body: JSON.stringify(body)

        });

        const data = await response.json()
            .catch(function () {
                return null;
            });

        if (!response.ok || !data) {

            throw new Error(
                (data && data.error) ||
                "Unable to complete the request. Please reload and retry."
            );

        }

        return data;
    }

    // ==========================================
    // ENABLE / DISABLE CONTROLS
    // ==========================================

    function syncControls() {

        const busy =
            answerPending ||
            finishPending ||
            gameFinished ||
            exitOpen;

        skipBtn.disabled = busy || answered;

        submitBtn.disabled = busy || answered;

        hintBtn.disabled =
            busy ||
            answered ||
            !questions[index].hint;

        nextBtn.disabled = busy || !answered;

        choicesEl.querySelectorAll(".tv-choice")
            .forEach(function (btn) {
                btn.disabled = busy || answered;
            });

        if (exitLink) {

            exitLink.setAttribute(
                "aria-disabled",
                String(busy)
            );

            exitLink.style.opacity = busy ? "0.55" : "";

            exitLink.style.cursor =
                busy ? "not-allowed" : "";
        }
    }

    // ==========================================
    // HINT POPUP
    // ==========================================

    function setHintVisible(visible) {

        hintBox.hidden = !visible;

        hintBtn.setAttribute(
            "aria-expanded",
            String(visible)
        );
    }

    // ==========================================
    // DISPLAY ANSWER RESULT
    // ==========================================

    function showAnswerResult(result) {

        answered = true;

        selected = result.choice ?? null;

        card.classList.add("is-answer");

        if (result.correct) {

            cardTitle.textContent =
                "Correct! +" +
                result.pointsEarned +
                " pts. Did You Know?";

        } else if (selected) {

            cardTitle.textContent =
                "Not quite! Did You Know?";

        } else {

            cardTitle.textContent =
                "Skipped! Did You Know?";

        }

        cardText.textContent =
            result.explanation ||
            ("The correct answer is " +
                result.correctChoice + ".");

        choicesEl.querySelectorAll(".tv-choice")
            .forEach(function (btn) {

                const wasSelected =
                    btn.dataset.letter === selected;

                btn.classList.toggle(
                    "is-selected",
                    wasSelected
                );

                btn.setAttribute(
                    "aria-checked",
                    String(wasSelected)
                );

                btn.classList.toggle(
                    "is-correct",
                    btn.dataset.letter === result.correctChoice
                );

                btn.classList.toggle(
                    "is-wrong",
                    wasSelected &&
                    btn.dataset.letter !== result.correctChoice
                );

                btn.disabled = true;
            });

        setHintVisible(false);

        actions.hidden = true;

        nextWrap.hidden = false;

        nextBtn.textContent =
            index === questions.length - 1
                ? "See My Score >"
                : "Next Question >";

        syncControls();
    }

    // ==========================================
    // SHOW CURRENT QUESTION
    // ==========================================

    function showQuestion() {

        const q = questions[index];

        selected = null;
        answered = false;

        numEl.textContent = String(index + 1);

        scoreEl.textContent = String(score);

        card.classList.remove("is-answer");

        cardTitle.textContent =
            "Topic: " + (q.topic || "Health Trivia");

        cardText.textContent = "Q: " + q.question;

        setHintVisible(false);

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

                if (answered ||
                    answerPending ||
                    finishPending ||
                    gameFinished ||
                    exitOpen) {
                    return;
                }

                selected = c.letter;

                choicesEl.querySelectorAll(".tv-choice")
                    .forEach(function (other) {

                        const on = other === btn;

                        other.classList.toggle(
                            "is-selected",
                            on
                        );

                        other.setAttribute(
                            "aria-checked",
                            String(on)
                        );

                    });
            });

            choicesEl.appendChild(btn);

        });

        actions.hidden = false;

        nextWrap.hidden = true;

        // Restore previously answered questions
        // without requesting or awarding points again.
        const saved = answerMap.get(q.questionId);

        if (saved) {
            showAnswerResult(saved);
        }

        syncControls();
    }

    // ==========================================
    // SUBMIT ANSWER TO SERVER
    // ==========================================

    async function checkAnswer(choice) {

        if (answered ||
            answerPending ||
            finishPending ||
            gameFinished ||
            exitOpen) {
            return;
        }

        const q = questions[index];

        answerPending = true;

        syncControls();

        try {

            const result = await postJson(
                "/Trivia/Answer",
                {
                    questionId: q.questionId,
                    choice: choice
                }
            );

            // Server is the source of truth.
            // Do not add points locally.
            score = Number(result.score);

            scoreEl.textContent = String(score);

            answerMap.set(q.questionId, result);

            showAnswerResult(result);

        } catch (err) {

            alert(err.message);

        } finally {

            answerPending = false;

            syncControls();

            if (answered) {
                nextBtn.focus();
            }
        }
    }

    // ==========================================
    // FINISH DAILY GAME
    // ==========================================

    async function finishGame() {

        if (finishPending ||
            gameFinished ||
            answerPending ||
            exitOpen) {
            return;
        }

        finishPending = true;

        syncControls();

        try {

            // The server already stores all answers.
            // No browser-calculated score is submitted.
            const result = await postJson(
                "/Trivia/Finish",
                {
                    answers: []
                }
            );

            gameFinished = true;

            score = Number(result.score);

            scoreEl.textContent = String(score);

            document.getElementById(
                "tvEndScore"
            ).textContent = String(result.score);

            document.getElementById(
                "tvEndHigh"
            ).textContent = String(result.highestScore);

            setHintVisible(false);

            actions.hidden = true;

            nextWrap.hidden = true;

            endModal.show();

        } catch (err) {

            alert(err.message);

        } finally {

            finishPending = false;

            syncControls();
        }
    }

    // ==========================================
    // EXIT CONFIRMATION
    // ==========================================

    if (exitLink) {

        exitLink.addEventListener("click", function (e) {

            e.preventDefault();

            if (answerPending ||
                finishPending ||
                gameFinished ||
                exitOpen) {
                return;
            }

            exitConfirmed = false;

            exitOpen = true;

            exitScoreEl.textContent = String(score);

            confirmExitBtn.disabled = true;

            syncControls();

            exitModal.show();

        });
    }

    exitModalEl.addEventListener(
        "shown.bs.modal",
        function () {

            confirmExitBtn.disabled = false;

            cancelExitBtn.focus();

        }
    );

    confirmExitBtn.addEventListener("click", function () {

        if (!exitOpen ||
            exitConfirmed ||
            finishPending ||
            gameFinished) {
            return;
        }

        exitConfirmed = true;

        confirmExitBtn.disabled = true;

        exitModal.hide();

    });

    exitModalEl.addEventListener(
        "hidden.bs.modal",
        function () {

            const shouldFinish = exitConfirmed;

            exitConfirmed = false;

            exitOpen = false;

            confirmExitBtn.disabled = false;

            syncControls();

            if (shouldFinish) {

                finishGame();

            } else if (exitLink) {

                // Cancel returns to the current question.
                exitLink.focus();

            }
        }
    );

    // ==========================================
    // GAME BUTTONS
    // ==========================================

    hintBtn.addEventListener("click", function () {

        if (hintBtn.disabled) return;

        setHintVisible(hintBox.hidden);

    });

    skipBtn.addEventListener("click", function () {

        checkAnswer(null);

    });

    submitBtn.addEventListener("click", function () {

        if (submitBtn.disabled) return;

        if (!selected) {

            alert(
                "Please pick an answer first, or click Skip."
            );

            return;
        }

        checkAnswer(selected);

    });

    nextBtn.addEventListener("click", function () {

        if (!answered ||
            answerPending ||
            finishPending ||
            gameFinished ||
            exitOpen) {
            return;
        }

        if (index < questions.length - 1) {

            index++;

            showQuestion();

        } else {

            finishGame();

        }
    });

    // ==========================================
    // START OR RESUME DAILY GAME
    // ==========================================

    showQuestion();

})();
