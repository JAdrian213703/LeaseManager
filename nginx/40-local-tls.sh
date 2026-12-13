#!/bin/sh
set -eu
umask 077
dir=/etc/nginx/local-tls
mkdir -p "$dir"
if [ ! -s "$dir/key.pem" ] || ! openssl x509 -in "$dir/cert.pem" -noout -checkend 86400 >/dev/null 2>&1; then
  openssl req -x509 -newkey rsa:2048 -nodes -days 365 -sha256 \
    -subj '/CN=localhost' -addext 'subjectAltName=DNS:localhost,IP:127.0.0.1' \
    -keyout "$dir/key.pem" -out "$dir/cert.pem"
fi
nginx -t
