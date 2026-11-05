# =============================================================================
# Storefront - Nuxt 4 Multi-stage Production Dockerfile
# =============================================================================
FROM node:22-alpine AS build
WORKDIR /app

# Copy dependency manifests
COPY src/storefront/package*.json ./
RUN npm ci

# Copy source code and build SSR output
COPY src/storefront/ ./
ENV NODE_ENV=production
RUN npm run build

# =============================================================================
# Runtime Stage (Node.js Nitro Server)
# =============================================================================
FROM node:22-alpine AS runner
WORKDIR /app

ENV NODE_ENV=production
ENV NITRO_HOST=0.0.0.0
ENV NITRO_PORT=3000

# Copy built server and public client assets
COPY --from=build /app/.output ./.output

EXPOSE 3000

USER node

CMD ["node", ".output/server/index.mjs"]
