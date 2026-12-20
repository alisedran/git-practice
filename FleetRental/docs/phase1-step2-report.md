# تقرير المرحلة الأولى / الخطوة الثانية

تاريخ التنفيذ: 2026-12-20
نتيجة التحقق: `dotnet build --no-restore` ← نجح (0 أخطاء، 0 تحذيرات).

> لم يُشغَّل التطبيق (`dotnet run` ممنوع)، لذا لم تُختبر تدفقات تسجيل الدخول ولوحة التحكم وإدارة الموظفين فعلياً ضد قاعدة بيانات حقيقية؛ التحقق اقتصر على البناء (ويشمل ترجمة ملفات Razor).

## 1. خدمة سجل التدقيق

- `Services/IAuditService.cs` و`Services/AuditService.cs`.
- تسجّل في `AuditLogs`: معرّف المستخدم واسمه (من سياق الطلب عبر `IHttpContextAccessor`)، نوع العملية (إضافة/تعديل/حذف)، اسم الكيان، رقم السجل، التفاصيل، والتاريخ (UTC).
- مسجَّلة في `Program.cs` كـ `Scoped` مع `AddHttpContextAccessor()`.
- تُستدعى من `AccountController` و`VehiclesController` و`CustomersController`.

## 2. تسجيل الدخول وإدارة الموظفين

- `Controllers/AccountController.cs`:
  - `Login` (GET/POST) و`Logout` و`AccessDenied`: متاحة للجميع (`[AllowAnonymous]`).
  - `Users` و`CreateUser` و`ToggleActive`: `[Authorize(Roles = "Owner")]`.
  - إنشاء الموظف بدور `Employee`، وتفعيل/إيقاف الحساب عبر `LockoutEnd` في Identity؛ لا يمكن إيقاف حساب بدور `Owner`.
- `Controllers/AuditLogsController.cs` (`Owner` فقط): يعرض آخر 200 عملية، ليعمل رابط "سجل التدقيق" في القائمة.
- الواجهات: `Views/Account/` (`Login` صفحة مستقلة RTL، `AccessDenied`، `Users`، `CreateUser`) و`Views/AuditLogs/Index.cshtml`.
- ViewModels في `Models/ViewModels/`: `LoginViewModel`، `CreateEmployeeViewModel`، `EmployeeListItemViewModel`.

## 3. القالب العام ولوحة التحكم

- `Views/Shared/_Layout.cshtml`: `dir="rtl"` و`lang="ar"` و`bootstrap.rtl.min.css`، قائمة متجاوبة، وتُخفى روابط "إدارة الموظفين" و"سجل التدقيق" عن الموظف، مع اسم المستخدم وزر تسجيل الخروج، ورسائل النجاح/الخطأ من `TempData`.
- `Controllers/HomeController.cs` و`Views/Home/Index.cshtml`: بطاقات إحصائية (إجمالي المركبات، المؤجرة، المتاحة، خارج الخدمة، المستحقات المتبقية، المخالفات/الرسوم المعلقة).
  - المجاميع محسوبة داخل استعلامات EF Core (`GroupBy`/`SumAsync`/`CountAsync`) دون جلب الصفوف للذاكرة.
  - المستحقات المتبقية = `AgreedPrice - DownPayment - مجموع الدفعات والخصومات` للعقود السارية، بحد أدنى صفر لكل عقد.
  - المخالفات المعلقة = كل ما حالته غير `Settled`.
  - رادار الوثائق: الاستمارة والفحص الدوري والتأمين؛ أصفر خلال 30 يوماً، وأحمر خلال 7 أيام أو منتهية.
- `Program.cs`: فلتر تفويض عام (`RequireAuthenticatedUser`) يحمي كل الصفحات، مع `[AllowAnonymous]` على الدخول ورفض الصلاحية وصفحة الخطأ.

## 4. إدارة المركبات والعملاء

- `Controllers/VehiclesController.cs` و`Controllers/CustomersController.cs`: عرض/إضافة/تعديل/حذف، وتحقق من تكرار رقم اللوحة ورقم الهوية، وتسجيل كل عملية في `AuditLogs`.
- حذف مركبة أو عميل يمر بصفحة تأكيد مخصصة (`Delete.cshtml`) توضح العواقب (دون `confirm()` المتصفح)، ويُمنع الحذف برسالة توضيحية عند وجود عقود/مخالفات مرتبطة (`DbUpdateException`).
- `VehicleFormViewModel` و`CustomerFormViewModel` ونماذج `_Form.cshtml` مشتركة بين الإضافة والتعديل؛ حقول المبالغ `type="number" step="1"` التزاماً بقاعدة الأعداد الصحيحة.
- الصلاحيات: متاحة للمالك والموظف معاً (ضمن قواعد الموظف المعتمدة).

## 5. إصلاحات أثناء التنفيذ

- تحذير `MVC1004`: تعارض اسم المعامل `model` مع خاصية `Model` (موديل السيارة) في `VehicleFormViewModel`؛ أُعيدت تسمية المعامل إلى `form` في `VehiclesController`.
- أُضيف `[AllowAnonymous]` على `HomeController.Error` حتى لا يمنع الفلتر العام ظهور صفحة الخطأ لمستخدم غير مسجّل.

## 6. ملاحظات مفتوحة

- `Home/Privacy.cshtml` الافتراضية لم تُعدَّل ولم تعد مرتبطة بالقائمة.
- لم تُبنَ بعد شاشات العقود والدفعات والمخالفات وسندات القبض (PDF) وكشف الحساب.
- التسجيل في `AuditLogs` يتم باستدعاء الخدمة يدوياً من كل متحكم، وليس تلقائياً عند `SaveChanges`.
- لم تُنشأ أو تُشغَّل أي migrations.
