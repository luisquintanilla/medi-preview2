# Developer API

The departures API returns live sailing information.

## Get departures

`GET /v2/departures?pier={pierCode}`

Pier codes are `OQ` (Old Quay), `LP` (Lantern Point), `GI` (Gull Island) and `SM` (Saltmarsh).

```http
GET /v2/departures?pier=LP
Accept: application/json
```

```json
{
  "pier": "LP",
  "departures": [
    { "route": "H2", "time": "14:40", "status": "on-time" },
    { "route": "H1", "time": "14:42", "status": "delayed", "delayMinutes": 6 }
  ]
}
```

## Rate limits

Clients may make 60 requests per minute. Exceeding the limit returns HTTP 429 with a `Retry-After` header in seconds.