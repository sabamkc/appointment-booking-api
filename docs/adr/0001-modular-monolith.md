# 0001: Build one modular monolith, not microservices

- **Status:** Accepted
- **Date:** 2026-12-24

## Context

The API books one salon with one chair. Two facts decide the design:

- No two bookings may take the same time. The fix in Stage 4 depends on one database, because the booking and the chair row change in one transaction.
- One developer works on one salon. Nothing needs to scale across services yet.

Microservices would split bookings, customers and notifications into separate services, each with its own database.

## Decision

Build one deployable API with one database. Keep the code in separate projects, each with one job:

- `Domain`: the booking rules. It has no database code.
- `Application`: the use cases, and the ports they need.
- `Infrastructure`: the EF Core adapters and the migrations.
- `Api`: the HTTP endpoints and the startup wiring.

## Consequences

- One deployment, one database, and one transaction for a booking. The one-chair rule stays simple to enforce.
- Project references enforce the boundaries. `Application` cannot use EF Core, and `Domain` cannot use anything outside itself.
- Monitoring and deployment stay simple: there is one process to watch.
- If a part must become a separate service later, the port in `Application` is the seam. Reminders (email or SMS) are the most likely first candidate, because they do not need to be inside the booking transaction.

## Alternatives considered

- **Microservices (bookings, customers, notifications).** Rejected for now. A booking would call the customer service, and the clash check would span two databases. That needs retries, outbox messages and eventual consistency, all for one salon. Deployments, logs and failure modes multiply.
- **One project with no layers.** Rejected. It is quicker to start, but it mixes the rules with the database code. The rules are then hard to test on their own. The fake repository in Stage 3 depends on this separation.

## Revisit when

- Several salons share the platform, and their data or traffic must be kept apart.
- A separate team owns a part of the system, such as payments or messaging.
- Availability searches need to scale separately from bookings.
