using Clinique.Models;
using Clinique.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace Clinique.Pages;

public class RendezVousModel(CliniqueStore store) : PageModel
{
    [BindProperty] public RendezVous Saisie { get; set; } = new();
    public CliniqueData Data { get; private set; } = new();
    public List<RendezVous> Liste { get; private set; } = new();
    public bool Tous { get; private set; }
    // Pour un médecin : rendez-vous passés sans compte rendu.
    public bool ACompleter { get; private set; }
    public bool Formulaire { get; private set; }
    public RendezVous? AAnnuler { get; private set; }
    private void Charger(bool tous = false, bool aCompleter = false)
    {
        Data = store.Lire().Pour(User);
        Tous = tous;
        ACompleter = aCompleter && User.EstMedecin();
        if (ACompleter)
        {
            Liste = Data.RendezVous.Where(User.PeutConsulter).OrderByDescending(r => r.Date).ToList();
            return;
        }
        Liste = tous
            ? Data.RendezVous.OrderByDescending(r => r.Date.Date).ThenBy(r => r.Date).ToList()
            : Data.RendezVous.Where(r => r.Statut == Statuts.Planifie && r.Date >= DateTime.Today).OrderBy(r => r.Date).ToList();
    }
    public IActionResult OnGet(bool ajouter, int? annuler, bool tous, bool aCompleter, int? medecin, DateTime? date)
    {
        if ((ajouter || annuler is not null) && !User.PeutGererAccueil()) return Forbid();
        Charger(tous, aCompleter);
        Formulaire = ajouter;
        // Médecin et créneau choisis dans le calendrier.
        if (medecin is int choisi) Saisie.MedecinId = choisi;
        if (date is { } creneau) Saisie.Date = creneau;
        if (annuler is not int id) return Page();
        AAnnuler = Data.RendezVous.FirstOrDefault(r => r.Id == id && r.Statut == Statuts.Planifie);
        if (AAnnuler is not null) return Page();
        TempData["Erreur"] = "Ce rendez-vous est introuvable, terminé ou déjà annulé.";
        return RedirectToPage();
    }
    public IActionResult OnPost()
    {
        if (!User.PeutGererAccueil()) return Forbid();
        if (Saisie.Date <= DateTime.Now)
            ModelState.AddModelError("", "Choisissez une date future.");
        if (ModelState.IsValid)
        {
            try
            {
                store.AjouterRendezVous(Saisie);
                TempData["Message"] = "Rendez-vous planifié.";
                return RedirectToPage();
            }
            catch (ArgumentException e) { ModelState.AddModelError("", e.Message); }
            catch (InvalidOperationException e) { ModelState.AddModelError("", e.Message); }
        }
        Charger();
        Formulaire = true;
        return Page();
    }
    public IActionResult OnPostAnnuler(int id)
    {
        if (!User.PeutGererAccueil()) return Forbid();
        try { store.Annuler(id); TempData["Message"] = "Rendez-vous annulé."; }
        catch (KeyNotFoundException e) { TempData["Erreur"] = e.Message; }
        catch (InvalidOperationException e) { TempData["Erreur"] = e.Message; }
        return RedirectToPage();
    }
}
