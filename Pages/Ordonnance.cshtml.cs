using Clinique.Models;
using Clinique.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace Clinique.Pages;

public class OrdonnanceModel(CliniqueStore store) : PageModel
{
    public Consultation Consultation { get; private set; } = new();
    public Patient Patient { get; private set; } = new();
    public Medecin Medecin { get; private set; } = new();

    // Seul le médecin qui a prescrit peut imprimer l'ordonnance.
    public IActionResult OnGet(int id)
    {
        if (store.TrouverConsultation(id, User.MedecinId()) is not { Lignes.Count: > 0 } c)
        {
            TempData["Erreur"] = "Ordonnance introuvable.";
            return RedirectToPage("/Patients");
        }
        var data = store.Lire();
        Consultation = c;
        Patient = data.Patients.First(p => p.Id == c.RendezVous!.PatientId);
        Medecin = data.Medecins.First(m => m.Id == c.RendezVous!.MedecinId);
        return Page();
    }
}
