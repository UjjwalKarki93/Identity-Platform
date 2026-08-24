# syntax=docker/dockerfile:1.7

FROM node:22.18.0-alpine AS build
WORKDIR /app
COPY frontend/package.json frontend/package-lock.json ./
RUN npm ci
COPY frontend/ ./
RUN npm run build

FROM nginxinc/nginx-unprivileged:1.28-alpine AS final
# nginx-unprivileged already runs as UID 101 and listens on 8080.
COPY --from=build /app/dist /usr/share/nginx/html
COPY deploy/docker/frontend.nginx.conf /etc/nginx/conf.d/default.conf
EXPOSE 8080
