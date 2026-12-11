# Weather Measurement Aggregation

The service accepts weather measurements as a UTF-8 JSON Lines (JSONL) stream in the body of an HTTP request. The response contains the minimum, mean, and maximum temperatures for each station. Every request requires the service's single API key, set through application configuration.

## Streaming aggregation

### Measurements

Each line contains one JSON object with the following fields.

| Field | Valid values |
| --- | --- |
| `stationName` | A string whose decoded value occupies 1–100 bytes in UTF-8, including spaces and punctuation. |
| `temperature` | A number from `-99.9` to `99.9` inclusive, written in fixed-point notation with exactly one fractional digit (e.g. `12.0`). |

One submission can contain up to 1,000,000,000 measurements and exceed 10 GB. The service processes measurements as they arrive and keeps a running summary per station in memory. Memory for the summaries grows with the number of distinct station names.

An authenticated request with a zero-byte body returns `200 OK` with an empty body (zero stations). A valid final record may omit the trailing newline. On the first blank line, malformed JSON, or invalid measurement, return `400 Bad Request` with an `application/problem+json` body giving the 1-based line number and reason.

### Station summaries

- Group names that differ only in letter case. Each measurement contributes once, including identical measurements supplied on separate lines.
- Use invariant title casing for output names. Uppercase the first letter of each word, lowercase its other letters, and preserve spaces and punctuation. For example, `NEW YORK` becomes `New York`, and `st. john's` and `ST. JOHN'S` both become `St. John's`.
- After receiving the complete valid stream, return one JSONL object per station sorted alphabetically by output name using invariant culture. Each object contains `stationName`, `min`, `mean`, and `max`. Divide the station's temperature sum by its measurement count using decimal arithmetic. Return the quotient without rounding to tenths. For `12.0` and `12.1`, the mean is `12.05`.

### Example

Input

```jsonl
{"stationName":"Hamburg","temperature":12.0}
{"stationName":"Bulawayo","temperature":8.9}
{"stationName":"HAMBURG","temperature":34.2}
```

Output

```jsonl
{"stationName":"Bulawayo","min":8.9,"mean":8.9,"max":8.9}
{"stationName":"Hamburg","min":12.0,"mean":23.1,"max":34.2}
```

## Test client

The .NET console test client exercises the service. It generates a configurable number of measurements as JSONL, submits the stream using the configured API key, and prints the returned JSONL.

## Deliverables

Publish the ASP.NET service and the .NET console test client in a public GitHub repository. The README covers building and running the service and test client, configuring the API key, sample input and output, assumptions, design decisions, and performance considerations.
