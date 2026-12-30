namespace Clinique.Models;

// Compte rendu écrit par le médecin. Le patient, le médecin et la date viennent du rendez-vous.
public class Consultation
{
    public int Id { get; set; }
    public int RendezVousId { get; set; }
    public RendezVous? RendezVous { get; set; }
    public string? Observations { get; set; }
    public string Diagnostic { get; set; } = "";
    public string? Conseils { get; set; }
    public DateTime EnregistreeLe { get; set; }
    public DateTime? ModifieeLe { get; set; }
    // L'ordonnance : un médicament par ligne, vide si rien n'est prescrit.
    public List<LigneOrdonnance> Lignes { get; set; } = new();
}

public class LigneOrdonnance
{
    public int Id { get; set; }
    public int ConsultationId { get; set; }
    public string Medicament { get; set; } = "";
    public string Posologie { get; set; } = "";
    public string? Duree { get; set; }
}

// Une consultation avec son rendez-vous et son médecin, pour l'affichage.
public record Visite(Consultation Consultation, RendezVous RendezVous, Medecin Medecin);
