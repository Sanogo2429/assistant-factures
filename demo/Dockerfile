# Démo publique : les deux API dans un seul conteneur, pour l'hébergement gratuit de Render.
# À construire depuis la racine du projet : docker build -f demo/Dockerfile .
FROM mcr.microsoft.com/dotnet/sdk:9.0-alpine AS compilation
WORKDIR /source
COPY backend/Directory.Build.props backend/Directory.Packages.props ./
COPY backend/src/ src/
ARG TARGETARCH
# Code précompilé (ReadyToRun) : le réveil est plus rapide sur le petit processeur de l'offre gratuite.
RUN dotnet publish src/Lecture/Lecture.Api -c Release -a $TARGETARCH --self-contained false -p:PublishReadyToRun=true -o /publie/lecture \
 && dotnet publish src/Factures/Factures.Api -c Release -a $TARGETARCH --self-contained false -p:PublishReadyToRun=true -o /publie/factures

FROM mcr.microsoft.com/dotnet/aspnet:9.0-alpine
RUN apk add --no-cache tzdata icu-libs
ENV DOTNET_SYSTEM_GLOBALIZATION_INVARIANT=false \
    DEMO=true \
    LECTEUR=Local \
    Demo__Dossier=/app/exemples \
    Lecture__Url=http://127.0.0.1:5002/
WORKDIR /app
COPY --from=compilation /publie/lecture lecture/
COPY --from=compilation /publie/factures factures/
COPY donnees-test/bons-commande.csv exemples/
COPY donnees-test/factures/facture-01.pdf donnees-test/factures/facture-04.pdf \
     donnees-test/factures/facture-05.pdf donnees-test/factures/facture-06.pdf \
     donnees-test/factures/facture-07.pdf donnees-test/factures/facture-08.pdf exemples/factures/
COPY demo/demarrer.sh ./
USER $APP_UID
ENTRYPOINT ["sh", "/app/demarrer.sh"]
