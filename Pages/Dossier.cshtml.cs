using Clinique.Models;
using Clinique.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace Clinique.Pages;

public class DossierModel(CliniqueStore store) : PageModel
{
    public Patient Patient { get; private set; } = new();
    public List<Visite> Visites { get; private set; } = new();
    public List<RendezVous> ACompleter { get; private set; } = new();

    public IActionResult OnGet(int id)
    {
        var data = store.Lire().Pour(User);
        var patient = data.Patients.FirstOrDefault(p => p.Id == id);
        if (patient is null || !store.PeutVoirDossier(id, User.MedecinId()))
        {
            TempData["Erreur"] = "Ce dossier est introuvable ou ne fait pas partie de vos patients.";
            return RedirectToPage("/Patients");
        }
        Patient = patient;
        Visites = store.Historique(id, User.MedecinId());
        ACompleter = data.RendezVous.Where(r => r.PatientId == id && User.PeutConsulter(r)).OrderBy(r => r.Date).ToList();
        return Page();
    }
}
