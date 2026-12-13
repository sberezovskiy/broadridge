# Weather Measurement Aggregation Design

[Specification](spec.md)

## Repository layout

```text
Broadridge.Weather.slnx
src/
  Broadridge.Weather.Api/Broadridge.Weather.Api.csproj
  Broadridge.Weather.TestClient/Broadridge.Weather.TestClient.csproj
tests/
  Broadridge.Weather.Api.UnitTests/
  Broadridge.Weather.Api.IntegrationTests/
```

## HTTP contract

An ASP.NET Core controller exposes `POST /measurements/aggregate`. An authentication handler checks `Authorization: Bearer <api-key>` against the `ApiKey` setting before the controller reads the body. The service refuses to start when that setting is empty or `MaxMeasurements` is below 1. The request and successful response use `text/plain; charset=utf-8` and carry JSONL. The action consumes only `text/plain`, because MVC would otherwise read a form body before the action. Other request content types get `415 Unsupported Media Type` during routing, before the key is checked. The route has no body-size limit, because the specification limits measurements, not bytes.

The first invalid measurement ends processing with `400 Bad Request` and an `application/problem+json` response with the 1-based line number in `lineNumber` and the reason in `detail`. The first measurement over the `MaxMeasurements` setting, 1,000,000,000 by default, ends processing with `413 Content Too Large` and the same problem details. A successful response starts after the entire input has passed validation. An empty stream yields zero summaries and a `200 OK` response with an empty body.

## Responsibilities and checks

| Boundary | Responsibility | Checks |
| --- | --- | --- |
| `MeasurementReader.ReadAllAsync` | Use `StreamReader.ReadLineAsync` and `System.Text.Json` to parse and validate one UTF-8 line at a time. The JSON Lines mode of `System.Text.Json` accepts blank lines and can report the wrong line number for malformed JSON. Check the JSON number token for fixed-point notation with exactly one fractional digit before converting it to `decimal`. Yield valid measurements as `IAsyncEnumerable<Measurement>`. Reject invalid UTF-8, which `StreamReader` reads as U+FFFD, and station names with an unpaired surrogate escape. Report the first invalid line and its reason, and the first line over the given measurement limit. | Use a `MemoryStream` to check temperature spellings (`12.0` passes, `12` and `1.2e1` fail), UTF-8 byte-length limits, invalid UTF-8, unpaired surrogates, blank lines, a valid final line without a newline, the number of the first invalid line, and the first line over the measurement limit. |
| `MeasurementAggregator` | Keep one dictionary per request with culture-independent, case-insensitive station keys. Store the minimum, maximum, and sum as `decimal`, plus the measurement count. At completion, emit `sum / count` without rounding to tenths, format each output name once with invariant lowercase followed by invariant `ToTitleCase`, and sort by output name using `StringComparer.InvariantCulture`. | Pass measurements directly to check case-insensitive grouping, name formatting, min and max, a mean of `12.05` for `12.0` and `12.1`, and final ordering. |
| `ApiKeyAuthenticationHandler` and `MeasurementsController` | The handler compares the Bearer key with the `ApiKey` setting in constant time before the controller runs. The controller passes the `MaxMeasurements` setting to the reader, feeds measurements to the aggregator, maps invalid input to `400` and too many measurements to `413`, and writes the sorted summaries as JSONL. | Use `WebApplicationFactory` to check that the service refuses to start without an API key or with a measurement limit below 1, Bearer authentication, the successful content type and body (including an empty submission), and the error status and line number. Set `MaxMeasurements` to 2 to check the `413` response and its line number. Send form data and JSON to check the `415` response. Show that measurements are processed as they arrive: an upload that never finishes is rejected as soon as its first line is invalid. |

## Console test client

The test client exercises the API. It generates a configurable number of JSONL measurements directly into the request stream and prints the streamed response. For a manual end-to-end check, run the client against the service with a count of one. Expect one JSONL station summary with equal `min`, `mean`, and `max`. Run it once with 1,000,000,000 measurements and report the duration in the README. No automated test checks that the service accepts a submission of that size.
