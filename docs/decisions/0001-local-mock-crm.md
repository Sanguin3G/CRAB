# ADR 0001 — Local Mock CRM

## Status

Accepted for OJT development.

## Context

The original hackathon brief assumes access to a Bank A CRM Sandbox API.
The OJT project does not currently have that environment.

The project still needs a realistic CRM integration boundary for customer
search, product holdings, interactions, and opportunities.

## Decision

Use a separate ASP.NET Core mock CRM service backed by SQLite.

Crab.Api communicates with it only through HTTP and `ICrmClient`.

## Reasons

- Keeps the same HTTP boundary as a real CRM.
- Allows deterministic synthetic data.
- Supports realistic search and relational data.
- Is lightweight for a single fresher developer.
- Can be replaced later without rewriting Crab.Web.

## Replacement strategy

Current:

```text
ICrmClient → MockCrmClient → Crab.MockCrm
```

Future:

```text
ICrmClient → BankACrmClient → Bank A CRM Sandbox
```

## Limitations

- The local mock is not the real Bank A sandbox.
- It does not by itself satisfy real sandbox integration requirements.
- Authentication and rate limiting are not simulated yet.
- All current data is synthetic.

## Consequences

The team must avoid mock-specific assumptions in Crab.Web and Crab.Api
controllers. All records in Crab.MockCrm are synthetic development data and
contain no real customer, account, contact, or banking information.
