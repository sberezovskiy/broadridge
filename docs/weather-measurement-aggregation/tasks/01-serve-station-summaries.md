# Serve station summaries over HTTP

## Specification

A caller sends a UTF-8 JSONL stream to `POST /measurements/aggregate` with `Authorization: Bearer <api-key>`. The service uses a single key from configuration. The request and successful response use `application/jsonl`.

Accept one measurement object per line. `stationName` is a string occupying 1–100 UTF-8 bytes after decoding. `temperature` is a number from `-99.9` to `99.9` inclusive with exactly one fractional digit. Accept up to 1,000,000,000 measurements per request and do not limit the request size in bytes.

Return one JSONL object per station after validating the complete stream. Group names case-insensitively and include every measurement. Capitalize the first letter of each word, lowercase its other letters, and preserve spaces and punctuation. Each result contains `stationName`, `min`, `mean`, and `max`, sorted alphabetically by the output name.

## Acceptance

- [x] The service refuses to start without an API key.
- [x] A missing or incorrect Bearer key is rejected before the request body is processed.
- [x] Given `ST. JOHN'S` at `12.0` and `st. john's` at `12.1` followed by `hamburg` at `-1.0`, the response is `200` with two JSONL rows. `Hamburg` is first with all three statistics equal to `-1.0`. `St. John's` follows with `min` `12.0`, `mean` `12.05`, and `max` `12.1`.
- [x] The service accepts the stated name and temperature boundaries, including a multibyte name occupying 100 bytes. Names of 0 or 101 bytes and unpaired surrogate escapes are rejected. For temperature, `12.0` is valid. Inputs such as `12`, `1.2e1`, `12.00`, `12.01`, and `100.0` are invalid.
- [x] An authenticated request with a zero-byte body returns `200 OK` with an empty body.
- [x] A valid final record is accepted without a trailing newline. A malformed record, blank line, or invalid measurement yields `400` with `application/problem+json` and the reason for the first offending line.
- [x] A submission with a content type other than `application/jsonl` yields `415` without being read.

## Design

### Required constraints

Create `Broadridge.Weather.slnx` at the repository root. Add `src/Broadridge.Weather.Api/Broadridge.Weather.Api.csproj` and the separate API test projects in `tests/Broadridge.Weather.Api.UnitTests/` and `tests/Broadridge.Weather.Api.IntegrationTests/`. Name each test project after its directory.

Use an ASP.NET Core controller to process the measurement stream. The reader uses `StreamReader.ReadLineAsync` and `System.Text.Json` to yield measurements as `IAsyncEnumerable<Measurement>`. The `Measurement` constructor validates the input and preserves the submitted station name. `TemperatureStatisticsByStation` groups names with `StringComparer.InvariantCultureIgnoreCase` in a request-local dictionary and exposes the station names and statistics as an enumerable sequence of pairs. Each station's `TemperatureStatistics` tracks the decimal minimum, maximum and sum plus a count and divides the sum by the count without rounding to tenths. The `StationSummary` constructor captures the results and formats the first spelling of each name using invariant lowercase followed by invariant `ToTitleCase`. The controller sorts summaries by the formatted name with `StringComparer.InvariantCulture`. An authentication handler checks the Bearer key before the controller runs. The controller composes these steps, maps input errors to HTTP responses, and lifts the body-size limit of its action.

### Proposed approach

In the API unit project, test the measurement rules by constructing measurements, the reader with `MemoryStream` inputs, and station grouping by adding measurements and enumerating the results. In the API integration project, test the HTTP contract with `WebApplicationFactory`. Show processing as measurements arrive with an upload that never finishes after an invalid first line. Document service startup, API key configuration, an input/output example, assumptions, and performance considerations in the root README.
