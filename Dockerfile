# syntax=docker/dockerfile:1.7

ARG BUN_IMAGE=oven/bun:1.3.14-alpine
ARG NODE_IMAGE=node:24.14.1-alpine3.22

FROM ${BUN_IMAGE} AS dependencies
WORKDIR /app

# Dependency installation is cached until the manifest or lock file changes.
COPY package.json bun.lock ./
RUN bun install --frozen-lockfile

FROM dependencies AS build
WORKDIR /app
COPY . .

# An empty value makes browser requests same-origin: /api/... goes through the gateway.
ARG VITE_API_URL=
ENV VITE_API_URL=${VITE_API_URL}
RUN bun run build

FROM ${NODE_IMAGE} AS runtime
WORKDIR /app

ENV NODE_ENV=production \
    NITRO_HOST=0.0.0.0 \
    NITRO_PORT=3000

COPY --from=build --chown=node:node /app/.output ./.output

USER node
EXPOSE 3000

HEALTHCHECK --interval=10s --timeout=3s --start-period=10s --retries=5 \
  CMD wget -qO- http://127.0.0.1:3000/ > /dev/null || exit 1

CMD ["node", ".output/server/index.mjs"]
