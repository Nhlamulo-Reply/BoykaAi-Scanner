# BOYKA AI — Master Development Specification
## Phase 3: BOYKA MT5 Conversion & End-to-End Integration
## Phase 4: Full Assisted-Trading Application
## Phases 5–6: Intelligence, Production & Commercial Readiness

**Project:** BoykaAi-Scanner  
**Repository:** https://github.com/Nhlamulo-Reply/BoykaAi-Scanner  
**Primary platforms:** MetaTrader 5, .NET MAUI mobile app, ASP.NET Core backend  
**Document purpose:** Master scope and implementation guide for the next development milestones  
**Status:** Proposed implementation specification — confirm unresolved decisions before implementation

---

# 1. Product vision

BOYKA AI is a multi-user, MT5-connected trading and signal-management platform.

The existing BOYKA v3 market-structure indicator is to be converted from Pine Script into an MT5-compatible MQL5 Expert Advisor (EA). The EA analyses market data, generates trading signals and sends them to the Boyka backend. The backend validates, stores and distributes eligible signals to users' mobile applications in real time.

Users can then:

1. Receive a signal notification.
2. Open the signal and review its analysis and trade levels.
3. Select one of their connected MT5 accounts.
4. Adjust permitted execution parameters, such as volume.
5. Approve or reject the signal.
6. Have the backend route an account-bound command to the correct EA.
7. See the broker execution result and subsequent trade updates.

Users must also be able to place independent manual BUY and SELL orders without waiting for a generated signal.

**Core principle:** The MT5 EA is the initial market-analysis and signal-generation engine. The backend manages users, accounts, signals, delivery, approvals, commands and records. The mobile app is the user interface. The MT5 EA is the bridge to the broker and the execution environment.

The mobile application must never connect directly to a broker or contain broker/EA credentials.

---

# 2. Scope and development principles

## 2.1 In scope

- Faithful conversion of the existing BOYKA strategy into MQL5.
- MT5 market analysis and signal generation.
- EA-to-backend signal submission.
- Backend signal persistence, validation and distribution.
- Real-time mobile signal delivery.
- User signal preferences, including timeframe selection.
- Multiple broker/MT5 account registration and management.
- Signal review, approval and rejection.
- Account-specific trade-command routing.
- Manual BUY and SELL order entry.
- MT5 execution acknowledgements and trade-state updates.
- Mobile dashboard, signal feed, trade centre, account management and profile.
- Demo testing, security, monitoring and operational readiness.

## 2.2 Out of scope for the initial Phase 3 delivery

- Replacing the existing BOYKA strategy with a newly invented strategy.
- Using TradingView as a signal-generation or relay service.
- Backend-generated trading signals.
- Unattended live trading enabled by default.
- AI independently changing trade parameters or executing orders.
- Direct broker connectivity from the mobile app.
- Promising profitability or a particular signal win rate.

AI Desk, chart-image analysis, advanced analytics, licensing and subscription commerce are later-stage capabilities.

## 2.3 Preserve the existing repository

The implementation agent must inspect the current repository before changing code.

Repository:
`https://github.com/Nhlamulo-Reply/BoykaAi-Scanner.git`

Existing technology direction:

- Mobile: .NET MAUI / C#.
- Backend: ASP.NET Core / C#.
- Database: SQL Server.
- Data access: Entity Framework Core.
- Trading integration: MQL5 Expert Advisor.
- API documentation: Swagger / OpenAPI.
- Source control: GitHub.

Do not rebuild existing screens, services, entities, endpoints or EA functionality when they can be extended safely. Do not rename or remove existing API contracts without checking all consumers and providing a migration path.

Do not commit secrets, EA API keys, passwords, certificates or production connection strings.

---

# 3. Target architecture

```text
                    MARKET DATA FROM BROKER
                              |
                              v
                  +------------------------+
                  |   MT5 TERMINAL         |
                  |   BOYKA MQL5 EA        |
                  |------------------------|
                  | Market data scanning   |
                  | BOYKA strategy logic   |
                  | MTF analysis            |
                  | Signal generation      |
                  | Signal queue/retry     |
                  | Command polling        |
                  | Order execution        |
                  | Position monitoring    |
                  +-----------+------------+
                              |
                    Authenticated HTTPS API
                              |
                              v
                  +------------------------+
                  |    BOYKA BACKEND      |
                  |     ASP.NET Core      |
                  |------------------------|
                  | Authentication        |
                  | User/account ownership |
                  | EA registrations      |
                  | Signal ingestion      |
                  | Signal persistence    |
                  | Signal distribution   |
                  | Signal approvals      |
                  | Trade commands        |
                  | Risk validation       |
                  | Execution records     |
                  | Notifications         |
                  +----+-------------+---+
                       |             |
                 SignalR/API     Push provider
                       |          FCM/APNs
                       v             v
                +--------------------------+
                |     BOYKA MOBILE APP     |
                |       .NET MAUI          |
                |--------------------------|
                | Dashboard                |
                | Signal feed              |
                | Signal details/approval  |
                | Manual BUY/SELL          |
                | Trade centre             |
                | Account management       |
                | Notifications             |
                | Profile/settings         |
                | AI Desk (later phase)    |
                +--------------------------+

Execution path:
Mobile approval/manual order -> Backend -> account-bound command queue
-> correct MT5 EA -> broker -> EA acknowledgement -> Backend -> Mobile
```

## 3.1 Responsibility boundaries

### MT5 EA

- Read broker-provided market data.
- Run the ported BOYKA analysis.
- Generate confirmed signals.
- Calculate and report trade levels.
- Submit signals to the backend.
- Receive only commands associated with its authenticated account registration.
- Validate broker-specific execution constraints.
- Execute permitted commands.
- Report order results, positions and relevant account status.

### Backend

- Authenticate users and EA registrations.
- Enforce user/account ownership.
- Receive and validate signals.
- Deduplicate and persist signals.
- Apply user signal preferences.
- Distribute signals in real time.
- Store approvals and rejections.
- Validate and queue manual or signal-based orders.
- Route commands to the correct EA registration/account.
- Track command and execution lifecycle.
- Provide APIs and real-time events to the mobile app.

### Mobile app

- Display account and system connection state.
- Display signals and notifications.
- Let users filter signals and configure timeframe preferences.
- Let users select an account and approve/reject a signal.
- Let users place independent manual orders.
- Display order, position and execution status.
- Never store or transmit broker passwords or raw EA API keys.

---

# 4. Phase 3 — BOYKA MT5 conversion and complete integration

**Phase 3 outcome:** A working, tested pipeline from the BOYKA strategy running in MT5 through the backend to the mobile app, and from user approval back to the correct MT5 terminal and broker.

Phase 3 must be delivered as an end-to-end milestone. The subphases below are implementation workstreams, not independent definitions of completion.

## 4.1 Phase 3.1 — Convert the existing BOYKA indicator to MQL5

### Source of truth

Use the latest existing BOYKA Pine Script source supplied by the project owner as the strategy reference. Locate and verify the exact source file/version before porting. Do not assume an older script is the latest one.

The port must preserve the original trading rules. It must not silently simplify, replace or invent strategy conditions.

### Strategy capabilities to inspect and port

The source strategy has included the following concepts. Confirm each against the actual latest source before implementation:

- Market structure highs and lows.
- Break of Structure (BOS).
- Change of Character (CHOCH).
- Order Blocks (OB).
- Breaker Blocks (BB).
- Mitigation Blocks (MB).
- Supply and demand zones.
- Reversal setups.
- Continuation setups.
- Retest/touch qualification.
- Rejection candle confirmation.
- Bullish and bearish engulfing confirmation.
- Close-back-inside confirmation.
- Confirmation windows.
- ATR-based stop-loss buffer.
- Configurable risk/reward targets.
- TP1, TP2 and TP3.
- Multi-timeframe (MTF) analysis and alignment.
- Duplicate-per-zone prevention.
- Confirmed-candle signal generation.
- Configurable strategy inputs and presets.
- Relevant visual market-structure labels, zones, lines and signal markers.

The original Pine Script settings and defaults must be extracted into a conversion mapping document. Do not rely on memory or this list in place of inspecting the source.

### Conversion requirements

1. Map each Pine Script calculation to its MQL5 equivalent.
2. Document differences in bar indexing, series arrays, time handling, price precision, indicator handles and execution timing.
3. Avoid look-ahead bias and accidental use of incomplete candles where the source requires confirmed bars.
4. Preserve signal direction, setup type, zone identity, entry, SL and target calculations.
5. Preserve multiple valid signals on the same candle when the source permits them.
6. Implement stable object naming and cleanup for chart drawings.
7. Make inputs configurable in the EA.
8. Separate analysis from execution code so either can be tested independently.
9. Avoid expensive full-history recalculation on every tick where incremental processing is possible.
10. Handle insufficient history, missing indicator data, symbol digits, point size and broker trading sessions safely.

### MQL5 architecture recommendation

Organise the EA into clear modules or include files. Exact names can follow repository conventions.

```text
ea/
  BoykaEA.mq5
  Include/
    Boyka/
      StrategyConfig.mqh
      MarketData.mqh
      MarketStructure.mqh
      OrderBlocks.mqh
      Confirmations.mqh
      MultiTimeframe.mqh
      SignalEngine.mqh
      SignalModels.mqh
      SignalPublisher.mqh
      CommandClient.mqh
      ExecutionManager.mqh
      PositionManager.mqh
      RiskValidator.mqh
      Persistence.mqh
      Logging.mqh
  docs/
    PINE_TO_MQL5_MAPPING.md
    MT5_SETUP.md
    EA_BACKEND_INTEGRATION.md
```

This is a suggested structure; reuse the existing EA structure if it is already organised differently.

### Strategy parity validation

Create a repeatable comparison procedure:

- Use the same symbol and historical period in Pine Script and MT5.
- Use matching timeframe and strategy inputs.
- Compare BOS/CHOCH events, qualifying zones, confirmations, signal timestamps, direction, entry, SL and TP levels.
- Record any unavoidable platform differences.
- Explain every discrepancy.
- Test multiple symbols and timeframes after the initial parity test.

Do not claim a faithful conversion based only on successful compilation or visual similarity.

**Deliverables:**

- Compilable `.mq5` EA and required `.mqh` files.
- Pine-to-MQL5 mapping document.
- Strategy parity test report.
- MT5 installation and configuration guide.
- EA input/settings documentation.

## 4.2 Phase 3.2 — EA market analysis and signal generation

The EA must analyse market data and generate signals without requiring TradingView or the mobile app to be open.

Requirements:

- Support configured symbols and timeframes.
- Allow the user/operator to enable or disable scanning per timeframe and symbol.
- Evaluate signals according to the ported BOYKA rules.
- Generate only when the source strategy's confirmation conditions are satisfied.
- Calculate entry, stop loss, TP1, TP2 and TP3.
- Calculate risk/reward using a documented formula.
- Capture strategy/setup type, signal strength if defined by the strategy, and MTF alignment.
- Generate a stable unique signal ID.
- Record broker symbol, timeframe, bar time and signal creation time.
- Prevent duplicate publication for the same strategy event.
- Maintain a local pending-publication queue if the backend is temporarily unreachable.
- Retry failed submissions safely.
- Provide clear EA logs for signal evaluation, qualification, suppression, publication and errors.

Signal strength must be based on explicitly documented factors. Do not fabricate a percentage or label a heuristic as a statistically calibrated probability.

### Suggested signal lifecycle

```text
DETECTED
  -> CONFIRMED
  -> PENDING_PUBLICATION
  -> PUBLISHED
  -> EXPIRED / INVALIDATED (if applicable)
```

The backend should retain the signal even if no user is currently connected. User delivery is a separate state from signal generation.

## 4.3 Phase 3.3 — Immediate EA-to-backend signal submission

Use authenticated HTTPS requests from the EA to the existing backend.

The EA must submit a signal immediately after confirmation, subject to a short retry queue if the API is unavailable.

### Suggested signal request

The final contract must be reconciled with existing DTOs and API conventions before implementation.

```json
{
  "signalId": "stable-unique-id",
  "source": "BOYKA_MT5_EA",
  "strategy": "BOYKA",
  "strategyVersion": "configured-version",
  "eaVersion": "configured-ea-version",
  "eaRegistrationId": "registration-id",
  "symbol": "XAUUSD",
  "brokerSymbol": "XAUUSD",
  "timeframe": "M5",
  "direction": "BUY",
  "setupType": "REVERSAL",
  "zoneType": "OB",
  "entryPrice": 0.0,
  "stopLoss": 0.0,
  "takeProfit1": 0.0,
  "takeProfit2": 0.0,
  "takeProfit3": 0.0,
  "riskReward": 3.0,
  "signalStrength": null,
  "mtfClassification": null,
  "mtfAlignment": null,
  "barTimeUtc": "ISO-8601 timestamp",
  "generatedAtUtc": "ISO-8601 timestamp"
}
```

Example values are illustrative only. Use the actual strategy output and types agreed by the API contract.

### API requirements

- Authenticated EA signal-ingestion endpoint.
- Registration/account association validated server-side.
- Request validation and sensible payload-size limits.
- Idempotency using `signalId` and registration identity.
- Server-side receipt timestamp.
- Clear success/failure response.
- Retryable versus non-retryable error classification.
- Rate limiting and audit logging.
- No EA secret in signal payload.
- Never expose the raw EA API key to mobile clients.

The EA's existing account heartbeat and command polling should continue to work. Avoid creating unnecessary high-frequency API traffic.

## 4.4 Phase 3.4 — Backend signal storage and distribution

The backend must distinguish:

1. A market signal generated by an EA.
2. A signal stored by the backend.
3. A signal eligible for a particular user.
4. A signal delivered to a user/device.
5. A user's approval/rejection.
6. A trade command created from approval.

These are different records/states and must not be collapsed into one status.

### Signal preferences

Each user can configure:

- All timeframes (default).
- One or more selected timeframes.
- Enabled symbols or asset groups, if supported.
- Push notification preference.
- In-app notification preference.
- Optional quiet hours, if introduced later.

A user selecting M5 should receive eligible M5 signals, not every timeframe. A user selecting All receives all supported timeframes. The exact matching and subscription rules must be documented and tested.

### Signal lifecycle and expiry

Define rules for:

- New signal.
- Active signal.
- Expired signal.
- Invalidated signal.
- Closed/completed signal, if the product tracks signal outcomes.

A signal's expiration and invalidation logic must be explicit. Do not silently remove historical signals.

## 4.5 Phase 3.5 — Real-time mobile distribution

### Connected clients

Use ASP.NET Core SignalR for live updates while the mobile app is connected.

Required behaviours:

- Authenticated SignalR connection.
- User-scoped groups or equivalent server-side routing.
- Signal-created event.
- Signal-updated event.
- Trade-command status event.
- Execution-result event.
- Reconnect handling.
- Catch-up API request after reconnection.
- No user may subscribe to another user's private account or trade events.

### Background notifications

Use:
- Firebase Cloud Messaging (FCM) for Android.
- Apple Push Notification service (APNs), normally through an appropriate provider, for iOS.

Push notifications should contain minimal information and direct the user to fetch the authenticated signal details. Do not put secrets or sensitive account data in push payloads.

SignalR and push notifications serve different states: SignalR for active sessions, push for background/offline delivery.

## 4.6 Phase 3.6 — Signal approval and account routing

A signal approval must be an explicit user action.

Approval flow:

1. User opens signal details.
2. App displays symbol, direction, timeframe, entry, SL, TP1–TP3, setup type and generation time.
3. User selects one of their connected MT5 accounts.
4. App displays relevant account and execution information.
5. User selects or confirms volume.
6. Backend revalidates signal state, account ownership, account status and risk constraints.
7. Backend records approval and creates an account-bound command.
8. The correct registered EA retrieves the command.
9. EA validates symbol availability, volume step/minimum/maximum, stops level, free margin and market state.
10. EA executes if all checks pass and execution is enabled.
11. EA acknowledges broker result.
12. Backend updates trade/command state and notifies the mobile app.

The app must never display “Executed” merely because a command was queued.

### Preserve accepted trade parameters

The approved order must preserve the accepted direction, symbol, SL and TP values unless the user explicitly changes permitted fields before confirmation. Broker-side normalization or rejection must be recorded and explained.

### Command lifecycle

Use an explicit lifecycle such as:

```text
PENDING
  -> DELIVERED
  -> EXECUTING
  -> FILLED / PARTIALLY_FILLED
  -> REJECTED / FAILED / EXPIRED / UNKNOWN
```

Use the repository's existing status names if they already provide equivalent semantics. Document any migration.

### Account-specific routing

- Each EA registration is associated with one specific trading account/terminal identity.
- Commands must be retrievable only by that registration.
- A command for Account A must never be executed by Account B's EA.
- A user may own multiple accounts.
- A user must not be able to select or operate another user's account.
- EA registration keys must be revocable and rotatable.
- Do not use one shared EA key across unrelated users/accounts.

---

# 5. Phase 4 — Full trading application

Phase 4 builds out the complete user-facing assisted-trading experience and strengthens the workflows established in Phase 3.

## 5.1 Phase 4.1 — EA analysis and signal-generation improvements

- Strategy parameter management.
- Symbol/timeframe scanning configuration.
- Improved signal diagnostics.
- Historical signal tracking.
- Signal outcome tracking.
- Backtesting and forward-testing procedures.
- Strategy version compatibility.
- Performance reporting.
- Clear distinction between signal strength and probability.

Do not change core strategy logic without a versioned change and regression/parity tests.

## 5.2 Phase 4.2 — Reliable signal submission and ingestion

- Persistent EA retry queue.
- Idempotent backend ingestion.
- Duplicate and stale signal handling.
- Connection health monitoring.
- EA heartbeat and version monitoring.
- Server-side signal audit history.
- Recovery after terminal or network restart.

## 5.3 Phase 4.3 — Real-time delivery improvements

- SignalR lifecycle and reconnection.
- Push token registration and rotation.
- Notification preferences.
- Per-user timeframe subscriptions.
- Multi-device delivery.
- Unread counts and notification history.
- Delivery diagnostics.
- Catch-up of missed signals after reconnect.

## 5.4 Phase 4.4 — Signal approval and account routing improvements

- Multiple account selector.
- Per-account execution settings.
- Volume entry and risk estimate.
- Signal accept/reject.
- Signal expiry handling.
- Approval audit history.
- Duplicate approval prevention.
- Command expiry and retry policies.
- Trade status updates.
- Open and closed position display.

## 5.5 Phase 4.5 — Independent manual BUY/SELL

Users must be able to place a manual order without selecting or waiting for a generated BOYKA signal.

### Manual trade ticket

Required fields:

- Destination MT5 account.
- Symbol.
- Direction: BUY or SELL.
- Order type: Market initially.
- Volume in lots.
- Optional stop loss.
- Optional take profit.
- Estimated risk/monetary exposure where reliable account/contract data is available.
- Order summary.
- Explicit confirmation.

### Manual execution flow

```text
User opens Trade
  -> selects account
  -> selects symbol
  -> chooses BUY or SELL
  -> enters volume and SL/TP
  -> reviews order
  -> confirms
  -> backend validates and queues account-bound command
  -> correct EA retrieves command
  -> EA validates broker constraints
  -> EA submits order
  -> EA acknowledges result
  -> backend updates trade
  -> mobile app displays final status
```

Requirements:

- Manual orders use the same secure backend-to-EA command pipeline.
- The app must not send orders directly to a broker.
- Validate account ownership, account status, symbol, volume and stops.
- Validate risk rules and configured limits.
- Prevent double taps/retries from creating duplicate orders.
- Require explicit confirmation.
- Show queued, delivered, executing, filled, rejected and failed states accurately.
- Market orders are the initial minimum. Pending orders can be added as a separately tested extension.

## 5.6 Phase 4.6 — Multiple broker and MT5 account management

Users must be able to register and manage multiple trading accounts.

### Account fields

- User-owned account ID.
- Broker/provider name.
- MT5 account number.
- MT5 server.
- Account currency.
- Demo/live classification.
- Account label/nickname.
- EA registration identity.
- Connection status and last heartbeat.
- Active/inactive state.
- Execution mode and permitted settings.

### Account security

- Do not collect or store broker trading passwords.
- EA connects through the user's own MT5 terminal.
- Use a unique, securely provisioned EA credential per registration.
- Store only a secure hash of EA credentials where the existing security design supports this.
- Display raw provisioning keys only once.
- Provide revocation and rotation.
- Mask account numbers in ordinary mobile views.
- Enforce ownership at every API endpoint.
- Never trust a client-supplied account ID without checking ownership.

### Multiple terminal model

A connected MT5 terminal runs the EA and is registered to a particular trading account. If the same user has multiple MT5 accounts, each must have an independently authenticated EA registration/terminal connection unless a separately designed and tested multi-account bridge is introduced.

## 5.7 Phase 4.7 — Mobile dashboard

Dashboard information:

- Selected account.
- Account connection state.
- EA connection state.
- Backend connection state.
- Balance and equity when supplied by the EA/backend.
- Open positions.
- Recent signals.
- Recent executions.
- Daily and overall performance, where reliable data exists.
- Quick navigation to Signals and Trade.

Never show fabricated balances or performance. Clearly display “Not available” when the data is not supplied or is stale.

## 5.8 Phase 4.8 — Signals experience

Signal list:

- Symbol.
- BUY/SELL.
- Timeframe.
- Setup type.
- Signal status.
- Generation time.
- Relevant signal levels.

Signal details:

- Entry.
- Stop loss.
- TP1, TP2 and TP3.
- Risk/reward.
- MTF alignment.
- Signal strength and its calculation basis, if provided.
- Source EA/strategy version.
- Expiry/invalidation state.
- Approval action.
- Account selector.

Filters:

- Symbol.
- Direction.
- Timeframe.
- Status.
- Date range.

## 5.9 Phase 4.9 — Trade centre

- Pending commands.
- Orders awaiting execution.
- Open positions.
- Closed trades.
- Execution results.
- Rejections and errors.
- Account association.
- Entry, SL and TP.
- Volume.
- Broker ticket/deal identifiers where available.
- Profit/loss where supplied by the broker.
- Trade history and filters.

## 5.10 Phase 4.10 — AI Desk (optional later capability)

AI is an assistant, not the authoritative strategy engine.

Potential features:

- Explain a generated signal using its recorded evidence.
- Explain BOS, CHOCH, order blocks and confirmations.
- Summarise MTF alignment.
- Explain trade risk and SL/TP placement.
- Summarise historical performance.
- Analyse user-provided chart images.
- Provide market commentary using appropriately sourced data.

AI must not silently alter an approved order, bypass user confirmation or enable live trading. AI-generated commentary must be clearly distinguished from EA-generated signal data.

---

# 6. Phase 5 — Advanced intelligence and analytics

Potential scope:

- AI-assisted signal explanations.
- Chart-image analysis.
- Multi-chart context analysis.
- Economic calendar and event analysis.
- Strategy performance analytics.
- User-configurable strategy presets, subject to validation.
- Advanced risk analytics.
- Trade journaling and review.
- Historical signal outcome analysis.
- AI evaluation, observability and safety controls.

Any AI feature that uses external market/news/economic data must record source and timestamp. AI commentary must not be presented as a guaranteed prediction.

---

# 7. Phase 6 — Production and commercial readiness

## 7.1 Deployment

- Production ASP.NET Core hosting.
- Production SQL Server.
- HTTPS with managed certificates.
- Secure secrets management.
- Database backups and restore testing.
- Monitoring and alerting.
- Centralised application logs.
- Environment separation: development, test/staging and production.
- CI build and test pipelines.
- Mobile release signing and distribution.
- EA release/version management.

## 7.2 Security and operations

- Authentication and refresh-token lifecycle.
- Role-based authorization.
- User-level data isolation.
- EA key provisioning, revocation and rotation.
- Rate limiting and abuse protection.
- Request validation.
- Audit logs.
- Secure storage of push tokens.
- Data retention and deletion policies.
- Incident and recovery procedures.
- Dependency and vulnerability scanning.
- Security review of trade execution endpoints.

## 7.3 Commercial features (if required)

- User subscription plans.
- Feature entitlements.
- EA licensing.
- Account/device limits.
- Payment provider integration.
- Subscription renewal and cancellation.
- Admin portal.
- User support and audit tools.

Commercial features should not delay the first working MT5-to-mobile trading workflow unless required by the product owner.

---

# 8. Suggested backend API contracts

These are proposed logical contracts. Before implementation, inspect existing controllers, DTOs, services and routes. Reuse existing routes where appropriate and document any changes.

## 8.1 EA signal ingestion

`POST /api/signals`

Purpose: receive a signal generated by an authenticated EA.

The backend must derive the EA registration/account identity from authentication, not trust an arbitrary account ID in the body.

Example request:

```json
{
  "signalId": "unique-event-id",
  "strategy": "BOYKA",
  "strategyVersion": "2.x",
  "eaVersion": "1.x",
  "symbol": "XAUUSD",
  "timeframe": "M5",
  "direction": "BUY",
  "setupType": "REVERSAL",
  "zoneType": "OB",
  "entryPrice": 0.0,
  "stopLoss": 0.0,
  "takeProfit1": 0.0,
  "takeProfit2": 0.0,
  "takeProfit3": 0.0,
  "riskReward": 3.0,
  "mtfClassification": null,
  "mtfAlignment": null,
  "barTimeUtc": "ISO-8601",
  "generatedAtUtc": "ISO-8601"
}
```

Expected behaviour:

- Authenticate EA.
- Validate registration and account.
- Validate data and timestamps.
- Deduplicate.
- Persist.
- Publish eligible real-time events.
- Return stable signal ID and ingestion status.

## 8.2 Signal retrieval

Suggested existing or equivalent routes:

- `GET /api/signals`
- `GET /api/signals/{signalId}`
- `GET /api/signals/preferences`
- `PUT /api/signals/preferences`

Use pagination and server-side filtering.

## 8.3 Signal approval

Suggested route:

`POST /api/signals/{signalId}/approve`

Example request:

```json
{
  "tradingAccountId": "account-guid",
  "volume": 0.01,
  "clientRequestId": "unique-request-id"
}
```

The backend must verify ownership, eligibility, signal state and risk rules. The command must retain the accepted signal's direction, symbol and SL/TP unless a permitted user adjustment is explicitly supported and confirmed.

## 8.4 Signal rejection

Suggested route:

`POST /api/signals/{signalId}/reject`

Example request:

```json
{
  "reason": "User declined"
}
```

## 8.5 Manual order

Suggested route:

`POST /api/trades/manual`

Example request:

```json
{
  "tradingAccountId": "account-guid",
  "symbol": "XAUUSD",
  "direction": "BUY",
  "orderType": "MARKET",
  "volume": 0.01,
  "stopLoss": 0.0,
  "takeProfit": 0.0,
  "clientRequestId": "unique-request-id"
}
```

The backend must validate ownership and account state before creating a command. The EA must perform broker-specific validation before submission.

## 8.6 Command retrieval and acknowledgement

Reuse existing MT5 command endpoints where possible.

The command protocol must include:

- Command ID.
- Target EA registration/account.
- Command type.
- Symbol and direction.
- Volume.
- SL and TP.
- Creation and expiry timestamps.
- Idempotency/client request ID.
- Execution acknowledgement.
- Broker return code/message.
- Order/deal/position identifiers when available.

The EA must not execute commands intended for another account.

## 8.7 Real-time events

Suggested event names (final names should follow existing code conventions):

- `SignalCreated`
- `SignalUpdated`
- `SignalExpired`
- `TradeCommandUpdated`
- `TradeExecutionUpdated`
- `AccountStatusUpdated`
- `PositionUpdated`

Events must be authenticated and scoped to the relevant user. Do not broadcast private account or trade data to all connected clients.

---

# 9. Suggested data model

Inspect existing EF Core entities and migrations first. Extend and reuse existing tables rather than duplicating them.

| Entity | Main responsibility |
|---|---|
| Users | User identity and profile |
| TradingAccounts | User-owned broker/MT5 accounts |
| EARegistrations | Per-terminal/account EA identity and credential hash |
| UserSignalPreferences | Timeframe, symbol and notification preferences |
| TradingSignals | Signal generated by an EA |
| SignalTargets | TP1, TP2, TP3 and target metadata |
| SignalDeliveries | Delivery/read state per user/device |
| SignalApprovals | Accept/reject decisions and audit |
| TradeCommands | Commands waiting for the correct EA |
| Trades | Trade/order records |
| TradeExecutions | Broker execution acknowledgements and fills |
| Positions | Open/closed position snapshots |
| Notifications | In-app notification history |
| PushDevices | FCM/APNs device tokens |
| AuditLogs | Security-sensitive and trading actions |
| Subscriptions | Optional commercial entitlements |

Important modelling rules:

- Use stable primary keys and UTC timestamps.
- Use decimal types with appropriate precision for prices and volume.
- Preserve broker ticket/deal IDs.
- Make signal IDs and client request IDs idempotent.
- Track state transitions rather than overwriting history.
- Add indexes for user, account, symbol, timeframe, status and timestamps where justified.
- Enforce user/account ownership in application services and database queries.

---

# 10. Mobile application requirements

## 10.1 Navigation

Retain the existing app navigation where practical:

- Home
- Signals
- Trade
- AI Desk
- Profile

## 10.2 Home

- Selected account card.
- API status.
- EA status for selected account.
- Balance/equity if available.
- Latest signals.
- Open positions summary.
- Recent trade activity.
- Refresh/reconnect controls.

## 10.3 Signals

- Real-time signal list.
- Search/filter.
- Signal details.
- Signal status.
- Approve/reject.
- Account selection.
- Volume review.
- Clear empty/loading/error/offline states.

## 10.4 Trade

Separate the page into clear areas:

- Signal-based trade approval.
- Manual trade ticket.
- Pending commands.
- Open positions.
- Trade history.

Manual trading must not depend on a signal being selected.

## 10.5 Profile and account management

- API environment/base URL settings appropriate to build configuration.
- User profile and authentication.
- Add trading account.
- View account details.
- Register/connect EA.
- Connection and last-heartbeat state.
- Enable/disable account use.
- Signal timeframe preferences.
- Notification settings.
- Secure logout.

Never expose raw EA credentials in the mobile UI after provisioning.

## 10.6 UI/UX standards

- Modern, professional trading application.
- Dark theme consistent with existing Boyka styling.
- Clear BUY/SELL distinction.
- Readable on phone-sized screens.
- Responsive layouts for Android, iOS and desktop development.
- Accessible labels and touch targets.
- Loading, empty, offline, error and stale-data states.
- Confirmations for consequential actions.
- Do not show fake balances, fake signals or fabricated connection status.

---

# 11. Security, risk and trading safeguards

These are mandatory.

## 11.1 Execution defaults

- `ExecutionEnabled = false` by default.
- Demo-only execution during development and validation.
- Live-account execution must remain blocked until a separately approved live-readiness milestone.
- Never enable live trading automatically.
- Do not bypass the EA's live-account guard.
- No automated order may be placed merely because a signal was received.
- Signal-based execution requires explicit user approval.
- Manual execution requires explicit order confirmation.

## 11.2 Credential protection

- Never store broker trading passwords.
- Never place EA API keys in Pine Script, source control, mobile app configuration or logs.
- Provision a unique EA key per registration.
- Store only a secure verifier/hash on the backend.
- Show raw provisioning credentials once.
- Support revocation and rotation.
- Use HTTPS in deployed environments.

## 11.3 Validation

Validate:

- User owns selected account.
- Account is active and connected.
- EA registration matches the account.
- Symbol is available.
- Direction and order type are valid.
- Volume is within broker minimum/maximum and step.
- SL/TP are valid for direction and broker stops/freeze levels.
- Market is open and price is valid.
- Margin/risk limits where data is available.
- Command has not expired.
- Signal has not already been approved or invalidated.
- Client request ID has not already been processed.

## 11.4 Honest status reporting

A queued command is not an executed trade.

Use separate statuses for:

- Created/queued.
- Delivered to EA.
- Execution started.
- Filled/partially filled.
- Rejected.
- Failed.
- Expired.
- Unknown (when broker response cannot be confirmed).

If execution status is unknown, do not automatically submit a duplicate order. Reconcile with the terminal/broker first.

---

# 12. Testing and acceptance criteria

## 12.1 EA conversion tests

- EA compiles with no errors.
- Warnings are reviewed and explained.
- Strategy calculations are compared against Pine Script.
- Confirmed-bar behaviour matches source rules.
- MTF values are aligned correctly.
- No accidental duplicate signal publication.
- Multiple qualifying zones/signals on a candle are handled as defined by source.
- Different symbol digits and point sizes are handled.
- Restart and reconnect do not create duplicate signals.

## 12.2 Backend tests

- EA authentication.
- Signal ingestion.
- Signal validation.
- Duplicate signal rejection/idempotency.
- Account ownership.
- User signal filtering.
- Signal approval and rejection.
- Duplicate approval prevention.
- Manual order validation.
- Account-specific command retrieval.
- Command expiry.
- Idempotent acknowledgements.
- Execution status transitions.
- SignalR user isolation.

## 12.3 Mobile tests

- Login and authenticated API calls.
- Account list and selection.
- Add/manage multiple accounts.
- Signal feed and filters.
- Real-time SignalR delivery.
- Push notification delivery.
- Reconnection and missed-signal recovery.
- Signal approval/rejection.
- Manual BUY and SELL ticket.
- Trade status updates.
- Loading, empty and error states.
- Android and iOS builds.

## 12.4 End-to-end demo test

The minimum successful demonstration:

1. Start backend and database.
2. Register a demo trading account.
3. Attach BOYKA EA to the corresponding MT5 demo terminal.
4. Confirm EA authentication and heartbeat.
5. Confirm the EA analyses the selected market/timeframe.
6. Produce a valid strategy signal in a controlled test.
7. Confirm backend receives and stores it once.
8. Confirm the mobile app receives it in real time.
9. Select the correct demo account.
10. Approve the signal.
11. Confirm the correct EA retrieves the command.
12. Confirm broker validation.
13. Confirm the demo order is placed.
14. Confirm EA acknowledgement reaches backend.
15. Confirm mobile shows the final execution result.
16. Verify SL/TP and broker ticket values.
17. Test rejection, expiry, disconnection and duplicate requests.

Also test a separate manual BUY and manual SELL order in demo mode, with explicit user confirmation.

Do not use a live account for initial validation.

---

# 13. Delivery plan and gates

## Phase 3 — MT5 conversion and end-to-end workflow

| Workstream | Deliverable | Gate |
|---|---|---|
| 3.1 Strategy conversion | MQL5 implementation and mapping | Compile + parity review |
| 3.2 EA signal engine | Confirmed signals and local queue | Strategy test |
| 3.3 Signal ingestion | Authenticated API submission | Backend integration tests |
| 3.4 Signal persistence/distribution | User-scoped signal records | Filtering and persistence tests |
| 3.5 Real-time delivery | SignalR and push path | Connected/background delivery tests |
| 3.6 Approval/execution | Account-bound MT5 commands | End-to-end demo trade |

**Phase 3 exit criterion:** The entire signal-to-mobile-to-approved-MT5-execution workflow succeeds on a demo account, with accurate statuses and auditable records.

## Phase 4 — Full trading application

| Workstream | Deliverable |
|---|---|
| 4.1 | EA strategy configuration, diagnostics and signal-quality improvements |
| 4.2 | Reliable ingestion, retries, deduplication and monitoring |
| 4.3 | Complete real-time and push notification experience |
| 4.4 | Multi-account signal approval and routing |
| 4.5 | Independent manual BUY/SELL |
| 4.6 | Multi-broker/account registration and management |
| 4.7 | Dashboard and account information |
| 4.8 | Complete signal feed and detail experience |
| 4.9 | Trade centre, positions and history |
| 4.10 | AI Desk foundations, if approved |

## Phase 5 — Intelligence and analytics

- AI signal explanations.
- Chart-image analysis.
- Economic-event analysis.
- Advanced performance and risk analytics.
- Trading journal and strategy insights.

## Phase 6 — Production and commercial readiness

- Cloud hosting and database.
- Production security and monitoring.
- Backups and disaster recovery.
- Mobile release pipelines.
- EA licensing/version management.
- Admin portal.
- Optional subscriptions and payments.

---

# 14. Copilot / implementation-agent operating instructions

The coding agent must follow these rules throughout the project.

1. Inspect the repository and current branch before coding.
2. Read existing implementation-status and architecture documents.
3. Inspect the actual Pine Script source and existing MQL5 EA.
4. Produce a gap analysis before changing files.
5. Reuse existing services, entities, DTOs, endpoints and screens.
6. Do not assume a feature works because a class, route or screen exists.
7. Do not invent strategy rules when source logic is missing or ambiguous.
8. Ask for clarification when a strategy condition cannot be mapped faithfully.
9. Implement one approved subphase at a time.
10. Do not start the next subphase until the current one passes its acceptance tests.
11. Keep database migrations reversible and documented.
12. Update API documentation and integration guides.
13. Add unit/integration tests for new behaviour.
14. Build the backend and mobile app after relevant changes.
15. Compile the EA in MetaEditor and record the result.
16. Never claim a demo trade succeeded without a broker acknowledgement.
17. Never enable live trading by default.
18. Never commit credentials or secrets.
19. Update `IMPLEMENTATION_STATUS.md` after each completed workstream.
20. Report changed files, tests run, results, known limitations and next step.

### Required report after every subphase

```text
SUBPHASE:
OBJECTIVE:
FILES INSPECTED:
FILES CREATED:
FILES MODIFIED:
DATABASE CHANGES:
API CHANGES:
EA CHANGES:
MOBILE CHANGES:
TESTS ADDED:
BUILD/TEST RESULTS:
MANUAL VALIDATION:
KNOWN LIMITATIONS:
ACCEPTANCE CRITERIA:
STATUS: PASS / PARTIAL / BLOCKED
NEXT RECOMMENDED STEP:
```

---

# 15. Decisions and assumptions requiring owner confirmation

The following defaults are recommendations, not silently approved requirements.

| Decision | Recommended default | Confirmation needed |
|---|---|---|
| Conversion scope | Full strategy conversion, with analysis and execution modules separated | Yes |
| Strategy source | Latest owner-approved BOYKA Pine Script | Confirm exact source/version |
| Initial execution | Demo-only, disabled by default | Mandatory safety gate |
| Account model | Multiple accounts per user, one authenticated EA registration per terminal/account | Confirm |
| Initial order type | Market orders; pending orders later | Confirm |
| Symbols | Multi-symbol architecture; begin validation with XAUUSD | Confirm |
| Signal distribution | Central source EA shared to subscribed users, with option for private account-originated signals | Confirm |
| Timeframe preference | All timeframes by default; user can select one or more | Confirm |
| Signal strength | Only expose a score if its calculation is documented | Confirm formula |
| AI | Optional and non-authoritative for initial trading | Confirm later |

### Important signal-distribution design choice

Two different operating models are possible:

**Model A — Private EA per user/account**

Each user's own EA generates signals and those signals are visible only to that user (or their authorised devices).

**Model B — Central signal-source EA**

A designated MT5 terminal generates signals once. The backend distributes them to eligible users, who can execute approved signals on their own connected accounts.

**Model C — Hybrid**

Support both private EA-generated signals and a central shared signal feed.

The system should be designed so this choice does not require a complete rewrite. Confirm the intended initial operating model before implementing subscription/distribution rules.

---

# 16. Definition of a fully functional BOYKA AI application

The application is not complete merely because:

- The mobile app can reach the API.
- The EA can authenticate.
- The dashboard loads.
- A signal can be inserted manually through Swagger.
- A trade command can be queued.

A fully functional first release must demonstrate:

- BOYKA strategy running in MT5.
- Signals generated from live or controlled MT5 market data.
- Signals delivered to the backend without TradingView.
- Signals stored and distributed to the correct users.
- Real-time mobile notification.
- User-selected timeframe preferences.
- Multiple user-owned trading accounts.
- Signal approval and account-specific routing.
- Independent manual BUY/SELL.
- Correct EA execution and broker acknowledgement.
- Accurate trade/position updates in the mobile app.
- Secure user/account/EA isolation.
- Demo validation and documented test evidence.

**Final product principle:** BOYKA AI must provide users with control and visibility. A signal is information, approval is consent, a queued command is not execution, and only a confirmed broker result is an executed trade.
