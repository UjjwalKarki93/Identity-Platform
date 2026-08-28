$ErrorActionPreference = "Stop"

$root = Split-Path -Parent $PSScriptRoot
Set-Location $root

Write-Host "Starting Compose stack..."
docker compose up -d --wait
if ($LASTEXITCODE -ne 0) {
    throw "docker compose up failed"
}

$services = @("postgres", "redis", "rabbitmq", "seq", "prometheus", "grafana", "mailpit")
foreach ($name in $services) {
    $container = "identity-$name"
    $health = docker inspect --format "{{if .State.Health}}{{.State.Health.Status}}{{else}}none{{end}}" $container
    Write-Host "${container}: $health"
    if ($health -ne "healthy") {
        docker compose logs --tail 80 $name
        throw "Service $container is not healthy (status: $health)"
    }
}

function Assert-HttpOk([string]$url) {
    $response = Invoke-WebRequest -Uri $url -UseBasicParsing -TimeoutSec 15
    if ($response.StatusCode -lt 200 -or $response.StatusCode -ge 300) {
        throw "Expected HTTP 2xx from $url, received $($response.StatusCode)"
    }
}

$seqPort = if ($env:SEQ_HOST_PORT) { $env:SEQ_HOST_PORT } else { "5341" }
$prometheusPort = if ($env:PROMETHEUS_HOST_PORT) { $env:PROMETHEUS_HOST_PORT } else { "9090" }
$grafanaPort = if ($env:GRAFANA_HOST_PORT) { $env:GRAFANA_HOST_PORT } else { "3000" }
$mailpitPort = if ($env:MAILPIT_UI_HOST_PORT) { $env:MAILPIT_UI_HOST_PORT } else { "8025" }
$rabbitPort = if ($env:RABBITMQ_MANAGEMENT_HOST_PORT) { $env:RABBITMQ_MANAGEMENT_HOST_PORT } else { "15672" }

Write-Host "Probing HTTP endpoints..."
Assert-HttpOk "http://127.0.0.1:${seqPort}/health"
Assert-HttpOk "http://127.0.0.1:${prometheusPort}/-/healthy"
Assert-HttpOk "http://127.0.0.1:${grafanaPort}/api/health"
Assert-HttpOk "http://127.0.0.1:${rabbitPort}/"
Assert-HttpOk "http://127.0.0.1:${mailpitPort}/live"

Write-Host "Infrastructure smoke checks passed."
