using Applet.Misc.EncDec;
using Applet.Nat.Api.Br;
using Applet.Nat.Api.Br.Models;
using Applet.Nat.Api.DC;
using Applet.Nat.Api.Models;
using Applet.Nat.Api.Static;
using Microsoft.AspNetCore.Authentication.OAuth;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using Microsoft.SqlServer.Server;
using Nat.API.Properties;
using Newtonsoft.Json;
using System.IdentityModel.Tokens.Jwt;
using System.Net.Http.Headers;
using System.Security.Cryptography;
using System.Text;

namespace Applet.Nat.Api.Controllers
{
    [Route("[controller]")]
    [ApiController]
    public class LoginController : ControllerBase
    {
        private readonly NatContext mioContext;

        private readonly Token mioToken;
        public LoginController(NatContext vioContext, IHttpContextAccessor vioHttpContextAccessor)
        {
            mioContext = vioContext;
            if (vioHttpContextAccessor.HttpContext.Request.Headers.Authorization.ToString().StartsWith("NatToken"))
                mioToken = Auth.DeserializeToken(vioHttpContextAccessor.HttpContext.Request.Headers.Authorization, vioContext);
        }
        // GET: api/Login/5
        [HttpGet]
        public Response GetLogin()
        {
            try
            {
                string[] lcvstrCreds = HttpsHeaderHelper.GetCredencials(AuthenticationHeaderValue.Parse(Request.Headers["Authorization"]));
                if (lcvstrCreds == null || lcvstrCreds.Length == 0)
                    throw new Exception(Resources.lioE_NoCreds);
                if (lcvstrCreds.Length != 3)
                    throw new Exception(Resources.lioE_NoCreds);
                if (string.IsNullOrEmpty(lcvstrCreds[1]))
                    throw new Exception(Resources.lioE_NoCreds);
                User lioUser = new User(lcvstrCreds[1], mioContext, mioToken);
                if (!lioUser.ioDcModel.ivblnEnable ?? false)
                    throw new Exception(Resources.lioE_UserDisabled);
                lioUser.ivstrPass = lcvstrCreds[2];
                lioUser.ieTask = eTask.Auth;
                lioUser.Task();
                lioUser.ivstrPass = null;
                var lioO = ResponseHelper.Get(
                    new Login
                    {
                        ioUser = lioUser,
                        ivstrToken = Auth.Get(lioUser.ioDcModel.ivnumUser, mioContext, lcvstrCreds[0]),
                    });
                LogHelper.writeinfo($"User {lioUser.ioDcModel.ivstrUserName} authenticated successfully. Response: {JsonConvert.SerializeObject(lioO)}", ListHelper.Verbose(mioContext));
                return (lioO);
            }
            catch (Exception lioE)
            {
                LogHelper.write(lioE);
                return ResponseHelper.Get(-1, lioE);
            }
        }
        [HttpGet("client")]
        public async Task<ActionResult> GetClientLogin()
        {
            try
            {
                string[] lcvstrCreds = HttpsHeaderHelper.GetCredencials(AuthenticationHeaderValue.Parse(Request.Headers["Authorization"]));
                if (lcvstrCreds == null || lcvstrCreds.Length == 0)
                    throw new Exception(Resources.lioE_NoCreds);
                if (lcvstrCreds.Length != 3)
                    throw new Exception(Resources.lioE_NoCreds);
                if (string.IsNullOrEmpty(lcvstrCreds[1]))
                    throw new Exception(Resources.lioE_NoCreds);
                ClientModel? lioClientModel = mioContext.Clients.Find(lcvstrCreds[1]);
                if (lioClientModel == null || lioClientModel.ivnumUser==null)
                    throw new Exception(Resources.lioE_NoCreds);
                UserModel? lioUserModel = mioContext.Users.Find(lioClientModel.ivnumUser);
                if (lioUserModel == null || (!lioUserModel.ivblnEnable ?? false))
                    throw new Exception(Resources.lioE_NoCreds);
                if (Chain.Decrypt(lioClientModel.ivstrClientSecret ?? string.Empty) != lcvstrCreds[2])
                    throw new Exception(Resources.lioE_NoCreds);
                lioClientModel.ivstrToken = Auth.Get(lioClientModel.ivnumUser ?? 0, mioContext, lcvstrCreds[2]);
                mioContext.Clients.Update(lioClientModel);
                mioContext.SaveChanges();
                return Ok(
                    new Oauth2Response
                    {
                        access_token = lioClientModel.ivstrToken,
                        expires_in = int.Parse(ListHelper.GetValue("Expire", "Token", mioContext)) * 3600,
                        token_type = "Bearer"
                    }
                );
            }
            catch (Exception lioE)
            {
                LogHelper.write(lioE);
                return Unauthorized(
                    new Oauth2Response
                    {
                        Error = lioE.Message
                    }
                );

            }
        }
        [HttpPost("client")]
        public async Task<ActionResult> ClientAuthorize()
        {
            return await GetClientLogin();
        }
        [HttpPost("OidcState")]
        public async Task<Response> OidcState([FromBody] OidcRequest vioOidcRequest)
        {
            try
            {
                IdentityProviderModel? lioIdentityProviderModel = null;
                User lioUser;
                if (vioOidcRequest.ivnroType == null)
                    throw new Exception($"{Resources.lioE_NoCreds} Request Type");
                switch ((eOidcRequestType)vioOidcRequest.ivnroType)
                {
                    case eOidcRequestType.GetAuthUrl:
                        if (vioOidcRequest.ivnumIdentityProvider == null)
                            throw new Exception($"{Resources.lioE_NoCreds} IdentityProvider");
                        lioIdentityProviderModel = mioContext.IdentityProviders.Find(vioOidcRequest.ivnumIdentityProvider);
                        if (lioIdentityProviderModel == null)
                            throw new Exception($"{Resources.lioE_NoCreds} IdentityProviderModel");
                        string livstrState = Guid.NewGuid().ToString();
                        const int livnumVerifierLength = 50;
                        const string livstrChars = "abcdefghijklmnopqrstuvwxyzABCDEFGHIJKLMNOPQRSTUVWXYZ0123456789-._~";
                        byte[] lcoRandom = new byte[livnumVerifierLength];
                        using (RandomNumberGenerator lioRandomNumberGenerator = RandomNumberGenerator.Create())
                        {
                            lioRandomNumberGenerator.GetBytes(lcoRandom);
                        }
                        StringBuilder lioSB = new StringBuilder(livnumVerifierLength);
                        foreach (byte lioByte in lcoRandom)
                        {
                            lioSB.Append(livstrChars[lioByte % livstrChars.Length]);
                        }
                        string livstrCodeVerifier = PkceHelper.GenerateCodeVerifier();
                        mioContext.OidcStates.Add(
                            new OidcStateModel
                            {
                                ivstrState = livstrState,
                                ivstrIdentityProviderId = lioIdentityProviderModel.ivstrIdentityProviderId,
                                ivnumIdentityProvider = lioIdentityProviderModel.ivnumIdentityProvider,
                                ivdtmState = DateTime.UtcNow,
                                ivstrCodeVerifier = livstrCodeVerifier
                            });
                        mioContext.SaveChanges();
                        string livstrRedirectUrl = lioIdentityProviderModel.ivstrIdentityProviderUrlLogin
                            .Replace("{CI}", lioIdentityProviderModel.ivstrIdentityProviderId)
                            .Replace("{RU}", Uri.EscapeDataString(ListHelper.GetValue("FORMAT", "OidcUrl", mioContext)))
                            .Replace("{ST}", livstrState)
                            .Replace("{CH}", PkceHelper.GenerateCodeChallenge(livstrCodeVerifier));
                        LogHelper.writeinfo($"RedirectUrl: {livstrRedirectUrl}", ListHelper.Verbose(mioContext));
                        return ResponseHelper.Get(livstrRedirectUrl);
                    case eOidcRequestType.GetExchangeParams:
                        if (string.IsNullOrEmpty(vioOidcRequest.ivstrState))
                            throw new Exception($"{Resources.lioE_NoCreds} STATE");
                        OidcStateModel? lioOidcStateModel = mioContext.OidcStates.FirstOrDefault(x => x.ivstrState == vioOidcRequest.ivstrState);
                        if (lioOidcStateModel == null)
                            throw new Exception($"{Resources.lioE_NoCreds} IdentityProvider");
                        if (vioOidcRequest.ivnumIdentityProvider == null)
                            throw new Exception($"{Resources.lioE_NoCreds} IdentityProvider");
                        lioIdentityProviderModel = mioContext.IdentityProviders.Find(lioOidcStateModel.ivnumIdentityProvider);
                        if (lioIdentityProviderModel == null)
                            throw new Exception($"{Resources.lioE_NoCreds} IdentityProviderModel");
                        return ResponseHelper.Get(new Dictionary<string, string>
                            {
                                { "IdentityProviders",lioIdentityProviderModel.ivnumIdentityProvider.ToString() },
                                { "UrlToken",lioIdentityProviderModel.ivstrIdentityProviderUrlToken },
                                { "client_id", lioIdentityProviderModel.ivstrIdentityProviderId },
                                { "grant_type", "authorization_code" },
                                { "code", string.Empty },
                                { "redirect_uri",  ListHelper.GetValue("FORMAT", "OidcUrl", mioContext) },
                                { "code_verifier",  lioOidcStateModel.ivstrCodeVerifier }
                            });
                    case eOidcRequestType.GetUser:
                        JwtSecurityTokenHandler lioJwtSecurityTokenHandler = new JwtSecurityTokenHandler();
                        JwtSecurityToken? lioJwtSecurityToken = lioJwtSecurityTokenHandler.ReadToken(vioOidcRequest.ivstrToken??string.Empty) as JwtSecurityToken;
                        string livstrUserEmail = lioJwtSecurityToken?.Claims.FirstOrDefault(c => c.Type == "upn")?.Value?? string.Empty;
                        UserModel? lioUserModel = mioContext.Users.FirstOrDefault(u => u.ivstrUserEmail == livstrUserEmail);
                        if (lioUserModel == null)
                            throw new Exception($"{Resources.lioE_NoCreds} User {livstrUserEmail}");
                        lioUser = new User(lioUserModel, mioContext);
                        LogHelper.writeinfo($"User {lioUserModel.ivstrUserName} authenticated successfully.", ListHelper.Verbose(mioContext));
                        return ResponseHelper.Get(
                            new Login
                            {
                                ioUser = new User(lioUserModel, mioContext),
                                ivstrToken = Auth.Get(lioUser.ioDcModel.ivnumUser, mioContext, "NatAuth"),
                            });
           
                    default:
                        throw new Exception(Resources.lioE_NoCreds);
                }

            }
            catch (Exception lioE)
            {
                LogHelper.write(lioE);
                return ResponseHelper.Get(-1, lioE.Message);
            }
        }
    }
}

