# Bun Bo Friday

A small bilingual order page for a 10–20 person Friday lunch. Vietnamese is the default. Members do not register; the administrator opens `/admin` directly in V1.

## Stack

- React + TypeScript + Vite (`frontend/`)
- ASP.NET Core minimal API (`backend/BunBoFriday.Api/`)
- Layerbase Cloud SQLite accessed through its PostgreSQL-compatible wire endpoint. The API uses Npgsql; `menu.json` seeds the current menu the first time the database is initialized.

## Run locally

Requires .NET 9 SDK and Node.js 20+. The API requires `DATABASE_URL`.

1. Set `DATABASE_URL` in the API process environment to the Layerbase SQLite connection URL, then start the API with `dotnet run --project backend/BunBoFriday.Api` or press Run in Visual Studio. Keep the value out of source control. The API status page is `http://localhost:52725/`; API requests are also available on port `5077`.
2. In a second terminal, run `cd frontend`, `npm ci` once, then `npm start`.
3. Open the React page shown in the terminal, usually `http://localhost:5173/`. It connects to the API on port `5077`.
4. Create a session by opening `/admin` directly, then click **Mở phiên** to accept orders. Share the root frontend URL with members. Sessions have no automatic closing time; ordering stays open until the admin closes the session.

## Build

```sh
dotnet build BBOrder.sln
cd frontend
npm ci
npm run build
```

`render.yaml` defines the free Render API service. It uses the root `Dockerfile`, runs in Singapore, and allows requests from the GitHub Pages origin. The React frontend is deployed separately to GitHub Pages at `https://hasktri.github.io/BBOrder/`.

## Database and deployment

The API creates three namespaced tables on startup: `bbf_current_menu` stores the editable menu, `bbf_sessions` stores each session and its immutable menu snapshot, and `bbf_orders` stores bowl choices, notes, totals, private edit tokens and paid status. Orders reference their session; an index enforces at most one open session. Session and order writes use SQL transactions. Startup checks the SQLite catalog before creating tables and indexes, so restarts are safe. Existing generic tables in the Layerbase database are left untouched. Session history is read from these database tables and does not depend on Render's local filesystem.

The supplied Layerbase connection URL is for **SQLite exposed through a PostgreSQL-compatible wire endpoint**, not a native PostgreSQL server. The API configures Npgsql for that endpoint and uses SQLite-compatible SQL. Keep `DATABASE_URL` in the Render service environment, never in the repository. `render.yaml` declares it as a secret environment value (`sync: false`), so add it in the Render dashboard under the API service's Environment settings. A Layerbase Free database can sleep when idle and wake on connection; its data remains in the managed database while the Render API itself can still spin down. The first Render request after inactivity may take around one minute. The GitHub Pages workflow builds the frontend against `https://bun-bo-friday-api.onrender.com` and deploys it when changes are pushed to `main`.

The prior project `hasktri/DontNameYourBabyIs` uses GitHub Actions to build and deploy its frontend to GitHub Pages (`.github/workflows/deploy-frontend.yml`). Bun Bo Friday follows that frontend workflow pattern while Render hosts the API and Layerbase stores application data.

## Behavior notes

- The API calculates prices from the menu snapshot by default; it also stores the member-entered bowl total when one is supplied.
- Member-entered bowl totals start at 30,000 VND and must increase in 5,000 VND steps. Older saved totals are rounded to the nearest valid amount when read.
- The outfit preview changes at 5,000 VND price tiers: long sleeves through 30,000, short sleeves through 35,000, tank top through 40,000, the two-strap base through 45,000, then the numbered `outfits/{price}.jpg` images from 50,000 through 75,000 VND (75,000 and above use `75.jpg`).
- Each successful anonymous order returns a private edit token stored in that member's browser local storage. Public session responses omit tokens. Members can edit while a session is open; the admin can edit/delete and mark paid after closure.
- `/admin` is public by design in V1, as requested. Put the app behind a trusted private network or add authentication before exposing admin access to the public internet.
- SMS output is plain ASCII text in a compact provisional format. Update its layout after the exact reference template is supplied.
- Data loads when the page opens, refreshes after actions, and rechecks when a member returns to the tab; there is no timed polling.

## API overview

`GET /api/menu`, `PUT /api/menu`, `GET /api/sessions`, `GET /api/sessions/current`, `POST /api/sessions`, `POST /api/sessions/{id}/open|close`, `GET /api/sessions/{id}`, `POST /api/sessions/{id}/orders`, `PUT /api/orders/{id}`, `DELETE /api/orders/{id}`, and `GET /api/sessions/{id}/sms`.



