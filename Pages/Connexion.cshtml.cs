using System.ComponentModel.DataAnnotations;
using System.Security.Claims;
using Clinique.Models;
using Clinique.Services;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace Clinique.Pages;

public class ConnexionModel(CompteStore comptes) : PageModel
{
    [BindProperty, Required(ErrorMessage = "Saisissez le nom d’utilisateur."), StringLength(60)]
    public string Nom { get; set; } = "";
    [BindProperty, Required(ErrorMessage = "Saisissez le mot de passe."), StringLength(100), DataType(DataType.Password)]
    public string MotDePasse { get; set; } = "";

    public IActionResult OnGet() => User.Identity?.IsAuthenticated == true ? RedirectToPage("/Index") : Page();

    public async Task<IActionResult> OnPostAsync(string? returnUrl)
    {
        if (!ModelState.IsValid) return Page();
        var utilisateur = comptes.Verifier(Nom, MotDePasse);
        if (utilisateur is null)
        {
            ModelState.AddModelError("", "Nom d’utilisateur ou mot de passe incorrect.");
            return Page();
        }
        await OuvrirSessionAsync(HttpContext, utilisateur);
        // On revient à la page demandée, uniquement si elle appartient à l'application.
        return Url.IsLocalUrl(returnUrl) ? LocalRedirect(returnUrl) : RedirectToPage("/Index");
    }
    // Le rôle est placé dans le cookie de session, puis vérifié par chaque page.
    public static Task OuvrirSessionAsync(HttpContext contexte, Utilisateur utilisateur)
    {
        var claims = new List<Claim>
        {
            new(ClaimTypes.Name, utilisateur.Nom),
            new(ClaimTypes.Role, utilisateur.Role),
            new(Acces.ClaimJeton, utilisateur.Jeton)
        };
        if (utilisateur.MedecinId is int id) claims.Add(new(Acces.ClaimMedecin, id.ToString()));
        var identite = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);
        return contexte.SignInAsync(new ClaimsPrincipal(identite));
    }
    public async Task<IActionResult> OnPostQuitterAsync()
    {
        await HttpContext.SignOutAsync();
        TempData["Message"] = "Vous êtes déconnecté.";
        return RedirectToPage();
    }
}
