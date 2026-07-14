# Contributing

Issues and pull requests are welcome. Please keep measurements transparent, label reachability separately from throughput, avoid unsupported ISP accusations, and include tests for statistical or persistence changes.

Before submitting:

```powershell
dotnet test ISPvu.slnx -c Release
cd web
npm ci
npm run build
```

