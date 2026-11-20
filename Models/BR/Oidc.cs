
using Microsoft.AspNetCore.Mvc;

namespace Applet.Nat.Api.Br
{
    public class OidcRequest
    {
        public short? ivnroType { get; set; } 
        public int? ivnumIdentityProvider { get; set; } = 0;
        public string? ivstrState { get; set; }
        public string? ivstrCode { get; set; }
        public string? ivstrToken { get; set; }
    }
    public class OidcResponse
    {
        public string? ivstrUrlRedirect { get; set; }
        public string? ivstrClientId { get; set; }
        public string? ivstrState { get; set; }
    }
    public class Oauth2Response
    {
        public string? access_token { get; set; }
        public string? RefreshToken { get; set; }
        public string? token_type { get; set; }
        public int? expires_in { get; set; }
        public string? Error { get; set; }
        
    }
    public class Oauth2TokenRequest
    {
        [FromForm(Name = "grant_type")]
        public string ivstrGrantType { get; set; }

        [FromForm(Name = "client_id")]
        public string ivstrClientId { get; set; }

        [FromForm(Name = "client_secret")]
        public string ivstrClientSecret { get; set; }
    }
}