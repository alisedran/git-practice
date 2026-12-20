$.extend($.validator.messages, {
    required: "هذا الحقل مطلوب.",
    remote: "يرجى تصحيح هذا الحقل.",
    email: "أدخل بريداً إلكترونياً صحيحاً.",
    url: "أدخل رابطاً صحيحاً.",
    date: "أدخل تاريخاً صحيحاً.",
    dateISO: "أدخل تاريخاً صحيحاً.",
    number: "أدخل رقماً صحيحاً.",
    digits: "أدخل أرقاماً فقط.",
    equalTo: "القيمتان غير متطابقتين.",
    maxlength: $.validator.format("الحد الأقصى {0} حرفاً."),
    minlength: $.validator.format("الحد الأدنى {0} أحرف."),
    rangelength: $.validator.format("أدخل بين {0} و{1} حرفاً."),
    range: $.validator.format("أدخل قيمة بين {0} و{1}."),
    max: $.validator.format("أدخل قيمة لا تتجاوز {0}."),
    min: $.validator.format("أدخل قيمة لا تقل عن {0}."),
    step: $.validator.format("أدخل قيمة بمضاعفات {0}.")
});
