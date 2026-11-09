# ZakaInsights Web

The ZakaInsights frontend is a React 19, TypeScript, Vite, and Material UI single-page application. Production images compile the application with Node.js and serve the static output from Nginx. Nginx proxies `/api` to `kmlabs-zakainsights-api:8080`.

## Local development

```powershell
npm install
npm start
```

Vite listens on `http://localhost:5173` and proxies API requests to `https://localhost:7188` by default. Override this with `VITE_API_PROXY_TARGET`.

## Verification

```powershell
npm test
npm run build
docker build -t kmlabs-zakainsights-web .
```

## Containerized development

The included `compose.yml` mounts the source tree for live Vite development and joins the external `kmlabs-network` network used by the API container.

```powershell
docker compose up --build
```

The development container is available on `http://localhost:5174` by default. Set
`ZAKAINSIGHTS_WEB_PORT` before starting Compose when another host port is preferred. Vite continues
to listen on port `5173` inside the container. The production image exposes port `80`.
