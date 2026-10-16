namespace AdminPanel.E2E.Screenplay;

/// <summary>چیزی که بازیگر «می‌تواند» (تماس با API، نگاه به دیتابیس). فقط یک مسئولیت دارد.</summary>
public interface IAbility;

/// <summary>یک کار کسب‌وکاری با زبان دامنه («پرسنل معرفی کن»)، نه جزئیات HTTP.</summary>
public interface ITask
{
    Task PerformAs(Actor actor);
}

/// <summary>پرسشی که بازیگر از سیستم می‌پرسد تا نتیجه را بسنجد.</summary>
public interface IQuestion<TAnswer>
{
    Task<TAnswer> AnsweredBy(Actor actor);
}

/// <summary>ساخت کار از یک تابع، برای گام‌های کوچکِ یک‌خطی.</summary>
public sealed class Step(string description, Func<Actor, Task> perform) : ITask
{
    public Task PerformAs(Actor actor) => perform(actor);
    public override string ToString() => description;
}
