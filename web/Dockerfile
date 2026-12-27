# Stage 1: install exactly what the lockfile says, then build
FROM node:24-alpine AS build
WORKDIR /src
ENV NEXT_TELEMETRY_DISABLED=1
COPY package.json package-lock.json ./
# Patient with slow or unstable internet: retry, wait longer, and keep
# what was already downloaded for the next attempt
RUN --mount=type=cache,target=/root/.npm npm ci --no-audit --no-fund \
    --fetch-retries=6 --fetch-retry-mintimeout=20000 \
    --fetch-retry-maxtimeout=120000 --fetch-timeout=600000
COPY . .
RUN npm run build

# Stage 2: a small image with only what is needed to run
FROM node:24-alpine
WORKDIR /app
ENV NODE_ENV=production NEXT_TELEMETRY_DISABLED=1 HOSTNAME=0.0.0.0 PORT=3000
COPY --from=build /src/.next/standalone ./
COPY --from=build /src/.next/static ./.next/static
# never run as root
USER node
CMD ["node", "server.js"]
