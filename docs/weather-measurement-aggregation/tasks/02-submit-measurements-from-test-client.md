# Submit generated measurements from the test client

## Specification

The .NET console test client exercises the weather service. A user configures a measurement count, runs the client, and sees the returned station summaries. The client generates that many UTF-8 JSONL objects. Each line contains a `stationName` string of 1–100 UTF-8 bytes and a numeric `temperature` from `-99.9` to `99.9` inclusive, written in fixed-point notation with exactly one fractional digit (e.g. `12.0`).

## Acceptance

- [ ] With the service running, the client generates exactly the configured number of valid JSONL measurements and submits them to `POST /measurements/aggregate` using the configured Bearer API key.
- [ ] The client prints the successful response as JSONL. Each printed row contains the station name, minimum, mean, and maximum returned by the service, in the same order.
- [ ] A one-time run with 1,000,000,000 measurements succeeds against the service, and the README reports its duration.

## Design

### Required constraints

Add `src/Broadridge.Weather.TestClient/Broadridge.Weather.TestClient.csproj` to the root `Broadridge.Weather.slnx` created by the API task.

The API task supplies the server contract. Send `Authorization: Bearer <api-key>` and `Content-Type: text/plain; charset=utf-8`. A successful response uses the same content type and carries sorted JSONL with `stationName`, `min`, `mean`, and `max`. Generate directly into the request stream and read the response as a stream.

### Proposed approach

Use `HttpClient` with streaming request content. Check the configured count against the number of JSONL records in the outgoing request.

Add a build and run example to the root README. Run it against the service with a count of one and a valid key. Expect one JSONL record on standard output with equal `min`, `mean`, and `max`. Then run it once with 1,000,000,000 measurements: no automated test checks that the service accepts a submission of that size.
