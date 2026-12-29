# 0005. Logging with Serilog

- Status: Accepted
- Date: 2026-10-09

## Context

The desktop app needs logging for diagnostics on user machines (Windows/Linux), where no debugger
is available. NHibernate and other libraries log as well.

## Decision

- Use **Serilog** as logging framework, writing to log files in the same application data folder
  as the database: `<LocalApplicationData>/NinePins/logs/` (see ADR-0004).
- **Rolling by file size:** new file at 10 MB, keep the latest 10 files (max. ~100 MB).
  The values are constants in `SerilogSetup`; making them configurable is open (roadmap).
- Application code logs through the **`Microsoft.Extensions.Logging.ILogger<T>`** abstraction;
  Serilog is plugged in as provider (`Serilog.Extensions.Logging`). This keeps libraries like
  `NinePins.NHib` independent of Serilog and fits the DI container.
- NHibernate's internal logging is bridged to the same pipeline
  (`NHibernateLogging.UseLoggerFactory`, called once at app start).

## Consequences

- One log configuration for app, persistence and third-party libraries.
- Sinks (file, debug output) can be changed without touching application code.
