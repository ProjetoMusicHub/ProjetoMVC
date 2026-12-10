using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ProjetoMVC.Data;
using ProjetoMVC.ViewModels;
using ProjetoMVC.Models;
using ProjetoMVC.ViewModels;

namespace ProjetoMVC.Controllers;

public class AccountController : Controller
{
    private readonly AppDbContext _context;
    private readonly PasswordHasher<Usuario> _hasher = new();

    public AccountController(AppDbContext context)
    {
        _context = context;
    }

    [HttpGet("/login")]
    public IActionResult Login(string? returnUrl = null)
    {
        if (User.Identity?.IsAuthenticated == true)
            return RedirectToAction("Index", "Home");

        ViewData["ReturnUrl"] = returnUrl;
        return View("~/Views/Login.cshtml", new LoginViewModel());

    }

    [HttpPost("/login")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Login(LoginViewModel model, string? returnUrl = null)
    {
        ViewData["ReturnUrl"] = returnUrl;

        if (!ModelState.IsValid)
            return View("~/Views/Login.cshtml", model);


        var email = model.Email.Trim();
        var usuario = await _context.Usuario.SingleOrDefaultAsync(u => u.Email == email);

        if (usuario is null || !VerificarSenha(usuario, model.Senha))
        {
            ModelState.AddModelError(string.Empty, "E-mail ou senha inválidos.");
            return View("~/Views/Login.cshtml", model);

        }

        // Se a senha no banco ainda estava em texto puro, converte para hash agora.
        if (!EhHash(usuario.Senha))
        {
            usuario.Senha = _hasher.HashPassword(usuario, model.Senha);
            await _context.SaveChangesAsync();
        }

        var claims = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, usuario.IdUsuario.ToString()),
            new(ClaimTypes.Name, usuario.Nome),
            new(ClaimTypes.Email, usuario.Email)
        };

        if (await _context.Administrador.AnyAsync(a => a.IdAdmin == usuario.IdUsuario))
            claims.Add(new Claim(ClaimTypes.Role, "Administrador"));

        var principal = new ClaimsPrincipal(
            new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme));

        await HttpContext.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme, principal);

        if (!string.IsNullOrWhiteSpace(returnUrl) && Url.IsLocalUrl(returnUrl))
            return LocalRedirect(returnUrl);

        return RedirectToAction("Index", "Home");
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Logout()
    {
        await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
        return RedirectToAction(nameof(Login));
    }

    // Hashes do PasswordHasher (Identity V3) sempre começam com "AQAAAA".
    private static bool EhHash(string senhaArmazenada) =>
        senhaArmazenada.StartsWith("AQAAAA", StringComparison.Ordinal);

    private bool VerificarSenha(Usuario usuario, string senhaDigitada)
    {
        if (EhHash(usuario.Senha))
        {
            return _hasher.VerifyHashedPassword(usuario, usuario.Senha, senhaDigitada)
                != PasswordVerificationResult.Failed;
        }

        // Legado: dados de teste (ex.: 'hash_maria_123') estão em texto puro.
        var a = System.Text.Encoding.UTF8.GetBytes(usuario.Senha);
        var b = System.Text.Encoding.UTF8.GetBytes(senhaDigitada);
        return System.Security.Cryptography.CryptographicOperations.FixedTimeEquals(a, b);
    }
}
