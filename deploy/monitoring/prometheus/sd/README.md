When the API or workers run on the Compose network and expose /metrics, replace the empty arrays with:

```json
[
  {
    "targets": ["api:8080"],
    "labels": {
      "service": "identity-api"
    }
  }
]
```

and:

```json
[
  {
    "targets": ["workers:8080"],
    "labels": {
      "service": "identity-workers"
    }
  }
]
```

These files exist so Prometheus is ready to scrape. They do not invent application metrics.
