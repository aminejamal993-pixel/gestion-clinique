using Clinique.Models;
using Clinique.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace Clinique.Pages;

public class CalendrierModel(CliniqueStore store) : PageModel
{
    public CliniqueData Data { get; private set; } = new();
    public Medecin? Medecin { get; private set; }
    public List<RendezVous> Liste { get; private set; } = new();
    public List<DateTime> Jours { get; private set; } = new();
    public DateTime Lundi { get; private set; }
    public int PremiereHeure { get; private set; } = 8;
    public int DerniereHeure { get; private set; } = 17;

    public IActionResult OnGet(int? medecin, DateTime? semaine)
    {
        // Un médecin n'ouvre que son propre calendrier.
        if (User.EstMedecin() && medecin is not null && medecin != User.MedecinId()) return Forbid();
        Data = store.Lire().Pour(User);
        Medecin = User.EstMedecin()
            ? Data.Medecins.FirstOrDefault(m => m.Id == User.MedecinId())
            : Data.Medecins.FirstOrDefault(m => m.Id == medecin) ?? Data.Medecins.OrderBy(m => m.Nom).FirstOrDefault();

        var date = semaine is { Year: > 1900 and < 3000 } choisie ? choisie : DateTime.Today;
        Lundi = date.Lundi();
        Liste = Data.RendezVous
            .Where(r => r.MedecinId == Medecin?.Id && r.Statut != Statuts.Annule && r.Date.Lundi() == Lundi)
            .OrderBy(r => r.Date).ToList();

        // Le dimanche n'apparaît que s'il contient un rendez-vous.
        var nombre = Liste.Any(r => r.Date.DayOfWeek == DayOfWeek.Sunday) ? 7 : 6;
        Jours = Enumerable.Range(0, nombre).Select(i => Lundi.AddDays(i)).ToList();
        // La grille s'élargit si un rendez-vous sort des heures habituelles.
        if (Liste.Count > 0)
        {
            PremiereHeure = Math.Min(PremiereHeure, Liste.Min(r => r.Date.Hour));
            DerniereHeure = Math.Max(DerniereHeure, Liste.Max(r => r.Date.Hour));
        }
        return Page();
    }
}
