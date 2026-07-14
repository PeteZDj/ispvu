# Deploy ISPvu to Windows IIS

This deployment serves the exported Next.js website and ASP.NET Core speed-test API from one IIS application at `https://ispvu.afrosoftware.com`.

## Server requirements

- Windows Server with IIS
- IIS Static Content feature
- Current .NET 10 Hosting Bundle
- A DNS record for `ispvu.afrosoftware.com`
- A valid TLS certificate
- Git and Node.js 22+ for building on the server, or a prebuilt deployment artifact

The production site does not need a running Node.js process after it is built.

## Build

From the cloned repository, run in an elevated PowerShell terminal:

```powershell
./scripts/publish-iis.ps1
```

This builds the React website, publishes the ASP.NET Core host, and produces `artifacts/iis`.

## Create the IIS site

1. Create an application pool named `ISPvu` using **No Managed Code**.
2. Create a site whose physical path is the full `artifacts/iis` folder or copy that folder to a stable deployment directory.
3. Assign the `ISPvu` application pool.
4. Grant the application-pool identity read and execute permission on the deployment directory.
5. Add an HTTPS binding for `ispvu.afrosoftware.com` and select its certificate.
6. Add an HTTP binding only to redirect traffic to HTTPS.
7. Set the application pool start mode to `AlwaysRunning` and disable idle timeout if the speed-test API must always be warm.

The generated `web.config` starts `Ispvu.Api.dll` through the ASP.NET Core Module.

## Configuration

Set production values through IIS Configuration Editor, environment variables, or an uncommitted `appsettings.Production.json`:

```json
{
  "AllowedOrigins": ["https://ispvu.afrosoftware.com"]
}
```

Do not commit production credentials. The current MVP API has no database or account secret.

## Validation

After deployment, verify:

- `https://ispvu.afrosoftware.com/`
- `https://ispvu.afrosoftware.com/dashboard/`
- `https://ispvu.afrosoftware.com/health`
- `https://ispvu.afrosoftware.com/api/v1/endpoints`

Run one browser speed test and confirm download, upload, latency and local history all update.

## Updating

Build into a new staging folder, stop the site or use `app_offline.htm`, replace the deployed files, then restart the site. Keep the previous deployment folder for rollback.

## Reverse-proxy and CDN caution

Do not cache `/api/v1/speed/*`. If Cloudflare or another CDN proxies the site, ensure request-body and response-size limits allow the configured speed-test payloads. A CDN result measures the route to that edge, which must be disclosed in the methodology.

