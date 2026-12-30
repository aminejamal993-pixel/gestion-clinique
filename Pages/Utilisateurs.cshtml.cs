using System.ComponentModel.DataAnnotations;
using Clinique.Models;
using Clinique.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace Clinique.Pages;

// Page réservée aux administrateurs (voir Program.cs).
public class UtilisateursModel(CompteStore comptes, CliniqueStore store) : PageModel
{
    public class Formulaire
    {
        [Required(ErrorMessage = "Le nom d’utilisateur est obligatoire."), StringLength(60, ErrorMessage = "Le nom d’utilisateur ne doit pas dépasser 60 caractères.")]
        [RegularExpression(@"[A-Za-z0-9._\-]+", ErrorMessage = "Le nom d’utilisateur accepte les lettres sans accent, les chiffres, le point et le tiret.")]
        public string Nom { get; set; } = "";
        [Required(ErrorMessage = "Choisissez un rôle.")] public string Role { get; set; } = "";
        public int? MedecinId { get; set; }
        [StringLength(100, ErrorMessage = "Le mot de passe ne doit pas dépasser 100 caractères."), DataType(DataType.Password)] public string? MotDePasse { get; set; }
    }

    [BindProperty] public Formulaire Saisie { get; set; } = new();
    public List<Utilisateur> Utilisateurs { get; private set; } = new();
    public List<Medecin> Medecins { get; private set; } = new();
    public bool Ajout { get; private set; }
    public bool Edition { get; private set; }
    public Utilisateur? ASupprimer { get; private set; }

    public bool EstMoi(string nom) => nom.Equals(User.Identity?.Name, StringComparison.OrdinalIgnoreCase);
    private void Charger() { Utilisateurs = comptes.Lister(); Medecins = store.Lire().Medecins; }

    public IActionResult OnGet(bool ajouter, string? modifier, string? supprimer)
    {
        Charger();
        Ajout = ajouter;
        if ((modifier ?? supprimer) is not { } nom) return Page();
        var u = comptes.Trouver(nom);
        if (u is null) { TempData["Erreur"] = "Compte introuvable."; return RedirectToPage(); }
        if (EstMoi(u.Nom)) return RedirectToPage("/Compte");
        if (modifier is null) { ASupprimer = u; return Page(); }
        Edition = true;
        Saisie = new() { Nom = u.Nom, Role = u.Role, MedecinId = u.MedecinId };
        return Page();
    }

    private void VerifierMedecin()
    {
        if (Saisie.Role == Roles.Medecin && Saisie.MedecinId is int id && !store.Lire().Medecins.Any(m => m.Id == id))
            ModelState.AddModelError("", "Médecin introuvable.");
    }

    public IActionResult OnPost()
    {
        VerifierMedecin();
        if (string.IsNullOrEmpty(Saisie.MotDePasse)) ModelState.AddModelError("", "Le mot de passe est obligatoire.");
        if (ModelState.IsValid)
        {
            try
            {
                comptes.Ajouter(Saisie.Nom, Saisie.MotDePasse!, Saisie.Role, Saisie.MedecinId);
                TempData["Message"] = "Compte ajouté.";
                return RedirectToPage();
            }
            catch (ArgumentException e) { ModelState.AddModelError("", e.Message); }
        }
        Charger();
        Ajout = true;
        return Page();
    }

    public IActionResult OnPostModifier()
    {
        // Un administrateur ne peut pas changer son propre rôle par erreur.
        if (EstMoi(Saisie.Nom)) return RedirectToPage("/Compte");
        VerifierMedecin();
        if (ModelState.IsValid)
        {
            try
            {
                comptes.Modifier(Saisie.Nom, Saisie.Role, Saisie.MedecinId, Saisie.MotDePasse);
                TempData["Message"] = "Compte modifié.";
                return RedirectToPage();
            }
            catch (KeyNotFoundException e) { TempData["Erreur"] = e.Message; return RedirectToPage(); }
            catch (ArgumentException e) { ModelState.AddModelError("", e.Message); }
            catch (InvalidOperationException e) { ModelState.AddModelError("", e.Message); }
        }
        Charger();
        Edition = true;
        return Page();
    }

    public IActionResult OnPostSupprimer(string nom)
    {
        if (EstMoi(nom ?? "")) { TempData["Erreur"] = "Vous ne pouvez pas supprimer votre propre compte."; return RedirectToPage(); }
        try { comptes.Supprimer(nom ?? ""); TempData["Message"] = "Compte supprimé."; }
        catch (KeyNotFoundException e) { TempData["Erreur"] = e.Message; }
        catch (InvalidOperationException e) { TempData["Erreur"] = e.Message; }
        return RedirectToPage();
    }
}
