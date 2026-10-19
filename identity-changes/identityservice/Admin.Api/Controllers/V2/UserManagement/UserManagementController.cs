using Admin.Api.Filters;
using IdentityService.Application.Handler.Admin.UserManagementPanel;
using OmidBank.Common.Attribute;

namespace Admin.Api.Controllers.V2.UserManagement
{
    /// <summary>
    /// ماژول «مدیریت کاربران» پنل ادمین — طبق فلوچارت Figma «Amin panel(2)».
    ///
    /// چهار تب طرح:
    ///   ۱. مدیریت دسترسی‌ها  → Accesses/*
    ///   ۲. مدیریت مجوزها     → Roles/*      (kind = 0)
    ///   ۳. مدیریت گروه‌ها     → Groups/*     (kind = 1، همان جدول با Kind متفاوت)
    ///   ۴. مدیریت کاربران    → PanelUsers/*
    ///
    /// نمایش خود منو در sidebar بر عهدهٔ MainMenu است؛ اگر کاربر مجوز این منو را
    /// نداشته باشد منو نمایش داده نمی‌شود و این مسیرها هم برایش صدا زده نمی‌شوند.
    /// </summary>
    // [AdminPanel] RolePanelMenu حالا ماتریس مجوز پنل است؛ پس هر endpoint این کنترلر هم مجوز کلیدی می‌خواهد
    // (قبلاً فقط ورود چک می‌شد و هر کاربر واردشده‌ای می‌توانست نقش و دسترسی را عوض کند). چیزی حذف نشده است.
    [Route("UserManagement")]
    [ApiVersion("2")]
    public class UserManagementController : BaseIdentityApplicationApi
    {
        // ── تب ۱: مدیریت دسترسی‌ها ────────────────────────────────────────────────
        [HttpGet("Accesses")]
        [AuthenticationUserAdminByCookie]
        [Admin.Api.Presentation.Attributes.RequirePermission(IdentityService.Domain.Authorization.AdminPermissionKeys.PermissionsRead)]
        public async Task<IActionResult> SearchAccesses([FromQuery] string? term, [FromQuery] int page, [FromQuery] int pageSize, CancellationToken cancellationToken)
            => BaseResult(await _mediator.Send(new SearchAccessesQuery(term, page, pageSize), cancellationToken));

        [HttpGet("Accesses/{id:int}")]
        [AuthenticationUserAdminByCookie]
        [Admin.Api.Presentation.Attributes.RequirePermission(IdentityService.Domain.Authorization.AdminPermissionKeys.PermissionsRead)]
        public async Task<IActionResult> GetAccess(int id, CancellationToken cancellationToken)
            => BaseResult(await _mediator.Send(new GetAccessQuery(id), cancellationToken));

        [HttpPost("Accesses")]
        [AuthenticationUserAdminByCookie]
        [Admin.Api.Presentation.Attributes.RequirePermission(IdentityService.Domain.Authorization.AdminPermissionKeys.PermissionsWrite)]
        public async Task<IActionResult> CreateAccess([FromBody] CreateAccessCommand command, CancellationToken cancellationToken)
            => BaseResult(await _mediator.Send(command, cancellationToken));

        [HttpPut("Accesses/{id:int}")]
        [AuthenticationUserAdminByCookie]
        [Admin.Api.Presentation.Attributes.RequirePermission(IdentityService.Domain.Authorization.AdminPermissionKeys.PermissionsWrite)]
        public async Task<IActionResult> UpdateAccess(int id, [FromBody] UpdateAccessCommand command, CancellationToken cancellationToken)
            => BaseResult(await _mediator.Send(command with { Id = id }, cancellationToken));

        // ── تب ۲: مدیریت مجوزها (نقش) ────────────────────────────────────────────
        [HttpGet("Roles")]
        [AuthenticationUserAdminByCookie]
        [Admin.Api.Presentation.Attributes.RequirePermission(IdentityService.Domain.Authorization.AdminPermissionKeys.RolesRead)]
        public async Task<IActionResult> SearchRoles([FromQuery] string? term, [FromQuery] int page, [FromQuery] int pageSize, CancellationToken cancellationToken)
            => BaseResult(await _mediator.Send(new SearchRolesQuery(PanelRoleKind.Role, term, page, pageSize), cancellationToken));

        [HttpGet("Roles/{id:int}")]
        [AuthenticationUserAdminByCookie]
        [Admin.Api.Presentation.Attributes.RequirePermission(IdentityService.Domain.Authorization.AdminPermissionKeys.RolesRead)]
        public async Task<IActionResult> GetRole(int id, CancellationToken cancellationToken)
            => BaseResult(await _mediator.Send(new GetRoleQuery(id, PanelRoleKind.Role), cancellationToken));

        [HttpPost("Roles")]
        [AuthenticationUserAdminByCookie]
        [Admin.Api.Presentation.Attributes.RequirePermission(IdentityService.Domain.Authorization.AdminPermissionKeys.RolesWrite)]
        [Admin.Api.Presentation.Attributes.RequirePermission(IdentityService.Domain.Authorization.AdminPermissionKeys.UsersAssign)]
        public async Task<IActionResult> CreateRole([FromBody] CreateRoleCommand command, CancellationToken cancellationToken)
            => BaseResult(await _mediator.Send(
                command with { Kind = PanelRoleKind.Role, Token = _baseRequest.RequestInfo.Token }, cancellationToken));

        [HttpPut("Roles/{id:int}")]
        [AuthenticationUserAdminByCookie]
        [Admin.Api.Presentation.Attributes.RequirePermission(IdentityService.Domain.Authorization.AdminPermissionKeys.RolesWrite)]
        [Admin.Api.Presentation.Attributes.RequirePermission(IdentityService.Domain.Authorization.AdminPermissionKeys.UsersAssign)]
        public async Task<IActionResult> UpdateRole(int id, [FromBody] UpdateRoleCommand command, CancellationToken cancellationToken)
            => BaseResult(await _mediator.Send(command with { Id = id, Kind = PanelRoleKind.Role }, cancellationToken));

        // ── تب ۳: مدیریت گروه‌ها ─────────────────────────────────────────────────
        [HttpGet("Groups")]
        [AuthenticationUserAdminByCookie]
        [Admin.Api.Presentation.Attributes.RequirePermission(IdentityService.Domain.Authorization.AdminPermissionKeys.GroupsRead)]
        public async Task<IActionResult> SearchGroups([FromQuery] string? term, [FromQuery] int page, [FromQuery] int pageSize, CancellationToken cancellationToken)
            => BaseResult(await _mediator.Send(new SearchRolesQuery(PanelRoleKind.Group, term, page, pageSize), cancellationToken));

        [HttpGet("Groups/{id:int}")]
        [AuthenticationUserAdminByCookie]
        [Admin.Api.Presentation.Attributes.RequirePermission(IdentityService.Domain.Authorization.AdminPermissionKeys.GroupsRead)]
        public async Task<IActionResult> GetGroup(int id, CancellationToken cancellationToken)
            => BaseResult(await _mediator.Send(new GetRoleQuery(id, PanelRoleKind.Group), cancellationToken));

        [HttpPost("Groups")]
        [AuthenticationUserAdminByCookie]
        [Admin.Api.Presentation.Attributes.RequirePermission(IdentityService.Domain.Authorization.AdminPermissionKeys.GroupsWrite)]
        [Admin.Api.Presentation.Attributes.RequirePermission(IdentityService.Domain.Authorization.AdminPermissionKeys.UsersAssign)]
        public async Task<IActionResult> CreateGroup([FromBody] CreateRoleCommand command, CancellationToken cancellationToken)
            => BaseResult(await _mediator.Send(
                command with { Kind = PanelRoleKind.Group, Token = _baseRequest.RequestInfo.Token }, cancellationToken));

        [HttpPut("Groups/{id:int}")]
        [AuthenticationUserAdminByCookie]
        [Admin.Api.Presentation.Attributes.RequirePermission(IdentityService.Domain.Authorization.AdminPermissionKeys.GroupsWrite)]
        [Admin.Api.Presentation.Attributes.RequirePermission(IdentityService.Domain.Authorization.AdminPermissionKeys.UsersAssign)]
        public async Task<IActionResult> UpdateGroup(int id, [FromBody] UpdateRoleCommand command, CancellationToken cancellationToken)
            => BaseResult(await _mediator.Send(command with { Id = id, Kind = PanelRoleKind.Group }, cancellationToken));

        // ── تب ۴: مدیریت کاربران پنل ─────────────────────────────────────────────
        [HttpGet("PanelUsers")]
        [AuthenticationUserAdminByCookie]
        [Admin.Api.Presentation.Attributes.RequirePermission(IdentityService.Domain.Authorization.AdminPermissionKeys.UsersRead)]
        public async Task<IActionResult> SearchPanelUsers([FromQuery] string? term, [FromQuery] int page, [FromQuery] int pageSize, CancellationToken cancellationToken)
            => BaseResult(await _mediator.Send(new SearchPanelUsersQuery(term, page, pageSize), cancellationToken));

        [HttpGet("PanelUsers/{id:int}")]
        [AuthenticationUserAdminByCookie]
        [Admin.Api.Presentation.Attributes.RequirePermission(IdentityService.Domain.Authorization.AdminPermissionKeys.UsersRead)]
        public async Task<IActionResult> GetPanelUser(int id, CancellationToken cancellationToken)
            => BaseResult(await _mediator.Send(new GetPanelUserQuery(id), cancellationToken));

        [HttpPut("PanelUsers/{id:int}/Active")]
        [AuthenticationUserAdminByCookie]
        [Admin.Api.Presentation.Attributes.RequirePermission(IdentityService.Domain.Authorization.AdminPermissionKeys.UsersWrite)]
        public async Task<IActionResult> SetPanelUserActive(int id, [FromQuery] bool isActive, CancellationToken cancellationToken)
            => BaseResult(await _mediator.Send(new SetPanelUserActiveCommand(id, isActive), cancellationToken));

        // ── ماتریس دسترسی: هر Role/Group به چه دسترسی‌هایی دسترسی دارد ──────────────
        [HttpGet("AccessMatrix")]
        [AuthenticationUserAdminByCookie]
        [RequirePanelRole("SuperAdmin", "Admin")]
        [Admin.Api.Presentation.Attributes.RequirePermission(IdentityService.Domain.Authorization.AdminPermissionKeys.RolesRead, IdentityService.Domain.Authorization.AdminPermissionKeys.GroupsRead)]
        public async Task<IActionResult> GetAccessMatrix(CancellationToken cancellationToken)
            => BaseResult(await _mediator.Send(new GetRoleAccessMatrixQuery(), cancellationToken));
    }

}
