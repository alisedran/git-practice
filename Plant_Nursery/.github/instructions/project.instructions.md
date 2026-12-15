---
applyTo: "**"
---

# Instructions

For all files, follow the general project coding and configuration standards.
Ensure consistent formatting, naming conventions, and adherence to project-specific rules across all code and configuration files.
Follow best practices for code readability, maintainability, and security throughout the project.
Regularly review and update code and configuration files to ensure compliance with evolving project standards and best practices.
Document any deviations from the established standards and provide justifications for such exceptions.

## المشروع والتقنيات

- انا اعمل على تطوير تطبيق لادارة متجري الخاص ببيع النباتات والخدمات للحدائق المنزلية
- جهاز المتجر يعمل بويندوز 10
- نحن دائما نعمل على جهاز التطوير وليس جهاز المتجر
- انا انقل التحديثات بأستخدام فلاش ميموري واطبقها على نسخة التطبيق في المتجر
- تطبيق «مشتل حقول الجنوب» لإدارة عمليات المشتل، بواجهة عربية من اليمين إلى اليسار.
- مشروع التطبيق في `Plant_Nursery/Plant_Nursery.csproj`: ‏ASP.NET Core MVC وRazor وC# على .NET 10، مع CSS وJavaScript دون إطار واجهات منفصل.
- يستخدم Entity Framework Core مع SQL Server وقاعدة `Mashtal`، وASP.NET Core Identity للمستخدمين والأدوار، وQuestPDF للتقارير.
- يدعم الإدخال والتنقل الصوتي عبر واجهة التعرف على الكلام في المتصفح؛ يعتمد توفرها على المتصفح وبيئة التشغيل.

## خريطة الملفات

المسارات التالية نسبية إلى مجلد `Plant_Nursery` الذي يحتوي ملف المشروع:

- `Program.cs`: إعداد الخدمات والمصادقة والمسارات وتهيئة البيانات وتحديث بنية قاعدة البيانات الموجودة عند بدء التشغيل.
- `Controllers/`: تسجيل الدخول، الرئيسية، العمليات، العمليات اليومية، المنتجات، التقارير والمستخدمون.
- `Models/` و`Data/PlantNurseryDbContext.cs`: نماذج التصنيفات والمنتجات والعمليات والورقة اليومية، والصلاحيات وعلاقات قاعدة البيانات وقيودها.
- `Services/`: معالجة حقول المبالغ الفارغة وإنشاء تقارير PDF.
- `Views/`: صفحات Razor؛ القالب المشترك في `Views/Shared/_Layout.cshtml`.
- `wwwroot/css/site.css` و`wwwroot/js/`: التصميم والإدخال والتنقل الصوتي.
- `deployment/`: ملفات إعداد قاعدة البيانات وتثبيت IIS وإزالة إعدادات المدير المؤقتة؛ راجع `deployment/INSTALL.txt` قبل التثبيت.
- `bin/` و`obj/` و`publish/` مخرجات مولدة وليست مصدر التعديلات المعتاد.

## قواعد العمل المهمة

- سجّل بالعربية الطلبات المهمة والتعديلات الأساسية المنفذة، باختصار ودون تفاصيل زائدة أو بيانات حساسة، في `Plant_Nursery/سجل-الطلبات-والتعديلات.md` (بالنسبة لمجلد المستودع).
- احتفظ بالسياق الخاص بهذا المشروع دائما ولا تنسى.
- حافظ على الوظائف والتصميم والصلاحيات القائمة، وافحص تأثير أي تعديل على الشاشات والتقارير وقاعدة البيانات المرتبطة به.
- العمليات تشمل المشتريات والمبيعات والمصروفات والسحوبات والتسديدات. الحذف فيها منطقي، والمبالغ وقيودها محفوظة في نموذج البيانات وقاعدة البيانات.
- «بنك 2» للمبيعات فقط، ويخضع لصلاحية مستقلة؛ لا تكشف قيمه أو تضمّنها في الملخصات والتقارير لمن لا يملك الصلاحية، واحفظ القيم القائمة عند التعديل دون هذه الصلاحية.
- نموذج العمليات اليومية يعرض بيانات اليوم المختار إن وجدت، ويتيح تعديلها؛ الحفظ الناجح يعود للرئيسية. تقبل حقول المبالغ الفارغة دون مطالبة المستخدم بإدخال أصفار.
- حافظ على الواجهات العربية الواضحة والمختصرة، والخطوط المقروءة، والتصاميم المتناسقة والمريحة، وتقليل الحاجة للتمرير حيث أمكن. اعرض رسائل التحقق والأخطاء بالعربية.
- تغييرات قاعدة البيانات تحتاج مراجعة التهيئة في `Program.cs` والقيود في `PlantNurseryDbContext.cs` والتوافق مع البيانات الموجودة. لا تحذف أو تستبدل بيانات أو نسخًا احتياطية دون طلب صريح.
- لا تضع كلمات المرور أو بيانات الاعتماد أو محتويات الإعدادات الحساسة في هذا الملف أو المستودع.

## تفضيلات العمل والسياق

- راجع هذا المرجع وسياق الجلسات السابقة المتاح قبل تكرار البحث أو العمل. حدّث هذا الملف عند تغير بنية المشروع أو الاتفاقات الدائمة، دون تسجيل معلومات حساسة أو تفاصيل مؤقتة.
- نفذ المطلوب مباشرة وبأقل مقاطعة ممكنة، وأجب بإيجاز. نفذ الأوامر الضرورية دون طلب موافقة إضافية عندما تسمح البيئة بذلك، مع الالتزام بالموافقات والقيود الإلزامية، ووضّح العوائق والنتيجة.
- إذا طلب المستخدم إجابة فقط أو طلب عدم التنفيذ، فلا تُجرِ تغييرات. اسأله عند غموض يؤثر في السلوك أو النطاق.
- لا تنشر التغييرات تلقائيًا دون طلب. عند طلب النشر على جهاز التطوير هذا، الوجهة المتفق عليها `C:\inetpub\PlantNursery` على IIS والمنفذ `8080`. جهاز المتجر مستقل؛ راجع إعداداته قبل التثبيت أو التحديث، وفضّل تقليل الجهد عند طلب نشر التعديلات مع الحفاظ على البيانات.
- جهاز المتجر يعمل على ويندوز 10 وعليك الالتزام بذلك عند اعداد ملفات نشر المشروع الى ذلك الجهاز
- عمليات النشر الى جهاز المتجر المستقبلية تحتوي فقط على التعديلات الجديدة، مع الحفاظ على البيانات الموجودة وعدم استبدالها إلا عند الضرورة. 
- تأكد من اختبار التعديلات محليًا قبل نشرها على جهاز المتجر.
- احتفظ بنسخ احتياطية من البيانات قبل أي عملية نشر لضمان إمكانية الاسترجاع عند الحاجة.

## 1. نظرة عامة والتقنيات المستخدمة (Tech Stack)

- **إطار العمل:** ASP.NET Core MVC.
- **قاعدة البيانات:** Microsoft SQL Server.
- **الوصول للبيانات:** Entity Framework Core (Code-First) مع استخدام LINQ.
- **الواجهة الأمامية (Frontend):** Razor Views، Bootstrap 5، و JavaScript / jQuery.
- **اللغة واتجاه التصميم:** الواجهات باللغة العربية وتدعم اتجاه (RTL) بالكامل.

## 2. بنية المشروع والمعمارية (Architecture)

- التزم بنمط **Repository Pattern** و **Service Layer** لفصل منطق العمل (Business Logic) عن المتحكمات (Controllers).
- لا تكتب استعلامات قاعدة البيانات مباشرة داخل الـ Controllers؛ استدعِ الـ Services فقط.
- استخدم **ViewModels** أو **DTOs** لنقل البيانات بين الـ Controllers والـ Views، وتجنب تمرير كيانات قاعدة البيانات (Entities) مباشرة إلى الواجهة.

## 3. قواعد كتابة الكود (Coding Standards)

- **البرمجة غير المتزامنة:** استخدم `async` و `await` مع جميع عمليات قاعدة البيانات والإدخال/الإخراج (مثل `ToListAsync()`، `SaveChangesAsync()`).
- **التسمية:**
  - أسماء الفئات (Classes) والدوال (Methods) بصيغة `PascalCase`.
  - المتغيرات المحلية والبارامترات بصيغة `camelCase`.
  - الواجهات (Interfaces) تبدأ بحرف `I` (مثل `IProductService`).
- **الأمان:**
  - فعّل `[ValidateAntiForgeryToken]` في جميع دوال `POST`.
  - تحقق دائماً من `ModelState.IsValid` قبل حفظ أو تعديل البيانات.
- **التعليقات والردود:** اكتب الشروحات في المحادثة باللغة العربية، واجعل التعليقات البرمجية داخل الكود واضحة ومختصرة.

## 4. قواعد قاعدة البيانات (SQL Server & EF Core)

- استخدم `AsNoTracking()` في استعلامات القراءة فقط (Read-Only) لتحسين الأداء.
- تأكد من إضافة قيود الحقول (مثل `[Required]` و `[MaxLength]`) في الـ Entities قبل إنشاء أي Migration.
- لا تقم بتشغيل أو حذف أي Migration إلا بعد إخباري وتوضيح التغييرات.
- لا تضع اي بيانات او رموز او تصنيفات  داخل الاكواد نهائيا الا بعد موافقتي

## 5. طريقة العمل والتعديل

- عند تعديل أي ملف، حافظ على الأكواد الموجودة ولا تحذف ميزات تعمل مسبقاً إلا إذا طلبت منك ذلك.
- إذا احتجت إلى إضافة حزمة NuGet جديدة، اذكر اسمها والغرض منها أولاً.
- عند إجراء أي تعديل، اختبر التغييرات محليًا قبل رفعها إلى جهاز المتجر.
- احتفظ بسجل للتعديلات التي قمت بها لتسهيل تتبع التغييرات والمراجعة لاحقًا.

## 6. التجارب والنهج البديلة (Forks)

• Respect Core Standards: Even when exploring experimental solutions or alternative implementations in forked sessions, strictly adhere to the project's core architecture, naming conventions, and security rules defined above.
• Isolate Changes: When proposing a new approach or refactoring, clearly state which files will be modified or created before applying edits, keeping experimental code modular and easy to revert.
• Trade-off Analysis: Whenever asked to provide an alternative implementation (e.g., comparing EF Core vs. Dapper, or different caching strategies), briefly highlight the pros, cons, and performance impact specific to our ASP.NET Core and SQL Server stack.
• No Unsolicited Rewrites: Do not alter existing database schemas, migrations, or shared services during experimental tasks unless explicitly instructed.
• Document Experiments: Clearly document any experimental changes, including the rationale, expected outcomes, and potential risks, to facilitate review and decision-making by me.
