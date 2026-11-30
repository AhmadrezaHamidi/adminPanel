using System.Data.SqlClient;
using System.Reflection;

namespace OmidBank.Common.UnitTest.Helpers;

internal static class SqlExceptionFactory
{
    public static SqlException Create(int number)
    {
        var assembly = typeof(SqlException).Assembly;
        var errorCollectionType = assembly.GetType("System.Data.SqlClient.SqlErrorCollection", throwOnError: true)!;
        var errorType = assembly.GetType("System.Data.SqlClient.SqlError", throwOnError: true)!;

        var errorCollection = Activator.CreateInstance(errorCollectionType, nonPublic: true)!;
        var errorCtor = errorType.GetConstructors(BindingFlags.Instance | BindingFlags.NonPublic)
            .OrderByDescending(c => c.GetParameters().Length)
            .First();
        var intIndex = 0;
        var stringIndex = 0;
        var errorArgs = errorCtor.GetParameters().Select(p =>
        {
            if (p.ParameterType == typeof(int))
            {
                var value = intIndex++ == 0 ? number : 100;
                return (object)value;
            }

            if (p.ParameterType == typeof(byte))
                return (object)(byte)2;

            if (p.ParameterType == typeof(string))
                return (object)(stringIndex++ switch { 0 => "server", 1 => "err", 2 => "proc", _ => "x" });

            if (p.ParameterType == typeof(uint))
                return (object)0u;

            if (p.ParameterType == typeof(Exception))
                return null!;

            if (p.ParameterType.IsEnum)
                return Enum.ToObject(p.ParameterType, 0);

            throw new InvalidOperationException(
                $"Unsupported SqlError ctor parameter {p.Name} ({p.ParameterType.Name}). Ctors: {string.Join("; ", errorType.GetConstructors(BindingFlags.Instance | BindingFlags.NonPublic).Select(c => c.ToString()))}");
        }).ToArray();
        var error = errorCtor.Invoke(errorArgs)!;

        errorCollectionType
            .GetMethod("Add", BindingFlags.Instance | BindingFlags.NonPublic)!
            .Invoke(errorCollection, [error]);

        return (SqlException)Activator.CreateInstance(
            typeof(SqlException),
            BindingFlags.Instance | BindingFlags.NonPublic,
            binder: null,
            args: [$"Sql error {number}", errorCollection, null, Guid.NewGuid()],
            culture: null)!;
    }
}
