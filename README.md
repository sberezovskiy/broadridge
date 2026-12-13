# Broadridge Weather

An ASP.NET Core service that takes a stream of weather measurements and returns the minimum, mean, and maximum temperature for each station. The [specification](docs/weather-measurement-aggregation/spec.md) defines the input and output, and the [design](docs/weather-measurement-aggregation/design.md) describes how the service is built.

## Running the service

Requires the .NET SDK 11.0. Run it from the repository root:

```shell
dotnet run --project src/Broadridge.Weather.Api
```

The [launch profile](src/Broadridge.Weather.Api/Properties/launchSettings.json) runs the service at <http://localhost:5000> in the Development environment, where [appsettings.Development.json](src/Broadridge.Weather.Api/appsettings.Development.json) sets the API key to `local-dev-only`. In any other environment, the service refuses to start until a key is configured:

```shell
dotnet run --project src/Broadridge.Weather.Api --no-launch-profile -- --ApiKey=<api-key>
```

[appsettings.json](src/Broadridge.Weather.Api/appsettings.json) holds the other settings. Override any of them on the command line, as above, or with an environment variable of the same name:

- `ApiKey` - the key every request sends as `Authorization: Bearer <api-key>`. Required.
- `MaxMeasurements` - the most measurements one submission may contain, at least 1. `appsettings.json` sets 1,000,000,000, the limit in the specification.

## Submitting measurements

Post JSON Lines to `/measurements/aggregate`. The [sample](samples/measurements.jsonl) is the example from the specification:

```jsonl
{"stationName":"Hamburg","temperature":12.0}
{"stationName":"Bulawayo","temperature":8.9}
{"stationName":"HAMBURG","temperature":34.2}
```

```shell
curl --data-binary "@samples/measurements.jsonl" -H "Authorization: Bearer local-dev-only" -H "Content-Type: text/plain; charset=utf-8" http://localhost:5000/measurements/aggregate
```

In Windows PowerShell 5.1, call `curl.exe`: `curl` there is an alias for `Invoke-WebRequest`.

The response has one line per station, sorted by name:

```jsonl
{"stationName":"Bulawayo","min":8.9,"mean":8.9,"max":8.9}
{"stationName":"Hamburg","min":12.0,"mean":23.1,"max":34.2}
```

The response starts only after the whole submission has been read and validated, so a client receives either every summary or a single error. The first problem stops processing:

- `400 Bad Request` for a blank line, malformed JSON, or an invalid measurement.
- `413 Content Too Large` for the first measurement over `MaxMeasurements`.
- `401 Unauthorized` without the right key, before the body is read.
- `415 Unsupported Media Type` for a `Content-Type` other than `text/plain`. This check comes before the key check.

The `400` and `413` responses are `application/problem+json` with the line number, counted from 1, and the reason:

```json
{"type":"https://tools.ietf.org/html/rfc9110#section-15.5.1","title":"Bad Request","status":400,"detail":"The temperature must have exactly one fractional digit, as in 12.0.","lineNumber":2}
```

## Assumptions

Where the specification is silent, the service:

- Reads a `text/plain` body as UTF-8 whatever its `charset`, and ignores a leading byte order mark. A body without `Content-Type` is read the same way.
- Accepts LF and CRLF line endings.
- Ignores properties other than `stationName` and `temperature`.
- Rejects a line that is not valid UTF-8. Invalid bytes are read as U+FFFD, so a correctly encoded U+FFFD is rejected too.
- Rejects a station name with an unpaired surrogate escape such as `\ud800`.
- Accepts the `Bearer` scheme in any letter case.
- Returns the mean with as many digits as `decimal` division gives: for `10.0`, `10.0`, and `10.1` it is `10.033333333333333333333333333`.

## Design decisions

- The service reads the body line by line as it arrives and keeps one running summary per station. Memory therefore depends on the number of distinct station names, not on the size of a submission.
- Each line is parsed on its own. The JSON Lines mode of `System.Text.Json` accepts blank lines and can report the wrong line number for malformed JSON.
- A temperature's JSON spelling is checked before conversion, and temperatures are summed as `decimal`, so the mean is exact rather than a binary floating-point approximation.
- A submission is limited by its number of measurements, not by its size in bytes, so the route lifts Kestrel's default limit of 30,000,000 bytes.
- Station names are grouped with a culture-independent, case-insensitive comparison and sorted in invariant culture order, which puts `Évora` before `Faro`.

## Performance considerations

- A Release build read 1 GB with 21,900,000 measurements of 8 stations in about 9 seconds over loopback on the development machine, about 2,400,000 measurements per second. At that rate, 1,000,000,000 measurements take about 7 minutes. Most of the time goes to the string and JSON document created for each line; reading UTF-8 bytes directly with `PipeReader` and `Utf8JsonReader` would avoid both.
- The service does not limit the number of distinct station names. A submission with millions of distinct names needs memory for each of them.
- A large submission holds its connection for minutes. A proxy in front of the service must allow such long requests and unlimited request bodies.

## Tests

```shell
dotnet test
```

The unit tests cover the rules for reading and aggregating measurements. The integration tests host the API in process with `WebApplicationFactory`, send requests through its HTTP contract, and need no external services.
