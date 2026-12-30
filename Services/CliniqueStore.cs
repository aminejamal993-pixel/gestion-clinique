using Clinique.Models;
using Microsoft.EntityFrameworkCore;

namespace Clinique.Services;

public class CliniqueStore(IDbContextFactory<CliniqueContext> usine)
{
    // Une seule écriture à la fois : la vérification et l'enregistrement ne peuvent pas être séparés.
    private readonly object gate = new();

    public CliniqueData Lire()
    {
        using var db = usine.CreateDbContext();
        return new CliniqueData
        {
            Patients = db.Patients.AsNoTracking().ToList(),
            Medecins = db.Medecins.AsNoTracking().ToList(),
            RendezVous = db.RendezVous.AsNoTracking().ToList()
        };
    }

    public void AjouterPatient(Patient p)
    {
        using var db = usine.CreateDbContext();
        p.Id = 0; // La base choisit le numéro.
        db.Patients.Add(p);
        db.SaveChanges();
    }

    public void AjouterMedecin(Medecin m)
    {
        using var db = usine.CreateDbContext();
        m.Id = 0;
        db.Medecins.Add(m);
        db.SaveChanges();
    }

    public void ModifierPatient(Patient p)
    {
        using var db = usine.CreateDbContext();
        var x = db.Patients.Find(p.Id) ?? throw new KeyNotFoundException("Patient introuvable.");
        x.Nom = p.Nom; x.Prenom = p.Prenom; x.DateNaissance = p.DateNaissance; x.Telephone = p.Telephone;
        db.SaveChanges();
    }

    public void ModifierMedecin(Medecin m)
    {
        using var db = usine.CreateDbContext();
        var x = db.Medecins.Find(m.Id) ?? throw new KeyNotFoundException("Médecin introuvable.");
        x.Nom = m.Nom; x.Prenom = m.Prenom; x.Specialite = m.Specialite;
        db.SaveChanges();
    }

    // Refuse tant qu'un rendez-vous est planifié ou qu'une consultation existe ; les rendez-vous annulés partent avec la fiche.
    public void SupprimerPatient(int id)
    {
        lock (gate)
        {
            using var db = usine.CreateDbContext();
            var x = db.Patients.Find(id) ?? throw new KeyNotFoundException("Patient introuvable.");
            RetirerRendezVous(db, db.RendezVous.Where(r => r.PatientId == id).ToList());
            db.Patients.Remove(x);
            db.SaveChanges();
        }
    }

    public void SupprimerMedecin(int id)
    {
        lock (gate)
        {
            using var db = usine.CreateDbContext();
            var x = db.Medecins.Find(id) ?? throw new KeyNotFoundException("Médecin introuvable.");
            RetirerRendezVous(db, db.RendezVous.Where(r => r.MedecinId == id).ToList());
            db.Medecins.Remove(x);
            db.SaveChanges();
        }
    }

    private static void RetirerRendezVous(CliniqueContext db, List<RendezVous> liste)
    {
        if (liste.Any(r => r.Statut == Statuts.Termine))
            throw new InvalidOperationException("Suppression impossible : des consultations sont enregistrées et doivent être conservées.");
        if (liste.Any(r => r.Statut == Statuts.Planifie))
            throw new InvalidOperationException("Suppression impossible : des rendez-vous sont encore planifiés.");
        db.RendezVous.RemoveRange(liste);
    }

    public void AjouterRendezVous(RendezVous r)
    {
        lock (gate)
        {
            using var db = usine.CreateDbContext();
            if (!db.Patients.Any(p => p.Id == r.PatientId) || !db.Medecins.Any(m => m.Id == r.MedecinId))
                throw new ArgumentException("Patient ou médecin introuvable.");
            if (db.RendezVous.Any(x => x.MedecinId == r.MedecinId && x.Date == r.Date && x.Statut != Statuts.Annule))
                throw new InvalidOperationException("Ce créneau est déjà occupé.");
            r.Id = 0;
            r.Statut = Statuts.Planifie;
            db.RendezVous.Add(r);
            db.SaveChanges();
        }
    }

    public void Annuler(int id)
    {
        lock (gate)
        {
            using var db = usine.CreateDbContext();
            var r = db.RendezVous.Find(id) ?? throw new KeyNotFoundException("Rendez-vous introuvable.");
            if (r.Statut == Statuts.Termine) throw new InvalidOperationException("La consultation est enregistrée : ce rendez-vous ne peut plus être annulé.");
            r.Statut = Statuts.Annule;
            db.SaveChanges();
        }
    }

    // --- Dossier médical : chaque méthode vérifie le médecin connecté. ---

    // Un médecin ouvre le dossier des patients avec qui il a un rendez-vous non annulé.
    public bool PeutVoirDossier(int patientId, int medecinId)
    {
        using var db = usine.CreateDbContext();
        return db.RendezVous.Any(r => r.PatientId == patientId && r.MedecinId == medecinId && r.Statut != Statuts.Annule);
    }

    // Toutes les consultations du patient dans la clinique, la plus récente d'abord.
    public List<Visite> Historique(int patientId, int medecinId)
    {
        if (!PeutVoirDossier(patientId, medecinId)) return new();
        using var db = usine.CreateDbContext();
        return db.Consultations.AsNoTracking().Include(c => c.Lignes.OrderBy(l => l.Id)).Include(c => c.RendezVous)
            .Where(c => c.RendezVous!.PatientId == patientId)
            .Join(db.Medecins, c => c.RendezVous!.MedecinId, m => m.Id, (c, m) => new { c, m })
            .AsEnumerable()
            .Select(x => new Visite(x.c, x.c.RendezVous!, x.m))
            .OrderByDescending(v => v.RendezVous.Date).ToList();
    }

    // La consultation d'un rendez-vous, seulement pour le médecin qui l'a écrite.
    public Consultation? TrouverConsultation(int rendezVousId, int medecinId)
    {
        using var db = usine.CreateDbContext();
        return db.Consultations.AsNoTracking().Include(c => c.Lignes.OrderBy(l => l.Id)).Include(c => c.RendezVous)
            .FirstOrDefault(c => c.RendezVousId == rendezVousId && c.RendezVous!.MedecinId == medecinId);
    }

    // Crée ou corrige la consultation, et marque le rendez-vous comme terminé.
    public void EnregistrerConsultation(int medecinId, Consultation saisie)
    {
        lock (gate)
        {
            using var db = usine.CreateDbContext();
            var r = db.RendezVous.FirstOrDefault(r => r.Id == saisie.RendezVousId && r.MedecinId == medecinId)
                ?? throw new KeyNotFoundException("Rendez-vous introuvable.");
            if (r.Statut == Statuts.Annule) throw new InvalidOperationException("Ce rendez-vous est annulé.");
            if (r.Date.Date > DateTime.Today) throw new InvalidOperationException("Ce rendez-vous n’a pas encore eu lieu.");

            var c = db.Consultations.Include(c => c.Lignes).FirstOrDefault(c => c.RendezVousId == r.Id);
            if (c is null) db.Consultations.Add(c = new() { RendezVousId = r.Id, EnregistreeLe = DateTime.Now });
            else c.ModifieeLe = DateTime.Now;
            c.Observations = saisie.Observations; c.Diagnostic = saisie.Diagnostic; c.Conseils = saisie.Conseils;
            c.Lignes.Clear();
            c.Lignes.AddRange(saisie.Lignes);
            r.Statut = Statuts.Termine;
            db.SaveChanges();
        }
    }
}
