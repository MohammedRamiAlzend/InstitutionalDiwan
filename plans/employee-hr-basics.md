# خطة: رفع موديول الموظفين إلى «HR ابتدائي حقيقي»

> **الحالة:** معتمدة ومنفّذة (2026-11-30). **المراحل 1–6 منفّذة** — راجع «ما نُفِّذ» أسفل كل مرحلة. الخطة تقديرية.

## 1. النطاق

الموديول الحالي (`/api/employees` + `Employee`) سجل موظفين إداري: اسم، رقم وظيفي، قسم، مسمّى نصّي،
بريد/هاتف، حالة نشط/موقوف، وربط بالحساب ومدير القسم. الخطة ترفعه إلى «HR ابتدائي» عبر أربعة محاور:

| المحور | المخرَج |
| --- | --- |
| حقول الموظف | `HireDate` (تاريخ التعيين)، `ContractTypeId` (نوع العقد من كتالوج)، `NationalId` (الرقم الوطني، فريد)، `JobTitleId` (مسمّى من كتالوج) |
| سجل النقل | جدول تاريخي ملحق للقراءة فقط لكل انتقال بين الأقسام (من ← إلى، تاريخ السريان، السبب، من سجّله) |
| الكتالوج المرجعي للمسميات | كتالوجان: `employee-job-titles` و`employee-contract-types` على النمط العام `LookupEntity` |
| الإجازات | نوع إجازة (مدفوعة/غير مدفوعة/مرضية)، استحقاق سنوي بحد أدنى **15 يوم مدفوعة**، وتسجيل الإجازات مع ملخص سنوي (المستحق/المستهلك/المتبقي) |

**خارج النطاق:** الرواتب والبدلات، الحضور والانصراف، دورة الموافقة على الإجازة (Workflow)، التقييم
والترقية، عقود الموظف كمستندات، تسلسل مدير مباشر للموظف. هذه تبقى مراحل لاحقة منفصلة.

## 2. قرارات تصميم مثبَّتة قبل البدء

1. **المسمّى الوظيفي**: لا يُحذف الحقل النصّي `JobTitleAr` لحظةً واحدة. نضيف `JobTitleId` (int، Nullable
   في الترحيل)، نُهاجر القيم الحالية إلى كتالوج `employee-job-titles` بقيم فريدة، نملأ `JobTitleId`،
   ويبقى النصّ كعمود قديم للقراءة فقط حتى المرحلة 6 ثم يُسقط. السبب: كتالوج واحد للمسميات لا يكفي
   لإعادة تسميته لكل الموظفين دون تحقق بصري.
2. **الرقم الوطني**: `string?` بطول ≤ 30، فريد على مستوى الجدول عبر فهرس مفلتر
   (`WHERE NationalId IS NOT NULL`) لأن الصفوف الحالية بلا رقم. لا تشفير على مستوى الحقل في هذه
   المرحلة (SQL Server/TDE إن وُجد)، ويُعامَل كبيان شخصي: يُقصّ في تقارير العرض ولا يُسجَّل في سجلات
   التطبيق.
3. **تاريخ التعيين**: إلزامي في أوامر الإنشاء الجديدة؛ الصفوف الحالية تُملأ بـ`CreatedAt` (تاريخ
   الترحيل) مع ملاحظة في تقرير الترحيل، لأن البديل الأصدق غير متاح. لا يُقبل تاريخ مستقبلي.
4. **سجل النقل**: جدول ملحق فقط (append-only). لا يُعاد كتابة صف ولا يُحذف. `Employee.Update` الحالي
   يغيّر `DepartmentId` بصمت — بعد هذه الخطة أي تغيير قسم يمرّ عبر مسار النقل ويُسجَّل.
5. **الحد الأدنى للإجازات المدفوعة = 15 يوم/سنة**: قيمة افتراضية في إعدادات المؤسسة، وأي تعديل
   (عام أو استحقاق فردي) أقل من 15 يُرفض بخطأ نطاق. الترحيل بين السنوات اختياري وبحدّ أقصى 15 يوم
   (قرار قابل للتعديل قبل تنفيذ المرحلة 4).

## 3. المراحل

كل مرحلة مستقلة قابلة للدمج والتجربة، وتنتهي بـ`dotnet build` + `dotnet test` خضراء، و`npm run build`
+ `npm run lint` إن لمسِت الواجهة، وتحديث README المجلدات المتأثرة و`knowledge.md` وعدد الأكواد في
`Permissions.cs`/`permissions.ts` إن تغيّر.

---

### المرحلة 1 — الكتالوجان المرجعيان ✅ منفّذة (2026-11-30)

**الهدف:** وجود `employee-job-titles` و`employee-contract-types` قابلين للإدارة من `/lookups` قبل ربط
الموظف بهما.

- **Domain:** `JobTitle : LookupEntity` و`ContractType : LookupEntity` في
  `InstitutionalDiwan.Domain/Entities/Identity/IdentityLookups.cs` بنمط `UserScopeType` (ثوابت Ids +
  `Create`).
- **Infrastructure:** سجلّان في `LookupCatalog.Definitions` (`LookupRepository.cs`)، وسيدران
  `JobTitleSeeder` و`ContractTypeSeeder` فوق `LookupSeederBase` بترتيب قبل `EmployeeSeeder`، وDbSet.
- **الترحيل:** `Add_Employee_Lookups` — جدولا الكتالوجين فقط (البيانات تُبذر عند الإقلاع، لا داخل
  الترحيل، كما في بقية الكتالوجات).
- **الواجهة:** لا شاشة جديدة؛ الكتالوجان يظهران تلقائياً في `/lookups` و`shared/config/lookupCatalogs.ts`
  (التسميات العربية).
- **الاختبارات:** اختبارا سيدر (Ids ثابتة، idempotent)، `LookupHandlerTests` لسرد الكتالوجين، وتحديث
  `ExportSettingsPackageQueryTests`/`SettingsPackageSampleTests` لعدد الكتالوجات ووجود المفتاحين في
  الحزمة.
- **القبول:** `GET /api/lookups/employee-job-titles` يعيد منتجات مزروعة، وإضافة/تسمية/تعطيل تعمل عبر
  `LOOKUP_MANAGE`.

---

### المرحلة 2 — حقول الموظف وربط المسمّى ✅ منفّذة (2026-11-30)

**الهدف:** `HireDate` + `ContractTypeId` + `NationalId` + `JobTitleId` على الموظف، وتعبئة المسمّى
الموجود من النصّ الحر.

- **Domain:** `Employee.Create`/`Update` يستقبلان الحقول الجديدة؛ تحقّق: `HireDate` ليس فارغاً ولا في
  المستقبل، `NationalId` بعد تطبيع (أرقام لاتينية فقط) وبطول 5..30، `JobTitleId`/`ContractTypeId`
  موجبان إن وُجدا، وأخطاء جديدة في `DomainErrors.Identity`:
  `EmployeeHireDateInvalid`, `EmployeeNationalIdInvalid`, `EmployeeNationalIdTaken`,
  `EmployeeJobTitleInvalid`, `EmployeeContractTypeInvalid`.
- **Application:** أوامر Create/Update + Validators (أطوال وقيم) + Handler يتحقق أن مفتاح الكتالوج
  نشط وموجود عبر `ILookupRepository`، و`EmployeeResponse` يحمل الحقول الأربعة **والأسماء العربية**
  (`jobTitleAr`, `contractTypeAr`) لتفادي N+1 في الشبكة.
- **Server:** `CreateEmployeeRequest`/`UpdateEmployeeRequest` + توثيق OpenAPI كامل لكل حقل جديد
  (وإلا يفشل `OpenApiDocumentationTests`).
- **الترحيل:** `Add_Employee_Hr_Fields` — أربعة أعمدة، فهرس مفلتر فريد على `NationalId`، وSQL تعبئة:
  `HireDate = CreatedAt`، وإنشاء صفوف كتالوج للمسميات النصّية المتمايزة ثم مطابقة `JobTitleId`
  (السكربت في الترحيل نفسه ليكون قابلاً للتكرار على أي بيئة).
- **الواجهة:** `entities/employee/model/types.ts`؛ `EmployeeFormDialog` (منتقي تاريخ، منتقيا كتالوج،
  حقل الرقم الوطني داخل `dir="ltr"`، ورسائل Zod عربية مطابقة لحدود الخادم)؛ أعمدة جديدة في
  `EmployeesTable` قابلة للإخفاء عبر `diwan.table.employees-table.columns.v1`؛ إظهار الحقول في
  `DepartmentEmployeeDetailDialog`.
- **الاختبارات:** Domain (تاريخ مستقبلي، رقم غير صالح)، Validators، Handlers (كتالوج غير موجود/معطّل،
  رقم مكرر ⇒ `EmployeeNationalIdTaken`)، اختبار ترحيل تعبئة، `CreateEmployeeCommandHandlerTests` و
  `UpdateEmployeeCommandHandlerTests` محدَّثة، وOpenAPI.
- **القبول:** إنشاء موظف بالحقول الأربعة ينجح، ورقم وطني مكرر يُرفض برسالة عربية، والشبكة تعرض
  الأعمدة الجديدة.

---

### المرحلة 3 — سجل النقل التاريخي ✅ منفّذة (2026-11-30)

**الهدف:** كل انتقال بين أقسام له صفّ تاريخي دائم، مع أول صف عند التعيين.

- **Domain:** كيان جديد `EmployeeTransfer` (`Guid EmployeeTransferId`, `EmployeeId`,
  `FromDepartmentId?`, `ToDepartmentId`, `EffectiveDate`, `Reason?` ≤ 500, `RecordedByUserId?`,
  `CreatedAt`) لا يملك أي عملية تعديل؛ و`Employee.TransferDepartment` يُبقي الحالة الحالية فقط،
  والتاريخ يُكتب في الـHandler. خطأ `Identity.EmployeeTransferSameDepartment` عند النقل إلى القسم
  نفسه.
- **Application:** `CreateEmployeeCommandHandler` يكتب صف «تعيين» (`FromDepartmentId = null`) في نفس
  المعاملة؛ `UpdateEmployeeCommandHandler` يكتب صف نقل عند تغيّر القسم فقط؛ أمر جديد
  `TransferEmployeeCommand` (+Validator) وتاريخ سريان وسبب اختياري؛ استعلام
  `GetEmployeeTransfersQuery` يعيد القائمة مرتبة تنازلياً بتاريخ السريان.
- **Server:** `GET /api/employees/{id}/transfers` و`POST /api/employees/{id}/transfer` تحت
  `EMPLOYEE_MANAGE` مع توثيق OpenAPI.
- **الترحيل:** `Add_Employee_Transfers` — الجدول + فهارس `(EmployeeId, EffectiveDate)`؛ تعبئة صف تعيين
  واحد لكل موظف موجود بتاريخ `HireDate` (أو `CreatedAt`).
- **الواجهة:** تبويب «سجل النقل» في نافذة تفاصيل الموظف (شبكة مصغّرة أو خط زمني بالتواريخ LTR
  والأقسام بالعربية) وزر «نقل» في قائمة صف الموظف. `features/employee-manage` يضمّ طفرة النقل
  ويبطل `employeeKeys` (بما فيها المفاتيح الجديدة لسجل النقل).
- **الاختبارات:** كيان (لا تعديل بعد الإنشاء)، Handler (صف واحد لكل تغيير قسم، ولا صف عند عدم التغيير،
  ونفس القسم مرفوض)، ترتيب القراءة، تكامل الترحيل، OpenAPI.
- **القبول:** تعديل قسم موظف من الواجهة يُنشئ صفاً يظهر فوراً في «سجل النقل» بالنقل السابق واللاحق.

---

### المرحلة 4 — الإجازات والاستحقاق السنوي (الحد الأدنى 15 يوماً) ✅ منفّذة (2026-11-30)

**الهدف:** تسجيل إجازات الموظف واستعراض ملخصها السنوي، مع حد أدنى مضمون للإجازة المدفوعة.

- **Domain:**
  - `LeaveType : LookupEntity` مع عمود إضافي `IsPaid` (نمط `DepartmentType.HierarchyLevelOrder`)،
    وكتالوج `leave-types` + `LeaveTypeSeeder` (مدفوعة=1، غير مدفوعة=2، مرضية=3).
  - `EmployeeLeave` (`Guid`, `EmployeeId`, `LeaveTypeId`, `StartDate`, `EndDate`, `Days`,
    `Note?` ≤ 500, `CreatedAt`): الأيام تُحسب شاملة الطرفين، `EndDate >= StartDate`، ورفض التداخل مع
    إجازة أخرى لنفس الموظف: `Identity.LeaveDateRangeInvalid`, `Identity.LeaveOverlaps`.
  - `Employee.PaidLeaveOverride?` (int?) — استحقاق فردي اختياري لا يقل عن 15:
    `Identity.PaidLeaveBelowMinimum` (القيمة في الخطأ 15).
  - `InstitutionSetting.DefaultAnnualPaidLeaveDays` بقيمة افتراضية **15** ونفس الحد الأدنى،
    مع `Identity.PaidLeaveMinimumInvalid`.
- **Application:** أوامر `RecordEmployeeLeaveCommand`, `DeleteEmployeeLeaveCommand`؛ استعلامات
  `ListEmployeeLeavesQuery` و`GetEmployeeLeaveSummaryQuery(employeeId, year)` تعيد
  `entitledDays`, `usedPaidDays`, `remainingPaidDays`, `unpaidDays`, `carriedOverDays?`, وقائمة
  الإجازات في السنة. قواعد: مجموع الأيام المدفوعة في السنة لا يتجاوز المستحق إلا إذا كان الاستحقاق
  الفردي أعلى (وإلا `Identity.PaidLeaveExceeded`)، وتُحسب السنة بالتقويم المحلي للمؤسسة
  (`DefaultTimezone`).
- **Server:** `GET/POST /api/employees/{id}/leaves`، `DELETE /api/employees/{id}/leaves/{leaveId}`،
  `GET /api/employees/{id}/leaves/summary?year=`، وحقل الاستحقاق في `PUT /api/institution-settings`،
  كلها موثّقة OpenAPI.
- **الترحيل:** `Add_Employee_Leaves` — جدول `EmployeeLeaves`، عمود `PaidLeaveOverride`، عمود
  `DefaultAnnualPaidLeaveDays` بقيمة افتراضية 15 (مع `DEFAULT 15` على مستوى SQL للصفوف القائمة)،
  وكتالوج `LeaveTypes` ببياناته المزروعة.
- **الواجهة:** تبويب «الإجازات» في تفاصيل الموظف: منتقي سنة، بطاقات (المستحق/المستهلك/المتبقي)،
  وجدول الإجازات مع إضافة وحذف؛ حقل «الحد الأدنى للإجازات المدفوعة» في `/institution-settings`؛
  عمود «إجازات السنة» اختياري في `EmployeesTable`.
- **الاختبارات:** Domain (تداخل، مدى معكوس، استحقاق < 15)، حساب الملخص عبر حدود السنة، تجاوز المستحق،
  Handler مع اختلاف الاستحقاق الفردي عن العام، إعدادات المؤسسة، ترحيل القيمة الافتراضية 15، OpenAPI.
- **القبول:** موظف جديد يظهر له مستحق 15 يوماً، وتسجيل إجازة مدفوعة 5 أيام يعرض «مستهلك 5 / متبقٍ 10»،
  ومحاولة ضبط استحقاق 10 أيام تُرفض.

---

**ما نُفِّذ (2026-11-30):** كل ما سبق، مع هذه الفروق:

- `PaidLeavePolicy.MinimumPaidDays = 15` في `Domain/Common` يستخدمه الإعداد العام والاستحقاق الفردي
  والـValidators الثلاثة.
- الإجازة يجب أن تقع داخل **سنة ميلادية واحدة** (بحسب `DefaultTimezone`)، وإلا
  `Identity.LeaveDateRangeInvalid`؛ لذلك أُسقط `carriedOverDays` (لا ترحيل بين السنوات، ويُوثَّق).
- الملخص يعيد `year`, `entitledDays`, `usedPaidDays`, `remainingPaidDays`, `unpaidDays` وقائمة
  إجازات السنة؛ غير المدفوعة = مجموع أيام الأنواع غير المدفوعة، لا تُخصم من الاستحقاق.
- كتالوج `leave-types` يُدار من `/api/lookups`؛ أي نوع يُضاف منه يكون **غير مدفوع** (`IsPaid = false`)
  حتى يُضبط في قاعدة البيانات، والأنواع الثلاثة المزروعة تحمل القيم الصحيحة.
- لم يُضَف عمود «إجازات السنة» إلى `EmployeesTable` (يتطلب استعلاماً مجمّعاً جديداً) ولا حقل الاستحقاق
  الفردي إلى نموذج الموظف؛ يُضبط `paidLeaveOverride` عبر `PUT /api/employees/{id}` فقط ويعرضه الملخص.
- الترحيل `20261130074636_Add_Employee_Leaves` يضيف الجدولين والعمودين (بقيمة افتراضية 15)، والبيانات
  تُبذر عند الإقلاع كما في بقية الكتالوجات.

---

### المرحلة 5 — صلاحية القراءة والواجهة الموحّدة ✅ منفّذة (2026-11-30)

**الهدف:** فصل القراءة عن الإدارة، وتجميع الحقول الجديدة في مكان واحد.

- **Permissions:** `EMPLOYEE_VIEW` جديد (يصبح العدد 27) في `Permissions.cs`، مزروعاً إلى الكتالوجات
  والأدوار المناسبة، معكوساً في `permissions.ts`، وفي `knowledge.md`. قراءات `/api/employees`
  وتوابعها (`transfers`, `leaves`, `summary`) تنتقل إلى `EMPLOYEE_VIEW` والكتابة تبقى
  `EMPLOYEE_MANAGE`؛ روستر الموظفين في شجرة الأقسام يستخدم `EMPLOYEE_VIEW`.
- **الواجهة:** إعادة تنظيم تفاصيل الموظف في نافذة واحدة بثلاثة تبويبات (بيانات / سجل النقل / الإجازات)
  بدل ثلاث نقاط دخول، مع `RequirePermission` على مستوى الزر لا الصفحة؛ دليل `EmployeePicker` يبقى على
  `EMPLOYEE_VIEW`.
- **الاختبارات:** `PermissionSeederTests` (27)، `JwtSecurityPipelineTests` (403 لقراءة بلا الصلاحية
  و200 بها)، واختبارات الصفحة/الحوار الحالية.
- **القبول:** مستخدم بصلاحية قراءة فقط يرى الموظفين وسجلّهم وإجازاتهم ولا يرى أزرار الإنشاء/التعديل.

---

**ما نُفِّذ (2026-11-30):**

- `EMPLOYEE_VIEW` في `Permissions.cs` (`All` صار 27)، مزروعاً في الكتالوج و`ADMIN` فقط (29 منحة)،
  ومنعكساً في `permissions.ts`. `SUPER_ADMIN` يحصل عليه تلقائياً عبر `Permissions.All`.
- `EmployeesController`: `[Authorize]` على الصنف، والقراءات (`List`, `GetById`, `ListTransfers`,
  `ListLeaves`, `GetLeaveSummary`) على `EMPLOYEE_VIEW`، وكل كتابة على `EMPLOYEE_MANAGE`.
  `identity-options` (الأقسام والموظفون) تقبل `EMPLOYEE_VIEW` أيضاً، فلا يحتاج القارئ إدارة الموظفين.
- الواجهة: `/employees` والقائمة والقائمة الجانبية على `EMPLOYEE_VIEW`، وأزرار الإنشاء/التعديل/النقل/
  الإيقاف وقائمة الصف تُخفى بدونه. تفاصيل الموظف في الشجرة صارت ثلاثة تبويبات (البيانات / سجل النقل /
  الإجازات) ببوابة `EMPLOYEE_VIEW`، وأزرار الإجازات (`RecordEmployeeLeaveDialog` والحذف) ببوابة
  `EMPLOYEE_MANAGE`. منتقي الموظف في نماذج الأقسام/الإعدادات على `EMPLOYEE_VIEW`.
- الاختبارات: `EmployeesControllerPermissionsTests` (قراءات/كتابات)، `PermissionSeederTests` (27)،
  `RoleSeederTests` (25 منحة لـ`ADMIN` و29 إجمالاً)، `SeedingPipelineTests`، وتحديث عدّاد
  `PermissionAuthorizationHandlerTests`.
- القبول لم يُجرَّب بمستخدم قراءة فقط على API حيّ/متصفح؛ البناء والاختبارات فقط.

---

### المرحلة 6 — إسقاط العمود القديم والتوثيق والحزمة ✅ منفّذة (2026-11-30)

- **الترحيل:** `Drop_Employee_Legacy_JobTitle` بعد التأكد أن كل صف له `JobTitleId` (استعلام تحقّق
  يفشل الترحيل إن وجد NULL)، ثم إزالة `JobTitleAr` من الكيان والاستجابات.
- **حزمة الإعدادات:** `SettingsPackage`/`ExportSettingsPackageQuery`/`SettingsImportPlanner` تحمل
  الحقول الأربعة والإجازات (أو الاستحقاق فقط كإعداد) والكتالوجين الجديدين؛ تحديث
  `examples/settings-package.sample.json` و`SettingsPackageSampleTests`.
- **الوثائق:** README لكل مجلد لُمس (`Features/Identity/Employees`، `Entities/Identity`،
  `Persistence/Seed`، `Controllers`، `Contracts/Identity`، وواجهات `entities/employee`،
  `features/employee-manage`، `widgets/employees-table`، `pages/employees`)، وسجل تغييرات الجذر،
  و`knowledge.md`، و`errorMessages.ts`، و`shared/config` للكتالوجات الجديدة.
- **الاختبارات:** تشغيل المجموعة كاملة + `npm run build` + `npm run lint`، وتجربة حيّة على API:
  إنشاء موظف، نقل، إجازة، ملخص سنة، وحزمة تصدير/استيراد.

**ما نُفِّذ (2026-11-30):**

- أُزيل `JobTitleAr` من `Employee` (الخاصية ومعاملات `Create`/`Update`، ومن معاملات `TransferDepartment`),
  ومن `CreateEmployeeCommand`/`UpdateEmployeeCommand` ومُحقِّقاتهما، ومن `EmployeeResponse` وطلبات
  الخادم وتوثيق `EmployeesController`، ومن `IdentityConfigurations`.
- ترحيل `20261130083551_Drop_Employee_Legacy_JobTitle`: حَرَس SQL يفشل (`THROW 50000`) إذا بقي صف
  فيه `JobTitleAr` غير فارغ بلا `JobTitleId`، ثم `DropColumn` (و`Down` يعيد العمود).
- `EmployeeSeeder` لم يعد يكتب نصّاً حرّاً: كل مسمّى تجريبي يُحلّ إلى معرّف من كتالوج
  `EMPLOYEE_JOB_TITLES` عبر خريطة صريحة، واختبارات السيدر تزرع `JobTitleSeeder`/`ContractTypeSeeder`
  قبله.
- `SettingsPackage`/`ExportSettingsPackageQuery` لم يعودا يحملان `jobTitleAr`، وحُدِّث
  `examples/settings-package.sample.json`. (باقي حقول الحزمة الأربعة والإجازات كانت في المراحل 2–4.)
- الواجهة: أُزيل `jobTitleAr` من أنواع `entities/employee` و`features/employee-manage`، ومن النموذج،
  وصار عرض المسمّى يعتمد `jobTitleNameAr` وحده في الشبكة وقائمة القسم وبطاقة الموظف وبطاقة المدير.
- الفحوص: `dotnet build` ✅، `dotnet test` **1445/1445** ✅، `npm run build` ✅، `npm run lint` ✅.
- **لم يُجرَّب:** تطبيق الترحيل على قاعدة SQL Server حقيقية، ولا تجربة API حيّة (إنشاء/نقل/إجازة/
  تصدير-استيراد)، ولا فحص بصري.

## 4. المخاطر وملاحظات التنفيذ

| الخطر | التخفيف |
| --- | --- |
| `Employee` يُصدَّر في حزمة إعدادات المؤسسة | أي حقل جديد يجب أن يدخل `SettingsPackage` في نفس المرحلة، وإلا كُسر الاستيراد |
| نقل القسم يُكتب حالياً بصمت من شاشة التعديل | إلزام الكتابة عبر مسار النقل في نفس الـHandler، مع اختبار يمنع صفاً مفقوداً |
| حد 15 يوماً في مكانين (عام وفردي) | ثابت واحد `PaidLeavePolicy.MinimumPaidDays = 15` في Domain يستخدمه الاثنان والواجهة |
| تعطيل مسمّى وظيفي مستخدم | `LookupRepository.IsInUseAsync` يعيد 409 تلقائياً بعد إضافة FK؛ يُختبر صراحةً |
| الرقم الوطني كبيان شخصي | فريد + لا يُسجَّل في السجلات + يُقصّ في التصدير خارج حزمة الإعدادات |
| جداول جديدة داخل معاملة أوامر موجودة | اختبارات تكامل واحدة لكل أمر (موظف + نقل/إجازة) لضمان الذرّية |

## 5. ترتيب الاعتماد

1 → 2 (المسمّى والكتالوجات)، 2 → 3 (تاريخ التعيين يُعبَّأ في سجل النقل)، 2 → 4 (الاستحقاق على الموظف)،
4 → 5 (الصلاحية تغطي المسارات الجديدة)، ثم 6.
