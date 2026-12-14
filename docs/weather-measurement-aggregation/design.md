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

An ASP.NET Core controller exposes `POST /measurements/aggregate`. An authentication handler checks `Authorization: Bearer <api-key>` against the `ApiKey` setting before the controller reads the body. The service refuses to start when that setting is empty. The request and successful response use `application/jsonl`. The action consumes only `application/jsonl`, because MVC would otherwise read a form body before the action. Other request content types get `415 Unsupported Media Type` during routing, before the key is checked. The route has no body-size limit, because a submission can exceed 10 GB.

The first invalid line ends processing with `400 Bad Request` and an `application/problem+json` response with the reason in `detail`. A successful response starts after the entire input has passed validation. An empty stream yields zero summaries and a `200 OK` response with an empty body.

## Responsibilities and checks

| Boundary | Responsibility | Checks |
| --- | --- | --- |
| `MeasurementReader.ReadAllAsync` | Use `StreamReader.ReadLineAsync` to read one UTF-8 line at a time and `System.Text.Json` to deserialize it into a `Measurement`. Parsing each line on its own keeps one measurement per line: the JSON Lines mode of `System.Text.Json` accepts blank lines and does not require one value per line. Strict serializer options reject missing, null, and mistyped fields, and reading the temperature as `decimal` keeps its fractional digits as written. Yield measurements as `IAsyncEnumerable<Measurement>`. Throw `InvalidDataException` for the first line that is not a valid measurement, with the reason the serializer or the `Measurement` constructor gives. | Use a `MemoryStream` to check missing, null, and mistyped fields, unpaired surrogates, blank lines, malformed JSON, a broken rule reported with its reason, station name bytes counted after JSON escapes are decoded, a valid final line with or without a newline, and a byte order mark. |
| `Measurement` | Its constructor enforces the rules of the specification: a station name of 1–100 UTF-8 bytes and a temperature from `-99.9` to `99.9` with a `decimal` scale of 1. A broken rule throws `ArgumentException`, or `ArgumentOutOfRangeException` for the range, which names the field and gives the reason. The constructor then writes the station name in invariant title case, invariant lowercase followed by invariant `ToTitleCase`, so names that differ only in letter case become equal. | Construct measurements directly to check the name's byte length, its title case, the temperature range, and its fractional digits (`12.0` passes, `12` and `12.00` fail). |
| `StationSummary` | Start from a station's first measurement and add the station's later measurements, rejecting a measurement of another station. Store the minimum, maximum, and sum as `decimal`, plus the measurement count. Report `sum / count` as the mean without rounding to tenths. | Pass measurements directly to check min and max, a mean of `12.05` for `12.0` and `12.1`, and the rejection of another station. |
| `MeasurementAggregator` | Keep one `StationSummary` per station for a request, keyed by station name. At completion, sort the summaries by station name using `StringComparer.InvariantCulture`. | Pass measurements directly to check that names differing only in letter case form one station, and the final ordering. |
| `ApiKeyAuthenticationHandler` and `MeasurementsController` | The handler compares the Bearer key with the `ApiKey` setting before the controller runs. The controller receives the reader by dependency injection, feeds its measurements to a new aggregator for each request, maps the reader's `InvalidDataException` to `400` with its message in `detail`, and returns the sorted summaries. `JsonLinesOutputFormatter` writes them as JSONL with the API's JSON settings. | Use `WebApplicationFactory` to check that the service refuses to start without an API key, Bearer authentication, the successful content type and body (including an empty submission), and the error status and reason for malformed JSON and for a broken rule. Send form data and JSON to check the `415` response. Show that measurements are processed as they arrive: an upload that never finishes is rejected as soon as its first line is invalid. |

## Console test client

The test client exercises the API. It generates a configurable number of JSONL measurements directly into the request stream and prints the streamed response. For a manual end-to-end check, run the client against the service with a count of one. Expect one JSONL station summary with equal `min`, `mean`, and `max`. Run it once with 1,000,000,000 measurements and report the duration in the README. No automated test checks that the service accepts a submission of that size.
