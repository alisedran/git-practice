(function () {
    const button = document.getElementById("dashboard-voice-button");
    const status = document.getElementById("dashboard-voice-status");
    if (!button || !status) return;

    const SpeechRecognition = window.SpeechRecognition || window.webkitSpeechRecognition;
    if (!SpeechRecognition) {
        button.disabled = true;
        status.textContent = "الأوامر الصوتية غير مدعومة في هذا المتصفح. جرّب Chrome أو Edge.";
        return;
    }

    function normalizeCommand(value) {
        return value.trim().toLocaleLowerCase("ar-SA")
            .replace(/[\u064B-\u065F\u0670]/g, "")
            .replace(/[أإآ]/g, "ا")
            .replace(/ى/g, "ي")
            .replace(/[.,؛،!?؟:]+/g, " ")
            .replace(/\s+/g, " ")
            .trim()
            .replace(/^ال/, "");
    }

    function removeCommandPrefix(value) {
        return value.replace(/^(?:افتح(?: بطاقة)?|اذهب الي|انتقل الي|اعرض|زر)\s+/, "");
    }

    const recognition = new SpeechRecognition();
    let isListening = false;
    recognition.lang = "ar-SA";
    recognition.interimResults = false;
    recognition.maxAlternatives = 1;
    status.textContent = "اضغط «أوامر صوتية» ثم انطق اسم بطاقة ظاهرة أو قل «خروج». قد يعالج المتصفح الصوت عبر خدمته.";

    recognition.onstart = function () {
        isListening = true;
        button.setAttribute("aria-pressed", "true");
        button.querySelector("span").textContent = "إيقاف الاستماع";
        status.textContent = "أستمع الآن. انطق اسم إحدى البطاقات الظاهرة أو قل «خروج».";
    };
    recognition.onresult = function (event) {
        const transcript = event.results[0][0].transcript;
        const command = normalizeCommand(transcript);
        const spokenTarget = normalizeCommand(removeCommandPrefix(command));

        if (["هوم", "رئيسية", "شاشة الرئيسية", "صفحة الرئيسية"].includes(command)) {
            status.textContent = "أنت بالفعل في الشاشة الرئيسية.";
            return;
        }

        if (["خروج", "تسجيل الخروج", "انهاء الجلسة", "اخرج"].includes(spokenTarget)) {
            const logoutForm = document.querySelector(".welcome-logout");
            if (!logoutForm) {
                status.textContent = "تعذر العثور على نموذج تسجيل الخروج.";
                return;
            }
            logoutForm.requestSubmit();
            return;
        }

        const cards = Array.from(document.querySelectorAll(".dashboard-card"));
        const matchingCard = cards.find(function (card) {
            const labels = Array.from(card.querySelectorAll("strong")).map(function (label) {
                return normalizeCommand(label.textContent);
            });
            const accessibleLabel = card.getAttribute("aria-label");
            if (accessibleLabel) labels.push(normalizeCommand(accessibleLabel));
            return labels.some(function (label) {
                return label === command || label === spokenTarget;
            });
        });

        if (!matchingCard) {
            status.textContent = "لم أتعرف على بطاقة مطابقة لـ «" + transcript + "». انطق اسم البطاقة كما يظهر أو قل «خروج».";
            return;
        }

        window.location.assign(matchingCard.href);
    };
    recognition.onerror = function (event) {
        const messages = {
            "not-allowed": "لم يُسمح باستخدام الميكروفون. تحقق من إذن الموقع.",
            "service-not-allowed": "خدمة التعرف على الكلام غير متاحة.",
            "no-speech": "لم أسمع كلامًا. حاول مرة أخرى.",
            "audio-capture": "تعذر الوصول إلى الميكروفون.",
            "network": "تعذر الاتصال بخدمة التعرف على الكلام."
        };
        if (event.error !== "aborted") {
            status.textContent = messages[event.error] || "تعذر التعرف على الأمر الصوتي. حاول مرة أخرى.";
        }
    };
    recognition.onend = function () {
        isListening = false;
        button.setAttribute("aria-pressed", "false");
        button.querySelector("span").textContent = "أوامر صوتية";
    };

    button.addEventListener("click", function () {
        if (isListening) {
            recognition.stop();
            return;
        }
        try {
            isListening = true;
            recognition.start();
        } catch (error) {
            isListening = false;
            status.textContent = "تعذر بدء الاستماع. حاول مرة أخرى.";
        }
    });
})();
