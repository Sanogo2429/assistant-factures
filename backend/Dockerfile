# Une image par API : « --target lecture » ou « --target factures ».
# global.json n'est pas copié (.dockerignore) : ici, c'est le SDK de l'image qui compile.
FROM mcr.microsoft.com/dotnet/sdk:9.0-alpine AS compilation
WORKDIR /source
COPY Directory.Build.props Directory.Packages.props ./
COPY src/ src/
RUN dotnet publish src/Lecture/Lecture.Api -c Release -o /publie/lecture \
 && dotnet publish src/Factures/Factures.Api -c Release -o /publie/factures

FROM mcr.microsoft.com/dotnet/aspnet:9.0-alpine AS execution
# L'image de base n'a ni les fuseaux horaires (heure de Paris) ni les règles Unicode (accents des fournisseurs).
RUN apk add --no-cache tzdata icu-libs
ENV DOTNET_SYSTEM_GLOBALIZATION_INVARIANT=false
WORKDIR /app
EXPOSE 8080

FROM execution AS lecture
COPY --from=compilation /publie/lecture .
USER $APP_UID
ENTRYPOINT ["dotnet", "Lecture.Api.dll"]

FROM execution AS factures
COPY --from=compilation /publie/factures .
# Créé ici pour que le volume appartienne à l'utilisateur de l'application, qui n'est pas root.
RUN mkdir /documents && chown $APP_UID /documents
USER $APP_UID
ENTRYPOINT ["dotnet", "Factures.Api.dll"]
