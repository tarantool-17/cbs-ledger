FROM node:26-alpine AS build
WORKDIR /app
ENV NEXT_TELEMETRY_DISABLED=1
COPY package.json package-lock.json ./
RUN npm ci
COPY . .
RUN npm run build

# The version must match @playwright/test in package.json.
FROM mcr.microsoft.com/playwright:v1.66.1-noble AS test
WORKDIR /app/frontend
COPY --from=build /app ./
CMD ["sh", "-c", "cp lib/api-types.ts /tmp/ && npm run -s generate:api && diff /tmp/api-types.ts lib/api-types.ts && npx playwright test"]

FROM node:26-alpine
WORKDIR /app
ENV NODE_ENV=production NEXT_TELEMETRY_DISABLED=1 HOSTNAME=0.0.0.0 PORT=3000
COPY --from=build /app/.next/standalone ./
COPY --from=build /app/.next/static ./.next/static
USER node
EXPOSE 3000
CMD ["node", "server.js"]
