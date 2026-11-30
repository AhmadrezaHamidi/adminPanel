using System.Security.Cryptography;
using OmidBank.AdminPanel.Core.ApplicationService.Services.PanelSessions;
using OmidBank.AdminPanel.Core.Contracts.DAL.PanelUsers;
using OmidBank.AdminPanel.Core.Contracts.Services.Approvals.Abstractions;
using OmidBank.AdminPanel.Core.Contracts.Services.SecurityEvents.Abstractions;
using OmidBank.AdminPanel.Core.Domain.Approvals;
using OmidBank.AdminPanel.Core.Domain.Approvals.Exceptions;
using OmidBank.AdminPanel.Core.Domain.PanelSessions;
using OmidBank.AdminPanel.Core.Domain.PanelUsers;
using OmidBank.AdminPanel.Core.Domain.SecurityEvents;

namespace OmidBank.AdminPanel.Core.ApplicationService.Services.Approvals.Handlers;

/// <summary>
/// بازنشانی رمز با تأیید نفر دوم: <c>TargetId</c> = شناسه کاربر. رمز موقت همین‌جا ساخته می‌شود (نه در Payload، که ذخیره
/// می‌شود)، یک‌بار در پاسخ Approve به تأییدکننده نشان داده می‌شود و کاربر باید در ورود بعدی آن را عوض کند.
/// </summary>
public sealed class ResetPanelUserPasswordApprovalHandler(
    IPanelUsersCommandRepository users,
    IPasswordHasher hasher,
    IPanelSessionRevoker sessionRevoker,
    ISecurityEventLog securityLog) : IApprovalHandler
{
    public const string OperationKey = "panel-user.reset-password";

    public string Operation => OperationKey;

    public async Task<string?> ApplyAsync(ApprovalRequest request, DateTime now, CancellationToken ct)
    {
        var user = request.TargetId is { } id ? await users.RetrieveAsync(id, ct) : null;
        if (user is null)
            throw new ApprovalTargetNotFoundException();

        var temporary = TemporaryPassword();
        user.ResetPassword(PlainPassword.Of(temporary), hasher, now);
        await sessionRevoker.EndAllAsync(user, ESessionEndReason.PasswordReset, now, ct);
        await users.UpdateAsync(user, ct);
        await securityLog.AddAsync(ESecurityEventType.PasswordReset, true, user.BusinessId, user.UserName.Value, request.Operation, ct);
        return temporary;
    }

    /// <summary>۱۲ نویسه تصادفی امن، با حداقل یک حرف و یک رقم (قاعده <see cref="PlainPassword"/>).</summary>
    private static string TemporaryPassword()
    {
        const string letters = "abcdefghjkmnpqrstuvwxyzABCDEFGHJKLMNPQRSTUVWXYZ";
        const string digits = "23456789";
        var chars = RandomNumberGenerator.GetItems<char>(letters + digits, 10).ToList();
        chars.Add(letters[RandomNumberGenerator.GetInt32(letters.Length)]);
        chars.Insert(RandomNumberGenerator.GetInt32(chars.Count + 1), digits[RandomNumberGenerator.GetInt32(digits.Length)]);
        return new string(chars.ToArray());
    }
}
