using System.Text.Json;
using Clinique.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace Clinique.Services;

// Au premier démarrage : crée la base, puis reprend les anciens fichiers JSON ou ajoute des exemples fictifs.
public static class Initialisation
{
    public static void Preparer(CliniqueContext db, string dossier, ILogger journal)
    {
        db.Database.EnsureCreated();
        // Il reste toujours au moins un administrateur : sans compte, la base n'a pas encore été remplie.
        if (db.Utilisateurs.Any()) return;

        // Tout est enregistré, ou rien : en cas d'erreur, la reprise recommence au démarrage suivant.
        using var transaction = db.Database.BeginTransaction();
        var data = LireJson<CliniqueData>(Path.Combine(dossier, "clinique.json"));
        var comptes = LireJson<List<Utilisateur>>(Path.Combine(dossier, "utilisateurs.json"));
        if (data is not null || comptes is not null)
            journal.LogInformation("Reprise des fichiers JSON dans la base SQLite. Ces fichiers ne sont pas modifiés.");

        AjouterDonnees(db, data ?? Exemples(), journal);
        AjouterComptes(db, comptes ?? new());
        transaction.Commit();
    }

    private static T? LireJson<T>(string chemin) where T : class =>
        File.Exists(chemin) ? JsonSerializer.Deserialize<T>(File.ReadAllText(chemin)) : null;

    private static void AjouterDonnees(CliniqueContext db, CliniqueData data, ILogger journal)
    {
        db.Patients.AddRange(data.Patients);
        db.Medecins.AddRange(data.Medecins);
        foreach (var r in data.RendezVous)
        {
            if (!data.Patients.Any(p => p.Id == r.PatientId) || !data.Medecins.Any(m => m.Id == r.MedecinId))
            {
                journal.LogWarning("Rendez-vous {Id} non repris : son patient ou son médecin n'existe plus.", r.Id);
                continue;
            }
            db.RendezVous.Add(r);
        }
        db.SaveChanges();
    }

    private static void AjouterComptes(CliniqueContext db, List<Utilisateur> comptes)
    {
        // Fichier créé avant les rôles : les comptes existants gardent leur mot de passe.
        var sansRoles = comptes.All(u => u.Role == "");
        foreach (var u in comptes)
        {
            if (sansRoles)
            {
                u.Role = u.Nom == "admin" ? Roles.Administrateur : Roles.Secretaire;
                u.Jeton = CompteStore.NouveauJeton();
            }
            if (!db.Medecins.Any(m => m.Id == u.MedecinId)) u.MedecinId = null;
        }
        if (sansRoles)
        {
            // Comptes de démonstration : seuls les mots de passe hachés sont enregistrés.
            Demo("admin", "Clinique2026!", Roles.Administrateur);
            Demo("secretaire", "Secretaire2026!", Roles.Secretaire);
            if (db.Medecins.OrderBy(m => m.Id).FirstOrDefault() is { } m)
                Demo("medecin", "Medecin2026!", Roles.Medecin, m.Id);
        }
        db.Utilisateurs.AddRange(comptes);
        db.SaveChanges();

        void Demo(string nom, string motDePasse, string role, int? medecinId = null)
        {
            if (comptes.Any(u => u.Nom.Equals(nom, StringComparison.OrdinalIgnoreCase))) return;
            comptes.Add(CompteStore.Creer(new PasswordHasher<Utilisateur>(), nom, motDePasse, role, medecinId));
        }
    }

    private static CliniqueData Exemples() => new()
    {
        Patients = new()
        {
            new() { Id = 1, Nom = "Amrani", Prenom = "Lina", DateNaissance = new(1996, 4, 12), Telephone = "0600000001" },
            new() { Id = 2, Nom = "Bensaid", Prenom = "Adam", DateNaissance = new(1988, 9, 3), Telephone = "0600000002" }
        },
        Medecins = new()
        {
            new() { Id = 1, Nom = "El Fassi", Prenom = "Sara", Specialite = "Médecine générale" },
            new() { Id = 2, Nom = "Mansouri", Prenom = "Youssef", Specialite = "Pédiatrie" }
        },
        RendezVous = new()
        {
            new() { Id = 1, PatientId = 1, MedecinId = 1, Date = DateTime.Today.AddHours(10), Motif = "Consultation générale" }
        }
    };
}
