using Microsoft.AspNetCore.Http;
using OmidBank.Common.Requests;

namespace OmidBank.Common.Helper;

public class CommonHelper
{
    public static RequestInfo GetRequestHeaders(HttpContext context)
        {
            var requestInfo = new RequestInfo
            {
                RequestTime = DateTime.Now,
                MobileNumber = context.Request.Headers["DeviceId"].ToString(),
                Version = context.Request.Headers["DeviceVersion"].ToString(),
                //requestInfo.IP = context.Connection.RemoteIpAddress?.ToString();
                IP = context.Request.Headers["X-Forwarded-For"].ToString(),
                UserAgent = context.Request.Headers["User-Agent"].ToString(),
                DeviceInfo = context.Request.Headers["DeviceInfo"].ToString(),
                AppId = (AppEnum)byte.Parse(context.Request.Headers["AppId"].ToString() == "" ? "0" : context.Request.Headers["AppId"]),
                DeviceTypeId = (DeviceTypeEnum)byte.Parse(context.Request.Headers["DeviceTypeId"].ToString() == "" ? "0" : context.Request.Headers["DeviceTypeId"]),
                UserTokenId = context.Request.Headers["TokenId"].ToString(),
                ApiKeyInternal = context.Request.Headers["ApiKeyInternal"],
                AccessToken = context.Request.Headers["AccessToken"],
                ServiceStatus = 0
            };

            string appLanguage = context.Request.Headers["AppLanguage"].ToString() == "" ? "fa" : context.Request.Headers["AppLanguage"];

            requestInfo.Language = appLanguage.ToLower() switch
            {
                "fa" => LanguageTypeEnum.Fa,
                "en" => LanguageTypeEnum.En,
                _ => LanguageTypeEnum.Fa
            };

            if (requestInfo.AppId == AppEnum.Owp)
                context.Request.Headers["Authorization"] = context.Request.Headers["AuthOwp"];


            string authHeader = context.Request.Headers["Authorization"];
            if (authHeader is not null && (authHeader.StartsWith("Bearer") || authHeader.StartsWith("Basic")))
            {
                var token = authHeader.Replace("Bearer", "").Replace("Basic", "").Trim();
                requestInfo.Token = token;
            }

            requestInfo.RequestUrl = context.Request.Host.ToUriComponent();
            return requestInfo;
        }
}
