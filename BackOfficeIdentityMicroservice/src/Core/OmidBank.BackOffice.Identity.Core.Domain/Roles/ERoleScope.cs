namespace OmidBank.BackOffice.Identity.Core.Domain.Roles;

/// <summary>محدوده داده نقش: همه چیز، شعبه کاربر، یا شرکت کاربر (در Facility).</summary>
public enum ERoleScope
{
    /// <summary>همه داده‌ها؛ یک نقش سراسری برای کاربر کافی است.</summary>
    Global = 0,

    /// <summary>فقط شرکت‌های شعبه کاربر؛ کاربر باید کد شعبه داشته باشد.</summary>
    Branch = 1,

    /// <summary>فقط شرکت خود کاربر؛ کاربر باید شناسه شرکت داشته باشد.</summary>
    Company = 2
}
