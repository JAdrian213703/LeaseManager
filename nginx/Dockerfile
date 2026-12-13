FROM nginx:1.28-alpine
RUN apk add --no-cache openssl curl
COPY default.conf /etc/nginx/conf.d/default.conf
COPY 40-local-tls.sh /docker-entrypoint.d/40-local-tls.sh
RUN sed -i 's/\r$//' /docker-entrypoint.d/40-local-tls.sh && chmod 755 /docker-entrypoint.d/40-local-tls.sh
