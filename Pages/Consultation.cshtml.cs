using System.ComponentModel.DataAnnotations;
using Clinique.Models;
using Clinique.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace Clinique.Pages;

public class ConsultationModel(CliniqueStore store) : PageModel
{
    public const int LignesMax = 20;

    public class SaisieConsultation
    {
        [StringLength(2000, ErrorMessage = "Les observations ne doivent pas dépasser 2000 caractères.")] public string? Observations { get; set; }
        [Required(ErrorMessage = "Le diagnostic est obligatoire."), StringLength(500, ErrorMessage = "Le diagnostic ne doit pas dépasser 500 caractères.")] public string? Diagnostic { get; set; }
        [StringLength(1000, ErrorMessage = "Les conseils ne doivent pas dépasser 1000 caractères.")] public string? Conseils { get; set; }
        public List<SaisieLigne> Lignes { get; set; } = new();
    }

    public class SaisieLigne
    {
        [StringLength(120, ErrorMessage = "Le nom du médicament ne doit pas dépasser 120 caractères.")] public string? Medicament { get; set; }
        [StringLength(200, ErrorMessage = "La posologie ne doit pas dépasser 200 caractères.")] public string? Posologie { get; set; }
        [StringLength(60, ErrorMessage = "La durée ne doit pas dépasser 60 caractères.")] public string? Duree { get; set; }
        public bool Vide => string.IsNullOrWhiteSpace(Medicament) && string.IsNullOrWhiteSpace(Posologie) && string.IsNullOrWhiteSpace(Duree);
    }

    [BindProperty] public SaisieConsultation Saisie { get; set; } = new();
    public RendezVous RendezVous { get; private set; } = new();
    public Patient Patient { get; private set; } = new();
    public bool Correction { get; private set; }
    public int? LigneAjoutee { get; private set; }

    // Vrai si le rendez-vous appartient au médecin connecté et peut recevoir un compte rendu.
    private bool Charger(int id)
    {
        var data = store.Lire().Pour(User);
        var r = data.RendezVous.FirstOrDefault(r => r.Id == id);
        if (r is null || r.Statut != Statuts.Termine && !User.PeutConsulter(r)) return false;
        RendezVous = r;
        Patient = data.Patients.First(p => p.Id == r.PatientId);
        Correction = r.Statut == Statuts.Termine;
        return true;
    }

    private IActionResult Refuser()
    {
        TempData["Erreur"] = "Ce rendez-vous est introuvable, annulé ou pas encore arrivé.";
        return RedirectToPage("/RendezVous");
    }

    public IActionResult OnGet(int id)
    {
        if (!Charger(id)) return Refuser();
        if (store.TrouverConsultation(id, User.MedecinId()) is { } c)
        {
            Saisie = new() { Observations = c.Observations, Diagnostic = c.Diagnostic, Conseils = c.Conseils };
            Saisie.Lignes.AddRange(c.Lignes.Select(l => new SaisieLigne { Medicament = l.Medicament, Posologie = l.Posologie, Duree = l.Duree }));
        }
        if (Saisie.Lignes.Count == 0) Saisie.Lignes.Add(new());
        return Page();
    }

    // Ajoute une ligne vide à l'ordonnance, sans rien enregistrer et sans perdre la saisie.
    public IActionResult OnPostLigne(int id)
    {
        if (!Charger(id)) return Refuser();
        ModelState.Clear();
        if (Saisie.Lignes.Count < LignesMax)
        {
            LigneAjoutee = Saisie.Lignes.Count;
            Saisie.Lignes.Add(new());
        }
        return Page();
    }

    public IActionResult OnPost(int id)
    {
        if (!Charger(id)) return Refuser();
        for (var i = 0; i < Saisie.Lignes.Count; i++)
        {
            var l = Saisie.Lignes[i];
            if (l.Vide) continue;
            if (string.IsNullOrWhiteSpace(l.Medicament)) ModelState.AddModelError($"Saisie.Lignes[{i}].Medicament", $"Médicament {i + 1} : indiquez son nom, ou videz la ligne.");
            if (string.IsNullOrWhiteSpace(l.Posologie)) ModelState.AddModelError($"Saisie.Lignes[{i}].Posologie", $"Médicament {i + 1} : indiquez la posologie, par exemple « 1 comprimé matin et soir ».");
        }
        if (Saisie.Lignes.Count > LignesMax) ModelState.AddModelError("", $"Une ordonnance contient au plus {LignesMax} médicaments.");
        if (!ModelState.IsValid) return Page();
        try
        {
            store.EnregistrerConsultation(User.MedecinId(), new Consultation
            {
                RendezVousId = id,
                Observations = Saisie.Observations?.Trim(),
                Diagnostic = Saisie.Diagnostic!.Trim(),
                Conseils = Saisie.Conseils?.Trim(),
                Lignes = Saisie.Lignes.Where(l => !l.Vide).Select(l => new LigneOrdonnance { Medicament = l.Medicament!.Trim(), Posologie = l.Posologie!.Trim(), Duree = l.Duree?.Trim() }).ToList()
            });
        }
        catch (Exception e) when (e is KeyNotFoundException or InvalidOperationException) { TempData["Erreur"] = e.Message; return RedirectToPage("/RendezVous"); }
        TempData["Message"] = Correction ? "Consultation corrigée." : "Consultation enregistrée.";
        return RedirectToPage("/Dossier", new { id = Patient.Id });
    }
}
