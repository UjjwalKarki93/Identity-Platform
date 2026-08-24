# Identity Platform Documentation

## Overview

This documentation describes the architecture, authentication flows,
security model, infrastructure, and operational behavior of the
Identity Platform.

The project is designed as a production-oriented authentication and
authorization platform demonstrating:

- Secure user registration
- Email verification
- Password authentication
- JWT access tokens
- Rotating refresh tokens
- Refresh-token reuse detection
- TOTP-based MFA
- Recovery codes
- Password reset
- Session management
- RBAC and policy-based authorization
- Redis-backed distributed state
- RabbitMQ asynchronous processing
- Transactional Outbox
- Background workers
- Rate limiting
- Security audit logging
- Structured logging
- Metrics and tracing
- Docker-based infrastructure
- GitHub Actions CI/CD

---

# Documentation Structure

## Architecture

- [Authentication](architecture/authentication.md)
- [Authorization](architecture/authorization.md)
- [Sessions](architecture/sessions.md)
- [Messaging](architecture/messaging.md)

## Authentication Flows

- [Registration](flows/registration.md)
- [Email Verification](flows/email-verification.md)
- [Login](flows/login.md)
- [MFA](flows/mfa.md)
- [Refresh Token](flows/refresh-token.md)
- [Logout](flows/logout.md)
- [Password Reset](flows/password-reset.md)

## Security

- [Authentication Security](security/authentication-security.md)
- [Token Security](security/token-security.md)
- [Threat Model](security/threat-model.md)

## Architecture Decisions

- ADR-001: Architecture
- ADR-002: PostgreSQL
- ADR-003: Redis
- ADR-004: RabbitMQ
- ADR-005: JWT and Refresh Tokens
- ADR-006: TOTP MFA
- ADR-007: Rate Limiting
- ADR-008: Transactional Outbox

---

# Core Architecture

```mermaid
flowchart TD
    Client[React Client]

    API[ASP.NET Core API]

    DB[(PostgreSQL)]
    Redis[(Redis)]
    Rabbit[RabbitMQ]

    Worker[Background Workers]

    Seq[Seq]
    Prom[Prometheus]
    Grafana[Grafana]

    Client --> API

    API --> DB
    API --> Redis
    API --> DB

    DB --> Outbox[Transactional Outbox]
    Outbox --> Rabbit

    Rabbit --> Worker

    API --> Seq
    Worker --> Seq

    API --> Prom
    Worker --> Prom

    Prom --> Grafana