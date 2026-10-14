using System.Net.Http.Headers;
using Applet.Nat.Api.Static;
using Nat.API.Properties;
using Newtonsoft.Json;

namespace Applet.Nat.Api.Middleware
{
    public class HeaderValidation
    {
        private readonly RequestDelegate mioNextRequest;
        public IConfiguration mioConfiguration { get; }

        public HeaderValidation(RequestDelegate vioNextRequest, IConfiguration vioConfiguration)
        {
            mioNextRequest = vioNextRequest;
            mioConfiguration = vioConfiguration;
        }

        public async Task InvokeAsync(HttpContext context)
        {
            try
            {
         
                string[] lcvstrNotoken = mioConfiguration.GetSection("Noto")?.Value?.Split(',');

                if (!lcvstrNotoken.Contains(context.Request.Path.Value.ToLower()))
                {
                    AuthenticationHeaderValue lioAuthHeader = AuthenticationHeaderValue.Parse(context.Request.Headers["Authorization"]);
                    if (lioAuthHeader == null)
                        throw new Exception(Resources.lioE_TokenNo);
                    Auth.Validate(HttpsHeaderHelper.GetCredencials(lioAuthHeader)[0]);
                }
                await mioNextRequest(context);
            }
            catch (Exception lioE)
            {
                context.Request.EnableBuffering();
                    using var reader = new System.IO.StreamReader(context.Request.Body, leaveOpen: true);
                    var body = await reader.ReadToEndAsync();
                    context.Request.Body.Position = 0;
                LogHelper.writeinfo($"Header: {JsonConvert.SerializeObject(context.Request.Headers)} Body: {body}",true);
                LogHelper.write(lioE);
                if (lioE is Microsoft.IdentityModel.Tokens.SecurityTokenExpiredException || lioE is Microsoft.IdentityModel.Tokens.SecurityTokenArgumentException)
                    context.Response.StatusCode = 527;
                else
                    throw lioE;
            }
        }



    }
    public static class HeaderValidationExtensions
    {
        public static IApplicationBuilder UseHeaderValidation(
            this IApplicationBuilder builder, IConfiguration vioConfiguration)
        {
            return builder.UseMiddleware<HeaderValidation>(vioConfiguration);
        }
    }


}
