using System.Text.Json.Serialization;
using Factures.Api.Configuration;
using Factures.Api.Demo;
using Factures.Api.Erreurs;
using Factures.Application.CasUsage;
using Factures.Application.Interfaces;
using Factures.Application.Services;
using Factures.Infrastructure;
using Factures.Infrastructure.Lecture;
using Microsoft.Extensions.Configuration.Memory;
using Npgsql;

var app = Program.Construire(args);

try
{
    await app.Services.AppliquerMigrationsAsync();
    if (app.Environment.IsDevelopment() && !app.Services.GetRequiredService<ModeDemo>().Actif)
    {
        await Program.ChargerBonsDeTestAsync(app);
    }
}
catch (NpgsqlException e)
{
    app.Logger.LogCritical(
        "PostgreSQL refuse la connexion ({Message}). Lancez « docker compose up -d postgres » et vérifiez .env.",
        e.Message);
    return 1;
}

await app.RunAsync();
return 0;

/// <summary>Séparé du lancement pour que les tests d'intégration démarrent la même application.</summary>
public partial class Program
{
    public static WebApplication Construire(string[] args)
    {
        var builder = WebApplication.CreateBuilder(new WebApplicationOptions
        {
            Args = args,
            ApplicationName = typeof(Program).Assembly.GetName().Name
        });
        var config = builder.Configuration;
        var services = builder.Services;
        var enDeveloppement = builder.Environment.IsDevelopment();

        if (enDeveloppement)
        {
            // En premier, donc le moins prioritaire : une vraie variable d'environnement l'emporte.
            config.Sources.Insert(0, new MemoryConfigurationSource
            {
                InitialData = FichierEnv.Lire(builder.Environment.ContentRootPath)
            });
        }

        var demo = new ModeDemo(config.GetValue("DEMO", false));
        services.AddSingleton(demo);

        string Exiger(string cle) => config[cle] is { Length: > 0 } valeur
            ? valeur
            : throw new InvalidOperationException($"Configuration manquante : {cle}.");

        string Chemin(string cle) => Path.GetFullPath(Exiger(cle), builder.Environment.ContentRootPath);

        services.AjouterInfrastructure(
            new NpgsqlConnectionStringBuilder
            {
                Host = Exiger("POSTGRES_HOST"),
                Port = config.GetValue("POSTGRES_PORT", 5432),
                Database = Exiger("POSTGRES_DB"),
                Username = Exiger("POSTGRES_USER"),
                Password = Exiger("POSTGRES_PASSWORD"),
                // VerifyFull pour une base hébergée : connexion chiffrée, et identité du serveur vérifiée.
                SslMode = config.GetValue("POSTGRES_SSL", SslMode.Prefer),
                // Une base gratuite s'endort au bout de 5 minutes et coupe les connexions restées ouvertes.
                ConnectionIdleLifetime = 60,
                MaxPoolSize = 20
            }.ConnectionString,
            Chemin(demo.Actif ? "Demo:Dossier" : "Documents:Dossier"));

        if (demo.Actif)
        {
            services.AjouterDemo(Chemin("Demo:Dossier"));
            services.AddScoped<OuvrirDemo>();
            services.AddScoped<DeposerExemple>();
            services.AddSingleton<LimitesDemo>();
            services.AddHostedService<PurgeDemo>();
            services.AddHostedService<EchauffementDemo>();
            // Aucun fichier à recevoir : une facture corrigée tient largement dans 64 Ko.
            builder.WebHost.ConfigureKestrel(k => k.Limits.MaxRequestBodySize = 64 * 1024);
        }

        services.AddHttpClient<ILectureClient, LectureClient>(http =>
        {
            http.BaseAddress = new Uri(Exiger("Lecture:Url").TrimEnd('/') + "/");
            http.Timeout = TimeSpan.FromSeconds(90);
        });

        services.AddSingleton(TimeProvider.System);
        services.AddScoped<ControleurFactures>();
        services.AddScoped<DeposerFacture>();
        services.AddScoped<ConsulterFactures>();
        services.AddScoped<CorrigerFacture>();
        services.AddScoped<ValiderFacture>();
        services.AddScoped<RejeterFacture>();
        services.AddScoped<ExporterFactures>();
        services.AddScoped<ConsulterBonsCommande>();
        services.AddScoped<ImporterBonsCommande>();

        services.AddControllers()
            .ConfigureApiBehaviorOptions(o => o.InvalidModelStateResponseFactory = DonneesInvalides.Repondre)
            .AddJsonOptions(o => o.JsonSerializerOptions.Converters.Add(
                new JsonStringEnumConverter(namingPolicy: null, allowIntegerValues: false)));

        services.AddHealthChecks();
        services.AddExceptionHandler<GestionErreurs>();
        // Pour les erreurs produites par ASP.NET lui-même (adresse inconnue, mauvais format…).
        services.AddProblemDetails(o => o.CustomizeProblemDetails = c =>
        {
            c.ProblemDetails.Title = GestionErreurs.Titre(c.ProblemDetails.Status ?? 500);
            c.ProblemDetails.Type = null;
            c.ProblemDetails.Extensions.Clear();
        });

        if (enDeveloppement)
        {
            services.AddSwaggerGen();
            services.AddCors(o => o.AddDefaultPolicy(p => p
                .WithOrigins(Exiger("Cors:Origine"))
                .WithMethods("GET", "POST", "PUT")
                .AllowAnyHeader()
                .WithExposedHeaders("Content-Disposition")));
        }

        var app = builder.Build();

        app.Use((http, suivant) =>
        {
            // Le navigateur ne doit pas deviner un autre type que celui que nous avons vérifié.
            http.Response.Headers.XContentTypeOptions = "nosniff";
            return suivant();
        });
        app.UseExceptionHandler();
        app.UseStatusCodePages();
        if (enDeveloppement)
        {
            app.UseSwagger();
            app.UseSwaggerUI();
            app.UseCors();
        }
        // Ne touche pas à la base : l'hébergeur l'appelle sans cesse, et la base ne pourrait jamais s'endormir.
        app.UseHealthChecks("/api/sante");
        if (demo.Actif)
        {
            app.UseMiddleware<EspaceDemoMiddleware>();
        }
        app.MapControllers();
        return app;
    }

    /// <summary>Charge les bons de test, si aucun bon n'existe encore.</summary>
    public static async Task ChargerBonsDeTestAsync(WebApplication app)
    {
        await using var portee = app.Services.CreateAsyncScope();
        var bons = await portee.ServiceProvider.GetRequiredService<ConsulterBonsCommande>().ListerAsync(default);
        if (bons.Count > 0)
        {
            return;
        }

        var chemin = Path.GetFullPath(
            app.Configuration["DonneesTest:BonsCommande"]!, app.Environment.ContentRootPath);
        var resultat = await portee.ServiceProvider.GetRequiredService<ImporterBonsCommande>()
            .ExecuterAsync(await File.ReadAllBytesAsync(chemin), default);
        app.Logger.LogInformation("{Nombre} bons de commande de test chargés.", resultat.Ajoutes);
    }
}
