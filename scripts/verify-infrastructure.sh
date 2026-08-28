#!/usr/bin/env bash
set -euo pipefail

root="$(cd "$(dirname "${BASH_SOURCE[0]}")/.." && pwd)"
cd "$root"

echo "Starting Compose stack..."
docker compose up -d --wait

services=(postgres redis rabbitmq seq prometheus grafana mailpit)
for name in "${services[@]}"; do
  container="identity-${name}"
  health="$(docker inspect --format '{{if .State.Health}}{{.State.Health.Status}}{{else}}none{{end}}' "$container")"
  echo "${container}: ${health}"
  if [[ "$health" != "healthy" ]]; then
    echo "Service ${container} is not healthy" >&2
    docker compose logs --tail=80 "$name" >&2
    exit 1
  fi
done

echo "Probing HTTP endpoints..."
curl -fsS "http://127.0.0.1:${SEQ_HOST_PORT:-5341}/health" >/dev/null
curl -fsS "http://127.0.0.1:${PROMETHEUS_HOST_PORT:-9090}/-/healthy" >/dev/null
curl -fsS "http://127.0.0.1:${GRAFANA_HOST_PORT:-3000}/api/health" >/dev/null
curl -fsS "http://127.0.0.1:${RABBITMQ_MANAGEMENT_HOST_PORT:-15672}" >/dev/null
curl -fsS "http://127.0.0.1:${MAILPIT_UI_HOST_PORT:-8025}/live" >/dev/null

echo "Infrastructure smoke checks passed."
