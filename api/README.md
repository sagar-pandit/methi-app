# API Contracts

This directory contains OpenAPI 3.0 specifications for all Methi platform microservices, and the AsyncAPI
specification of the messages between them.

## Files

| File                               | Service              | Port |
| ---------------------------------- | -------------------- | ---- |
| `gateway.openapi.yml`              | API Gateway          | 5001 |
| `catalog-service.openapi.yml`      | Catalog Service      | 5002 |
| `ordering-service.openapi.yml`     | Ordering Service     | 5003 |
| `payment-service.openapi.yml`      | Payment Service      | 5004 |
| `notification-service.openapi.yml` | Notification Service | 5005 |
| `delivery-service.openapi.yml`     | Delivery Service     | 5006 |
| `identity-service.openapi.yml`     | Identity Service     | 5007 |
| `messaging.asyncapi.yml`           | Messages on RabbitMQ | 5672 |

## Current Status

The gateway contract describes signing in and out, `/api/v1/session`, `/api/v1/me`, browsing
restaurants and menus, the basket, orders, and what administrators and restaurant staff manage. Catalog's describes browsing,
managing restaurants and menus, and `/health/ready`, and Ordering's describes the basket, orders,
what staff and administrators do with orders, and `/api/v1/me`. Identity's describes signing up and
logging in with a code by email, tokens, and the roles of accounts; the gateway does not use it yet. The other contracts contain
only `/health`; Payment and Notification do their work through messages.

The gateway and Ordering are reached differently. Browsers hold a session cookie with the gateway,
which adds the access token. A service takes a `Bearer` access token from Keycloak.

## Validation

CI checks every contract with [Spectral](https://github.com/stoplightio/spectral), using the rules in
`.spectral.yaml`. Name OpenAPI files `*.openapi.yml` and AsyncAPI files `*.asyncapi.yml` so they are
included. To run the same check, use the command in [CONTRIBUTING.md](../CONTRIBUTING.md).
