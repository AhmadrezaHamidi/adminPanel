using OmidBank.BackOffice.Identity.Core.Domain.PanelUsers.Exceptions;

namespace OmidBank.BackOffice.Identity.Core.DomainService.Policies;

/// <summary>
/// Template: تفکیک وظایف (Segregation of Duties) عمومی. جفت‌های ناسازگار (مثلاً «درخواست‌دهنده اعتبار» و «تأییدکننده
/// اعتبار») یک بار از تنظیمات داده می‌شوند و هر مجموعه‌ای از کلیدها (شناسه نقش، کلید دسترسی، ...) با آن بررسی می‌شود.
/// ترتیب جفت مهم نیست.
/// </summary>
public sealed class SegregationOfDutiesPolicy<TKey> where TKey : notnull
{
    private readonly HashSet<(TKey, TKey)> _conflicts = [];

    public SegregationOfDutiesPolicy(IEnumerable<(TKey First, TKey Second)> conflicts)
    {
        ArgumentNullException.ThrowIfNull(conflicts);
        foreach (var (first, second) in conflicts)
        {
            _conflicts.Add((first, second));
            _conflicts.Add((second, first));
        }
    }

    /// <summary>اولین جفت ناسازگار در <paramref name="keys"/>، یا <c>null</c>.</summary>
    public (TKey First, TKey Second)? FindConflict(IEnumerable<TKey> keys)
    {
        ArgumentNullException.ThrowIfNull(keys);
        var list = keys.Distinct().ToList();
        for (var i = 0; i < list.Count; i++)
            for (var j = i + 1; j < list.Count; j++)
                if (_conflicts.Contains((list[i], list[j])))
                    return (list[i], list[j]);

        return null;
    }

    /// <summary>
    /// پیش از <c>AssignRoles</c> یا <c>Join</c> صدا زده می‌شود (با نقش‌های فعلی + جدید)؛ جفت ناسازگار
    /// <see cref="SegregationOfDutiesViolatedException"/> می‌دهد.
    /// </summary>
    public void EnsureAllowed(IEnumerable<TKey> keys)
    {
        if (FindConflict(keys) is not null)
            throw new SegregationOfDutiesViolatedException();
    }
}
