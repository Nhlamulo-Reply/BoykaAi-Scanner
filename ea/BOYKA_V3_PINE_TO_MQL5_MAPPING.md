# BOYKA v3 Pine-to-MQL5 mapping — Phase 3.1

## Scope

This document records the Phase 3.1 local-analysis port from the owner-approved
[BOYKA v3.txt](../BOYKA%20v3.txt) Pine source into
[BoykaV3Strategy.mqh](Include/Boyka/BoykaV3Strategy.mqh).

The module is analysis-only. It runs once per completed MT5 chart candle,
writes an eligible signal to the Experts log, and has no HTTP, database, or
trade-execution code. Existing backend heartbeat, account snapshot, command
polling, authentication, and demo-only safeguards are unchanged.

## Rule mapping

| Pine source construct | MQL5 port |
|---|---|
| zigzag_len = 9 | StrategyZigZagLength (default 9) |
| fib_factor = 0.33 | StrategyFibFactor (default 0.33) |
| ta.atr(atr_length) | BoykaV3Atr, using Wilder/RMA true range |
| EmreKb market-shift test | BoykaV3MarketDirection |
| Opposite source candle for Bu/Be OB and BB/MB | BoykaV3FindSourceCandle |
| Zone invalidation (buy below bottom, sell above top) | zone scan in BoykaV3Analyse |
| Zone-touch window | StrategyConfirmationBars (default 10) |
| rejection, engulfing and close-back confirmations | BoykaV3Confirmation |
| sl_buffer | StrategyStopBufferAtr (default 0.25 ATR) |
| TP1 / TP2 / final RR target | 2R / 3R / StrategyRewardRisk (default 5R) |
| display-only confluence score | BoykaV3Strength |

## Deliberate Phase 3.1 boundaries

- No signal is sent to Boyka API. Authenticated ingestion is Phase 3.3.
- No command is created and no order is sent. The existing EA command bridge
  continues to require its separate ExecutionEnabled switch and demo account.
- No database or mobile change is included.
- The Pine chart drawings, tables, historical labels, alerts, and internal
  structure display are not replicated in the EA. The analysis result is a
  normalized log entry instead.
- The current source port evaluates confirmed swing pivots in chronological
  MT5 rates. A formal candle-by-candle parity run remains required before it
  can be called production-equivalent.

## Parity procedure

Use this checklist before approving the next subphase:

1. In TradingView, apply the approved BOYKA v3.txt script to a demo symbol
   and timeframe used by MT5. Use its defaults: zigzag 9, fib 0.33, ATR 14,
   SL buffer 0.25, RR 5, confirmation window 10.
2. In MT5, attach BoykaEA to the equivalent demo symbol/timeframe. Keep
   ExecutionEnabled=false and StrategyAnalysisEnabled=true.
3. Use the same broker/session price history where possible. Record at least
   30 completed-candle opportunities, including no-signal candles.
4. For each Pine signal, compare direction, setup class, zone type, entry
   candle close, SL, TP1, TP2 and TP3 against the EA Experts log.
5. Record symbol naming, timezone, spread, and broker-feed differences. These
   differences can change a wick touch or a close-back result and must not be
   misclassified as logic parity.
6. Treat any rule discrepancy as a Phase 3.1 defect; do not begin backend
   ingestion or distribution until the result is reviewed and approved.

## Compile check

Compile BoykaEA.mq5 in MetaEditor after every change. The expected result is
zero errors; warnings, if any, must be reviewed rather than ignored.
