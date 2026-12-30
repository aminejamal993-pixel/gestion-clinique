using Clinique.Models;
using Clinique.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace Clinique.Pages;

public class MedecinsModel(CliniqueStore store, CompteStore comptes) : PageModel
{
    [BindProperty] public Medecin Saisie { get; set; } = new();
    public List<Medecin> Medecins { get; private set; } = new();
    public bool Formulaire { get; private set; }
    public string? CompteLie { get; private set; }
    public Medecin? ASupprimer { get; private set; }
    public int Planifies { get; private set; }
    public int Annules { get; private set; }
    public int Terminees { get; private set; }
    private void Charger() { Medecins = store.Lire().Medecins; Formulaire = true; }
    private string? TrouverCompte(int id) => comptes.Lister().FirstOrDefault(u => u.MedecinId == id)?.Nom;
    public IActionResult OnGet(int? modifier, int? supprimer, bool ajouter)
    {
        if ((ajouter || (modifier ?? supprimer) is not null) && !User.EstAdministrateur()) return Forbid();
        var data = store.Lire();
        Medecins = data.Medecins;
        Formulaire = ajouter;
        if ((modifier ?? supprimer) is not int id) return Page();
        var x = Medecins.FirstOrDefault(x => x.Id == id);
        if (x is null) { TempData["Erreur"] = "Médecin introuvable."; return RedirectToPage(); }
        if (modifier is not null) { Saisie = x; Formulaire = true; return Page(); }
        ASupprimer = x;
        CompteLie = TrouverCompte(id);
        Planifies = data.RendezVous.Count(r => r.MedecinId == id && r.Statut == Statuts.Planifie);
        Terminees = data.RendezVous.Count(r => r.MedecinId == id && r.Statut == Statuts.Termine);
        Annules = data.RendezVous.Count(r => r.MedecinId == id && r.Statut == Statuts.Annule);
        return Page();
    }
    public IActionResult OnPost()
    {
        if (!User.EstAdministrateur()) return Forbid();
        if (!ModelState.IsValid) { Charger(); return Page(); }
        store.AjouterMedecin(Saisie);
        TempData["Message"] = "Médecin ajouté.";
        return RedirectToPage();
    }
    public IActionResult OnPostModifier()
    {
        if (!User.EstAdministrateur()) return Forbid();
        if (!ModelState.IsValid) { Charger(); return Page(); }
        try { store.ModifierMedecin(Saisie); TempData["Message"] = "Médecin modifié."; }
        catch (KeyNotFoundException e) { TempData["Erreur"] = e.Message; }
        return RedirectToPage();
    }
    public IActionResult OnPostSupprimer(int id)
    {
        if (!User.EstAdministrateur()) return Forbid();
        // Sinon le compte resterait lié à un médecin qui n'existe plus.
        if (TrouverCompte(id) is { } nom)
        {
            TempData["Erreur"] = $"Suppression impossible : le compte « {nom} » est lié à ce médecin.";
            return RedirectToPage();
        }
        try { store.SupprimerMedecin(id); TempData["Message"] = "Médecin supprimé."; }
        catch (KeyNotFoundException e) { TempData["Erreur"] = e.Message; }
        catch (InvalidOperationException e) { TempData["Erreur"] = e.Message; }
        return RedirectToPage();
    }
}
