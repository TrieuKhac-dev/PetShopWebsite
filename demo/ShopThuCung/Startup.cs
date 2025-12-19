using System;
using Microsoft.Owin;
using Owin;
using Microsoft.Owin.Security.Cookies;
using Microsoft.Owin.Security.Google;
using Microsoft.AspNet.Identity;

[assembly: OwinStartup(typeof(ShopThuCung.Startup))]
namespace ShopThuCung
{
    public class Startup
    {
        public void Configuration(IAppBuilder app)
        {  app.UseCookieAuthentication(new CookieAuthenticationOptions
            {
                AuthenticationType = DefaultAuthenticationTypes.ApplicationCookie,
                LoginPath = new PathString("/Account/Login")
            });

             app.UseExternalSignInCookie(DefaultAuthenticationTypes.ExternalCookie);
             app.UseGoogleAuthentication(new GoogleOAuth2AuthenticationOptions()
            {
                ClientId = "314394640413-uktj82npj58dqcg6bkgh5chp5402v4dp.apps.googleusercontent.com",
                ClientSecret = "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",
                CallbackPath = new PathString("/signin-google")
            });
        }
       
    }
}
