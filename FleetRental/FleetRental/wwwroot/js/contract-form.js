(() => {
    const form = document.getElementById("contractForm");
    const list = document.getElementById("vehicleItems");
    const template = document.getElementById("vehicleTemplate");
    const historical = document.getElementById("IsHistorical");
    const opening = document.getElementById("PreviousPayments");
    const openingFields = document.getElementById("openingFields");

    function update() {
        const isHistorical = historical?.checked === true;
        if (openingFields) openingFields.classList.toggle("d-none", !isHistorical);
        if (opening) {
            opening.disabled = !isHistorical;
            opening.required = isHistorical;
        }
        let total = 0;
        let down = 0;
        list.querySelectorAll(".contract-vehicle-row").forEach(row => {
            const price = row.querySelector(".item-price");
            const deposit = row.querySelector(".item-down");
            if (isHistorical && !deposit.disabled) {
                deposit.dataset.previousValue = deposit.value;
                deposit.value = "";
                deposit.disabled = true;
            } else if (!isHistorical && deposit.disabled) {
                deposit.disabled = false;
                deposit.value = deposit.dataset.previousValue || "";
            }
            deposit.readOnly = deposit.dataset.closed === "true";
            total += Number(price.value) || 0;
            down += Number(deposit.value) || 0;
        });
        const previous = isHistorical ? Number(opening?.value) || 0 : 0;
        const settled = Number(form.dataset.settled) || 0;
        document.getElementById("contractTotal").textContent = total.toLocaleString("en-US");
        document.getElementById("contractBalance").textContent = (total - down - previous - settled).toLocaleString("en-US");
        const selects = Array.from(list.querySelectorAll(".vehicle-select"));
        const selected = new Set(selects.map(select => select.value).filter(Boolean));
        selects.forEach(select => {
            Array.from(select.options).forEach(option => {
                const taken = option.value && option.value !== select.value && selected.has(option.value);
                option.hidden = Boolean(taken);
                option.disabled = Boolean(taken);
            });
        });
    }

    function reindex() {
        list.querySelectorAll(".contract-vehicle-row").forEach((row, index) => {
            row.querySelectorAll("[name], [id], [for], [data-valmsg-for]").forEach(element => {
                ["name", "id", "for", "data-valmsg-for"].forEach(attribute => {
                    if (element.hasAttribute(attribute)) {
                        const value = element.getAttribute(attribute)
                            .replace(/Items\[\d+\]/g, `Items[${index}]`)
                            .replace(/Items_\d+__/g, `Items_${index}__`);
                        element.setAttribute(attribute, value);
                    }
                });
            });
        });
        if (window.jQuery?.validator?.unobtrusive) {
            const formElement = window.jQuery(form);
            formElement.removeData("validator").removeData("unobtrusiveValidation");
            window.jQuery.validator.unobtrusive.parse(formElement);
        }
    }

    document.getElementById("addVehicle").addEventListener("click", () => {
        const index = list.querySelectorAll(".contract-vehicle-row").length;
        list.insertAdjacentHTML("beforeend", template.innerHTML.replaceAll("__index__", index));
        reindex();
        update();
    });
    list.addEventListener("click", event => {
        const button = event.target.closest(".remove-vehicle");
        if (!button) return;
        button.closest(".contract-vehicle-row").remove();
        reindex();
        update();
    });
    form.addEventListener("input", update);
    form.addEventListener("change", update);
    update();
})();
