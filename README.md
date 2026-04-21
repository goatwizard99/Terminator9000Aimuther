# Grocery Reorder Assistant MVP

## 1) Repository inspection summary

The repository started effectively empty (only `.gitkeep`).
This MVP bootstraps a clean-architecture ASP.NET Core solution with API, application, domain, infrastructure, and test layers.

## 2) Architecture summary

- **`GroceryReorderAssistant.Domain`**
  - Core entities and enums (Products, Orders, OrderItems, RecurringItems, DraftCarts, SubstitutionPreferences, AuditLogs).
- **`GroceryReorderAssistant.Application`**
  - Use-case contracts and service orchestration (`IReorderService`, `IAiReorderParser`, `IProductMatcher`, `IReorderRepository`).
  - `ReorderService` enforces DB/provider APIs as source of truth and uses AI output only as structured intent input.
- **`GroceryReorderAssistant.Infrastructure`**
  - EF Core DbContext (SQLite), repository implementation, product matcher (exact + fuzzy), and JSON-only AI parser adapter.
- **`GroceryReorderAssistant.Api`**
  - Minimal Web API endpoint to build draft carts from parsed JSON intent.
  - Swagger + migration-on-start hook.
- **`GroceryReorderAssistant.Tests`**
  - Unit test for reorder flow (remove + quantity adjustment behavior).

## 3) Step-by-step implementation plan

1. ✅ **Foundation (implemented now):** scaffold clean architecture + persistence model + reorder draft endpoint.
2. Add EF Core migrations + deterministic local seed data for products/order history.
3. Expand NLP intent schema handling (date references, skip/add/replace semantics, confidence and validation errors).
4. Add substitution preference policy engine in draft generation.
5. Add draft-cart review/confirm endpoints and transition from draft to submitted purchase request.
6. Integrate real provider APIs for catalog lookup/cart operations (AI remains parse-only).
7. Add audit-log enrichment (before/after snapshots, actor/channel ids).
8. Add comprehensive tests:
   - service-level scenario matrix
   - API integration tests with SQLite in-memory
   - parser contract tests for JSON schema compliance.
9. Optional MAUI frontend for natural-language prompt input, draft review, and confirmation.
10. Hardening: authn/authz, idempotency keys, rate limits, observability, and operational docs.

## 4) First high-value step implemented immediately

Implemented Step 1 with production-oriented scaffolding:

- API endpoint: `POST /api/reorders/draft`
- Persistence model for required entities
- Reorder orchestration service using parsed JSON intent
- Product matching service with exact and fuzzy logic
- Audit log persistence when drafts are created
- Unit test for the key reorder behavior

### API request shape

`AiJsonRequest` must be JSON only, for example:

```json
{
  "intent": "reorder",
  "relativeDays": 14,
  "removeTerms": ["chips"],
  "quantityAdjustments": [
    { "productTerm": "yogurt", "multiplier": 2 }
  ]
}
```

This supports scenarios like:
- “Buy my last order again” (`relativeDays` omitted)
- “Reorder what I bought two weeks ago but skip chips and double yogurt” (`relativeDays: 14`, remove + multiplier)

