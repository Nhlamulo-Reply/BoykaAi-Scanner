# BOYKA AI — Mobile Application Development Blueprint

**Platform:** .NET MAUI / .NET 10  
**Backend:** Existing ASP.NET Core .NET 10 API + SQL Server  
**Trading bridge:** Existing MetaTrader 5 Expert Advisor (EA)  
**Default mode:** Assisted trading; automatic trading is deferred.

## 1. Product goal

Build Boyka AI as a premium AI-powered trading companion, not a generic banking dashboard or default MAUI template.

The mobile app must let users:
- Monitor their selected trading account and connection health.
- Review trading signals and their available rationale.
- Inspect entry, stop loss, take profit, volume and risk before approval.
- Approve or reject a trade from the phone.
- Send approved trades to the backend for delivery to the MT5 EA.
- Track the actual MT5 execution result.

The app should reduce the need to keep TradingView open just to monitor the Boyka workflow. Do not implement TradingView indicator replication, strategy uploads, chart-image analysis or autonomous AI trading in the first mobile phase.

**Critical status distinction:** queued does not mean delivered; delivered does not mean filled. Only show Filled after the EA/backend confirms the broker result.

## 2. Visual direction — Intelligent Trading Command Centre

Create a modern AI product aesthetic:
- Deep graphite/navy background.
- Layered dark surfaces with subtle borders.
- Crisp typography and tabular numerals for prices.
- Restrained lime accent for primary actions and cyan for AI/information.
- Clean charts, compact metrics, purposeful whitespace and polished motion.
- Consistent line icons; avoid emoji as UI icons.
- Avoid excessive neon, gradients, glowing borders and crowded card stacks.

### Suggested design tokens

| Token | Value | Usage |
|---|---|---|
| BgPrimary | `#090D14` | Main background |
| BgSecondary | `#101722` | Panels |
| BgElevated | `#172231` | Elevated cards |
| BorderSubtle | `#263447` | Borders/dividers |
| TextPrimary | `#F4F7FB` | Main text |
| TextSecondary | `#9AA9BA` | Supporting text |
| AccentPrimary | `#A3F56B` | Primary action |
| AccentSecondary | `#55D6E8` | AI/information |
| Buy | `#35C98A` | Buy/positive |
| Sell | `#F07878` | Sell/negative |
| Warning | `#F5B95F` | Warning |
| Danger | `#FF626E` | Critical error |

Use a central MAUI resource dictionary for all colours, typography, spacing and control styles. Cards should have consistent 16–22 dp radii; buttons should be at least 48 dp high. Respect font scaling, accessibility labels and reduced-motion preferences.

## 3. Navigation

Use a bottom navigation bar with five destinations:
1. **Home** — account overview and connection health.
2. **Signals** — signal feed and signal details.
3. **Trade** — approvals, queued orders and execution history.
4. **AI Desk** — AI experience; clearly show planned/coming soon until a real AI API exists.
5. **Profile** — account, connection, preferences and security.

Keep the current account selector and API/EA connection indicators easy to access.

## 4. Screens and requirements

### 4.1 Splash and onboarding
- Branded Boyka AI splash screen.
- Restore a valid session if authentication is implemented.
- Explain the connection chain: mobile app → Boyka API → MT5 EA → broker terminal.
- Show a setup checklist: API reachable, account selected, EA registered, MT5 connected.
- Do not invent authentication locally if backend authentication endpoints are unavailable.

### 4.2 Home dashboard
Display:
- Selected account and DEMO/LIVE label.
- Balance, equity, free margin and currency when supplied by the API.
- API reachability and EA heartbeat as separate statuses.
- Latest signal.
- Pending approvals.
- Recent trade activity.
- Last-update timestamps.

Do not hardcode demo balances or fabricate performance metrics. If data is unavailable, show “Not available” rather than sample numbers. A reachable API does not prove MT5 is connected.

### 4.3 Signals
Signal list items should show:
- Symbol and BUY/SELL direction.
- Timeframe.
- Status and creation time.
- Entry, stop loss and take profit when supplied.
- Strategy/source label and rationale only when actually supplied.

Provide filters for direction, symbol, timeframe, status and date. Signal detail should show all available values, age/expiry and a “Review trade” action. Do not invent confidence percentages.

### 4.4 Trade review and approval
Before submission, show:
- Selected account and DEMO/LIVE label.
- Symbol, direction and volume.
- Entry, stop loss and take profit.
- Risk/reward only when the necessary contract/tick-value data exists.
- Relevant risk limits and command expiry.
- Warning that market price can change before execution.

Actions: **Approve & send to MT5**, **Reject**, **Cancel**.

Approval workflow:
1. Validate the request.
2. Confirm the selected account.
3. Require explicit user confirmation.
4. Call `POST /api/trades/queue-mt5`.
5. Show “Queued for MT5” only after a successful API response.
6. Refresh order status.
7. Show Filled only after EA acknowledgement confirms the broker result.
8. Explain rejected, failed and expired outcomes.

Never use the mock `POST /api/trades/execute` route for broker execution. Do not retry a trade-queue POST blindly after a timeout; an order may already have been accepted. Add a server-side idempotency/correlation mechanism before production if one is not available.

### 4.5 Trade centre
Provide Pending, Open and History views. Each trade should show symbol, direction, volume, lifecycle status, requested/executed price when available, SL/TP, timestamps and MT5 ticket when supplied.

Show a timeline: Created → Validated → Queued → Delivered → Broker acknowledgement → Filled/Partially filled/Rejected/Failed/Expired.

The current backend position snapshot endpoint logs positions but does not persist them. Do not build an authoritative live-positions screen until the backend supports it.

### 4.6 AI Desk
Make this screen visually distinctive and clearly AI-oriented, but do not fake AI responses.

Initial state can introduce planned capabilities:
- Explain a signal.
- Summarise market context.
- Review risk.
- Analyse an uploaded chart.
- Answer questions about a selected strategy.

Mark these as planned until a real AI backend endpoint exists. Future AI answers must identify the data/context used, distinguish facts from model interpretations and never place an order without explicit user approval.

### 4.7 Account and MT5 connection
Show account name, broker, masked account number, server, currency, demo/live classification, EA registration state, last heartbeat and EA version when available.

Do not display the EA API key after provisioning. The EA key belongs to the EA and must never be embedded in the mobile app.

### 4.8 Profile and settings
Include user profile, selected account, trading mode, notifications, preferred symbols/timeframes, theme, app version, privacy/legal information and sign out.

Assisted mode is the default. Automatic mode must remain disabled until server-side permissions, risk controls, audit logs, emergency kill switch and demo acceptance tests exist. Hiding a button in the UI is not security.

## 5. Backend integration

Use the existing API as the source of truth. Inspect the actual DTOs, enums and controller response shapes before creating mobile models.

Known documented routes:

| Method | Route | Purpose |
|---|---|---|
| GET | `/api/accounts` | List accounts |
| GET | `/api/accounts/{id}` | Account details |
| GET | `/api/signals` | Signal feed |
| GET | `/api/signals/{id}` | Signal details |
| GET | `/api/trades` | Trade list |
| GET | `/api/trades/{id}` | Trade details |
| GET | `/api/trades/{id}/execution` | Execution details |
| POST | `/api/trades/queue-mt5` | Queue approved trade |
| GET | `/api/risk/{accountId}` | Risk profile |
| PUT | `/api/risk/{accountId}` | Update risk profile |

MT5-specific routes are EA-to-backend routes. The mobile app should not call the EA heartbeat, command polling or acknowledgement endpoints directly.

The integration guide documents a queue payload shaped like:

```json
{
  "tradingAccountId": "00000000-0000-0000-0000-000000000001",
  "symbol": "XAUUSD",
  "direction": 1,
  "volume": 0.01,
  "entryPrice": 2500.00,
  "stopLoss": 2490.00,
  "takeProfit": 2520.00
}
```

Verify the current request DTO and direction enum before implementing the mapping. The documented MT5 queue direction is `1 = Buy`, `2 = Sell`; the mock execution route may use a different mapping.

A `202 Accepted` response means queued, not filled.

### API client rules
- Use typed `HttpClient` registered through dependency injection.
- Use explicit `System.Text.Json` options.
- Use cancellation tokens and sensible timeouts.
- Handle validation, authentication, not-found, conflict, rate-limit and server errors.
- Show friendly messages; do not silently swallow exceptions.
- Avoid excessive polling; refresh after actions and when the app resumes.
- Do not log tokens, API keys or sensitive account data.

### Development base URLs

| Runtime | Example base URL |
|---|---|
| Windows app on same PC | `http://localhost:5047/` |
| Android emulator | `http://10.0.2.2:5047/` |
| Physical Android on same Wi-Fi | `http://<PC-LAN-IP>:5047/` |
| Remote/production | Secured, reachable HTTPS API |

The API must listen on an interface reachable by the selected device. Configure Android cleartext HTTP only for local development if needed. Production must use HTTPS with a valid certificate. Do not hardcode a temporary ngrok URL.

## 6. Recommended MAUI architecture

Use MVVM, dependency injection and reusable controls. Adapt this structure to the existing project; do not duplicate existing files.

```text
Boyka.Mobile/
├── Core/
│   ├── Constants/
│   ├── Enums/
│   └── Helpers/
├── Models/
│   ├── Accounts/
│   ├── Signals/
│   ├── Trades/
│   └── Risk/
├── Services/
│   ├── Api/
│   ├── Authentication/
│   ├── Connectivity/
│   ├── Notifications/
│   └── SecureStorage/
├── ViewModels/
│   ├── Base/
│   ├── Home/
│   ├── Signals/
│   ├── Trades/
│   ├── AiDesk/
│   ├── Accounts/
│   └── Profile/
├── Views/
│   ├── Onboarding/
│   ├── Home/
│   ├── Signals/
│   ├── Trades/
│   ├── AiDesk/
│   ├── Accounts/
│   └── Profile/
├── Controls/
│   ├── StatusBadge.xaml
│   ├── MetricCard.xaml
│   ├── SignalCard.xaml
│   ├── TradeRow.xaml
│   └── EmptyStateView.xaml
└── Resources/
    ├── Fonts/
    ├── Images/
    └── Styles/
        ├── Colors.xaml
        ├── Typography.xaml
        ├── Controls.xaml
        └── Styles.xaml
```

Technical requirements:
- Use `CommunityToolkit.Mvvm` if approved as a dependency.
- Keep API calls out of code-behind.
- Register services and view models in `MauiProgram.cs`.
- Use Shell routes for navigation.
- Use `SecureStorage` for secrets; `Preferences` only for non-sensitive settings.
- Use connectivity APIs for network hints, not as proof the API is reachable.
- Provide Loading, Loaded, Empty, Refreshing, Offline, Error and Stale states.
- Add tests for view models, API mapping and trade approval behaviour.

## 7. Connection and state model

Keep these statuses distinct:
- Internet connectivity.
- Boyka API reachable.
- User authenticated.
- Trading account active/selected.
- EA registration active.
- EA heartbeat recent.
- MT5 execution enabled, if the backend reports it.

Never collapse them into one generic green “Connected” badge.

Map backend trade statuses only after inspecting actual enums/DTOs. Likely user-facing labels include Pending, Queued, Delivered, Filled, Partially filled, Rejected, Failed, Expired and Unknown. Preserve raw values in diagnostic logs.

## 8. Notifications

Start with in-app notifications for:
- New signal.
- Approval needed.
- Trade queued.
- Trade filled/partially filled.
- Trade rejected/failed/expired.
- EA heartbeat stale/disconnected.

Do not poll every second. Add push notifications (FCM/APNs) later, after a secure notification backend exists. Never expose full account numbers or API keys in notification text.

## 9. Security and trading safety

Mandatory:
1. Never put the EA API key in the mobile app.
2. Never commit credentials or secrets.
3. Keep live execution unavailable.
4. Keep assisted approval as the default.
5. Enforce permissions and account controls on the server, not only in the UI.
6. Show account and DEMO/LIVE label on every trade confirmation.
7. Require explicit approval before queuing.
8. Prevent duplicate submissions.
9. Show expiry and stale-command outcomes.
10. Never report Filled before EA/backend confirmation.
11. Log approvals and trade lifecycle events server-side.
12. Add server-side kill switch before automatic execution.
13. Do not make financial promises or describe AI output as guaranteed.

The current repository status identifies gaps: mobile authentication is not connected; account and position snapshots are not persisted; EA provisioning is unauthenticated; automatic-trading permission is not enforced in the queue path; and real demo order acceptance testing remains outstanding. Do not pretend frontend work resolves these backend gaps.

## 10. Phased delivery with approval gates

**Do one phase at a time. Do not start the next phase until the user explicitly approves the current phase.**

### Phase 1 — Mobile foundation and design system
Deliver:
- Replace default MAUI counter screen.
- Brand app as Boyka AI.
- Add dark design tokens, typography and reusable controls.
- Add Shell navigation: Home, Signals, Trade, AI Desk, Profile.
- Create responsive layouts and shared loading/empty/error/offline states.
- Use placeholders only when clearly labelled.

Acceptance:
- Android build succeeds.
- Navigation works.
- No default template counter remains.
- Consistent visual design.
- No fake balances, AI output or trade performance.

**Stop and request approval.**

### Phase 2 — API client and account connection
Deliver typed API client/DTOs based on actual backend source, environment-specific base URL, account list/detail, API reachability and account selection.

Acceptance: real account data loads; Android host mapping works; errors are visible; no EA key is in the app.

**Stop and request approval.**

### Phase 3 — Signals
Deliver signal feed, filters, detail page, refresh/stale handling and review navigation.

Acceptance: all displayed signals come from API; no invented confidence or rationale; empty state works.

**Stop and request approval.**

### Phase 4 — Assisted trade approval
Deliver trade review, validation, explicit confirmation, reject flow, MT5 queue integration, duplicate protection and status feedback.

Acceptance: uses `/api/trades/queue-mt5`, never mock execute; Queued is shown only after successful response; Filled requires EA confirmation.

**Stop and request approval.**

### Phase 5 — Trade centre
Deliver pending/history lists, details and execution timeline.

Acceptance: status is backend-derived; no fabricated positions; limitations are documented.

**Stop and request approval.**

### Phase 6 — Profile, preferences and notifications
Deliver settings, preferences, in-app notifications and secure session handling only when backend authentication exists.

Acceptance: secrets stored securely; no unauthenticated account data presented as a protected user session.

**Stop and request approval.**

### Phase 7 — AI Desk (later)
Only begin after core mobile workflow is stable and a real AI backend contract is approved. Potential features: explain signals, summarise market context, review risk, analyse uploaded charts and answer strategy questions. AI must not place trades without explicit approval.

### Phase 8 — Automated trading (later, gated)
Do not begin until server-side account permission, risk limits, audit trail, emergency kill switch, reconciliation, demo acceptance tests and explicit user consent are implemented.

## 11. Testing

For each phase:
- Build Android target and run unit tests.
- Test small and large phone layouts.
- Test no internet, API unavailable, slow network and backend errors.
- Test repeated taps and uncertain POST timeouts.
- Test accessibility, contrast and font scaling.
- Verify secrets never appear in logs.

Trade workflow tests must include valid approval, invalid values, inactive account, duplicate tap, timeout after submission, EA offline, EA rejection, expiry, fill and partial fill.

## 12. Instructions to the coding agent

You are working in the existing `Boyka.Mobile` project. Do not rewrite the backend or EA unless a mobile blocker is found and the user approves that change.

Before coding:
1. Inspect the existing MAUI files and solution structure.
2. Inspect actual API DTOs, enums and controller responses before defining models.
3. Preserve working backend and EA functionality.
4. Identify missing backend capabilities honestly.
5. Present a concise Phase 1 plan.

Implementation rules:
- Implement **Phase 1 only** initially.
- Do not start Phase 2 until the user explicitly approves Phase 1.
- Do not add fake AI, fake trading data, fake balances or fake execution.
- Do not change API contracts based on assumptions.
- Keep nullable reference types, MVVM, dependency injection and reusable components.
- Make small, reviewable changes.
- Report changed files, build/test commands, results and known limitations.

### First task

Start Phase 1 only: inspect the current MAUI starter, propose the screen/navigation structure, then implement the branded dark UI and reusable components. Do not connect APIs or implement trade execution in Phase 1. Stop and request user approval when Phase 1 is complete.
