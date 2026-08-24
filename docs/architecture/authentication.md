
---

# 2. `docs/architecture/authentication.md`

```markdown
# Authentication Architecture

## Purpose

The authentication subsystem establishes and verifies the identity of
users and creates authenticated sessions.

The authentication system supports:

- Registration
- Email verification
- Password authentication
- MFA
- JWT access tokens
- Refresh tokens
- Session management
- Password reset

---

# Authentication Components

```mermaid
flowchart LR
    Client[React Client]

    API[Authentication API]

    UserDB[(PostgreSQL)]
    Cache[(Redis)]

    JWT[Token Service]

    Outbox[Transactional Outbox]
    Rabbit[RabbitMQ]
    Worker[Worker]

    Client --> API

    API --> UserDB
    API --> Cache
    API --> JWT

    API --> Outbox
    Outbox --> Rabbit
    Rabbit --> Worker