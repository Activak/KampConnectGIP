# Infra

Alles om KampConnect op een server te draaien: compose-bestanden en de configuratie van de servers
en de reverse proxy. Geheimen horen hier niet; die staan in de omgevingsvariabelen van de server.

Staging op de lokale k3s-cluster: zie [k8s/README.md](k8s/README.md).

Statusscherm voor die cluster (de waakhond): zie [waakhond/README.md](waakhond/README.md).

Lokaal alle services starten gebeurt niet hier, maar met de Aspire AppHost in
`backend/800 - Hosting/KampConnect.Hosting.AppHost`.
