(() => {
    function normalize(value) {
        return value.replace(/[٠-٩۰-۹]/g, digit => {
            const code = digit.charCodeAt(0);
            return String(code - (code >= 0x06f0 ? 0x06f0 : 0x0660));
        }).replace(/[^0-9]/g, "");
    }

    document.querySelectorAll(".customer-entry-form #Phone, .customer-entry-form #NationalId").forEach(field => {
        field.addEventListener("input", () => {
            const position = field.selectionStart;
            const prefix = normalize(field.value.slice(0, position));
            field.value = normalize(field.value);
            if (position !== null) field.setSelectionRange(prefix.length, prefix.length);
        });
    });
})();
