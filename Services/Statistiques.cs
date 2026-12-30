using Clinique.Models;

namespace Clinique.Services;

public record Barre(string Nom, int Valeur, int Pourcentage);
public record SemaineActivite(DateTime Debut, int Prevus, int Annules, bool EnCours);

// Statistiques du tableau de bord. Elles comptent des rendez-vous et n'utilisent jamais le contenu médical.
// Les données reçues sont déjà filtrées par Acces.Pour : un médecin n'obtient que ses propres chiffres.
public class Statistiques
{
    // Cinq semaines passées, la semaine en cours et deux semaines à venir.
    private const int SemainesPassees = 5, SemainesAffichees = 8;

    public DateTime Debut { get; }
    public DateTime Fin { get; }
    public int Total { get; }
    public List<SemaineActivite> ParSemaine { get; }
    public List<Barre> ParMedecin { get; }
    public List<Barre> ParStatut { get; }
    // La plus grande valeur sert d'échelle ; 1 au minimum pour ne pas diviser par zéro.
    public int MaxSemaine => Math.Max(1, ParSemaine.Max(s => s.Prevus));

    public Statistiques(CliniqueData data, DateTime aujourdhui)
    {
        var enCours = aujourdhui.Lundi();
        Debut = enCours.AddDays(-7 * SemainesPassees);
        Fin = Debut.AddDays(7 * SemainesAffichees - 1);
        var periode = data.RendezVous.Where(r => r.Date.Date >= Debut && r.Date.Date <= Fin).ToList();
        var maintenus = periode.Where(r => r.Statut != Statuts.Annule).ToList();
        Total = periode.Count;

        ParSemaine = Enumerable.Range(0, SemainesAffichees).Select(i => Debut.AddDays(7 * i)).Select(lundi =>
        {
            var semaine = periode.Where(r => r.Date.Lundi() == lundi).ToList();
            var annules = semaine.Count(r => r.Statut == Statuts.Annule);
            return new SemaineActivite(lundi, semaine.Count - annules, annules, lundi == enCours);
        }).ToList();
        ParMedecin = Barres(data.Medecins.Select(m => (m.NomComplet, maintenus.Count(r => r.MedecinId == m.Id))), maintenus.Count)
            .OrderByDescending(b => b.Valeur).ThenBy(b => b.Nom).ToList();
        ParStatut = Barres(new[] { Statuts.Planifie, Statuts.Termine, Statuts.Annule }
            .Select(s => (s, periode.Count(r => r.Statut == s))), Total).ToList();
    }

    private static IEnumerable<Barre> Barres(IEnumerable<(string Nom, int Valeur)> valeurs, int total) =>
        valeurs.Select(v => new Barre(v.Nom, v.Valeur, total == 0 ? 0 : (int)Math.Round(100.0 * v.Valeur / total)));
}

public static class Semaine
{
    // Le lundi de la semaine qui contient cette date.
    public static DateTime Lundi(this DateTime date) => date.Date.AddDays(-(((int)date.DayOfWeek + 6) % 7));
}
