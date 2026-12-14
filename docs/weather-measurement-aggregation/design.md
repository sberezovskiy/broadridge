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
  Broadridge.Weather.TestClient.IntegrationTests/
```

## HTTP contract

An ASP.NET Core controller exposes `POST /measurements/aggregate`. An authentication handler checks `Authorization: Bearer <api-key>` against the `ApiKey` setting before the controller reads the body. The service refuses to start when that setting is empty. The request and successful response use `application/jsonl`. The action consumes only `application/jsonl`, because MVC would otherwise read a form body before the action. Other request content types get `415 Unsupported Media Type` during routing, before the key is checked. The route has no body-size limit, because a submission can exceed 10 GB.

The first invalid line ends processing with `400 Bad Request` and an `application/problem+json` response with the reason in `detail`. A successful response starts after the entire input has passed validation. An empty stream yields zero summaries and a `200 OK` response with an empty body.

## Responsibilities and checks

| Boundary | Responsibility | Checks |
| --- | --- | --- |
| `MeasurementReader.ReadAllAsync` | Read UTF-8 lines with `StreamReader.ReadLineAsync` and deserialize each into a `Measurement` with `System.Text.Json`. Disable encoding detection so a byte order mark cannot switch the reader to UTF-16 or UTF-32. Parsing each line on its own keeps one measurement per line: the JSON Lines mode of `System.Text.Json` accepts blank lines and does not require one value per line. Strict serializer options reject missing, null, and mistyped fields, and reading the temperature as `decimal` keeps its fractional digits as written. Yield measurements as `IAsyncEnumerable<Measurement>`. Throw `InvalidDataException` for the first line that is not a valid measurement, with the reason the serializer or the `Measurement` constructor gives. | Use a `MemoryStream` to check missing, null, and mistyped fields, unpaired surrogates, blank lines, malformed JSON, a broken rule reported with its reason, station name bytes counted after JSON escapes are decoded, a final line with or without a newline, acceptance of a UTF-8 byte order mark and rejection of UTF-16 and UTF-32. |
| `Measurement` | Validate the station name (1–100 UTF-8 bytes) and temperature (`-99.9` to `99.9`, decimal scale 1). Preserve the submitted name. Invalid values raise an `ArgumentException` naming the field and the reason. | Check name length, original spelling, temperature range and scale (`12.0` passes, `12` and `12.00` fail). |
| `TemperatureStatistics` | Track the minimum, maximum, sum and count as temperatures arrive. Divide the decimal sum by the count without rounding to tenths. | Check a single temperature, extremes, repeated values and a mean of `12.05` for `12.0` and `12.1`. |
| `TemperatureStatisticsByStation` | Group measurements by the submitted station name using `StringComparer.InvariantCultureIgnoreCase`. Enumerate `(StationName, Statistics)` pairs. | Check that case variants share one set of statistics and different stations have independent results. |
| `StationSummary` | Create an immutable response row using the current statistics and the station's first spelling, converted to invariant lowercase then invariant title case. | Check multi-word names, punctuation and that later measurements cannot change an existing summary. |
| `ApiKeyAuthenticationHandler` and `MeasurementsController` | The handler compares the Bearer key with the `ApiKey` setting before the controller runs. The controller adds each measurement from `MeasurementReader.ReadAllAsync` to a request-local `TemperatureStatisticsByStation` collection, maps the reader's `InvalidDataException` to `400` with its message in `detail`, and sorts the resulting summaries by their formatted station names with `StringComparer.InvariantCulture`. `JsonLinesOutputFormatter` writes them as JSONL with the API's JSON settings. | Use `WebApplicationFactory` to check that the service refuses to start without an API key, Bearer authentication, the successful content type, station order (`Évora` before `Faro`), an empty submission, and the error status and reason for malformed JSON and for a broken rule. Send form data and JSON to check the `415` response. Show that measurements are processed as they arrive: an upload that never finishes is rejected as soon as its first line is invalid. |

## Console test client

The console reads `Count`, `ApiKey` and `ServiceUrl` from environment variables and command-line arguments. Arguments take precedence. `MeasurementGenerator.Generate` yields random measurements for ten stations, with temperatures in whole tenths from `-99.9` to `99.9`. `WeatherApiClient` sends the Bearer key and streams measurements through `JsonLinesContent` using one `HttpClient`. The client has no request timeout because a billion measurements take minutes. The console writes the JSONL response to standard output and the elapsed time to standard error.

The client's integration tests host the API with `WebApplicationFactory` and record the request and response. They check that the request has the requested number of lines, that the service accepts it, and that the client copies the response unchanged to the output stream. For a manual end-to-end check, run the client against the service with a count of one. Expect one JSONL station summary with equal `min`, `mean`, and `max`. Run it once with 1,000,000,000 measurements and report the duration in the README. No automated test checks that the service accepts a submission of that size.
