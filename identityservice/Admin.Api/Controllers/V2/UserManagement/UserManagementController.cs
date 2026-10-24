using Microsoft.AspNetCore.Authorization;
using Admin.Api.Filters;
using IdentityService.Common.Authorization;
using Admin.Api.Authorization;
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
    [Route("UserManagement")]
    [ApiVersion("2")]
    // احراز هویت و مجوز هر اکشن با [RequirePermission] است (توکن از کوکی یا Bearer ← PanelAccessProvider).
    // [Authorize] ِ کلاس پایه (BaseApplicationApi ِ OmidBank) با JWT ِ ASP.NET کار می‌کند و توکن کوکی را نمی‌خواند؛
    // بدون این، درخواست با کوکی قبل از رسیدن به [RequirePermission] 401 ِ خالی می‌گیرد.
    // ⚠ هر اکشن تازه در این کنترلر باید [RequirePermission(...)] داشته باشد.
    [AllowAnonymous]
    public class UserManagementController : BaseIdentityApplicationApi
    {
        // ── تب ۱: مدیریت دسترسی‌ها ────────────────────────────────────────────────
        [HttpGet("Accesses")]
        [AuthenticationUserAdminByCookie]
        [RequirePermission("admin.roles.read")]
        public async Task<IActionResult> SearchAccesses([FromQuery] string? term, [FromQuery] int page, [FromQuery] int pageSize, CancellationToken cancellationToken)
            => BaseResult(await _mediator.Send(new SearchAccessesQuery(term, page, pageSize), cancellationToken));

        [HttpGet("Accesses/{id:int}")]
        [AuthenticationUserAdminByCookie]
        [RequirePermission("admin.roles.read")]
        public async Task<IActionResult> GetAccess(int id, CancellationToken cancellationToken)
            => BaseResult(await _mediator.Send(new GetAccessQuery(id), cancellationToken));

        [HttpPost("Accesses")]
        [AuthenticationUserAdminByCookie]
        [RequirePermission("admin.roles.write")]
        public async Task<IActionResult> CreateAccess([FromBody] CreateAccessCommand command, CancellationToken cancellationToken)
            => BaseResult(await _mediator.Send(command, cancellationToken));

        [HttpPut("Accesses/{id:int}")]
        [AuthenticationUserAdminByCookie]
        [RequirePermission("admin.roles.write")]
        [LogoutAffectedPanelUsers(PanelAccessTarget.Menu)]
        public async Task<IActionResult> UpdateAccess(int id, [FromBody] UpdateAccessCommand command, CancellationToken cancellationToken)
            => BaseResult(await _mediator.Send(command with { Id = id }, cancellationToken));

        // ── تب ۲: مدیریت مجوزها (نقش) ────────────────────────────────────────────
        [HttpGet("Roles")]
        [AuthenticationUserAdminByCookie]
        [RequirePermission("admin.roles.read")]
        public async Task<IActionResult> SearchRoles([FromQuery] string? term, [FromQuery] int page, [FromQuery] int pageSize, CancellationToken cancellationToken)
            => BaseResult(await _mediator.Send(new SearchRolesQuery(PanelRoleKind.Role, term, page, pageSize), cancellationToken));

        [HttpGet("Roles/{id:int}")]
        [AuthenticationUserAdminByCookie]
        [RequirePermission("admin.roles.read")]
        public async Task<IActionResult> GetRole(int id, CancellationToken cancellationToken)
            => BaseResult(await _mediator.Send(new GetRoleQuery(id, PanelRoleKind.Role), cancellationToken));

        [HttpPost("Roles")]
        [AuthenticationUserAdminByCookie]
        [RequirePermission("admin.roles.write")]
        public async Task<IActionResult> CreateRole([FromBody] CreateRoleCommand command, CancellationToken cancellationToken)
            => BaseResult(await _mediator.Send(
                command with { Kind = PanelRoleKind.Role, Token = _baseRequest.RequestInfo.Token }, cancellationToken));

        [HttpPut("Roles/{id:int}")]
        [AuthenticationUserAdminByCookie]
        [RequirePermission("admin.roles.write")]
        [LogoutAffectedPanelUsers(PanelAccessTarget.Role)]
        public async Task<IActionResult> UpdateRole(int id, [FromBody] UpdateRoleCommand command, CancellationToken cancellationToken)
            => BaseResult(await _mediator.Send(command with { Id = id, Kind = PanelRoleKind.Role }, cancellationToken));

        // ── تب ۳: مدیریت گروه‌ها ─────────────────────────────────────────────────
        [HttpGet("Groups")]
        [AuthenticationUserAdminByCookie]
        [RequirePermission("admin.roles.read")]
        public async Task<IActionResult> SearchGroups([FromQuery] string? term, [FromQuery] int page, [FromQuery] int pageSize, CancellationToken cancellationToken)
            => BaseResult(await _mediator.Send(new SearchRolesQuery(PanelRoleKind.Group, term, page, pageSize), cancellationToken));

        [HttpGet("Groups/{id:int}")]
        [AuthenticationUserAdminByCookie]
        [RequirePermission("admin.roles.read")]
        public async Task<IActionResult> GetGroup(int id, CancellationToken cancellationToken)
            => BaseResult(await _mediator.Send(new GetRoleQuery(id, PanelRoleKind.Group), cancellationToken));

        [HttpPost("Groups")]
        [AuthenticationUserAdminByCookie]
        [RequirePermission("admin.roles.write")]
        public async Task<IActionResult> CreateGroup([FromBody] CreateRoleCommand command, CancellationToken cancellationToken)
            => BaseResult(await _mediator.Send(
                command with { Kind = PanelRoleKind.Group, Token = _baseRequest.RequestInfo.Token }, cancellationToken));

        [HttpPut("Groups/{id:int}")]
        [AuthenticationUserAdminByCookie]
        [RequirePermission("admin.roles.write")]
        [LogoutAffectedPanelUsers(PanelAccessTarget.Role)]
        public async Task<IActionResult> UpdateGroup(int id, [FromBody] UpdateRoleCommand command, CancellationToken cancellationToken)
            => BaseResult(await _mediator.Send(command with { Id = id, Kind = PanelRoleKind.Group }, cancellationToken));

        // ── تب ۴: مدیریت کاربران پنل ─────────────────────────────────────────────
        [HttpGet("PanelUsers")]
        [AuthenticationUserAdminByCookie]
        [RequirePermission("admin.users.read")]
        public async Task<IActionResult> SearchPanelUsers([FromQuery] string? term, [FromQuery] int page, [FromQuery] int pageSize, CancellationToken cancellationToken)
            => BaseResult(await _mediator.Send(new SearchPanelUsersQuery(term, page, pageSize), cancellationToken));

        [HttpGet("PanelUsers/{id:int}")]
        [AuthenticationUserAdminByCookie]
        [RequirePermission("admin.users.read")]
        public async Task<IActionResult> GetPanelUser(int id, CancellationToken cancellationToken)
            => BaseResult(await _mediator.Send(new GetPanelUserQuery(id), cancellationToken));

        [HttpPut("PanelUsers/{id:int}/Active")]
        [AuthenticationUserAdminByCookie]
        [RequirePermission("admin.users.write")]
        [LogoutAffectedPanelUsers(PanelAccessTarget.User)]
        public async Task<IActionResult> SetPanelUserActive(int id, [FromQuery] bool isActive, CancellationToken cancellationToken)
            => BaseResult(await _mediator.Send(new SetPanelUserActiveCommand(id, isActive), cancellationToken));

        /// <summary>تعریف کاربر (سند: نکات تکمیلی، جدول ۶.۹). خروجی: شناسهٔ کاربر.</summary>
        [HttpPost("PanelUsers")]
        [AuthenticationUserAdminByCookie]
        [RequirePermission("admin.users.write")]
        public async Task<IActionResult> CreatePanelUser([FromBody] CreatePanelUserCommand command, CancellationToken cancellationToken)
            => BaseResult(await _mediator.Send(command, cancellationToken));

        /// <summary>ویرایش مشخصات؛ تغییر شعبه دامنهٔ نقش شعبه را عوض می‌کند ← کاربر خارج می‌شود.</summary>
        [HttpPut("PanelUsers/{id:int}")]
        [AuthenticationUserAdminByCookie]
        [RequirePermission("admin.users.write")]
        [LogoutAffectedPanelUsers(PanelAccessTarget.User)]
        public async Task<IActionResult> UpdatePanelUser(int id, [FromBody] UpdatePanelUserCommand command, CancellationToken cancellationToken)
            => BaseResult(await _mediator.Send(command with { Id = id }, cancellationToken));

        /// <summary>جایگزینی نقش‌های کاربر (و شرکت برای نقش شرکت) ← کاربر خارج می‌شود (معیار دسترسی ۶).</summary>
        [HttpPut("PanelUsers/{id:int}/Roles")]
        [AuthenticationUserAdminByCookie]
        [RequirePermission("admin.users.write")]
        [LogoutAffectedPanelUsers(PanelAccessTarget.User)]
        public async Task<IActionResult> UpdatePanelUserRoles(int id, [FromBody] UpdatePanelUserRolesCommand command, CancellationToken cancellationToken)
            => BaseResult(await _mediator.Send(command with { Id = id }, cancellationToken));

        /// <summary>بازنشانی رمز توسط ادمین ← نشست‌های کاربر بسته می‌شود.</summary>
        [HttpPost("PanelUsers/{id:int}/ResetPassword")]
        [AuthenticationUserAdminByCookie]
        [RequirePermission("admin.users.write")]
        [LogoutAffectedPanelUsers(PanelAccessTarget.User)]
        public async Task<IActionResult> ResetPanelUserPassword(int id, [FromBody] ResetPanelUserPasswordCommand command, CancellationToken cancellationToken)
            => BaseResult(await _mediator.Send(command with { Id = id }, cancellationToken));

        /// <summary>خروج اجباری از همهٔ نشست‌ها (ابطال در LogoutAffectedPanelUsers).</summary>
        [HttpPost("PanelUsers/{id:int}/RevokeSessions")]
        [AuthenticationUserAdminByCookie]
        [RequirePermission("admin.users.write")]
        [LogoutAffectedPanelUsers(PanelAccessTarget.User)]
        public async Task<IActionResult> RevokePanelUserSessions(int id, CancellationToken cancellationToken)
            => BaseResult(await _mediator.Send(new RevokePanelUserSessionsCommand(id), cancellationToken));

        // ── ماتریس دسترسی: هر Role/Group به چه دسترسی‌هایی دسترسی دارد ──────────────
        [HttpGet("AccessMatrix")]
        [AuthenticationUserAdminByCookie]
        [RequirePermission("admin.roles.read")]
        [RequirePanelRole("SuperAdmin", "Admin")]
        public async Task<IActionResult> GetAccessMatrix(CancellationToken cancellationToken)
            => BaseResult(await _mediator.Send(new GetRoleAccessMatrixQuery(), cancellationToken));
    }

}
