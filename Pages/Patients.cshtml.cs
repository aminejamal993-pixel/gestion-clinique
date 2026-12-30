using Clinique.Models;
using Clinique.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace Clinique.Pages;

public class PatientsModel(CliniqueStore store) : PageModel
{
    [BindProperty] public Patient Saisie { get; set; } = new();
    public List<Patient> Patients { get; private set; } = new();
    // Pour un médecin : patients dont il peut ouvrir le dossier médical.
    public HashSet<int> Dossiers { get; private set; } = new();
    public string? Recherche { get; private set; }
    public bool Formulaire { get; private set; }
    public Patient? ASupprimer { get; private set; }
    public int Planifies { get; private set; }
    public int Annules { get; private set; }
    public int Terminees { get; private set; }
    private void VerifierDate()
    {
        if (Saisie.DateNaissance.Date > DateTime.Today || Saisie.DateNaissance.Year < 1900)
            ModelState.AddModelError("", "La date de naissance est invalide.");
    }
    private void Charger() { Patients = store.Lire().Pour(User).Patients; Formulaire = true; }
    public IActionResult OnGet(int? modifier, int? supprimer, bool ajouter, string? q)
    {
        if ((ajouter || modifier is not null) && !User.PeutGererAccueil()) return Forbid();
        if (supprimer is not null && !User.EstAdministrateur()) return Forbid();
        var data = store.Lire().Pour(User);
        Patients = data.Patients;
        Formulaire = ajouter;
        if (User.EstMedecin()) Dossiers = data.RendezVous.Where(r => r.Statut != Statuts.Annule).Select(r => r.PatientId).ToHashSet();
        Recherche = q?.Trim();
        if ((modifier ?? supprimer) is not int id)
        {
            if (!string.IsNullOrEmpty(Recherche))
                Patients = Patients.Where(p => $"{p.NomComplet} {p.Nom} {p.Prenom} {p.Telephone}"
                    .Contains(Recherche, StringComparison.CurrentCultureIgnoreCase)).ToList();
            return Page();
        }
        var x = Patients.FirstOrDefault(x => x.Id == id);
        if (x is null) { TempData["Erreur"] = "Patient introuvable."; return RedirectToPage(); }
        if (modifier is not null) { Saisie = x; Formulaire = true; return Page(); }
        ASupprimer = x;
        Planifies = data.RendezVous.Count(r => r.PatientId == id && r.Statut == Statuts.Planifie);
        Terminees = data.RendezVous.Count(r => r.PatientId == id && r.Statut == Statuts.Termine);
        Annules = data.RendezVous.Count(r => r.PatientId == id && r.Statut == Statuts.Annule);
        return Page();
    }
    public IActionResult OnPost()
    {
        if (!User.PeutGererAccueil()) return Forbid();
        VerifierDate();
        if (!ModelState.IsValid) { Charger(); return Page(); }
        store.AjouterPatient(Saisie);
        TempData["Message"] = "Patient ajouté.";
        return RedirectToPage();
    }
    public IActionResult OnPostModifier()
    {
        if (!User.PeutGererAccueil()) return Forbid();
        VerifierDate();
        if (!ModelState.IsValid) { Charger(); return Page(); }
        try { store.ModifierPatient(Saisie); TempData["Message"] = "Patient modifié."; }
        catch (KeyNotFoundException e) { TempData["Erreur"] = e.Message; }
        return RedirectToPage();
    }
    public IActionResult OnPostSupprimer(int id)
    {
        if (!User.EstAdministrateur()) return Forbid();
        try { store.SupprimerPatient(id); TempData["Message"] = "Patient supprimé."; }
        catch (KeyNotFoundException e) { TempData["Erreur"] = e.Message; }
        catch (InvalidOperationException e) { TempData["Erreur"] = e.Message; }
        return RedirectToPage();
    }
}
