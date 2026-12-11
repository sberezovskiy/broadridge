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

The ASP.NET Core Minimal API exposes `POST /measurements/aggregate`. It checks `Authorization: Bearer <api-key>` against the `ApiKey` setting before reading the body. The request and successful response use `text/plain; charset=utf-8` and carry JSONL. Configure Kestrel's body-size limit for this route to accept streams larger than 10 GB.

The first invalid measurement ends processing with `400 Bad Request` and an `application/problem+json` response with the 1-based line number in `lineNumber` and the reason in `detail`. A successful response starts after the entire input has passed validation. An empty stream yields zero summaries and a `200 OK` response with an empty body.

## Responsibilities and checks

| Boundary | Responsibility | Checks |
| --- | --- | --- |
| `MeasurementReader.ReadAllAsync` | Use `StreamReader.ReadLineAsync` and `System.Text.Json` to parse and validate one UTF-8 line at a time. The JSON Lines mode of `System.Text.Json` accepts blank lines and can report the wrong line number for malformed JSON. Check the JSON number token for fixed-point notation with exactly one fractional digit before converting it to `decimal`. Yield valid measurements as `IAsyncEnumerable<Measurement>`. Report the first invalid line and its reason. | Use a `MemoryStream` to check temperature spellings (`12.0` passes, `12` and `1.2e1` fail), UTF-8 byte-length limits, blank lines, a valid final line without a newline, and the number of the first invalid line. |
| `MeasurementAggregator` | Keep one dictionary per request with culture-independent, case-insensitive station keys. Store the minimum, maximum, and sum as `decimal`, plus the measurement count. At completion, emit `sum / count` without rounding to tenths, format each output name once with invariant lowercase followed by invariant `ToTitleCase`, and sort by output name using `StringComparer.InvariantCulture`. | Pass measurements directly to check case-insensitive grouping, name formatting, min and max, a mean of `12.05` for `12.0` and `12.1`, and final ordering. |
| HTTP handler | Authenticate the request, feed measurements to the aggregator, map invalid input to `400`, and write the sorted summaries as JSONL. | Use `WebApplicationFactory` to check Bearer authentication, the successful content type and body (including an empty submission), and the error status and line number. Verify the upload size configuration with a streamed request on Kestrel above its default body-size limit. |

## Console test client

The test client exercises the API. It generates a configurable number of JSONL measurements directly into the request stream and prints the streamed response. For a manual end-to-end check, run the client against the service with a count of one. Expect one JSONL station summary with equal `min`, `mean`, and `max`.
