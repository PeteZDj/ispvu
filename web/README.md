# ISPvu web

The ISPvu marketing site and browser speed test are built with Next.js, React and TypeScript. The production build is statically exported and bundled into `Ispvu.Api` for a single IIS deployment.

```powershell
npm install
npm run dev -- --webpack
npm run build
```

During local development the browser test targets `http://127.0.0.1:5074/api/v1/speed`. In production it uses the same-origin `/api/v1/speed` endpoint. See the [root documentation](../README.md) for the complete application.
