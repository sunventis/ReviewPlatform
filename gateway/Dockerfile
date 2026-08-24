# syntax=docker/dockerfile:1.7

ARG NGINX_IMAGE=nginx:1.30.4-alpine3.24
FROM ${NGINX_IMAGE}

COPY --chown=nginx:nginx nginx.conf /etc/nginx/nginx.conf

USER nginx
EXPOSE 8080

HEALTHCHECK --interval=10s --timeout=3s --start-period=5s --retries=5 \
  CMD wget -qO- http://127.0.0.1:8080/health/gateway > /dev/null || exit 1

ENTRYPOINT ["nginx", "-g", "daemon off;"]
