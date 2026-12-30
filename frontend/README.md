# Frontend

Next.js web app. The page is `components/ledger-page.tsx`; requests and messages are in `lib/api.ts`.

```sh
./test.sh              # browser tests, in containers; writes ../test-results/frontend.xml
npm run generate:api   # after a contract change: regenerates lib/api-types.ts
```

The tests use the production build and simulate the API in the browser. The first run downloads the Playwright image, about 2 GB.

To develop against a running stack: `API_URL=http://localhost:8080 npm run dev`, after stopping the `web` container.
