(() => {
    const chassis = document.getElementById("ChassisNumber");
    const count = document.getElementById("chassisCount");
    if (!chassis || !count) return;

    function updateChassis() {
        const start = chassis.selectionStart;
        const prefix = chassis.value.slice(0, start).replace(/\s/g, "").toUpperCase();
        chassis.value = chassis.value.replace(/\s/g, "").toUpperCase();
        if (start !== null) chassis.setSelectionRange(prefix.length, prefix.length);
        count.textContent = `${chassis.value.length}/17`;
    }

    chassis.addEventListener("input", updateChassis);
    updateChassis();
})();

(() => {
    const source = document.getElementById("PlateNumber");
    const group = document.getElementById("plateFields");
    const fields = Array.from(group.querySelectorAll("input"));
    const error = document.querySelector('[data-valmsg-for="PlateNumber"]');
    const form = source.form;
    const isDigit = value => /^[0-9٠-٩۰-۹]$/u.test(value);
    const isLetter = value => /^\p{L}$/u.test(value);
    const isValid = (value, index) => index < 3 ? isLetter(value) : isDigit(value);
    const original = source.value.match(/^([0-9٠-٩۰-۹]{1,4})(\p{L}{3})$/u);

    if (source.value && !original) return;
    const values = original ? [...Array.from(original[2]), ...Array.from(original[1])] : [];
    fields.forEach((field, index) => {
        field.value = values[index] || "";
        field.required = index < 4;
    });
    source.hidden = true;
    source.required = false;
    group.hidden = false;

    function sync() {
        source.value = fields.slice(3).map(field => field.value).join("") +
            fields.slice(0, 3).map(field => field.value).join("");
    }

    fields.forEach((field, index) => {
        field.addEventListener("focus", () => field.select());
        field.addEventListener("input", () => {
            if (field.value && !isValid(field.value, index)) {
                field.value = "";
                error.textContent = index < 3 ? "أدخل حرفاً في هذه الخانة." : "أدخل رقماً في هذه الخانة.";
            } else {
                error.textContent = "";
                if (field.value && index < fields.length - 1) fields[index + 1].focus();
            }
            sync();
        });
        field.addEventListener("keydown", event => {
            if (event.key === "Backspace" && !field.value && index > 0) fields[index - 1].focus();
            if (event.key === "ArrowRight" && index > 0) fields[index - 1].focus();
            if (event.key === "ArrowLeft" && index < fields.length - 1) fields[index + 1].focus();
        });
        field.addEventListener("paste", event => {
            event.preventDefault();
            const chars = Array.from(event.clipboardData.getData("text").replace(/\s/g, ""));
            if (!chars.length || chars.length > fields.length - index ||
                chars.some((value, offset) => !isValid(value, index + offset))) {
                error.textContent = "ألصق ثلاثة حروف ثم من رقم إلى أربعة أرقام بالترتيب.";
                return;
            }
            chars.forEach((value, offset) => { fields[index + offset].value = value; });
            error.textContent = "";
            sync();
            fields[Math.min(index + chars.length, fields.length - 1)].focus();
        });
    });

    form.addEventListener("submit", event => {
        const invalid = fields.findIndex((field, index) =>
            (index < 4 && !isValid(field.value, index)) ||
            (index >= 4 && field.value && (!isValid(field.value, index) || !fields[index - 1].value)));
        if (invalid !== -1) {
            event.preventDefault();
            error.textContent = "أدخل ثلاثة حروف ومن رقم إلى أربعة أرقام متتالية.";
            fields[invalid].focus();
            return;
        }
        sync();
    });
})();
