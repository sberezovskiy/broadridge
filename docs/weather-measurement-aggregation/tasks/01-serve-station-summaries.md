# Serve station summaries over HTTP

## Specification

A caller sends a UTF-8 JSONL stream to `POST /measurements/aggregate` with `Authorization: Bearer <api-key>`. The service uses a single key from configuration. The request and successful response use `text/plain; charset=utf-8`.

Accept one measurement object per line. `stationName` is a string occupying 1–100 UTF-8 bytes after decoding. `temperature` is a number from `-99.9` to `99.9` inclusive, written in fixed-point notation with exactly one fractional digit. Accept up to 1,000,000,000 measurements per request, the default of the `MaxMeasurements` setting. Reject the first measurement over the limit with `413 Content Too Large`. Do not limit the request size in bytes.

Return one JSONL object per station after validating the complete stream. Group names case-insensitively and include every measurement. Capitalize the first letter of each word, lowercase its other letters, and preserve spaces and punctuation. Each result contains `stationName`, `min`, `mean`, and `max`, sorted alphabetically by the output name.

## Acceptance

- [x] The service refuses to start without an API key or with `MaxMeasurements` below 1.
- [x] A missing or incorrect Bearer key is rejected before the request body is processed.
- [x] Given `ST. JOHN'S` at `12.0` and `st. john's` at `12.1` followed by `hamburg` at `-1.0`, the response is `200` with two JSONL rows. `Hamburg` is first with all three statistics equal to `-1.0`. `St. John's` follows with `min` `12.0`, `mean` `12.05`, and `max` `12.1`.
- [x] The service accepts the stated name and temperature boundaries, including a multibyte name occupying 100 bytes. Names of 0 or 101 bytes, invalid UTF-8, and unpaired surrogate escapes are rejected. For temperature, `12.0` is valid. Inputs such as `12`, `1.2e1`, `12.00`, `12.01`, and `100.0` are invalid.
- [x] An authenticated request with a zero-byte body returns `200 OK` with an empty body.
- [x] A valid final record is accepted without a trailing newline. A malformed record, blank line, or invalid measurement yields `400` with `application/problem+json`, the first offending line number counted from 1, and its reason.
- [x] A submission with a content type other than `text/plain` yields `415` without being read.
- [x] With `MaxMeasurements` set to 2, a third measurement yields `413` with `application/problem+json` and line number 3.

## Design

### Required constraints

Create `Broadridge.Weather.slnx` at the repository root. Add `src/Broadridge.Weather.Api/Broadridge.Weather.Api.csproj` and the separate API test projects in `tests/Broadridge.Weather.Api.UnitTests/` and `tests/Broadridge.Weather.Api.IntegrationTests/`. Name each test project after its directory.

Use an ASP.NET Core controller with three boundaries. The reader uses `StreamReader.ReadLineAsync` and `System.Text.Json` to yield validated measurements as `IAsyncEnumerable<Measurement>` and stops at the first line over the measurement limit. The aggregator uses a request-local dictionary with culture-independent, case-insensitive station keys. Store `decimal` min, max and sum plus a count. Divide sum by count without rounding to tenths, format each output name once using invariant lowercase followed by invariant `ToTitleCase` and sort with `StringComparer.InvariantCulture`. An authentication handler checks the Bearer key before the controller runs. The controller composes these steps, maps input errors to HTTP responses, and lifts the body-size limit of its action.

### Proposed approach

In the API unit project, test the reader with `MemoryStream` inputs and the aggregator with direct measurements. In the API integration project, test the HTTP contract with `WebApplicationFactory`. Check the measurement limit with a low `MaxMeasurements` setting. Show processing as measurements arrive with an upload that never finishes after an invalid first line. Document service startup, API key and measurement limit configuration, an input/output example, assumptions, and performance considerations in the root README.
