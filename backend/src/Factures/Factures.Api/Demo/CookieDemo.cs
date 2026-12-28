using Factures.Application.Dtos;

namespace Factures.Api.Demo;

/// <summary>
/// Le préfixe __Host- fait refuser par le navigateur un cookie sans Secure, ou posé par un autre domaine.
/// Illisible en JavaScript, et jamais envoyé avec une action venue d'un autre site.
/// </summary>
public static class CookieDemo
{
    public const string Nom = "__Host-espace-demo";

    public static string? LireJetonDemo(this HttpRequest requete) => requete.Cookies[Nom];

    public static void PoserJetonDemo(this HttpResponse reponse, AccesDemoDto acces) =>
        reponse.Cookies.Append(Nom, acces.Jeton, new CookieOptions
        {
            HttpOnly = true,
            Secure = true,
            SameSite = SameSiteMode.Lax,
            Path = "/",
            Expires = acces.ExpireLe
        });
}
