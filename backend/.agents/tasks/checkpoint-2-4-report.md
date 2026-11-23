# Checkpoint 2.4 — Integration Testing and End-to-End Validation

## Status

Automated validation completed. Real MT5 broker execution acceptance remains a
manual step that requires the MT5 terminal and broker demo account.

## Automated validation

| Check | Result |
|---|---|
| .NET solution build, isolated output | Succeeded with 0 errors |
| Backend unit tests | 23 passed, 0 failed |
| EA MetaEditor compile | 0 errors, 0 warnings |
| Swagger/HTTPS listener | HTTP 200 on `/swagger/index.html` |
| MT5 endpoint authentication | Missing-key request returned HTTP 401 |

## Safety correction

Unknown execution outcomes now preserve an explicit `TradeOrderStatus.Unknown`
state instead of incorrectly rejecting the order. This prevents an ambiguous
broker result from being treated as a confirmed rejection.

## Automated coverage added

- Partial-fill acknowledgement maps to `PartiallyFilled` and executed order state.
- Unknown acknowledgement creates an unknown execution and unknown order state.
- Expired commands move to `Expired` and reject the linked order.

## Manual demo validation still required

The following cannot be claimed from unit, compile, or HTTP checks:

- Successful heartbeat and account snapshot against a real MT5 demo account.
- One small BUY order executed and reported by a real broker.
- One small SELL order executed and reported by a real broker.
- Broker partial-fill, rejection, and network-loss behavior.
- EA restart while a command is delivered or acknowledged.
- Confirmation that the broker symbol mapping matches the demo broker's symbol.

## Demo validation procedure

1. Start the Boyka API and confirm Swagger is reachable.
2. Apply EF migrations.
3. Provision the seeded demo account registration.
4. Configure the EA with the returned API key and `ExecutionEnabled=false`.
5. Attach the EA to a chart and confirm heartbeat/account-snapshot calls.
6. Queue one BUY and confirm an execution-disabled acknowledgement.
7. Set `ExecutionEnabled=true` and queue a small BUY and SELL command.
8. Confirm the MT5 Trade tab, backend trade/execution endpoints, broker ticket,
   execution price, and executed volume.
9. Record any broker-specific retcodes or symbol constraints.

## Stop conditions

Do not enable live trading or claim real-broker acceptance until the manual
demo steps have been completed and recorded.

## CORS verification

The API now serves an allowlisted CORS policy for local Swagger/browser clients.
Verified behavior:

- `OPTIONS` with `Origin: https://localhost:7161` returns `204` with the expected
  `Access-Control-Allow-Origin`, `Access-Control-Allow-Headers`, and
  `Access-Control-Allow-Methods` headers.
- An untrusted origin receives no CORS allowance.
- EA-authenticated requests still require `X-EA-Api-Key`.
- Missing-key MT5 requests return `401` rather than bypassing authentication.
