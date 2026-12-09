# Caddy with the acme-dns plugin, which gets the certificate for your own domain. See README "Your own domain".
FROM caddy:2-builder AS build
RUN xcaddy build --with github.com/caddy-dns/acmedns

FROM caddy:2
COPY --from=build /usr/bin/caddy /usr/bin/caddy
