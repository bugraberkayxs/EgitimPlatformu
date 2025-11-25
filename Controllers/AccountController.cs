using EgitimPlatformu.Controllers;
using EgitimPlatformu.Models.Entities;
using EgitimPlatformu.Models.ViewModels.Account;
using EgitimPlatformu.Services.Abstract;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using System.Threading.Tasks;

namespace EgitimPlatformu.Controllers
{
    public class AccountController : Controller
    {
        private readonly IAuthService _authService;
        private readonly IUserService _userService;
        private readonly IFileService _fileService;
        private readonly UserManager<User> _userManager; // Doğrudan UserManager'a da ihtiyaç duyabiliriz.

        public AccountController(IAuthService authService, IUserService userService, IFileService fileService, UserManager<User> userManager)
        {
            _authService = authService;
            _userService = userService;
            _fileService = fileService;
            _userManager = userManager;
        }

        // GET: /Account/Register
        [HttpGet]
        [AllowAnonymous] // Herkes erişebilir
        public IActionResult Register()
        {
            if (User.Identity != null && User.Identity.IsAuthenticated)
            {
                return RedirectToAction("Index", "Home"); // Zaten giriş yapmışsa ana sayfaya yönlendir
            }
            return View();
        }

        // POST: /Account/Register
        [HttpPost]
        [AllowAnonymous]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Register(RegisterViewModel model, string? returnUrl = null)
        {
            ViewData["ReturnUrl"] = returnUrl;
            if (ModelState.IsValid)
            {
                var result = await _authService.RegisterUserAsync(model);
                if (result.Succeeded)
                {
                    // Kullanıcıyı hemen login yapalım
                    var user = await _userService.GetUserByEmailAsync(model.Email);
                    if (user != null)
                    {
                        // SignInManager ile login yapmamız lazım, AuthService'e Login metodu ekleyebiliriz
                        // ya da burada SignInManager'ı doğrudan kullanabiliriz.
                        // Şimdilik AuthService'teki LoginUserAsync'i kullanalım.
                        var loginModel = new LoginViewModel { Email = model.Email, Password = model.Password, RememberMe = false };
                        var loginResult = await _authService.LoginUserAsync(loginModel);

                        if (loginResult.Succeeded)
                        {
                            // _logger.LogInformation("User created a new account with password and logged in.");
                            return RedirectToLocal(returnUrl);
                        }
                        // Eğer login olmazsa (ki olmalı), hata mesajı eklenebilir.
                    }
                    return RedirectToLocal(returnUrl);
                }
                AddErrors(result);
            }
            // If we got this far, something failed, redisplay form
            return View(model);
        }

        // GET: /Account/Login
        [HttpGet]
        [AllowAnonymous]
        public IActionResult Login(string? returnUrl = null)
        {
            if (User.Identity != null && User.Identity.IsAuthenticated)
            {
                return RedirectToAction("Index", "Home");
            }
            ViewData["ReturnUrl"] = returnUrl;
            return View();
        }

        // POST: /Account/Login
        [HttpPost]
        [AllowAnonymous]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Login(LoginViewModel model, string? returnUrl = null)
        {
            ViewData["ReturnUrl"] = returnUrl;
            if (ModelState.IsValid)
            {
                var result = await _authService.LoginUserAsync(model);
                if (result.Succeeded)
                {
                    // _logger.LogInformation("User logged in.");
                    return RedirectToLocal(returnUrl);
                }
                if (result.IsLockedOut)
                {
                    // _logger.LogWarning("User account locked out.");
                    ModelState.AddModelError(string.Empty, "Hesabınız kilitlendi. Lütfen daha sonra tekrar deneyin.");
                    return View(model);
                }
                else
                {
                    ModelState.AddModelError(string.Empty, "Giriş denemesi başarısız. E-posta veya şifre hatalı.");
                    return View(model);
                }
            }
            // If we got this far, something failed, redisplay form
            return View(model);
        }

        // POST: /Account/Logout
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize] // Sadece giriş yapmış kullanıcılar çıkış yapabilir
        public async Task<IActionResult> Logout()
        {
            await _authService.LogoutUserAsync();
            // _logger.LogInformation("User logged out.");
            return RedirectToAction(nameof(HomeController.Index), "Home");
        }

        // GET: /Account/Profile
        [HttpGet]
        [Authorize]
        public async Task<IActionResult> Profile()
        {
            var user = await _authService.GetCurrentUserAsync(User);
            if (user == null)
            {
                return NotFound("Kullanıcı bulunamadı.");
            }

            var model = new ProfileViewModel
            {
                UserId = user.Id,
                FirstName = user.FirstName ?? "",
                LastName = user.LastName ?? "",
                Email = user.Email ?? "",
                PhoneNumber = user.PhoneNumber,
                ExistingProfilePictureUrl = user.ProfilePictureUrl
            };
            return View(model);
        }

        // POST: /Account/Profile
        [HttpPost]
        [Authorize]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Profile(ProfileViewModel model)
        {
            if (!ModelState.IsValid)
            {
                return View(model);
            }

            var user = await _userManager.FindByIdAsync(model.UserId); // _authService.GetCurrentUserAsync(User) de kullanılabilir ama Id ile bulmak daha garanti
            if (user == null)
            {
                return NotFound("Güncellenecek kullanıcı bulunamadı.");
            }

            // E-posta değişikliği kontrolü
            var oldEmail = user.Email;
            bool emailChanged = user.Email != model.Email;

            user.FirstName = model.FirstName;
            user.LastName = model.LastName;
            user.Email = model.Email;
            user.PhoneNumber = model.PhoneNumber;

            if (emailChanged)
            {
                user.UserName = model.Email; // UserName'i de e-posta ile senkronize et
                user.EmailConfirmed = false; // E-posta değiştiyse tekrar onay isteyebiliriz (şimdilik false yapıyoruz)
            }


            if (model.ProfilePictureFile != null)
            {
                try
                {
                    user.ProfilePictureUrl = await _fileService.SaveFileAsync(model.ProfilePictureFile, FileType.ProfilePicture, user.ProfilePictureUrl);
                }
                catch (Exception ex)
                {
                    ModelState.AddModelError("ProfilePictureFile", $"Profil resmi yüklenirken bir hata oluştu: {ex.Message}");
                    return View(model);
                }
            }

            var result = await _userManager.UpdateAsync(user);
            if (result.Succeeded)
            {
                // E-posta değiştiyse veya hassas bir bilgi güncellendiyse kullanıcının oturumunu yenilemek iyi bir pratik olabilir.
                await _authService.LogoutUserAsync(); // Önce çıkış yaptır
                var loginViewModel = new LoginViewModel { Email = user.Email!, Password = "", RememberMe = false }; // Şifreyi burada alamayız, kullanıcıyı login ekranına yönlendirmeli.
                                                                                                                    // Ya da sadece session'ı yenilemeliyiz.
                                                                                                                    // await _signInManager.RefreshSignInAsync(user); // Bu daha doğru bir yaklaşım olabilir ama SignInManager'ı inject etmemiz gerekir.
                                                                                                                    // Şimdilik kullanıcıyı login'e yönlendirelim veya sadece başarılı mesajı verelim.

                TempData["SuccessMessage"] = "Profiliniz başarıyla güncellendi.";
                if (emailChanged)
                {
                    TempData["InfoMessage"] = "E-posta adresiniz değiştiği için yeniden giriş yapmanız gerekebilir.";
                    // Kullanıcıyı otomatik olarak login'e yönlendirebiliriz veya bir sonraki etkileşimde login olmasını bekleyebiliriz.
                    // Şimdilik profilde kalmasını sağlıyoruz.
                }
                return RedirectToAction(nameof(Profile));
            }

            AddErrors(result);
            model.ExistingProfilePictureUrl = user.ProfilePictureUrl; // Hata durumunda mevcut resmi tekrar yükle
            return View(model);
        }


        // GET: /Account/ChangePassword
        [HttpGet]
        [Authorize]
        public IActionResult ChangePassword()
        {
            return View();
        }

        // POST: /Account/ChangePassword
        [HttpPost]
        [Authorize]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ChangePassword(ChangePasswordViewModel model)
        {
            if (!ModelState.IsValid)
            {
                return View(model);
            }

            var user = await _authService.GetCurrentUserAsync(User);
            if (user == null)
            {
                return Challenge(); // Kullanıcı bulunamazsa veya yetkisizse
            }

            var changePasswordResult = await _authService.ChangePasswordAsync(user, model.CurrentPassword, model.NewPassword);
            if (changePasswordResult.Succeeded)
            {
                // _logger.LogInformation("User changed their password successfully.");
                TempData["SuccessMessage"] = "Şifreniz başarıyla değiştirildi.";
                return RedirectToAction(nameof(Profile)); // Ya da anasayfaya veya başka bir yere
            }

            AddErrors(changePasswordResult);
            return View(model);
        }


        // GET: /Account/AccessDenied
        [HttpGet]
        [AllowAnonymous]
        public IActionResult AccessDenied(string? returnUrl = null)
        {
            ViewData["ReturnUrl"] = returnUrl;
            return View();
        }


        #region Helpers

        private void AddErrors(IdentityResult result)
        {
            foreach (var error in result.Errors)
            {
                ModelState.AddModelError(string.Empty, error.Description);
            }
        }

        private IActionResult RedirectToLocal(string? returnUrl)
        {
            if (Url.IsLocalUrl(returnUrl))
            {
                return Redirect(returnUrl);
            }
            else
            {
                return RedirectToAction(nameof(HomeController.Index), "Home");
            }
        }

        #endregion
    }
}