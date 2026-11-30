using Grpc.Core;
using Microsoft.AspNetCore.Http;
using System.Reflection;

namespace OmidBank.Common.UnitTest.Helpers;

internal static class HttpServerCallContextFactory
{
    public static ServerCallContext Create(HttpContext httpContext, string method = "/test.Service/Method")
    {
        var type = typeof(Grpc.AspNetCore.Server.GrpcServiceOptions).Assembly
            .GetType("Grpc.AspNetCore.Server.Internal.HttpContextServerCallContext", throwOnError: true)!;

        var ctor = type.GetConstructors(BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public)
            .OrderByDescending(c => c.GetParameters().Length)
            .First();

        var args = ctor.GetParameters().Select(p => ResolveParameter(p, httpContext, method)).ToArray();
        return (ServerCallContext)ctor.Invoke(args);
    }

    private static object? ResolveParameter(ParameterInfo parameter, HttpContext httpContext, string method)
    {
        if (parameter.ParameterType == typeof(HttpContext))
            return httpContext;

        if (parameter.ParameterType == typeof(string))
            return method;

        if (parameter.ParameterType == typeof(CancellationToken))
            return CancellationToken.None;

        if (parameter.ParameterType == typeof(DateTime))
            return DateTime.UtcNow.AddMinutes(1);

        if (parameter.ParameterType == typeof(Metadata))
            return new Metadata();

        if (parameter.ParameterType == typeof(AuthContext))
            return null;

        if (parameter.ParameterType == typeof(IServiceProvider))
            return httpContext.RequestServices;

        if (parameter.ParameterType.IsEnum)
            return Enum.ToObject(parameter.ParameterType, 0);

        if (parameter.ParameterType.IsValueType)
            return Activator.CreateInstance(parameter.ParameterType);

        return null;
    }
}
