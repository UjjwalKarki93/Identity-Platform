# CI/CD

## Policy

| Event        | Required checks                                      | Images                         |
|--------------|------------------------------------------------------|--------------------------------|
| Pull request | Build, unit tests, API tests, integration tests, security | Not published                  |
| `main`       | Same checks as pull requests                         | Build and publish to GHCR      |

Images are never published from pull requests. Images are never published from a commit that failed tests. The Docker workflow calls the CI workflow and publishes only after that job succeeds.

## Workflows

| File | Purpose |
|------|---------|
| `.github/workflows/ci.yml` | Checkout, .NET restore/build, unit tests, API tests, Testcontainers integration tests, frontend build |
| `.github/workflows/docker.yml` | On `main` only: re-run CI, then build/push API, worker, and frontend images to GitHub Container Registry |
| `.github/workflows/security.yml` | Gitleaks, NuGet/npm vulnerability lists, CodeQL, Trivy filesystem/IaC scan |

## Testcontainers

Integration tests start PostgreSQL, Redis, and RabbitMQ themselves. CI does not depend on manually configured external infrastructure or the Compose stack.

## GitHub Container Registry

Images (lowercase owner):

- `ghcr.io/<owner>/identity-api`
- `ghcr.io/<owner>/identity-workers`
- `ghcr.io/<owner>/identity-web`

Tags: git SHA and `main`.

The Docker workflow uses `packages: write` and `GITHUB_TOKEN` to authenticate to `ghcr.io`. No registry password is stored in the repository.

## Secrets

GitHub Actions does not need extra secrets for this phase:

- `GITHUB_TOKEN` is provided by GitHub for GHCR and CodeQL.
- Do not add JWT keys, database passwords, or OAuth secrets to Actions until those features exist.

Configure production values in the deployment environment, not in workflow YAML.

## Running CI locally

```bash
dotnet restore Identity.Platform.slnx
dotnet build Identity.Platform.slnx --configuration Release
dotnet test Identity.Platform.slnx --configuration Release --no-build --logger "console;verbosity=normal"
cd frontend && npm ci && npm run build
```

You cannot fully emulate GitHub-hosted CodeQL, Gitleaks, and Trivy without Docker images for those tools. Approximate them if Docker is available:

```bash
docker run --rm -v "$PWD:/repo" zricethezav/gitleaks:v8.24.3 detect --source=/repo --config=/repo/.gitleaks.toml --redact --exit-code=1
```

## Dependabot

`.github/dependabot.yml` updates NuGet, npm, and GitHub Actions weekly so dependency vulnerability checks stay current.
