(() => {
    const source = document.getElementById("PlateNumber");
    const group = document.getElementById("plateFields");
    const fields = Array.from(group.querySelectorAll("input"));
    const error = document.querySelector('[data-valmsg-for="PlateNumber"]');
    const form = source.form;
    const isDigit = value => /^[0-9٠-٩۰-۹]$/u.test(value);
    const isLetter = value => /^\p{L}$/u.test(value);
    const isValid = (value, index) => index < 4 ? isDigit(value) : isLetter(value);
    const original = Array.from(source.value);

    if (original.length && (original.length !== 7 || !original.every(isValid))) return;
    fields.forEach((field, index) => { field.value = original[index] || ""; });
    source.hidden = true;
    group.hidden = false;

    function sync() {
        source.value = fields.map(field => field.value).join("");
    }

    fields.forEach((field, index) => {
        field.addEventListener("focus", () => field.select());
        field.addEventListener("input", () => {
            if (field.value && !isValid(field.value, index)) {
                field.value = "";
                error.textContent = index < 4 ? "أدخل رقماً في هذه الخانة." : "أدخل حرفاً في هذه الخانة.";
            } else {
                error.textContent = "";
                if (field.value && index < fields.length - 1) fields[index + 1].focus();
            }
            sync();
        });
        field.addEventListener("keydown", event => {
            if (event.key === "Backspace" && !field.value && index > 0) fields[index - 1].focus();
            if (event.key === "ArrowLeft" && index > 0) fields[index - 1].focus();
            if (event.key === "ArrowRight" && index < fields.length - 1) fields[index + 1].focus();
        });
        field.addEventListener("paste", event => {
            event.preventDefault();
            const chars = Array.from(event.clipboardData.getData("text").replace(/\s/g, ""));
            if (!chars.length || chars.length > fields.length - index ||
                chars.some((value, offset) => !isValid(value, index + offset))) {
                error.textContent = "ألصق أربعة أرقام تليها ثلاثة حروف بالترتيب.";
                return;
            }
            chars.forEach((value, offset) => { fields[index + offset].value = value; });
            error.textContent = "";
            sync();
            fields[Math.min(index + chars.length, fields.length - 1)].focus();
        });
    });

    form.addEventListener("submit", event => {
        const invalid = fields.findIndex((field, index) => !isValid(field.value, index));
        if (invalid !== -1) {
            event.preventDefault();
            error.textContent = "أكمل خانات اللوحة: أربعة أرقام وثلاثة حروف.";
            fields[invalid].focus();
            return;
        }
        sync();
    });
})();
