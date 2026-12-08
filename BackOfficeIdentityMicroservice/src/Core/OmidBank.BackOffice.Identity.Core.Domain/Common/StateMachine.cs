using OmidBank.BackOffice.Identity.Core.Domain.Common.Exceptions;

namespace OmidBank.BackOffice.Identity.Core.Domain.Common;

/// <summary>
/// Template: ماشین حالت عمومی برای هر enum وضعیت. انتقال‌های مجاز یک بار (static) تعریف می‌شوند و هر Aggregate پیش از
/// تغییر وضعیت <see cref="EnsureCanMove"/> را صدا می‌زند (مثل <c>EnsureStatus</c> در پروژه Order).
/// <code>
/// static readonly StateMachine&lt;EStatus&gt; Machine = new StateMachine&lt;EStatus&gt;()
///     .Allow(EStatus.Draft, EStatus.Submitted)
///     .Allow(EStatus.Submitted, EStatus.Approved, EStatus.Rejected);
/// </code>
/// </summary>
public sealed class StateMachine<TState> where TState : struct, Enum
{
    private readonly Dictionary<TState, HashSet<TState>> _moves = [];

    /// <summary>از <paramref name="from"/> می‌توان به هر یک از <paramref name="to"/> رفت.</summary>
    public StateMachine<TState> Allow(TState from, params TState[] to)
    {
        if (!_moves.TryGetValue(from, out var targets))
            _moves[from] = targets = [];
        targets.UnionWith(to);
        return this;
    }

    public bool CanMove(TState from, TState to) => _moves.TryGetValue(from, out var targets) && targets.Contains(to);

    /// <summary>انتقال غیرمجاز <see cref="StateTransitionInvalidException"/> می‌دهد.</summary>
    public void EnsureCanMove(TState from, TState to)
    {
        if (!CanMove(from, to))
            throw new StateTransitionInvalidException(from.ToString(), to.ToString());
    }
}
