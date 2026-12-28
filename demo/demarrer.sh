#!/bin/sh
# Lance les deux API. Si l'une s'arrête, le conteneur s'arrête aussi et l'hébergeur le relance.
unset ASPNETCORE_HTTP_PORTS

arreter() {
  trap - TERM INT
  kill "$lecture" "$factures" 2>/dev/null
  wait
}
trap 'arreter; exit 0' TERM INT

# Lecture.Api n'écoute que dans le conteneur et ne reçoit pas les accès à la base.
(
  unset POSTGRES_HOST POSTGRES_PORT POSTGRES_DB POSTGRES_USER POSTGRES_PASSWORD ANTHROPIC_API_KEY
  cd /app/lecture && ASPNETCORE_URLS=http://127.0.0.1:5002 exec dotnet Lecture.Api.dll
) &
lecture=$!

# L'hébergeur choisit le port et le donne dans PORT.
(cd /app/factures && ASPNETCORE_URLS="http://0.0.0.0:${PORT:-10000}" exec dotnet Factures.Api.dll) &
factures=$!

while kill -0 "$lecture" 2>/dev/null && kill -0 "$factures" 2>/dev/null; do
  sleep 2 &
  wait $!
done
echo "Une des deux API s'est arrêtée." >&2
arreter
exit 1
