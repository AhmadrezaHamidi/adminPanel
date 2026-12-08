namespace OmidBank.BackOffice.Identity.Core.Domain.LoginChallenges;

/// <summary>وضعیت مرحله دوم ورود.</summary>
public enum ELoginChallengeStatus
{
    /// <summary>منتظر تغییر رمز یا کد پیامکی.</summary>
    Pending = 1,

    /// <summary>کد درست وارد و نشست باز شد. هر challenge فقط یک بار مصرف می‌شود.</summary>
    Completed = 2,

    /// <summary>کد اشتباه بیش از حد مجاز؛ کاربر باید از مرحله رمز (با کپچا) دوباره شروع کند.</summary>
    Locked = 3
}
