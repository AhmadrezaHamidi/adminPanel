using Admin.Api.Presentation.Attributes;
using IdentityService.Application.Contracts.UserManagement;
using IdentityService.Domain.Authorization;
using OmidBank.Common.Base.Shared;
using Swashbuckle.AspNetCore.Annotations;

namespace Admin.Api.Controllers.V2.PanelUserManagement;

/// <summary>
/// مدیریت کاربران پنل — چهار تب طرح Figma + ماتریس دسترسی + لاگ امنیتی.
///   Accesses   → کاتالوگ مجوزها
///   Roles      → نقش‌ها (Kind = 0)
///   Groups     → گروه‌ها (Kind = 1)
///   PanelUsers → کاربران پنل
///
/// همهٔ Endpointها: کوکی معتبر + کلید مجوز. 401 = نشست نامعتبر، 403 = بدون مجوز.
/// Id و Kind از مسیر می‌آیند و در بدنه نیستند ([JsonIgnore] در قرارداد).
/// </summary>
[Route("PanelUserManagement")]   // مسیر جدا تا UserManagementController فعلی پروژه دست‌نخورده بماند
[ApiVersion("2")]
[Produces("application/json")]
[AuthenticationUserAdminByCookie]   // ⚠ اگر این Attribute روی کلاس مجاز نیست (خطای CS0592)، آن را بالای هر متد بگذار
[ProducesResponseType(StatusCodes.Status401Unauthorized)]
[ProducesResponseType(StatusCodes.Status403Forbidden)]
public class PanelUserManagementController : BaseIdentityApplicationApi
{
    private const string TagAccesses = "مدیریت کاربران — دسترسی‌ها";
    private const string TagRoles = "مدیریت کاربران — نقش‌ها";
    private const string TagGroups = "مدیریت کاربران — گروه‌ها";
    private const string TagUsers = "مدیریت کاربران — کاربران پنل";
    private const string TagAudit = "مدیریت کاربران — لاگ امنیتی";

    // ════════════════════════ تب ۱: دسترسی‌ها ════════════════════════

    [HttpGet("Accesses")]
    [RequirePermission(AdminPermissionKeys.PermissionsRead)]
    [SwaggerOperation(OperationId = "Permissions_Search", Summary = "جستجوی مجوزها", Tags = new[] { TagAccesses })]
    [SwaggerResponse(StatusCodes.Status200OK, null, typeof(BaseMessageResponse<PagedResponse<PermissionListItemDto>>))]
    public async Task<IActionResult> SearchPermissions([FromQuery] SearchPermissionsQuery query, CancellationToken ct)
        => BaseResult(await _mediator.Send(query, ct));

    [HttpGet("Accesses/Tree")]
    [RequirePermission(AdminPermissionKeys.PermissionsRead, AdminPermissionKeys.RolesRead, AdminPermissionKeys.UsersRead)]
    [SwaggerOperation(OperationId = "Permissions_Tree", Summary = "درخت کامل مجوزها",
        Description = "برای فرم چک‌باکسی نقش و کاربر؛ بدون صفحه‌بندی.", Tags = new[] { TagAccesses })]
    [SwaggerResponse(StatusCodes.Status200OK, null, typeof(BaseMessageResponse<IReadOnlyList<PermissionTreeNodeDto>>))]
    public async Task<IActionResult> GetPermissionTree([FromQuery] GetPermissionTreeQuery query, CancellationToken ct)
        => BaseResult(await _mediator.Send(query, ct));

    [HttpGet("Accesses/{id:int}")]
    [RequirePermission(AdminPermissionKeys.PermissionsRead)]
    [SwaggerOperation(OperationId = "Permissions_Get", Summary = "جزئیات مجوز", Tags = new[] { TagAccesses })]
    [SwaggerResponse(StatusCodes.Status200OK, null, typeof(BaseMessageResponse<PermissionDetailsDto>))]
    [SwaggerResponse(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetPermission(int id, CancellationToken ct)
        => BaseResult(await _mediator.Send(new GetPermissionQuery(id), ct));

    [HttpPut("Accesses/{id:int}")]
    [RequirePermission(AdminPermissionKeys.PermissionsWrite)]
    [SwaggerOperation(OperationId = "Permissions_Update", Summary = "ویرایش نمایشی مجوز",
        Description = "فقط عنوان، توضیح، ترتیب و فعال‌بودن. کلید قابل تغییر نیست. " +
                      "غیرفعال‌سازی، دسترسی همهٔ دارندگان را فوراً قطع می‌کند.", Tags = new[] { TagAccesses })]
    [SwaggerResponse(StatusCodes.Status200OK, null, typeof(BaseMessageResponse<PermissionDetailsDto>))]
    public async Task<IActionResult> UpdatePermission(int id, [FromBody] UpdatePermissionCommand command, CancellationToken ct)
        => BaseResult(await _mediator.Send(command with { Id = id }, ct));

    // ❌ POST Accesses حذف شد: مجوزها با Seed ساخته می‌شوند چون کد باید کلیدشان را بشناسد.

    // ════════════════════════ تب ۲: نقش‌ها ════════════════════════

    [HttpGet("Roles")]
    [RequirePermission(AdminPermissionKeys.RolesRead)]
    [SwaggerOperation(OperationId = "Roles_Search", Summary = "جستجوی نقش‌ها", Tags = new[] { TagRoles })]
    [SwaggerResponse(StatusCodes.Status200OK, null, typeof(BaseMessageResponse<PagedResponse<RoleListItemDto>>))]
    public async Task<IActionResult> SearchRoles([FromQuery] SearchRolesQuery query, CancellationToken ct)
        => BaseResult(await _mediator.Send(query with { Kind = PanelRoleKind.Role }, ct));

    [HttpGet("Roles/{id:int}")]
    [RequirePermission(AdminPermissionKeys.RolesRead)]
    [SwaggerOperation(OperationId = "Roles_Get", Summary = "جزئیات نقش (به‌همراه شناسهٔ مجوزها و RowVersion)", Tags = new[] { TagRoles })]
    [SwaggerResponse(StatusCodes.Status200OK, null, typeof(BaseMessageResponse<RoleDetailsDto>))]
    [SwaggerResponse(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetRole(int id, CancellationToken ct)
        => BaseResult(await _mediator.Send(new GetRoleQuery { Id = id, Kind = PanelRoleKind.Role }, ct));

    [HttpPost("Roles")]
    [RequirePermission(AdminPermissionKeys.RolesWrite)]
    [SwaggerOperation(OperationId = "Roles_Create", Summary = "ایجاد نقش", Tags = new[] { TagRoles })]
    [SwaggerResponse(StatusCodes.Status200OK, null, typeof(BaseMessageResponse<RoleDetailsDto>))]
    [SwaggerResponse(StatusCodes.Status409Conflict, "نام تکراری")]
    public async Task<IActionResult> CreateRole([FromBody] CreateRoleCommand command, CancellationToken ct)
        => BaseResult(await _mediator.Send(command with { Kind = PanelRoleKind.Role }, ct));

    [HttpPut("Roles/{id:int}")]
    [RequirePermission(AdminPermissionKeys.RolesWrite)]
    [SwaggerOperation(OperationId = "Roles_Update", Summary = "ویرایش اطلاعات نقش",
        Description = "RowVersion از Roles_Get. اگر هم‌زمان شخص دیگری تغییر داده باشد 409 برمی‌گردد.", Tags = new[] { TagRoles })]
    [SwaggerResponse(StatusCodes.Status200OK, null, typeof(BaseMessageResponse<RoleDetailsDto>))]
    [SwaggerResponse(StatusCodes.Status409Conflict, "تغییر هم‌زمان یا نام تکراری")]
    public async Task<IActionResult> UpdateRole(int id, [FromBody] UpdateRoleCommand command, CancellationToken ct)
        => BaseResult(await _mediator.Send(command with { Id = id, Kind = PanelRoleKind.Role }, ct));

    [HttpPut("Roles/{id:int}/Permissions")]
    [RequirePermission(AdminPermissionKeys.RolesWrite)]
    [SwaggerOperation(OperationId = "Roles_SetPermissions", Summary = "تعیین مجوزهای نقش (چک‌باکس‌ها)",
        Description = "جایگزینی کامل. همهٔ کاربرانِ این نقش فوراً از سامانه خارج می‌شوند.", Tags = new[] { TagRoles })]
    [SwaggerResponse(StatusCodes.Status200OK, null, typeof(BaseMessageResponse<RoleDetailsDto>))]
    [SwaggerResponse(StatusCodes.Status409Conflict, "تغییر هم‌زمان")]
    public async Task<IActionResult> UpdateRolePermissions(int id, [FromBody] UpdateRolePermissionsCommand command, CancellationToken ct)
        => BaseResult(await _mediator.Send(command with { Id = id, Kind = PanelRoleKind.Role }, ct));

    [HttpPut("Roles/{id:int}/Active")]
    [RequirePermission(AdminPermissionKeys.RolesWrite)]
    [SwaggerOperation(OperationId = "Roles_SetActive", Summary = "فعال/غیرفعال کردن نقش",
        Description = "نقش سیستمی قابل غیرفعال‌سازی نیست. کاربران نقش فوراً خارج می‌شوند.", Tags = new[] { TagRoles })]
    [SwaggerResponse(StatusCodes.Status200OK, null, typeof(BaseMessageResponse<bool>))]
    public async Task<IActionResult> SetRoleActive(int id, [FromBody] SetRoleActiveCommand command, CancellationToken ct)
        => BaseResult(await _mediator.Send(command with { Id = id, Kind = PanelRoleKind.Role }, ct));

    [HttpGet("AccessMatrix")]
    [RequirePermission(AdminPermissionKeys.RolesRead, AdminPermissionKeys.GroupsRead)]
    [SwaggerOperation(OperationId = "Roles_AccessMatrix", Summary = "ماتریس نقش × مجوز (فقط خواندنی)", Tags = new[] { TagRoles })]
    [SwaggerResponse(StatusCodes.Status200OK, null, typeof(BaseMessageResponse<AccessMatrixDto>))]
    public async Task<IActionResult> GetAccessMatrix([FromQuery] GetAccessMatrixQuery query, CancellationToken ct)
        => BaseResult(await _mediator.Send(query, ct));

    [HttpPut("AccessMatrix")]
    [RequirePermission(AdminPermissionKeys.RolesWrite)]
    [SwaggerOperation(OperationId = "Roles_AccessMatrixSave", Summary = "ذخیرهٔ گروهی ماتریس نقش × مجوز",
        Description = "دکمهٔ «ذخیرهٔ دسترسی نقش‌ها». فقط نقش‌های تغییرکرده را با فهرست کامل مجوزها و RowVersion بفرست. " +
                      "همه یا هیچ؛ کاربران نقش‌های تغییرکرده در درخواست بعدی 401 می‌گیرند.", Tags = new[] { TagRoles })]
    [SwaggerResponse(StatusCodes.Status200OK, null, typeof(BaseMessageResponse<AccessMatrixDto>))]
    public async Task<IActionResult> SaveAccessMatrix([FromBody] UpdateAccessMatrixCommand command, CancellationToken ct)
        => BaseResult(await _mediator.Send(command with { Kind = PanelRoleKind.Role }, ct));

    // ════════════════════════ تب ۳: گروه‌ها ════════════════════════
    // ⚠ تصمیم D1 (معنای گروه) باز است؛ فعلاً دقیقاً مثل نقش.

    [HttpGet("Groups")]
    [RequirePermission(AdminPermissionKeys.GroupsRead)]
    [SwaggerOperation(OperationId = "Groups_Search", Summary = "جستجوی گروه‌ها", Tags = new[] { TagGroups })]
    [SwaggerResponse(StatusCodes.Status200OK, null, typeof(BaseMessageResponse<PagedResponse<RoleListItemDto>>))]
    public async Task<IActionResult> SearchGroups([FromQuery] SearchRolesQuery query, CancellationToken ct)
        => BaseResult(await _mediator.Send(query with { Kind = PanelRoleKind.Group }, ct));

    [HttpGet("Groups/{id:int}")]
    [RequirePermission(AdminPermissionKeys.GroupsRead)]
    [SwaggerOperation(OperationId = "Groups_Get", Summary = "جزئیات گروه", Tags = new[] { TagGroups })]
    [SwaggerResponse(StatusCodes.Status200OK, null, typeof(BaseMessageResponse<RoleDetailsDto>))]
    [SwaggerResponse(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetGroup(int id, CancellationToken ct)
        => BaseResult(await _mediator.Send(new GetRoleQuery { Id = id, Kind = PanelRoleKind.Group }, ct));

    [HttpPost("Groups")]
    [RequirePermission(AdminPermissionKeys.GroupsWrite)]
    [SwaggerOperation(OperationId = "Groups_Create", Summary = "ایجاد گروه", Tags = new[] { TagGroups })]
    [SwaggerResponse(StatusCodes.Status200OK, null, typeof(BaseMessageResponse<RoleDetailsDto>))]
    public async Task<IActionResult> CreateGroup([FromBody] CreateRoleCommand command, CancellationToken ct)
        => BaseResult(await _mediator.Send(command with { Kind = PanelRoleKind.Group }, ct));

    [HttpPut("Groups/{id:int}")]
    [RequirePermission(AdminPermissionKeys.GroupsWrite)]
    [SwaggerOperation(OperationId = "Groups_Update", Summary = "ویرایش اطلاعات گروه", Tags = new[] { TagGroups })]
    [SwaggerResponse(StatusCodes.Status200OK, null, typeof(BaseMessageResponse<RoleDetailsDto>))]
    [SwaggerResponse(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> UpdateGroup(int id, [FromBody] UpdateRoleCommand command, CancellationToken ct)
        => BaseResult(await _mediator.Send(command with { Id = id, Kind = PanelRoleKind.Group }, ct));

    [HttpPut("Groups/{id:int}/Permissions")]
    [RequirePermission(AdminPermissionKeys.GroupsWrite)]
    [SwaggerOperation(OperationId = "Groups_SetPermissions", Summary = "تعیین مجوزهای گروه",
        Description = "جایگزینی کامل. اعضای گروه فوراً خارج می‌شوند.", Tags = new[] { TagGroups })]
    [SwaggerResponse(StatusCodes.Status200OK, null, typeof(BaseMessageResponse<RoleDetailsDto>))]
    public async Task<IActionResult> UpdateGroupPermissions(int id, [FromBody] UpdateRolePermissionsCommand command, CancellationToken ct)
        => BaseResult(await _mediator.Send(command with { Id = id, Kind = PanelRoleKind.Group }, ct));

    [HttpPut("Groups/{id:int}/Active")]
    [RequirePermission(AdminPermissionKeys.GroupsWrite)]
    [SwaggerOperation(OperationId = "Groups_SetActive", Summary = "فعال/غیرفعال کردن گروه", Tags = new[] { TagGroups })]
    [SwaggerResponse(StatusCodes.Status200OK, null, typeof(BaseMessageResponse<bool>))]
    public async Task<IActionResult> SetGroupActive(int id, [FromBody] SetRoleActiveCommand command, CancellationToken ct)
        => BaseResult(await _mediator.Send(command with { Id = id, Kind = PanelRoleKind.Group }, ct));

    // ════════════════════════ تب ۴: کاربران پنل ════════════════════════

    [HttpGet("PanelUsers")]
    [RequirePermission(AdminPermissionKeys.UsersRead)]
    [SwaggerOperation(OperationId = "PanelUsers_Search", Summary = "جستجوی کاربران پنل",
        Description = "فیلتر: نام/نام کاربری/کد، نقش، دامنه (شعبه یا شرکت)، وضعیت.", Tags = new[] { TagUsers })]
    [SwaggerResponse(StatusCodes.Status200OK, null, typeof(BaseMessageResponse<PagedResponse<PanelUserListItemDto>>))]
    public async Task<IActionResult> SearchPanelUsers([FromQuery] SearchPanelUsersQuery query, CancellationToken ct)
        => BaseResult(await _mediator.Send(query, ct));

    [HttpGet("PanelUsers/{id:int}")]
    [RequirePermission(AdminPermissionKeys.UsersRead)]
    [SwaggerOperation(OperationId = "PanelUsers_Get", Summary = "جزئیات کاربر (نقش‌ها، استثناها و RowVersion)", Tags = new[] { TagUsers })]
    [SwaggerResponse(StatusCodes.Status200OK, null, typeof(BaseMessageResponse<PanelUserDetailsDto>))]
    [SwaggerResponse(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetPanelUser(int id, CancellationToken ct)
        => BaseResult(await _mediator.Send(new GetPanelUserQuery(id), ct));

    [HttpPost("PanelUsers")]
    [RequirePermission(AdminPermissionKeys.UsersWrite, AdminPermissionKeys.UsersAssign)]
    [SwaggerOperation(OperationId = "PanelUsers_Create", Summary = "تعریف کاربر جدید",
        Description = "نام کاربری، رمز، نام کامل، کد کاربر، و نقش + دامنه (شعبه برای کاربر شعبه، شرکت برای کاربران شرکت). " +
                      "هیچ‌کس نمی‌تواند مجوزی بیش از اختیار خودش اعطا کند.", Tags = new[] { TagUsers })]
    [SwaggerResponse(StatusCodes.Status200OK, null, typeof(BaseMessageResponse<PanelUserDetailsDto>))]
    [SwaggerResponse(StatusCodes.Status409Conflict, "نام کاربری یا کد کاربر تکراری")]
    public async Task<IActionResult> CreatePanelUser([FromBody] CreatePanelUserCommand command, CancellationToken ct)
        => BaseResult(await _mediator.Send(command, ct));

    [HttpPut("PanelUsers/{id:int}")]
    [RequirePermission(AdminPermissionKeys.UsersWrite)]
    [SwaggerOperation(OperationId = "PanelUsers_Update", Summary = "ویرایش اطلاعات کاربر", Tags = new[] { TagUsers })]
    [SwaggerResponse(StatusCodes.Status200OK, null, typeof(BaseMessageResponse<PanelUserDetailsDto>))]
    [SwaggerResponse(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> UpdatePanelUser(int id, [FromBody] UpdatePanelUserCommand command, CancellationToken ct)
        => BaseResult(await _mediator.Send(command with { Id = id }, ct));

    [HttpPut("PanelUsers/{id:int}/Active")]
    [RequirePermission(AdminPermissionKeys.UsersWrite)]
    [SwaggerOperation(OperationId = "PanelUsers_SetActive", Summary = "فعال/غیرفعال کردن کاربر",
        Description = "غیرفعال‌سازی کاربر را فوراً خارج می‌کند. آخرین ادمین فعال قابل غیرفعال‌سازی نیست. " +
                      "⚠ قبلاً isActive در QueryString بود؛ حالا در بدنه است.", Tags = new[] { TagUsers })]
    [SwaggerResponse(StatusCodes.Status200OK, null, typeof(BaseMessageResponse<bool>))]
    public async Task<IActionResult> SetPanelUserActive(int id, [FromBody] SetPanelUserActiveCommand command, CancellationToken ct)
        => BaseResult(await _mediator.Send(command with { Id = id }, ct));

    [HttpPut("PanelUsers/{id:int}/Assignments")]
    [RequirePermission(AdminPermissionKeys.UsersAssign)]
    [SwaggerOperation(OperationId = "PanelUsers_SetAssignments", Summary = "تعیین نقش‌ها و دامنه‌های کاربر",
        Description = "جایگزینی کامل. کاربر فوراً خارج می‌شود.", Tags = new[] { TagUsers })]
    [SwaggerResponse(StatusCodes.Status200OK, null, typeof(BaseMessageResponse<PanelUserDetailsDto>))]
    public async Task<IActionResult> UpdateAssignments(int id, [FromBody] UpdatePanelUserAssignmentsCommand command, CancellationToken ct)
        => BaseResult(await _mediator.Send(command with { Id = id }, ct));

    [HttpPut("PanelUsers/{id:int}/Permissions")]
    [RequirePermission(AdminPermissionKeys.UsersAssign)]
    [SwaggerOperation(OperationId = "PanelUsers_SetPermissions", Summary = "اعطا/سلب مجوز به‌ازای کاربر (چک‌باکس‌ها)",
        Description = "استثنا نسبت به نقش‌ها؛ Deny بر Allow غلبه می‌کند. جایگزینی کامل. کاربر فوراً خارج می‌شود.", Tags = new[] { TagUsers })]
    [SwaggerResponse(StatusCodes.Status200OK, null, typeof(BaseMessageResponse<PanelUserDetailsDto>))]
    public async Task<IActionResult> UpdateUserPermissions(int id, [FromBody] UpdatePanelUserPermissionsCommand command, CancellationToken ct)
        => BaseResult(await _mediator.Send(command with { Id = id }, ct));

    [HttpGet("PanelUsers/{id:int}/EffectivePermissions")]
    [RequirePermission(AdminPermissionKeys.UsersRead)]
    [SwaggerOperation(OperationId = "PanelUsers_EffectivePermissions", Summary = "مجوزهای مؤثر کاربر",
        Description = "حاصل نقش‌ها + استثناها، با منبع هر مجوز؛ برای پر کردن چک‌باکس‌ها.", Tags = new[] { TagUsers })]
    [SwaggerResponse(StatusCodes.Status200OK, null, typeof(BaseMessageResponse<EffectivePermissionsDto>))]
    public async Task<IActionResult> GetEffectivePermissions(int id, CancellationToken ct)
        => BaseResult(await _mediator.Send(new GetPanelUserEffectivePermissionsQuery(id), ct));

    [HttpPost("PanelUsers/{id:int}/ResetPassword")]
    [RequirePermission(AdminPermissionKeys.UsersResetPassword)]
    [SwaggerOperation(OperationId = "PanelUsers_ResetPassword", Summary = "بازنشانی رمز کاربر",
        Description = "همهٔ نشست‌های کاربر بسته می‌شود. رمز خود کاربر جاری و رمز کاربری که مجوزی بیش از کاربر جاری دارد بازنشانی نمی‌شود.", Tags = new[] { TagUsers })]
    [SwaggerResponse(StatusCodes.Status200OK, null, typeof(BaseMessageResponse<bool>))]
    public async Task<IActionResult> ResetPassword(int id, [FromBody] ResetPanelUserPasswordCommand command, CancellationToken ct)
        => BaseResult(await _mediator.Send(command with { Id = id }, ct));

    [HttpPost("PanelUsers/{id:int}/RevokeSessions")]
    [RequirePermission(AdminPermissionKeys.UsersRevokeSessions)]
    [SwaggerOperation(OperationId = "PanelUsers_RevokeSessions", Summary = "خروج اجباری کاربر از همهٔ نشست‌ها", Tags = new[] { TagUsers })]
    [SwaggerResponse(StatusCodes.Status200OK, null, typeof(BaseMessageResponse<bool>))]
    public async Task<IActionResult> RevokeSessions(int id, CancellationToken ct)
        => BaseResult(await _mediator.Send(new RevokePanelUserSessionsCommand(id), ct));

    // ════════════════════════ لاگ امنیتی ════════════════════════

    [HttpGet("SecurityAudit")]
    [RequirePermission(AdminPermissionKeys.AuditRead)]
    [SwaggerOperation(OperationId = "SecurityAudit_Search", Summary = "لاگ تغییرات کاربران و دسترسی‌ها",
        Description = "ورود/خروج، ساخت و ویرایش کاربر، تغییر نقش و مجوز. رمز و توکن هرگز ثبت نمی‌شود.", Tags = new[] { TagAudit })]
    [SwaggerResponse(StatusCodes.Status200OK, null, typeof(BaseMessageResponse<PagedResponse<SecurityAuditItemDto>>))]
    public async Task<IActionResult> SearchSecurityAudit([FromQuery] SearchSecurityAuditQuery query, CancellationToken ct)
        => BaseResult(await _mediator.Send(query, ct));
}
