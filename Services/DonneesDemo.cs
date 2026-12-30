using Clinique.Models;
using Microsoft.EntityFrameworkCore;

namespace Clinique.Services;

// Données fictives pour la démonstration, ajoutées par la commande « dotnet run demo ».
// Les tirages dépendent seulement de la date et du médecin : relancer la commande ne crée pas de doublon,
// et la relancer plus tard remplit les nouvelles semaines.
public static class DonneesDemo
{
    private record Modele(string Motif, string Observations, string Diagnostic, string Conseils, params LigneOrdonnance[] Lignes);

    private static readonly (string Prenom, string Nom, int Annee)[] Adultes =
    {
        ("Salma", "Idrissi", 1991), ("Karim", "Tazi", 1974), ("Nadia", "Berrada", 1983), ("Omar", "Alaoui", 1959),
        ("Imane", "Chami", 1999), ("Rachid", "Bennani", 1966)
    };
    private static readonly (string Prenom, string Nom, int Annee)[] Enfants =
    {
        ("Yassine", "Tazi", 2018), ("Aya", "Idrissi", 2020), ("Rayan", "Sefrioui", 2016), ("Malak", "Chami", 2022)
    };

    private static readonly Modele[] Generale =
    {
        new("Consultation générale", "Fièvre et toux depuis deux jours.", "Rhume", "Repos et boissons chaudes.", new LigneOrdonnance { Medicament = "Paracétamol 500 mg", Posologie = "1 comprimé 3 fois par jour", Duree = "3 jours" }),
        new("Suivi", "État général bon, aucun nouveau symptôme.", "Évolution favorable", "Revenir en cas de gêne."),
        new("Contrôle", "Examen normal.", "Bilan de santé normal", "Poursuivre une activité physique régulière."),
        new("Mal de dos", "Douleur lombaire après un effort.", "Lombalgie", "Éviter de porter des charges.", new LigneOrdonnance { Medicament = "Paracétamol 500 mg", Posologie = "1 comprimé 3 fois par jour", Duree = "5 jours" })
    };
    private static readonly Modele[] Pediatrie =
    {
        new("Vaccination", "Enfant en bonne santé.", "Rappel de vaccin effectué", "Surveiller la température pendant 24 heures."),
        new("Suivi de croissance", "Taille et poids dans la moyenne.", "Croissance normale", "Prochain contrôle dans six mois."),
        new("Fièvre", "Température de 38,2 °C, gorge un peu rouge.", "Rhinopharyngite", "Faire boire souvent.", new LigneOrdonnance { Medicament = "Paracétamol sirop", Posologie = "Selon le poids, 3 fois par jour", Duree = "2 jours" })
    };
    private static readonly Modele[] Cardiologie =
    {
        new("Contrôle de tension", "Tension de 12/8.", "Tension normale", "Limiter le sel."),
        new("Électrocardiogramme", "Tracé régulier.", "Électrocardiogramme normal", "Contrôle dans un an."),
        new("Palpitations", "Palpitations en période de stress, examen normal.", "Palpitations sans gravité", "Réduire le café et bien dormir.")
    };

    public static int Ajouter(CliniqueContext db, DateTime aujourdhui)
    {
        // Tout est enregistré, ou rien.
        using var transaction = db.Database.BeginTransaction();
        var adultes = Patients(db, Adultes);
        var enfants = Patients(db, Enfants);
        if (!db.Medecins.Any(m => m.Nom == "Chraibi" && m.Prenom == "Hicham"))
            db.Medecins.Add(new() { Nom = "Chraibi", Prenom = "Hicham", Specialite = "Cardiologie" });
        db.SaveChanges();

        // Un créneau déjà pris, même annulé, n'est jamais modifié.
        var existants = db.RendezVous.AsNoTracking().ToList();
        var medecinsOccupes = existants.Select(r => (r.MedecinId, r.Date)).ToHashSet();
        var patientsOccupes = existants.Select(r => (r.PatientId, r.Date)).ToHashSet();
        var avecCompte = db.Utilisateurs.Where(u => u.MedecinId != null).Select(u => u.MedecinId!.Value).ToHashSet();

        // Les huit semaines des statistiques.
        var statistiques = new Statistiques(new(), aujourdhui);
        var ajoutes = 0;
        foreach (var medecin in db.Medecins.OrderBy(m => m.Id).ToList())
        {
            var pediatre = medecin.Specialite.Contains("diatrie");
            var patients = pediatre ? enfants : adultes;
            var modeles = pediatre ? Pediatrie : medecin.Specialite.Contains("Cardio") ? Cardiologie : Generale;
            for (var jour = statistiques.Debut; jour <= statistiques.Fin; jour = jour.AddDays(1))
            {
                if (jour.DayOfWeek == DayOfWeek.Sunday) continue;
                var tirage = new Random(jour.DayNumber() * 100 + medecin.Id);
                // Les médecins qui ont un compte sont plus chargés ; certaines semaines sont plus calmes.
                var calme = new Random(jour.Lundi().DayNumber()).Next(3) == 0;
                var nombre = tirage.Next(avecCompte.Contains(medecin.Id) ? 1 : 0, calme ? 2 : 3);
                for (var i = 0; i < nombre; i++)
                {
                    // Toutes les valeurs sont tirées avant les conditions, pour garder la même suite à chaque lancement.
                    var heure = tirage.Next(jour.DayOfWeek == DayOfWeek.Saturday ? 4 : 8);
                    var date = jour.AddHours(heure < 4 ? 8 + heure : 10 + heure).AddMinutes(30 * tirage.Next(2));
                    var patient = patients[tirage.Next(patients.Count)];
                    var modele = modeles[tirage.Next(modeles.Length)];
                    int sort = tirage.Next(100), reserve = tirage.Next(2);
                    // Les semaines à venir ne sont remplies qu'à moitié.
                    if (jour.Lundi() > aujourdhui.Lundi() && reserve == 0) continue;
                    if (medecinsOccupes.Contains((medecin.Id, date)) || patientsOccupes.Contains((patient.Id, date))) continue;
                    medecinsOccupes.Add((medecin.Id, date));
                    patientsOccupes.Add((patient.Id, date));

                    var r = new RendezVous { PatientId = patient.Id, MedecinId = medecin.Id, Date = date, Motif = modele.Motif };
                    if (sort < 12) r.Statut = Statuts.Annule;
                    // Quelques rendez-vous passés restent sans compte rendu.
                    else if (jour < aujourdhui.Date && sort < 95) r.Statut = Statuts.Termine;
                    db.RendezVous.Add(r);
                    if (r.Statut == Statuts.Termine)
                        db.Consultations.Add(new()
                        {
                            RendezVous = r, Observations = modele.Observations, Diagnostic = modele.Diagnostic, Conseils = modele.Conseils,
                            EnregistreeLe = date.AddMinutes(25),
                            Lignes = modele.Lignes.Select(l => new LigneOrdonnance { Medicament = l.Medicament, Posologie = l.Posologie, Duree = l.Duree }).ToList()
                        });
                    ajoutes++;
                }
            }
        }
        db.SaveChanges();
        transaction.Commit();
        return ajoutes;
    }

    private static List<Patient> Patients(CliniqueContext db, (string Prenom, string Nom, int Annee)[] personnes)
    {
        var liste = new List<Patient>();
        foreach (var (prenom, nom, annee) in personnes)
        {
            var p = db.Patients.FirstOrDefault(p => p.Nom == nom && p.Prenom == prenom);
            if (p is null) db.Patients.Add(p = new() { Nom = nom, Prenom = prenom, DateNaissance = new(annee, 1 + nom.Length, 3 + prenom.Length), Telephone = "0600000000" });
            liste.Add(p);
        }
        db.SaveChanges();
        return liste;
    }

    private static int DayNumber(this DateTime date) => DateOnly.FromDateTime(date).DayNumber;
}
