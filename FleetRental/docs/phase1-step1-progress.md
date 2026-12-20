# سجل الإنجاز — المرحلة الأولى / الخطوة الأولى

تاريخ التنفيذ: 2026-12-20
نتيجة التحقق: `dotnet build --no-restore` ← نجح (0 أخطاء، 0 تحذيرات).

> لم يُشغَّل التطبيق (`dotnet run` ممنوع)، لذا لم تُجرَّب فعلياً تهيئة قاعدة البيانات ولا إنشاء الأدوار وحساب المدير.

## 1. الحزم المثبتة (`FleetRental/FleetRental.csproj`)

| الحزمة | الإصدار |
|---|---|
| `Microsoft.EntityFrameworkCore.SqlServer` | 10.0.16 |
| `Microsoft.AspNetCore.Identity.EntityFrameworkCore` | 10.0.16 |
| `QuestPDF` | 2026.9.2 |

سبب اختيار 10.0.16: الإصدار 11.0.1 لا يدعم `net10.0`.

## 2. النماذج (`FleetRental/Models/`)

بتعليقات عربية وخصائص تحقق (`DataAnnotations`):

- `Vehicle.cs` — بطاقة المركبة وتواريخ انتهاء الاستمارة والفحص الدوري والتأمين، مع `VehicleStatus`.
- `Customer.cs` — بيانات العميل (الاسم، الهوية، الهاتف).
- `Contract.cs` — العقد: `AgreedPrice` و`DownPayment` والخاصية المحسوبة `InitialBalance`، مع `ContractStatus`.
- `ContractPayment.cs` — الدفعات والخصومات التفاوضية عبر `PaymentType`.
- `VehicleObligation.cs` — المخالفات والرسوم، مع `ObligationType` و`ObligationStatus` (`PendingCustomer` / `PaidByOwner` / `Settled`).
- `AuditLog.cs` — سجل التدقيق.

## 3. سياق البيانات (`FleetRental/Data/FleetRentalDbContext.cs`)

- يرث من `IdentityDbContext<IdentityUser>`.
- المبالغ المالية أعداد صحيحة بدقة `decimal(18,0)` (بدون هلالات)، مع `[WholeAmount]` و`{0:N0}` في النماذج.
- الـ enums تُخزَّن كنص.
- جميع العلاقات `DeleteBehavior.Restrict` (لا حذف متسلسل).
- فهرس فريد على `Vehicle.PlateNumber` و`Customer.NationalId`، وفهرس على `AuditLog.Timestamp`.
- `Contract.InitialBalance` مُتجاهَلة من التخطيط (`Ignore`).

## 4. الإعدادات والتهيئة

- `appsettings.Development.json`: سلسلة الاتصال `DefaultConnection` بقاعدة `FleetRentalDb` على `ALILAP\SQLEXPRESS`. ملف `appsettings.json` بقي دون كلمات مرور.
- `Program.cs`:
  - تسجيل `FleetRentalDbContext` مع SQL Server وASP.NET Core Identity (كلمة المرور 8 أحرف على الأقل).
  - مسار الدخول `/Account/Login` ومسار الرفض `/Account/AccessDenied` (المتحكم لم يُنشأ بعد).
  - إضافة `UseAuthentication()` قبل `UseAuthorization()`.
  - ترخيص QuestPDF Community وتسجيل الخطوط من `wwwroot/fonts` عبر `WebRootPath`.
  - `EnsureCreatedAsync()` عند الإقلاع، ثم إنشاء دوري `Owner` و`Employee`.
  - إنشاء المستخدم `admin` بدور `Owner`: كلمة المرور من `FLEET_ADMIN_PASSWORD`، أو `Admin@123456` في بيئة التطوير فقط. خارج التطوير وبدون المتغير لا يُنشأ الحساب ويُسجَّل تحذير.

## 6. ملاحظات مفتوحة

- الخطوط الموجودة في `wwwroot/fonts` هي `NotoNaskhArabic`، وليس `Cairo` كما في التعليمات؛ يُسجَّل المجلد كاملاً.
- التسجيل التلقائي في `AuditLogs` عند الحفظ لم يُنفَّذ بعد (الجدول فقط).
- لم تُنشأ أو تُشغَّل أي migrations.

---

# المرحلة الأولى / الخطوة الثانية

تاريخ التنفيذ: 2026-12-20
نتيجة التحقق: `dotnet build --no-restore` ← نجح (0 أخطاء، 0 تحذيرات).

## 1. خدمة سجل التدقيق

- [IAuditService.cs](/D:/DeskTop/git-practice/FleetRental/FleetRental/Services/IAuditService.cs) و[AuditService.cs](/D:/DeskTop/git-practice/FleetRental/FleetRental/Services/AuditService.cs): تسجّل تلقائياً (معرّف المستخدم، اسمه من سياق الطلب الحالي عبر `IHttpContextAccessor`، نوع العملية "إضافة/تعديل/حذف"، اسم الكيان، رقم السجل، التفاصيل، والتاريخ UTC) في `AuditLogs`.
- مسجَّلة في `Program.cs` كـ `Scoped`، مع `AddHttpContextAccessor()`.
- تُستدعى من `VehiclesController` و`CustomersController` و`AccountController` عند كل إضافة/تعديل/حذف.

## 2. تسجيل الدخول وإدارة الموظفين

- [AccountController.cs](/D:/DeskTop/git-practice/FleetRental/FleetRental/Controllers/AccountController.cs):
  - `Login` (GET/POST) و`Logout` و`AccessDenied` متاحة للجميع (`[AllowAnonymous]`).
  - `Users` و`CreateUser` و`ToggleActive` محصورة بدور `Owner` عبر `[Authorize(Roles = "Owner")]`.
  - تفعيل/إيقاف الحساب عبر `LockoutEnd` في Identity (لا يمكن إيقاف حساب بدور `Owner`).
- الواجهات: `Views/Account/Login.cshtml` (صفحة مستقلة بلا تخطيط عام)، `AccessDenied.cshtml`، `Users.cshtml`، `CreateUser.cshtml`.
- أُضيف أيضاً [AuditLogsController.cs](/D:/DeskTop/git-practice/FleetRental/FleetRental/Controllers/AuditLogsController.cs) (`Owner` فقط) لعرض آخر 200 عملية من سجل التدقيق.

## 3. القالب العام ولوحة التحكم

- [_Layout.cshtml](/D:/DeskTop/git-practice/FleetRental/FleetRental/Views/Shared/_Layout.cshtml): `dir="rtl"`/`lang="ar"`، `bootstrap.rtl.min.css`، قائمة تنقل متجاوبة تُخفي "إدارة الموظفين" و"سجل التدقيق" عن الموظف، وتعرض اسم المستخدم وزر تسجيل الخروج فقط إذا كان مسجّلاً دخوله.
- [HomeController.cs](/D:/DeskTop/git-practice/FleetRental/FleetRental/Controllers/HomeController.cs): يحسب كل الإحصائيات بأعداد SQL (`GroupBy`/`SumAsync`/`CountAsync`) دون جلب كل الصفوف للذاكرة:
  - إجمالي/مؤجرة/متاحة/خارج الخدمة.
  - إجمالي المستحقات المتبقية على العقود السارية = `AgreedPrice - DownPayment - مجموع الدفعات/الخصومات` (محدودة بصفر كحد أدنى).
  - عدد وقيمة المخالفات/الرسوم غير المسددة بالكامل.
  - رادار تنبيهات الوثائق: يفلتر المركبات التي تنتهي وثائقها خلال 30 يوماً، ويصنّفها "تحذير" (أصفر) أو "حرجة" (أحمر، خلال 7 أيام أو منتهية).
- فلتر تفويض عام (`AuthorizeFilter` + `RequireAuthenticatedUser`) في `Program.cs` يحمي كل الصفحات افتراضياً، مع `[AllowAnonymous]` على صفحات الدخول/رفض الصلاحية/الخطأ.

## 4. إدارة المركبات والعملاء

- [VehiclesController.cs](/D:/DeskTop/git-practice/FleetRental/FleetRental/Controllers/VehiclesController.cs) و[CustomersController.cs](/D:/DeskTop/git-practice/FleetRental/FleetRental/Controllers/CustomersController.cs): عرض/إضافة/تعديل/حذف، مع تحقق من تكرار رقم اللوحة/رقم الهوية، وتسجيل كل عملية في `AuditLogs`.
- حذف المركبة أو العميل يعرض صفحة تأكيد مخصصة (`Delete.cshtml`) توضح العواقب، بدلاً من `confirm()` في المتصفح؛ وفي حال وجود عقود/مخالفات مرتبطة يُمنع الحذف برسالة توضيحية (`DbUpdateException`).
- النماذج تستخدم `VehicleFormViewModel` و`CustomerFormViewModel` (`Models/ViewModels/`)، مع حقول المبالغ `type="number" step="1"` التزاماً بقاعدة الأعداد الصحيحة.

## 5. ملاحظات مفتوحة إضافية

- صفحة `Home/Privacy.cshtml` الافتراضية من القالب لم تُعدَّل ولم تعد مرتبطة بأي رابط في القائمة.
- لم تُبنَ بعد شاشات العقود/الدفعات/المخالفات (خارج نطاق هذه الخطوة).
- لم يُشغَّل التطبيق فعلياً (`dotnet run` ممنوع)، فلم تُختبر تدفقات تسجيل الدخول أو لوحة التحكم مباشرة ضد قاعدة بيانات حقيقية.
