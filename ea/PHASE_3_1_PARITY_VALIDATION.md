# Phase 3.1 parity validation record

**Status:** Partial — reference script run completed; matching MT5 EA data is
still required.

## DMCharts reference run

Date checked: 8 December 2026

| Field | Result |
| --- | --- |
| Linked chart | Pepperstone:XAUUSD, M5 |
| Pine source | BOYKA v3.txt |
| Source compilation | Passed, 0 errors |
| Pepperstone data run | Unavailable: DMCharts returned a data-request transport error |
| Fallback run | FXCM:XAUUSD, M5, 500 bars |
| Range returned | 6 December 2026 23:40 to 8 December 2026 18:10 |
| Current reference state | Waiting; bias: Bullish - wait BOS; no active signal |

The fallback returned recent historical BOYKA v3 signals, including a BUY
REVERSAL BB at 8 December 2026 15:40 (entry 3781.06, SL 3769.28, TP1 3804.62,
TP2 3816.40, TP3 3839.96). This is a functional reference only; it is not a
broker-feed parity result because FXCM prices can differ from the EA's XM MT5
prices.

## Required completion evidence

1. Attach the freshly compiled EA to the same XAUUSD M5 demo chart used for
   the intended broker comparison, with StrategyAnalysisEnabled=true and
   ExecutionEnabled=false.
2. Capture the EA Experts-log entries beginning with BOYKA v3 local signal.
3. Compare each log entry to the reference source on the same candle data:
   direction, setup/zone type, entry, SL, TP1, TP2, and TP3.
4. Use at least 30 opportunities, including no-signal candles. Record broker,
   server, spread, and timezone for each mismatch.

Do not use the FXCM fallback values to approve a production-equivalent port.
