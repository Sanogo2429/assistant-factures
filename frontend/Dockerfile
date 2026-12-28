FROM node:24-alpine AS compilation
WORKDIR /source
COPY package.json package-lock.json ./
RUN npm ci
COPY . .
# Vide : le site et l'API ont la même adresse, nginx transmet /api à Factures.Api.
ENV VITE_API_URL=
# « true » pour la démo publique.
ARG VITE_DEMO=
RUN npm run build

FROM nginx:1.29-alpine
COPY nginx.conf /etc/nginx/conf.d/default.conf
COPY --from=compilation /source/dist /usr/share/nginx/html
