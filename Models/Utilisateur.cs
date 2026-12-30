namespace Clinique.Models;

public class Utilisateur
{
    public string Nom { get; set; } = "";
    public string MotDePasseHache { get; set; } = "";
    public string Role { get; set; } = "";
    // Uniquement pour le rôle Médecin : la fiche du médecin qui utilise ce compte.
    public int? MedecinId { get; set; }
    // Change avec le rôle ou le mot de passe, ce qui ferme les sessions déjà ouvertes.
    public string Jeton { get; set; } = "";
}

public static class Roles
{
    public const string Administrateur = "Administrateur";
    public const string Secretaire = "Secrétaire";
    public const string Medecin = "Médecin";
    public static readonly string[] Tous = { Administrateur, Secretaire, Medecin };
}
