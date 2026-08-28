# Security

This folder documents security-related operations for the platform.

Identity, authentication, authorization, and session management are **not implemented** except for the OTP engine (see [OTP security](otp-security.md)).

Current controls:

- Secret scanning (Gitleaks)
- Dependency vulnerability checks (NuGet audit, `dotnet list package --vulnerable`, npm audit)
- Static analysis (CodeQL)
- Container/IaC scanning (Trivy)
- `.gitignore` rules for secrets and key material
- No production secrets in the repository

See [secrets and configuration](secrets-and-configuration.md).
