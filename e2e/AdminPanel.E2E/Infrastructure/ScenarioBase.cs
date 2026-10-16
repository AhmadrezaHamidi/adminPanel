using AdminPanel.E2E.Reporting;
using AdminPanel.E2E.Screenplay;
using Xunit.Abstractions;

namespace AdminPanel.E2E.Infrastructure;

/// <summary>
/// پایهٔ کلاس‌های سناریو: Given / When / Then خوانا، ثبت در گزارش و ساخت بازیگران.
/// هر کلاس سناریو مال یک Actor است (SRP).
/// </summary>
[Collection(PanelCollection.Name)]
public abstract class ScenarioBase(PanelEnvironment environment, ITestOutputHelper output)
{
    protected PanelEnvironment Environment { get; } = environment;
    protected ITestOutputHelper Output { get; } = output;
    protected string RunTag => Environment.RunTag;

    /// <summary>عنوان Actor این کلاس برای گزارش (مثلاً «ادمین»).</summary>
    protected abstract string ActorTitle { get; }

    private ScenarioRecorder? _recorder;
    private Cast? _cast;

    protected Cast Cast => _cast ?? throw new InvalidOperationException("فقط داخل Scenario(...) در دسترس است.");

    /// <summary>بدنهٔ سناریو را اجرا می‌کند و نتیجه (موفق/ناموفق + همهٔ درخواست‌ها و تغییرات DB) را در گزارش می‌گذارد.</summary>
    protected async Task Scenario(string title, Func<Task> body)
    {
        _recorder = new ScenarioRecorder(ActorTitle, title, Output);
        _cast = new Cast(Environment, _recorder);
        try
        {
            await body();
            Environment.Report.Add(_recorder, passed: true, failure: null);
        }
        catch (Exception ex)
        {
            Environment.Report.Add(_recorder, passed: false, failure: ex.Message);
            throw;
        }
        finally
        {
            _cast.Dispose();
            _cast = null;
        }
    }

    protected Task Given(string text, params ITask[] tasks) => Run("Given", text, tasks);
    protected Task When(string text, params ITask[] tasks) => Run("When", text, tasks);
    protected Task Then(string text, params ITask[] tasks) => Run("Then", text, tasks);
    protected Task And(string text, params ITask[] tasks) => Run("And", text, tasks);

    private async Task Run(string keyword, string text, ITask[] tasks)
    {
        _recorder!.Step($"{keyword} {text}");
        foreach (var task in tasks)
            await task.PerformAs(ActorOf(task));
    }

    /// <summary>کار باید بازیگرش را بداند؛ گام‌های این پایه همیشه با ActorTask ساخته می‌شوند.</summary>
    private static Actor ActorOf(ITask task) => task is ActorTask bound
        ? bound.Actor
        : throw new InvalidOperationException("از actor.Does(...) استفاده کن تا گام بازیگرش را بداند.");
}

/// <summary>کاری که به بازیگر مشخصی بسته شده (برای Given/When/Then).</summary>
public sealed class ActorTask(Actor actor, ITask inner) : ITask
{
    public Actor Actor { get; } = actor;
    public Task PerformAs(Actor _) => inner.PerformAs(Actor);
}

public static class ActorTaskExtensions
{
    public static ActorTask Does(this Actor actor, ITask task) => new(actor, task);
    public static ActorTask Does(this Actor actor, string description, Func<Actor, Task> perform) => new(actor, new Step(description, perform));

    /// <summary>بررسی نتیجهٔ آخرین کار بازیگر (پاسخ + تغییرات دیتابیس).</summary>
    public static ActorTask Sees(this Actor actor, Action<Tasks.Outcome> assertion)
        => new(actor, new Step("بررسی نتیجه", a => { assertion(Tasks.Notes.LastOutcomeOf(a)); return Task.CompletedTask; }));

    /// <summary>بررسی با پرسیدن از سیستم (API یا دیتابیس).</summary>
    public static ActorTask Sees(this Actor actor, Func<Actor, Task> assertion) => new(actor, new Step("بررسی", assertion));
}
