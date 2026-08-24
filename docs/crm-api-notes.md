# CRM Sandbox API Notes

## Status

Current provider: internal synthetic mock CRM. The real Bank A CRM API has not yet been supplied or verified.

Provider identifier: `LocalMock`.

Provider status endpoint: `GET /api/crm/status`.

The status response reports `Local CRM Simulation`, whether the provider is currently available, and whether it uses synthetic data.

## Base URL

Local mock: https://localhost:7301.

The real sandbox base URL remains unknown and must be confirmed with the supplied documentation or mentor before replacing the mock.

## Authentication

None for local development. A real provider authentication scheme remains unknown.

## Required headers

The local mock accepts normal JSON requests. Authentication headers for the real provider are unknown.

## Customers endpoint

The local mock exposes:

- GET /api/customers
- GET /api/customers/{customerId}

These are not claims about the real provider schema.

## Opportunities endpoint

The local mock exposes `GET /api/customers/{customerId}/opportunities`.
It returns synthetic opportunities for a known customer and `404 Not Found`
for an unknown customer.

## Interactions endpoint

The local mock exposes `GET /api/customers/{customerId}/interactions`.
It returns synthetic interactions for a known customer and `404 Not Found`
for an unknown customer.

## Pagination

The local mock uses a limit query parameter from 1 to 100. Real provider pagination is unknown.

## Filtering

The local mock supports query, maturingWithinDays, and limit. Accent-insensitive search and real provider filtering remain unknown.

## Rate limiting

Unknown for the real provider. No rate limiting is implemented in the local mock.

## Error response format

The local mock and Crab.Api return ProblemDetails for validation and controlled integration failures. The real provider error format is unknown.

## Sample response locations

The local sample response contracts are in backend/Crab.MockCrm/Contracts. Real provider samples have not been supplied.

## Security restrictions

All local records are synthetic. Do not commit CRM API keys, tokens, exports,
or real customer information. Use .NET Secret Manager or process environment
variables for local secrets.

All records in Crab.MockCrm are synthetic development data. They contain no real customer, account, contact, or banking information.

## Replacement boundary

Crab.Api.Integrations.Crm.ICrmClient is the replacement boundary. MockCrmClient currently calls the local mock over HTTP. A future real provider adapter can implement the same interface after its API contract is verified.

The assistant does not call this boundary directly for CRM capabilities. It
calls the local `Crab.McpServer` over MCP; the MCP server then reuses
`ICrmClient`. This preserves the HTTP/provider boundary and keeps the MCP
server independent of Mock CRM's SQLite implementation. See `docs/mcp.md`.

## Storage

The local mock owns a SQLite database containing synthetic records only. Crab.Api and Crab.Web do not access that database.

## Source metadata

CRAB adds safe `SourceReference` metadata to customer-details responses. It contains the logical source system, logical endpoint, customer record ID, and UTC retrieval time. It does not contain internal hosts, ports, connection strings, database paths, or secrets.

## Open questions

- What is the verified sandbox base URL?
- Which authentication method and headers are required?
- What are the exact real-provider customers, opportunities, and interactions routes?
- What pagination, filtering, rate-limit, and error conventions does the sandbox use?
- Which fields are approved for display in the demo?

## Blockers

The real Bank A CRM API remains blocked until its documentation, authentication, response schema, and approved display fields are supplied.
