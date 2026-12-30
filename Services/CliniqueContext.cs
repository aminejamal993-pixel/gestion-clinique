using Clinique.Models;
using Microsoft.EntityFrameworkCore;

namespace Clinique.Services;

// Base de données SQLite, dans le fichier Data/clinique.db.
public class CliniqueContext(DbContextOptions<CliniqueContext> options) : DbContext(options)
{
    public DbSet<Patient> Patients => Set<Patient>();
    public DbSet<Medecin> Medecins => Set<Medecin>();
    public DbSet<RendezVous> RendezVous => Set<RendezVous>();
    public DbSet<Consultation> Consultations => Set<Consultation>();
    public DbSet<LigneOrdonnance> LignesOrdonnance => Set<LigneOrdonnance>();
    public DbSet<Utilisateur> Utilisateurs => Set<Utilisateur>();

    // « Restrict » : la base refuse de supprimer une fiche encore utilisée ailleurs.
    protected override void OnModelCreating(ModelBuilder modele)
    {
        modele.Entity<RendezVous>().HasOne<Patient>().WithMany().HasForeignKey(r => r.PatientId).OnDelete(DeleteBehavior.Restrict);
        modele.Entity<RendezVous>().HasOne<Medecin>().WithMany().HasForeignKey(r => r.MedecinId).OnDelete(DeleteBehavior.Restrict);

        // Une seule consultation par rendez-vous.
        modele.Entity<Consultation>().HasOne(c => c.RendezVous).WithOne().HasForeignKey<Consultation>(c => c.RendezVousId).OnDelete(DeleteBehavior.Restrict);
        modele.Entity<Consultation>().HasMany(c => c.Lignes).WithOne().HasForeignKey(l => l.ConsultationId).OnDelete(DeleteBehavior.Cascade);

        modele.Entity<Utilisateur>().HasKey(u => u.Nom);
        modele.Entity<Utilisateur>().HasOne<Medecin>().WithMany().HasForeignKey(u => u.MedecinId).OnDelete(DeleteBehavior.Restrict);
    }
}
