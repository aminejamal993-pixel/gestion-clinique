using Clinique.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace Clinique.Services;

public class CompteStore(IDbContextFactory<CliniqueContext> usine)
{
    public const int LongueurMinimale = 8;
    private readonly object gate = new();
    private readonly PasswordHasher<Utilisateur> hacheur = new();

    public static string NouveauJeton() => Guid.NewGuid().ToString("N");

    public static Utilisateur Creer(PasswordHasher<Utilisateur> hacheur, string nom, string motDePasse, string role, int? medecinId)
    {
        var u = new Utilisateur { Nom = nom, Role = role, MedecinId = medecinId, Jeton = NouveauJeton() };
        u.MotDePasseHache = hacheur.HashPassword(u, motDePasse);
        return u;
    }

    // Comparaison faite en C# : SQLite ne reconnaît pas les majuscules accentuées.
    private static Utilisateur? Chercher(CliniqueContext db, string nom) =>
        db.Utilisateurs.AsEnumerable().FirstOrDefault(x => x.Nom.Equals(nom.Trim(), StringComparison.OrdinalIgnoreCase));

    private static Utilisateur Exiger(CliniqueContext db, string nom) => Chercher(db, nom) ?? throw new KeyNotFoundException("Compte introuvable.");

    private static void VerifierMotDePasse(string motDePasse)
    {
        if (motDePasse.Length < LongueurMinimale)
            throw new ArgumentException($"Le mot de passe doit contenir au moins {LongueurMinimale} caractères.");
    }

    private static void VerifierRole(string role, int? medecinId)
    {
        if (!Roles.Tous.Contains(role)) throw new ArgumentException("Choisissez un rôle.");
        if (role == Roles.Medecin && medecinId is null)
            throw new ArgumentException("Choisissez la fiche du médecin qui utilisera ce compte.");
    }

    private static void GarderUnAdministrateur(CliniqueContext db, Utilisateur sauf)
    {
        if (!db.Utilisateurs.Any(u => u.Nom != sauf.Nom && u.Role == Roles.Administrateur))
            throw new InvalidOperationException("Il doit rester au moins un administrateur.");
    }

    private bool MotDePasseCorrect(Utilisateur u, string motDePasse) =>
        hacheur.VerifyHashedPassword(u, u.MotDePasseHache, motDePasse) != PasswordVerificationResult.Failed;

    public List<Utilisateur> Lister()
    {
        using var db = usine.CreateDbContext();
        return db.Utilisateurs.AsNoTracking().AsEnumerable().OrderBy(u => Array.IndexOf(Roles.Tous, u.Role)).ThenBy(u => u.Nom).ToList();
    }

    public Utilisateur? Trouver(string nom)
    {
        using var db = usine.CreateDbContext();
        return Chercher(db, nom);
    }

    public Utilisateur? Verifier(string nom, string motDePasse) =>
        Trouver(nom) is { } u && MotDePasseCorrect(u, motDePasse) ? u : null;

    public void Ajouter(string nom, string motDePasse, string role, int? medecinId)
    {
        lock (gate)
        {
            using var db = usine.CreateDbContext();
            VerifierRole(role, medecinId);
            VerifierMotDePasse(motDePasse);
            if (Chercher(db, nom) is not null) throw new ArgumentException("Ce nom d’utilisateur existe déjà.");
            db.Utilisateurs.Add(Creer(hacheur, nom.Trim(), motDePasse, role, role == Roles.Medecin ? medecinId : null));
            db.SaveChanges();
        }
    }

    // Sans nouveau mot de passe, l'ancien est conservé.
    public void Modifier(string nom, string role, int? medecinId, string? motDePasse)
    {
        lock (gate)
        {
            using var db = usine.CreateDbContext();
            var u = Exiger(db, nom);
            VerifierRole(role, medecinId);
            if (!string.IsNullOrEmpty(motDePasse)) VerifierMotDePasse(motDePasse);
            if (role != Roles.Administrateur) GarderUnAdministrateur(db, u);
            u.Role = role;
            u.MedecinId = role == Roles.Medecin ? medecinId : null;
            if (!string.IsNullOrEmpty(motDePasse)) u.MotDePasseHache = hacheur.HashPassword(u, motDePasse);
            u.Jeton = NouveauJeton();
            db.SaveChanges();
        }
    }

    public Utilisateur ChangerMotDePasse(string nom, string ancien, string nouveau)
    {
        lock (gate)
        {
            using var db = usine.CreateDbContext();
            var u = Exiger(db, nom);
            if (!MotDePasseCorrect(u, ancien)) throw new ArgumentException("Le mot de passe actuel est incorrect.");
            VerifierMotDePasse(nouveau);
            u.MotDePasseHache = hacheur.HashPassword(u, nouveau);
            u.Jeton = NouveauJeton();
            db.SaveChanges();
            return u;
        }
    }

    public void Supprimer(string nom)
    {
        lock (gate)
        {
            using var db = usine.CreateDbContext();
            var u = Exiger(db, nom);
            GarderUnAdministrateur(db, u);
            db.Utilisateurs.Remove(u);
            db.SaveChanges();
        }
    }
}
