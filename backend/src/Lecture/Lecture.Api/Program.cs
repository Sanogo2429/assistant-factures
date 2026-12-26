using Lecture.Api.Configuration;
using Lecture.Api.Lecteurs;
using Microsoft.Extensions.Configuration.Memory;

var app = Lecture.Api.Application.Construire(args);
app.Logger.LogInformation("{Options}", app.Services.GetRequiredService<OptionsLecture>());
await app.RunAsync();

namespace Lecture.Api
{
    /// <summary>Séparé du lancement pour que les tests démarrent la même application.</summary>
    public static class Application
    {
        public static WebApplication Construire(string[] args)
        {
            var builder = WebApplication.CreateBuilder(new WebApplicationOptions
            {
                Args = args,
                ApplicationName = typeof(Application).Assembly.GetName().Name
            });
            if (builder.Environment.IsDevelopment())
            {
                // Le moins prioritaire : une vraie variable d'environnement l'emporte.
                builder.Configuration.Sources.Insert(0, new MemoryConfigurationSource
                {
                    InitialData = FichierEnv.Lire(builder.Environment.ContentRootPath)
                });
            }

            var options = OptionsLecture.Depuis(nom => builder.Configuration[nom]);
            builder.Services.AddSingleton(options);
            builder.Services.AddHttpClient("Claude", FabriqueLecteur.Configurer);
            builder.Services.AddScoped<ILecteurFacture>(s => FabriqueLecteur.Creer(
                options,
                s.GetRequiredService<IHttpClientFactory>().CreateClient("Claude"),
                s.GetRequiredService<ILoggerFactory>()));
            builder.Services.AddControllers();
            builder.Services.AddProblemDetails();

            var app = builder.Build();
            app.UseExceptionHandler(new ExceptionHandlerOptions
            {
                // Une requête refusée par le serveur (trop grosse, coupée) n'est pas une erreur interne.
                StatusCodeSelector = e => e is BadHttpRequestException refus ? refus.StatusCode : 500
            });
            app.UseStatusCodePages();
            app.MapControllers();
            if (options is { ClaudeChoisi: true, ClaudeActif: false })
            {
                app.Logger.LogWarning("LECTEUR=Claude, mais ANTHROPIC_API_KEY est vide : LecteurLocal est utilisé.");
            }
            return app;
        }
    }
}
