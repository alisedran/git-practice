(() => {
    document.querySelectorAll("[data-auto-dismiss]").forEach(alert => {
        window.setTimeout(() => bootstrap.Alert.getOrCreateInstance(alert).close(), 4000);
    });

    document.querySelectorAll('.page-search input[name="search"]').forEach(field => {
        field.addEventListener("input", event => {
            if (!event.isComposing && field.value === "" && field.defaultValue.trim() !== "") {
                field.form.requestSubmit();
            }
        });
    });

    document.querySelectorAll('[data-bs-toggle="tooltip"]').forEach(element => {
        new bootstrap.Tooltip(element, { container: "body", trigger: "hover focus" });
    });
    function restrict(id, invalidCharacters, message) {
        const field = document.getElementById(id);
        const error = document.querySelector(`[data-valmsg-for="${id}"]`);
        if (!field) return;
        field.addEventListener("input", () => {
            const cleaned = field.value.replace(invalidCharacters, "");
            if (cleaned !== field.value) {
                field.value = cleaned;
                if (error) error.textContent = message;
            } else if (error) error.textContent = "";
        });
    }

    restrict("ChassisNumber", /[^A-Za-z0-9]/g, "رقم الهيكل يقبل الحروف والأرقام الإنجليزية فقط.");
    restrict("NationalId", /[^0-9٠-٩۰-۹]/g, "رقم الهوية يقبل الأرقام فقط.");

    document.addEventListener("invalid", event => {
        const field = event.target;
        if (!(field instanceof HTMLInputElement || field instanceof HTMLSelectElement || field instanceof HTMLTextAreaElement) || field.validity.customError) return;
        let message = "القيمة المدخلة غير صالحة.";
        if (field.validity.valueMissing) message = "هذا الحقل مطلوب.";
        else if (field.validity.typeMismatch || field.validity.patternMismatch) message = "صيغة القيمة غير صحيحة.";
        else if (field.validity.rangeUnderflow) message = `يجب ألا تقل القيمة عن ${field.min}.`;
        else if (field.validity.rangeOverflow) message = `يجب ألا تتجاوز القيمة ${field.max}.`;
        else if (field.validity.stepMismatch) message = "أدخل قيمة صحيحة وفق الخطوة المطلوبة.";
        field.setCustomValidity(message);
    }, true);
    ["input", "change"].forEach(name => document.addEventListener(name, event => {
        const field = event.target;
        if (field instanceof HTMLInputElement || field instanceof HTMLSelectElement || field instanceof HTMLTextAreaElement)
            field.setCustomValidity("");
    }));
})();
