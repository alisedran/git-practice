(function () {
    const button = document.getElementById("site-home-voice-button");
    const status = document.getElementById("site-home-voice-status");
    if (!button || !status) return;

    const SpeechRecognition = window.SpeechRecognition || window.webkitSpeechRecognition;
    if (!SpeechRecognition) {
        button.disabled = true;
        status.textContent = "الأوامر الصوتية غير مدعومة في هذا المتصفح.";
        return;
    }

    function normalizeCommand(value) {
        return value.trim().toLocaleLowerCase("ar-SA")
            .replace(/[\u064B-\u065F\u0670]/g, "")
            .replace(/[أإآ]/g, "ا")
            .replace(/ى/g, "ي")
            .replace(/[.,؛،!?؟:]+/g, " ")
            .replace(/\s+/g, " ")
            .trim();
    }

    const homeCommands = ["هوم", "الرئيسية", "الشاشة الرئيسية", "الصفحة الرئيسية"];
    const recognition = new SpeechRecognition();
    let isListening = false;
    recognition.lang = "ar-SA";
    recognition.interimResults = false;
    recognition.maxAlternatives = 1;
    status.textContent = "اضغط الزر ثم قل «هوم» للعودة إلى الشاشة الرئيسية. قد يعالج المتصفح الصوت عبر خدمته.";

    recognition.onstart = function () {
        isListening = true;
        button.setAttribute("aria-pressed", "true");
        button.querySelector("span").textContent = "أستمع...";
        status.textContent = "أستمع الآن. قل «هوم» للعودة إلى الشاشة الرئيسية.";
    };
    recognition.onresult = function (event) {
        const command = normalizeCommand(event.results[0][0].transcript);
        if (homeCommands.includes(command)) {
            window.location.assign("/");
            return;
        }
        status.textContent = "لم أتعرف على الأمر. قل «هوم» للعودة إلى الشاشة الرئيسية.";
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
        button.querySelector("span").textContent = "هوم";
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
