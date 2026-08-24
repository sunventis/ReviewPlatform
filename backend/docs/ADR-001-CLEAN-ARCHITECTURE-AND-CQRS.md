# ADR-001: Clean Architecture, Vertical Slices and CQRS

## Status

Accepted — migration completed on 2026-08-22.

## Context

The first backend version had correct project boundaries at a coarse level, but most use-case
orchestration lived in minimal API endpoint classes. Endpoints directly used EF Core, Identity,
transactions, outbox records and domain entities. This made transaction policy repetitive and
made use cases difficult to test without HTTP and SQL Server.

## Decision

ReviewPlatform remains a modular monolith. Use cases are implemented as vertical slices in the
Application project using commands, queries and an in-process mediator.

The dependency rule is:

```text
Domain <- Application <- Infrastructure <- Api
```

- Domain contains entities, value rules and domain behavior.
- Application contains commands, queries, handlers, validators, result contracts and ports.
- Infrastructure implements persistence, Identity, messaging, link and external-service ports.
- Api maps HTTP requests to commands/queries and maps Application results to HTTP responses.

The mediator is owned by the solution instead of a third-party package. It supports request
handlers and ordered pipeline behaviors. Transactional commands implement
`ITransactionalCommand`; SQL Server execution strategy and transaction ownership are handled once
by `TransactionBehavior` and `EfTransactionExecutor`.

## Rules

1. New endpoints must not inject `ApplicationDbContext`, `UserManager` or `SignInManager`.
2. Endpoints must not open transactions or create outbox records.
3. Commands change state; queries do not change state.
4. Input validation belongs to request validators; domain invariants remain in Domain entities.
5. Application handlers depend only on Application ports and Domain types.
6. Infrastructure repositories may use EF Core and Identity.
7. Multi-record state changes use the transaction pipeline.
8. External side effects are represented by outbox messages inside the same transaction.
9. Layer dependency tests are mandatory and run in CI.

## Completed migration

1. QR creation, QR management and feedback submission.
2. Tenant provisioning and owner onboarding.
3. Authentication, account recovery, users and invitations.
4. Business, location and touchpoint management.
5. Public survey and feedback management queries and commands.
6. Subscription, platform management, operations and privacy.
7. Direct persistence, transaction and Identity dependencies removed from all endpoint classes.

The transitional coexistence period is over. All endpoint classes are thin HTTP adapters. Source-level
architecture tests prevent endpoint data access, forbidden Application dependencies and unregistered
request handlers from being introduced again.
