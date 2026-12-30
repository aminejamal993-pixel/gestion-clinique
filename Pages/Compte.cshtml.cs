using System.ComponentModel.DataAnnotations;
using Clinique.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace Clinique.Pages;

public class CompteModel(CompteStore comptes) : PageModel
{
    [BindProperty, Required(ErrorMessage = "Saisissez le mot de passe actuel."), StringLength(100), DataType(DataType.Password)]
    public string Ancien { get; set; } = "";
    [BindProperty, Required(ErrorMessage = "Saisissez le nouveau mot de passe."), StringLength(100, ErrorMessage = "Le mot de passe ne doit pas dépasser 100 caractères."), DataType(DataType.Password)]
    public string Nouveau { get; set; } = "";
    [BindProperty, Compare(nameof(Nouveau), ErrorMessage = "Les deux nouveaux mots de passe sont différents."), DataType(DataType.Password)]
    public string? Confirmation { get; set; }

    public async Task<IActionResult> OnPostAsync()
    {
        if (!ModelState.IsValid) return Page();
        try
        {
            var compte = comptes.ChangerMotDePasse(User.Identity!.Name!, Ancien, Nouveau);
            // Les autres sessions se ferment ; celle-ci est renouvelée.
            await ConnexionModel.OuvrirSessionAsync(HttpContext, compte);
        }
        catch (ArgumentException e) { ModelState.AddModelError("", e.Message); return Page(); }
        TempData["Message"] = "Mot de passe modifié.";
        return RedirectToPage();
    }
}
