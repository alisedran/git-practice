(function () {
    const form = document.getElementById("operation-form");
    const button = document.getElementById("voice-input-button");
    const status = document.getElementById("voice-input-status");
    if (!form || !button || !status) return;

    const SpeechRecognition = window.SpeechRecognition || window.webkitSpeechRecognition;
    let targetField = null;
    let isListening = false;

    form.addEventListener("focusin", function (event) {
        const field = event.target.closest("input, textarea, select");
        if (field && field.type !== "hidden") targetField = field;
    });

    button.addEventListener("pointerdown", function () {
        const activeField = document.activeElement;
        if (activeField && form.contains(activeField) && activeField.matches("input, textarea, select") && activeField.type !== "hidden") {
            targetField = activeField;
        }
    });

    function getTargetDescription(field) {
        const group = field.closest(".payment-field, .field-row");
        const label = group && group.querySelector("label");
        return label ? label.textContent.trim() : "الحقل المحدد";
    }

    function parseArabicInteger(text) {
        const numberWords = {
            "صفر": 0, "واحد": 1, "واحدة": 1, "احد": 1, "احدى": 1,
            "اثنان": 2, "اثنين": 2, "اثنتان": 2, "اثنتين": 2,
            "ثلاثة": 3, "ثلاث": 3, "اربعة": 4, "أربعة": 4, "اربع": 4, "أربع": 4,
            "خمسة": 5, "خمس": 5, "ستة": 6, "ست": 6, "سبعة": 7, "سبع": 7,
            "ثمانية": 8, "ثمان": 8, "ثماني": 8, "تسعة": 9, "تسع": 9,
            "عشرة": 10, "عشر": 10, "احد عشر": 11, "أحد عشر": 11, "اثنا عشر": 12,
            "ثلاثة عشر": 13, "اربعة عشر": 14, "أربعة عشر": 14, "خمسة عشر": 15,
            "ستة عشر": 16, "سبعة عشر": 17, "ثمانية عشر": 18, "تسعة عشر": 19,
            "عشرون": 20, "عشرين": 20, "ثلاثون": 30, "ثلاثين": 30,
            "اربعون": 40, "أربعون": 40, "اربعين": 40, "أربعين": 40,
            "خمسون": 50, "خمسين": 50, "ستون": 60, "ستين": 60,
            "سبعون": 70, "سبعين": 70, "ثمانون": 80, "ثمانين": 80,
            "تسعون": 90, "تسعين": 90, "مئة": 100, "مائة": 100, "مئه": 100,
            "مئتان": 200, "مائتان": 200, "ثلاثمئة": 300, "ثلاثمائة": 300,
            "اربعمئة": 400, "أربعمئة": 400, "خمسمئة": 500, "ستمئة": 600,
            "سبعمئة": 700, "ثمانمئة": 800, "تسعمئة": 900, "الف": 1000,
            "ألف": 1000, "آلاف": 1000, "الاف": 1000, "ألاف": 1000,
            "مليون": 1000000, "ملايين": 1000000
        };
        const rawTokens = text.trim().split(/\s+/).filter(Boolean);
        if (rawTokens.length === 0) return null;
        const tokens = rawTokens.map(function (token) {
            const withoutConjunction = token.replace(/^و(?=[\u0600-\u06FF])/, "");
            return numberWords[withoutConjunction] !== undefined ? withoutConjunction : token;
        });
        let total = 0;
        let current = 0;

        for (let index = 0; index < tokens.length; index++) {
            let token = tokens[index];
            if (index + 1 < tokens.length && numberWords[token + " " + tokens[index + 1]] !== undefined) {
                token += " " + tokens[++index];
            }
            const value = numberWords[token];
            if (value === undefined) return null;
            if (value === 100) {
                current = (current || 1) * 100;
            } else if (value >= 1000) {
                total += (current || 1) * value;
                current = 0;
            } else {
                current += value;
            }
        }

        return total + current;
    }

    function parseSpokenAmount(transcript) {
        const normalizedDigits = transcript
            .replace(/[٠-٩]/g, function (digit) { return String(digit.charCodeAt(0) - 0x660); })
            .replace(/[۰-۹]/g, function (digit) { return String(digit.charCodeAt(0) - 0x6f0); })
            .trim();
        const currencyFree = normalizedDigits
            .replace(/ريال(?:ات|اً|ا)?|ر\.?\s?س\.?|sar|هللة|هللات|سعودي/gi, " ")
            .replace(/[،,]/g, " ")
            .replace(/٬/g, "")
            .trim();
        const digitsOnly = currencyFree.replace(/٫/g, ".");
        if (/^\d+(?:\.\d{1,2})?$/.test(digitsOnly)) {
            const amount = Number(digitsOnly);
            return Number.isFinite(amount) ? amount : null;
        }

        const parts = currencyFree.split(/\s+(?:فاصلة|نقطة|عشرية)\s+/);
        if (parts.length > 2) return null;
        const whole = parseArabicInteger(parts[0]);
        if (whole === null) return null;
        if (parts.length === 1) return whole;

        const fraction = parseArabicInteger(parts[1]);
        if (fraction === null || fraction > 99) return null;
        const decimalPlaces = fraction < 10 ? 1 : 2;
        return whole + fraction / Math.pow(10, decimalPlaces);
    }

    function normalizeArabic(value) {
        return value.trim().toLocaleLowerCase("ar-SA")
            .replace(/[\u064B-\u065F\u0670]/g, "")
            .replace(/[أإآ]/g, "ا")
            .replace(/ى/g, "ي");
    }

    function isHomeCommand(value) {
        const command = normalizeArabic(value)
            .replace(/[.,؛،!?؟:]+/g, " ")
            .replace(/\s+/g, " ")
            .trim();
        return ["هوم", "الرئيسية", "الشاشة الرئيسية", "الصفحة الرئيسية"].includes(command);
    }

    function dispatchFieldEvents(field) {
        field.dispatchEvent(new Event("input", { bubbles: true }));
        field.dispatchEvent(new Event("change", { bubbles: true }));
    }

    function assignTranscript(field, transcript) {
        if (!transcript.trim()) {
            status.textContent = "لم أسمع كلامًا واضحًا. حاول مرة أخرى.";
            return false;
        }
        if (field.disabled || field.readOnly || field.getClientRects().length === 0) {
            status.textContent = "الحقل المحدد غير متاح. اختر حقلًا ظاهرًا ومتاحًا.";
            return false;
        }

        if (field.tagName === "SELECT") {
            const spokenValue = normalizeArabic(transcript);
            const option = Array.from(field.options).find(function (item) {
                return item.value && normalizeArabic(item.textContent) === spokenValue;
            });
            if (!option) {
                status.textContent = "لم أجد خيارًا مطابقًا لـ «" + transcript + "». حاول نطق اسم الخيار كما يظهر.";
                return false;
            }
            field.value = option.value;
        } else if (field.tagName === "TEXTAREA" || (field.tagName === "INPUT" && ["text", "search", "email", "tel", "url"].includes(field.type))) {
            field.value = transcript.trim();
        } else if (field.tagName === "INPUT" && field.type === "number") {
            const amount = parseSpokenAmount(transcript);
            if (amount === null) {
                status.textContent = "لم أتعرف على رقم من «" + transcript + "». حاول نطق الرقم بوضوح.";
                return false;
            }
            field.value = String(amount);
            status.textContent = "تم إدخال " + amount + ". راجع الرقم قبل الحفظ.";
            dispatchFieldEvents(field);
            field.focus();
            return true;
        } else {
            status.textContent = "الإملاء متاح للحقول النصية والرقمية وخيارات القوائم، وليس للتاريخ أو مربعات الاختيار.";
            return false;
        }

        dispatchFieldEvents(field);
        status.textContent = "تم إدخال النص. راجعه قبل الحفظ.";
        field.focus();
        return true;
    }

    if (!SpeechRecognition) {
        button.disabled = true;
        status.textContent = "الإملاء الصوتي غير مدعوم في هذا المتصفح. جرّب Chrome أو Edge.";
        return;
    }

    const recognition = new SpeechRecognition();
    recognition.lang = "ar-SA";
    recognition.interimResults = false;
    recognition.maxAlternatives = 1;
    status.textContent = "حدد الحقل أولًا، ثم اضغط إملاء. قد يعالج المتصفح الصوت عبر خدمته.";

    recognition.onstart = function () {
        isListening = true;
        button.setAttribute("aria-pressed", "true");
        button.querySelector("span").textContent = "إيقاف";
        const targetDescription = getTargetDescription(targetField);
        status.textContent = targetField.tagName === "SELECT"
            ? "جارٍ الاستماع في " + targetDescription + ". انطق اسم الخيار كما يظهر."
            : "جارٍ الاستماع للإدخال في " + targetDescription + ". تحدث الآن.";
    };
    recognition.onresult = function (event) {
        const transcript = event.results[0][0].transcript;
        if (isHomeCommand(transcript)) {
            window.location.assign("/");
            return;
        }
        assignTranscript(targetField, transcript);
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
            status.textContent = messages[event.error] || "تعذر التعرف على الكلام. حاول مرة أخرى.";
        }
    };
    recognition.onend = function () {
        isListening = false;
        button.setAttribute("aria-pressed", "false");
        button.querySelector("span").textContent = "إملاء";
    };

    button.addEventListener("click", function () {
        if (isListening) {
            recognition.stop();
            return;
        }
        if (!targetField) {
            status.textContent = "حدد الحقل الذي تريد الإملاء فيه، ثم اضغط إملاء.";
            return;
        }
        try {
            isListening = true;
            targetField.focus();
            recognition.start();
        } catch (error) {
            isListening = false;
            status.textContent = "تعذر بدء الإملاء. حاول مرة أخرى.";
        }
    });
})();
