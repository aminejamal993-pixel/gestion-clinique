using System.ComponentModel.DataAnnotations;

namespace Clinique.Models;

public abstract class Personne
{
    public int Id { get; set; }
    [Required(ErrorMessage = "Le nom est obligatoire."), StringLength(60, ErrorMessage = "Le nom ne doit pas dépasser 60 caractères.")] public string Nom { get; set; } = "";
    [Required(ErrorMessage = "Le prénom est obligatoire."), StringLength(60, ErrorMessage = "Le prénom ne doit pas dépasser 60 caractères.")] public string Prenom { get; set; } = "";
    public string NomComplet => $"{Prenom} {Nom}";
}

public class Patient : Personne
{
    [DataType(DataType.Date)] public DateTime DateNaissance { get; set; } = DateTime.Today.AddYears(-25);
    public int Age => DateTime.Today.Year - DateNaissance.Year - (DateNaissance.Date > DateTime.Today.AddYears(DateNaissance.Year - DateTime.Today.Year) ? 1 : 0);
    [StringLength(30, ErrorMessage = "Le téléphone ne doit pas dépasser 30 caractères.")] public string? Telephone { get; set; }
}

public class Medecin : Personne
{
    [Required(ErrorMessage = "La spécialité est obligatoire."), StringLength(80, ErrorMessage = "La spécialité ne doit pas dépasser 80 caractères.")] public string Specialite { get; set; } = "";
}

public class RendezVous
{
    public int Id { get; set; }
    [Range(1, int.MaxValue, ErrorMessage = "Choisissez un patient.")] public int PatientId { get; set; }
    [Range(1, int.MaxValue, ErrorMessage = "Choisissez un médecin.")] public int MedecinId { get; set; }
    [DataType(DataType.DateTime)] public DateTime Date { get; set; } = DateTime.Today.AddDays(1).AddHours(9);
    [Required(ErrorMessage = "Le motif est obligatoire."), StringLength(120, ErrorMessage = "Le motif ne doit pas dépasser 120 caractères.")] public string Motif { get; set; } = "";
    public string Statut { get; set; } = Statuts.Planifie;
}

public static class Statuts
{
    public const string Planifie = "Planifié";
    public const string Termine = "Terminé";
    public const string Annule = "Annulé";
}

public class CliniqueData
{
    public List<Patient> Patients { get; set; } = new();
    public List<Medecin> Medecins { get; set; } = new();
    public List<RendezVous> RendezVous { get; set; } = new();
}
