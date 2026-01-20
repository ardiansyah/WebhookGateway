# Unified Inbound Webhook Service

A centralized, reliable, and scalable Inbound Webhook Gateway for receiving webhook notifications from external providers such as payment gateways, booking providers, travel partners, and client systems.

This service standardizes webhook intake, validation, idempotency, normalization, and publishing of internal integration events.

## 🚀 Why This Service Exists

In large integration-heavy platforms, webhook endpoints tend to become:

- Scattered across multiple services
- Tightly coupled to business logic
- Hard to secure, retry, and debug
- Painful to maintain as providers grow

This service provides a single ingress point for all inbound webhooks and converts them into normalized internal events consumed asynchronously by domain services.

## 🧠 Core Principles

- **Infrastructure-first**: No domain logic
- **Async by default**: Fast ACK, background processing
- **Provider-agnostic**: Adapter-based design
- **At-least-once delivery**
- **Auditability & replay support**

## 🏗 High-Level Architecture

```text
External Providers
(Stripe, PlanPay, Hotelbeds, Viator, Clients)
        |
        v
Unified Webhook Service
 ├─ HTTP API
 ├─ Provider Registry
 ├─ Signature Verification
 ├─ Idempotency Guard
 ├─ Payload Normalization
 ├─ Raw Event Store
 ├─ Dead Letter Handling
 └─ Event Publisher
        |
        v
    RabbitMQ
        |
        v
 Domain Services
(Payment, Booking, Loyalty, etc)
```

## ✨ Features

- ✅ **Single webhook endpoint** for all providers
- 🔐 **Provider-specific signature verification**
- ♻️ **Idempotency protection**
- 🧾 **Raw webhook persistence** (audit & replay)
- 🔄 **Payload normalization** (anti-corruption layer)
- 📤 **Event publishing** via RabbitMQ
- 📊 **Observability** & structured logging

## 📌 Non-Goals

- ❌ No business or domain logic
- ❌ No synchronous calls to domain services
- ❌ No outbound webhook delivery (separate service)

## 🔌 API Design

### Receive Webhook

`POST /api/webhooks/{provider}`

#### Examples

```http
POST /api/webhooks/stripe
POST /api/webhooks/adyen
POST /api/webhooks/viator
```

#### Behavior

1. **Validate signature**
2. **Enforce idempotency**
3. **Persist raw event**
4. **Publish normalized event**
5. **Respond immediately**

#### Responses

| Scenario          | Status        |
| ----------------- | ------------- |
| Valid request     | `200 OK`      |
| Duplicate event   | `200 OK`      |
| Invalid signature | `401` / `403` |
| Internal failure  | `500`         |

## 🔐 Security

Each provider defines its own authentication strategy:

| Provider         | Mechanism        |
| ---------------- | ---------------- |
| Stripe           | HMAC + timestamp |
| Adyen            | HMAC             |
| PayPal           | RSA signature    |
| Hotelbeds        | Custom headers   |
| Internal clients | API key          |

All verification logic is isolated from domain services.

## ♻️ Idempotency

Webhook providers frequently retry events. This service ensures at-most-once processing using:

1. **Provider event ID**
2. **Payload hash fallback**

Duplicate events:

- Are acknowledged with `200 OK`
- Are logged and skipped
- Do not trigger downstream processing

## 🧾 Raw Webhook Storage (Mandatory)

All inbound webhook requests are stored before processing.

### RawWebhookEvent

- **Id**
- **Provider**
- **Headers** (JSON)
- **Payload** (JSON)
- **IdempotencyKey**
- **ReceivedAt**
- **Status** (Received | Processed | Failed)
- **ErrorMessage**

### Why This Matters

- Debugging provider disputes
- Event replay
- Compliance & auditing
- Safe refactoring

## 🔄 Payload Normalization

Each provider sends different payload formats. This service converts them into canonical internal integration events.

### Example: Internal Event

```json
{
  "eventId": "evt_123",
  "eventType": "PaymentSucceeded",
  "provider": "Stripe",
  "occurredAt": "2026-01-15T10:00:00Z",
  "data": {
    "externalReference": "pi_123",
    "amount": {
      "currency": "USD",
      "value": 100.0
    }
  }
}
```

This follows the DDD Anti-Corruption Layer pattern.

## 📤 Event Publishing

Events are published to RabbitMQ.

- Topic or routing-key based
- At-least-once delivery

### Examples

- `integration.payment.succeeded`
- `integration.booking.confirmed`
- `integration.loyalty.points-earned`

Domain services subscribe independently.

## 🗂 Suggested Folder Structure

```text
src/
 ├─ Api/
 ├─ Application/
 ├─ Domain/
 │   └─ RawWebhookEvent
 ├─ Infrastructure/
 │   ├─ Persistence
 │   ├─ Messaging
 │   └─ Providers
 ├─ Providers/
 │   ├─ Stripe/
 │   ├─ Adyen/
 │   ├─ Viator/
```

## ⚙️ Technology Stack

- **ASP.NET Core**
- **RabbitMQ**
- **Redis** (idempotency)
- **PostgreSQL** (event store)
- **OpenTelemetry**
- **Structured logging**

## 📈 Observability

- Correlation ID propagation
- Metrics:
  - Webhooks received
  - Duplicates detected
  - Failed events
- Provider-level dashboards (future)

## 🔁 Replay & Dead Letter

- Failed events are stored with error context
- Replay API available (internal use)
- Dead-letter strategy for poison events

## 🚚 Migration Strategy

1. Deploy service alongside existing endpoints
2. Migrate providers incrementally
3. Dual-run during transition
4. Decommission legacy webhook handlers

No big-bang migration required.

## 🧩 Future Enhancements

- [ ] Webhook schema versioning
- [ ] Admin UI
- [ ] Provider sandbox/testing mode
- [ ] Per-provider payload transformation rules
- [ ] SLA monitoring & alerting

## 🏁 Summary

This service:

- Decouples external integrations from core domains
- Centralizes security, reliability, and observability
- Scales with provider growth
- Enables safer, faster integration work

This is a platform capability, not just an API.

## 📬 Next Steps

- [ ] Add provider adapters (Stripe, Adyen, Viator)
- [ ] Implement DB schema & migrations
- [ ] Introduce replay & admin APIs
- [ ] Add integration tests per provider
