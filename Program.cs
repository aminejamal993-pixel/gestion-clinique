using System.Security.Claims;
using Clinique.Models;
using Clinique.Services;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);
if (args.Contains("demo")) builder.Logging.SetMinimumLevel(LogLevel.Warning);
builder.Services.AddRazorPages(options =>
{
    // Toutes les pages demandent une connexion, sauf la page Connexion.
    options.Conventions.AuthorizeFolder("/");
    options.Conventions.AllowAnonymousToPage("/Connexion");
    // La gestion des comptes est réservée aux administrateurs.
    options.Conventions.AuthorizePage("/Utilisateurs", "Administration");
    // Le contenu médical est réservé aux médecins.
    options.Conventions.AuthorizePage("/Dossier", "Medical");
    options.Conventions.AuthorizePage("/Consultation", "Medical");
    options.Conventions.AuthorizePage("/Ordonnance", "Medical");
}).AddMvcOptions(options =>
{
    var messages = options.ModelBindingMessageProvider;
    messages.SetValueMustNotBeNullAccessor(_ => "Un champ obligatoire est vide.");
    messages.SetAttemptedValueIsInvalidAccessor((_, _) => "Une valeur saisie n’est pas valide.");
});
builder.Services.AddAuthorization(options =>
{
    options.AddPolicy("Administration", p => p.RequireRole(Roles.Administrateur));
    options.AddPolicy("Medical", p => p.RequireRole(Roles.Medecin));
});
builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(options =>
    {
        options.LoginPath = "/Connexion";
        options.AccessDeniedPath = "/AccesRefuse";
        options.ExpireTimeSpan = TimeSpan.FromMinutes(30);
        // La session se ferme si le compte a été supprimé ou modifié depuis la connexion.
        options.Events.OnValidatePrincipal = async contexte =>
        {
            var comptes = contexte.HttpContext.RequestServices.GetRequiredService<CompteStore>();
            var compte = comptes.Trouver(contexte.Principal?.Identity?.Name ?? "");
            if (compte is not null && compte.Jeton == contexte.Principal!.FindFirstValue(Acces.ClaimJeton)) return;
            contexte.RejectPrincipal();
            await contexte.HttpContext.SignOutAsync();
        };
    });
var dossier = Path.Combine(builder.Environment.ContentRootPath, "Data");
Directory.CreateDirectory(dossier);
builder.Services.AddDbContextFactory<CliniqueContext>(options =>
    options.UseSqlite($"Data Source={Path.Combine(dossier, "clinique.db")}"));
builder.Services.AddSingleton<CliniqueStore>();
builder.Services.AddSingleton<CompteStore>();
var app = builder.Build();
using (var db = app.Services.GetRequiredService<IDbContextFactory<CliniqueContext>>().CreateDbContext())
{
    Initialisation.Preparer(db, dossier, app.Logger);
    // « dotnet run demo » ajoute des données fictives, puis s'arrête.
    if (args.Contains("demo"))
    {
        // Copie de la base avant l'ajout, à côté de l'originale.
        var copie = Path.Combine(dossier, $"clinique-avant-demo-{DateTime.Now:yyyyMMdd-HHmmss}.db");
        db.Database.ExecuteSql($"VACUUM INTO {copie}");
        Console.WriteLine($"Copie de la base : {copie}");
        Console.WriteLine($"{DonneesDemo.Ajouter(db, DateTime.Today)} rendez-vous fictifs ajoutés.");
        return;
    }
}
app.UseRequestLocalization("fr-FR");
app.UseStaticFiles();
app.UseRouting();
app.UseAuthentication();
app.UseAuthorization();
app.MapRazorPages();
app.Run();
