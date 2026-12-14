# Broadridge Weather

An ASP.NET Core service that takes a stream of weather measurements and returns the minimum, mean, and maximum temperature for each station, and a console test client that submits generated measurements to it. The [specification](docs/weather-measurement-aggregation/spec.md) defines the input and output, and the [design](docs/weather-measurement-aggregation/design.md) describes how the service is built.

## Running the service

Requires the .NET SDK 11.0. Run it from the repository root:

```shell
dotnet run --project src/Broadridge.Weather.Api
```

The [launch profile](src/Broadridge.Weather.Api/Properties/launchSettings.json) runs the service at <http://localhost:5000> in the Development environment, where [appsettings.Development.json](src/Broadridge.Weather.Api/appsettings.Development.json) sets the API key to `local-dev-only`. In any other environment, the service refuses to start until a key is configured:

```shell
dotnet run --project src/Broadridge.Weather.Api --no-launch-profile -- --ApiKey=<api-key>
```

Every request sends the key as `Authorization: Bearer <api-key>`. Set the `ApiKey` setting on the command line, as above, or with an environment variable of the same name.

## Submitting measurements

Post JSON Lines to `/measurements/aggregate`. The [sample](samples/measurements.jsonl) is the example from the specification:

```jsonl
{"stationName":"Hamburg","temperature":12.0}
{"stationName":"Bulawayo","temperature":8.9}
{"stationName":"HAMBURG","temperature":34.2}
```

```shell
curl --data-binary "@samples/measurements.jsonl" -H "Authorization: Bearer local-dev-only" -H "Content-Type: application/jsonl" http://localhost:5000/measurements/aggregate
```

In Windows PowerShell 5.1, call `curl.exe`: `curl` there is an alias for `Invoke-WebRequest`.

The `application/jsonl` response has one line per station, sorted by name:

```jsonl
{"stationName":"Bulawayo","min":8.9,"mean":8.9,"max":8.9}
{"stationName":"Hamburg","min":12.0,"mean":23.1,"max":34.2}
```

The response starts only after the whole submission has been read and validated, so a client receives either every summary or a single error. The first problem stops processing:

- `400 Bad Request` for a blank line, malformed JSON, or an invalid measurement.
- `401 Unauthorized` without the right key, before the body is read.
- `415 Unsupported Media Type` for a `Content-Type` other than `application/jsonl`. This check comes before the key check.

The `400` response is `application/problem+json` with the reason in `detail` and the request's `traceId`:

```json
{"type":"https://tools.ietf.org/html/rfc9110#section-15.5.1","title":"Bad Request","status":400,"detail":"The temperature must have exactly one fractional digit, as in 12.0. (Parameter 'temperature')","traceId":"00-e94ea8d03431d1ebde4858b8a4d2267a-0c40b22b088dbd08-02"}
```

## Running the test client

The [test client](src/Broadridge.Weather.TestClient) generates measurements for ten stations with random temperatures and sends them to the service as it generates them, so it never holds a submission in memory. It writes the service's JSONL response to standard output. With the service running as above, run it from the repository root:

```shell
dotnet run --project src/Broadridge.Weather.TestClient -- --Count 1 --ApiKey local-dev-only
```

```jsonl
{"stationName":"Roseau","min":-7.9,"mean":-7.9,"max":-7.9}
```

Command-line arguments override environment variables of the same name.

- `Count` is the required number of measurements to submit. Use a non-negative integer.
- `ApiKey` is the required API key for the service.
- `ServiceUrl` defaults to `http://localhost:5000`.

The client writes the elapsed time to standard error and the JSONL response to standard output. If the service rejects the submission, the client stops with an exception that names the status code, such as `401 (Unauthorized)` for a wrong key.

## Assumptions

Where the specification is silent, the service:

- Reads the body as UTF-8, as JSON Lines requires, whatever `charset` the `Content-Type` names, and ignores a leading UTF-8 byte order mark. UTF-16 and UTF-32 submissions with a byte order mark return `400`. A body without `Content-Type` is read the same way.
- Reads bytes that are not valid UTF-8 as U+FFFD instead of rejecting them, so a station name with such bytes is summarized under the name with U+FFFD.
- Accepts LF and CRLF line endings.
- Ignores properties other than `stationName` and `temperature`.
- Rejects a station name with an unpaired surrogate escape such as `\ud800`.
- Counts a temperature's fractional digits after reading it as `decimal`, so an exponent with one resulting fractional digit, such as `1.25e1` for `12.5`, is accepted.
- Accepts the `Bearer` scheme in any letter case.
- Returns the mean with as many digits as `decimal` division gives: for `10.0`, `10.0`, and `10.1` it is `10.033333333333333333333333333`.

## Design decisions

- The service reads the body line by line as it arrives and keeps one running summary per station. Memory therefore depends on the number of distinct station names and the length of the longest line, not on the size of a submission.
- Each line is parsed on its own, because the JSON Lines mode of `System.Text.Json` accepts blank lines and does not require one value per line.
- Each line is deserialized into a measurement with strict `System.Text.Json` options, which reject missing, null, and mistyped fields. The rules of the specification belong to the measurement's constructor, so every measurement is valid however it is created.
- Temperatures are read and summed as `decimal`, so a temperature keeps its written fractional digits for the check, and the mean is exact rather than a binary floating-point approximation.
- A submission can exceed 10 GB, so the route lifts Kestrel's default limit of 30,000,000 bytes.
- The service groups station names with `StringComparer.InvariantCultureIgnoreCase`. It formats the first spelling of each name in invariant title case once per station and sorts the results by the formatted name in invariant culture order, which puts `Évora` before `Faro`.

## Performance considerations

- A Release build read 1 GB with 21,900,000 measurements of 8 stations in about 9 seconds over loopback on the development machine, about 2,400,000 measurements per second. A run of the test client with 1,000,000,000 measurements of 10 stations against a Release build took 6 minutes 46 seconds over loopback on the same machine, about 2,460,000 measurements per second, and returned the 10 summaries. Most of the time goes to decoding each line into a string and deserializing it; reading UTF-8 bytes directly with `PipeReader` and `Utf8JsonReader` would avoid the string.
- The service does not limit the number of distinct station names. A submission with millions of distinct names needs memory for each of them.
- The service does not limit the length of a line and holds each line in memory whole. A submission without line breaks, such as one large JSON array, needs memory for all of it.
- A large submission holds its connection for minutes. A proxy in front of the service must allow such long requests and unlimited request bodies.

## Tests

```shell
dotnet test
```

The unit tests cover the rules for reading and aggregating measurements. The API integration tests host the API in process with `WebApplicationFactory` and send requests through its HTTP contract. The test client's integration tests send generated measurements through the client to the API hosted the same way, and check the number of lines sent and the response copied to the output stream. No test needs external services.
