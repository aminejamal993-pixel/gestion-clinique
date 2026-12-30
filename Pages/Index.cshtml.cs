using Clinique.Models;
using Clinique.Services;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace Clinique.Pages;

public class IndexModel(CliniqueStore store) : PageModel
{
    public CliniqueData Data { get; private set; } = new();
    public List<Medecin> Medecins { get; private set; } = new();
    public List<RendezVous> DuJour { get; private set; } = new();
    public List<RendezVous> Prochains { get; private set; } = new();
    public Statistiques Statistiques { get; private set; } = new(new(), DateTime.Today);
    public int PremiereHeure { get; private set; } = 8;
    public int DerniereHeure { get; private set; } = 17;
    public void OnGet()
    {
        Data = store.Lire().Pour(User);
        Statistiques = new(Data, DateTime.Today);
        var planifies = Data.RendezVous.Where(r => r.Statut == Statuts.Planifie).OrderBy(r => r.Date).ToList();
        DuJour = Data.RendezVous.Where(r => r.Statut != Statuts.Annule && r.Date.Date == DateTime.Today).OrderBy(r => r.Date).ToList();
        Prochains = planifies.Where(r => r.Date.Date > DateTime.Today).Take(5).ToList();
        Medecins = User.EstMedecin()
            ? Data.Medecins.Where(m => m.Id.ToString() == User.FindFirst(Acces.ClaimMedecin)?.Value).ToList()
            : Data.Medecins;
        // La grille s'élargit si un rendez-vous sort des heures habituelles.
        if (DuJour.Count == 0) return;
        PremiereHeure = Math.Min(PremiereHeure, DuJour.Min(r => r.Date.Hour));
        DerniereHeure = Math.Max(DerniereHeure, DuJour.Max(r => r.Date.Hour));
    }
}
