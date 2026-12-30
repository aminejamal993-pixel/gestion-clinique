using System.Security.Claims;
using Clinique.Models;

namespace Clinique.Services;

// Règles d'accès de l'application, réunies au même endroit.
public static class Acces
{
    public const string ClaimMedecin = "MedecinId";
    public const string ClaimJeton = "Jeton";

    public static bool EstAdministrateur(this ClaimsPrincipal u) => u.IsInRole(Roles.Administrateur);
    public static bool EstMedecin(this ClaimsPrincipal u) => u.IsInRole(Roles.Medecin);

    // La fiche du médecin connecté ; -1 pour les autres rôles.
    public static int MedecinId(this ClaimsPrincipal u) =>
        u.EstMedecin() && int.TryParse(u.FindFirstValue(ClaimMedecin), out var id) ? id : -1;

    // Un médecin écrit le compte rendu à partir du jour du rendez-vous.
    public static bool PeutConsulter(this ClaimsPrincipal u, RendezVous r) =>
        r.MedecinId == u.MedecinId() && r.Statut == Statuts.Planifie && r.Date.Date <= DateTime.Today;

    // Patients (ajout, modification) et rendez-vous (planification, annulation).
    public static bool PeutGererAccueil(this ClaimsPrincipal u) => u.EstAdministrateur() || u.IsInRole(Roles.Secretaire);

    // Un médecin ne voit que ses rendez-vous et les patients concernés.
    public static CliniqueData Pour(this CliniqueData data, ClaimsPrincipal u)
    {
        if (u.PeutGererAccueil()) return data;
        var id = u.MedecinId();
        var rendezVous = data.RendezVous.Where(r => r.MedecinId == id).ToList();
        return new CliniqueData
        {
            Medecins = data.Medecins,
            RendezVous = rendezVous,
            Patients = data.Patients.Where(p => rendezVous.Any(r => r.PatientId == p.Id)).ToList()
        };
    }
}
