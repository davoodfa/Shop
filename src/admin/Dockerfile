# =============================================================================
# Admin Panel - Vue 3 + Vite Multi-stage Production Dockerfile
# =============================================================================
FROM node:22-alpine AS build
WORKDIR /app

COPY src/admin/package*.json ./
RUN npm ci

COPY src/admin/ ./
RUN npm run build

# =============================================================================
# Static Hosting Stage via Nginx Alpine
# =============================================================================
FROM nginx:alpine AS runner

COPY --from=build /app/dist /usr/share/nginx/html
COPY src/admin/nginx.conf /etc/nginx/conf.d/default.conf

EXPOSE 80

CMD ["nginx", "-g", "daemon off;"]
