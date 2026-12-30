# Worldwide Movie Crawler

A .NET 10 and PostgreSQL foundation for ingesting worldwide movie metadata, with Docker Compose and an operations dashboard.

## Final system vision

A worldwide movie intelligence platform that continuously discovers historical, current and upcoming films; normalizes metadata from authorized sources; preserves provenance; and presents reliable, country-aware availability. A resilient .NET 10 and PostgreSQL core, observable background workers, and a clean, accessible control room bring the entire system together.

## Admin experience

The light-themed Framebase dashboard is served from the API root at `/`. It provides a movie-library view, crawl-run summary, health status, and quick links to Swagger and Grafana. The dashboard expects the API routes `/api/movies`, `/api/crawl-runs`, and `/health`.

## Stack

- .NET 10 API and background worker
- PostgreSQL 16
- Docker multi-stage builds and Compose
- Prometheus metrics and Grafana dashboards
- Vector container log collection and Seq log storage
- TMDB metadata ingestion for now-playing, upcoming and discover feeds
- Rights-cleared availability links only; no pirated copies, unauthorized torrents, or paid-service bypass links

## Run locally

1. Copy `.env.example` to `.env`.
2. Set strong unique values for `POSTGRES_PASSWORD` and `GRAFANA_ADMIN_PASSWORD`.
3. Add a TMDB read access token if you want TMDB ingestion.
4. Run:

```bash
docker compose up --build -d
docker compose ps
```

## Local endpoints

| Service | URL |
|---|---|
| Admin dashboard / API | http://localhost:8080/ |
| Swagger | http://localhost:8080/swagger |
| API health | http://localhost:8080/health |
| Prometheus metrics | http://localhost:8080/metrics |
| Grafana | http://localhost:3000 |
| Prometheus | http://localhost:9090 |
| Seq | http://localhost:8081 |
| Worker metrics | http://localhost:9091/metrics |

## Configuration

See `.env.example`. Keep real credentials in your local `.env`; never commit secrets. IMDb bulk import is not included in this repository revision. IMDb datasets have their own usage terms and should only be integrated within the applicable license. Other metadata providers should be integrated only under their current API terms or a separate commercial license.

## Production hardening

Before public deployment, add authentication and authorization to administrative write endpoints, configure TLS and secret management, restrict the Docker socket used by Vector, run migrations as a controlled deployment job, add rate limits and backups, and validate provider licensing. The current Compose file is intended as a development deployment baseline, not a hardened public production environment.
