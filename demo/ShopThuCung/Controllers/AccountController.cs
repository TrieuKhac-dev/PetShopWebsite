using System;
using System.Linq;
using System.Net;
using System.Security.Claims;
using System.Threading.Tasks;
using System.Web.Mvc;
using System.Web.Security;
using ShopThuCung.Models;
using ShopThuCung.Models.ViewModel;
using Microsoft.Owin.Security;
using Microsoft.Owin.Host.SystemWeb;
using Microsoft.AspNet.Identity.Owin;
using System.Web;
using System.Net.Mail;
using System.Security.Cryptography;
using System.Text;

namespace ShopThuCung.Controllers
{
    public class AccountController : Controller
    {
        private ShopThuCungDBEnti db = new ShopThuCungDBEnti();

        private IAuthenticationManager AuthenticationManager
        {
            get
            {
                 return System.Web.HttpContext.Current.GetOwinContext().Authentication;
            }
        }

        [AllowAnonymous]
        [HttpGet]
        public ActionResult Login(string returnUrl)
        {
            ViewBag.ReturnUrl = returnUrl;
            return View();
        }

        [AllowAnonymous]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Login(LoginVM model)
        {
            if (!ModelState.IsValid)
            {
                return View(model);
            }

            var user = db.Users.FirstOrDefault(u => u.Email == model.Email && u.Password == model.Password);

            if (user != null)
            {
                FormsAuthenticationTicket ticket = new FormsAuthenticationTicket(
                    1,
                    user.Email,
                    DateTime.Now,
                    DateTime.Now.AddHours(1),
                    false,
                    user.Role,
                    FormsAuthentication.FormsCookiePath
                );

                string encrypted = FormsAuthentication.Encrypt(ticket);
                HttpCookie cookie = new HttpCookie(FormsAuthentication.FormsCookieName, encrypted);
                Response.Cookies.Add(cookie);

                UpdateUserSession(user);
                TempData["LoginSuccessMessage"] = $"Chào mừng {user.UserName} đến với Shop Thú Cưng!";
                return RedirectToAction("Index", user.Role == "Admin" ? "Admin" : "Home");
            }

            else
            {
                ModelState.AddModelError("", "Email hoặc mật khẩu không đúng");
                return View(model);
            }
        }
        private async Task SendMail(string toEmail, string subject, string body)
        {
            MailMessage mail = new MailMessage();
            mail.From = new MailAddress("yourgmail@gmail.com", "Shop Thú Cưng");
            mail.To.Add(toEmail);
            mail.Subject = subject;
            mail.Body = body;
            mail.IsBodyHtml = true;

            SmtpClient smtp = new SmtpClient("smtp.gmail.com", 587);
            smtp.Credentials = new NetworkCredential(
                "huannvo3010@gmail.com",
                "nnwl supl wccv ebwm"
            );
            smtp.EnableSsl = true;

            await smtp.SendMailAsync(mail);
        }

        [AllowAnonymous]
        [HttpGet]
        public ActionResult Register()
        {
            return View();
        }

        [AllowAnonymous]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<ActionResult> Register(RegisterVM model)
        {
            if (!ModelState.IsValid)
                return View(model);

            // Kiểm tra trùng Email
            if (db.Users.Any(u => u.Email == model.Email))
            {
                ModelState.AddModelError("Email", "Email đã được đăng ký");
                return View(model);
            }

            // Kiểm tra trùng Số điện thoại
            if (db.Users.Any(u => u.PhoneNumber == model.PhoneNumber))
            {
                ModelState.AddModelError("PhoneNumber", "Số điện thoại đã được đăng ký");
                return View(model);
            }

            // LƯU TẠM thông tin đăng ký
            Session["RegisterVM"] = model;

            // TẠO OTP
            string otp = new Random().Next(100000, 999999).ToString();

            Session["EmailOTP"] = new EmailOtpModel
            {
                OtpCode = otp,
                ExpireTime = DateTime.Now.AddMinutes(3)
            };

            string body = $@"
        <h3>XÁC THỰC EMAIL</h3>
        <p>Mã OTP của bạn:</p>
        <h2>{otp}</h2>
        <p>Có hiệu lực trong 3 phút</p>
    ";

            await SendMail(model.Email, "Xác thực đăng ký", body);

            TempData["Email"] = model.Email;

            return RedirectToAction("VerifyOtp");
        }


        private string HashPassword(string password)
        {
            using (SHA256 sha = SHA256.Create())
            {
                byte[] bytes = Encoding.UTF8.GetBytes(password);
                byte[] hash = sha.ComputeHash(bytes);

                StringBuilder sb = new StringBuilder();
                foreach (byte b in hash)
                {
                    sb.Append(b.ToString("x2"));
                }
                return sb.ToString();
            }
        }

        [AllowAnonymous]
        [HttpGet]
        public ActionResult VerifyOtp()
        {
            return View();
        }

        [AllowAnonymous]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult VerifyOtp(string otp)
        {
            var sessionOtp = Session["EmailOTP"] as EmailOtpModel;
            var registerVm = Session["RegisterVM"] as RegisterVM;

            if (sessionOtp == null || registerVm == null)
            {
                ViewBag.Error = "Phiên đăng ký đã hết hạn";
                return View();
            }

            if (DateTime.Now > sessionOtp.ExpireTime ||
                sessionOtp.OtpCode != otp)
            {
                ViewBag.Error = "OTP sai hoặc đã hết hạn";
                return View();
            }
            //  OTP ĐÚNG → TẠO USER
            Users user = new Users
            {
                UserName = registerVm.UserName,
                Email = registerVm.Email,
                Password = registerVm.Password,
                PhoneNumber = registerVm.PhoneNumber,
                Role = "Customer"
            };

            db.Users.Add(user);
            db.SaveChanges();

            Session.Remove("EmailOTP");
            Session.Remove("RegisterVM");

            TempData["RegisterSuccess"] = "Đăng ký thành công!";
            return RedirectToAction("Login");
        }


        //[AllowAnonymous]
        //[HttpGet]
        //public ActionResult Register()
        //{
        //    return View();
        //}

        //[AllowAnonymous]
        //[HttpPost]
        //[ValidateAntiForgeryToken]
        //public ActionResult Register(RegisterVM model)
        //{
        //    if (!ModelState.IsValid)
        //    {
        //        return View(model);
        //    }

        //    if (db.Users.Any(u => u.Email == model.Email))
        //    {
        //        ModelState.AddModelError("Email", "Email đã được đăng ký");
        //        return View(model);
        //    }

        //    if (db.Users.Any(u => u.PhoneNumber == model.PhoneNumber))
        //    {
        //        ModelState.AddModelError("PhoneNumber", "Số điện thoại đã được đăng ký");
        //        return View(model);
        //    }

        //    Users newUser = new Users
        //    {
        //        UserName = model.UserName,
        //        Email = model.Email,
        //        Password = model.Password,
        //        PhoneNumber = model.PhoneNumber,
        //        Role = "User"
        //    };

        //    db.Users.Add(newUser);
        //    db.SaveChanges();

        //    TempData["SuccessMessage"] = "Đăng ký tài khoản thành công! Vui lòng đăng nhập.";
        //    return RedirectToAction("Login");
        //}


        [AllowAnonymous]
        public ActionResult Logout()
        {
            FormsAuthentication.SignOut();
            Session.Clear();
            AuthenticationManager.SignOut(Microsoft.AspNet.Identity.DefaultAuthenticationTypes.ExternalCookie);
            return RedirectToAction("Login", "Account");
        }

        [AllowAnonymous]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult ExternalLogin(string provider, string returnUrl)
        {
            if (string.IsNullOrEmpty(provider))
                return RedirectToAction("Login");

            return new ChallengeResult(provider,
                Url.Action("ExternalLoginCallback", "Account", new { ReturnUrl = returnUrl }));
        }

        [AllowAnonymous]
        public async Task<ActionResult> ExternalLoginCallback(string returnUrl)
        {
            var loginInfo = await AuthenticationManager.GetExternalLoginInfoAsync();

            if (loginInfo == null)
                return RedirectToAction("Login");

            var email = loginInfo.Email;

            if (email == null)
                email = loginInfo.DefaultUserName;

            var user = db.Users.FirstOrDefault(u => u.Email == email);

            if (user != null)
            {
                FormsAuthentication.SetAuthCookie(user.Email, false);
                UpdateUserSession(user);
                return RedirectToLocal(returnUrl);
            }


            string userName = email.Split('@')[0];

            int count = 1;
            string finalName = userName;

            while (db.Users.Any(u => u.UserName == finalName))
            {
                finalName = userName + count++;
            }

            var newUser = new Users
            {
                UserName = finalName,
                Email = email,
                Password = Guid.NewGuid().ToString(),
                Role = "User"
            };

            db.Users.Add(newUser);
            db.SaveChanges();
            FormsAuthenticationTicket ticket = new FormsAuthenticationTicket(
                    1,
                    newUser.Email,
                    DateTime.Now,
                    DateTime.Now.AddHours(1),
                    false,
                    newUser.Role,
                    FormsAuthentication.FormsCookiePath
                );

            string enc = FormsAuthentication.Encrypt(ticket);
            Response.Cookies.Add(new HttpCookie(FormsAuthentication.FormsCookieName, enc));
            UpdateUserSession(newUser);

            return RedirectToLocal(returnUrl);
        }

        private void UpdateUserSession(Users user)
        {
            Session["UserName"] = user.UserName;
            Session["UserId"] = user.UserId;
            Session["Role"] = user.Role;
        }

        private class ChallengeResult : HttpUnauthorizedResult
        {
            public ChallengeResult(string provider, string redirectUri)
            {
                LoginProvider = provider;
                RedirectUri = redirectUri;
            }

            public string LoginProvider { get; set; }
            public string RedirectUri { get; set; }

            public override void ExecuteResult(ControllerContext context)
            {
                var properties = new AuthenticationProperties { RedirectUri = RedirectUri };
                context.HttpContext.GetOwinContext().Authentication.Challenge(properties, LoginProvider);
            }
        }

        private ActionResult RedirectToLocal(string returnUrl)
        {
            if (Url.IsLocalUrl(returnUrl))
            {
                return Redirect(returnUrl);
            }
            return RedirectToAction("Index", "Home");
        }

        public ActionResult LoginFacebook()
        {
            return Content("Chức năng Login bằng Facebook đang phát triển");
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                db.Dispose();
            }
            base.Dispose(disposing);
        }
    }
}