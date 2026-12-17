# syntax=docker/dockerfile:1
# =====================================================================================
#  Publieke website (React + Vite) → statische bestanden, geserveerd door nginx.
#
#  Let op: VITE_*-variabelen worden tijdens het BOUWEN in de JavaScript gezet.
#  Een image hoort dus bij één omgeving; geef de waarden mee als build-args.
#  Nooit geheimen in VITE_*: alles komt in de browser terecht.
# =====================================================================================

FROM --platform=$BUILDPLATFORM node:24-alpine AS build
WORKDIR /src
COPY package.json package-lock.json ./
RUN npm ci
COPY . .

ARG VITE_DASHBOARD_URL
# Lokale .env-bestanden niet gebruiken: enkel de build-args tellen.
RUN rm -f .env .env.* && npm run build

FROM nginxinc/nginx-unprivileged:stable-alpine AS app
COPY nginx.conf /etc/nginx/conf.d/default.conf
COPY --from=build /src/dist /usr/share/nginx/html
EXPOSE 8080
