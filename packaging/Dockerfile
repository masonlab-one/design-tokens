# The design-tokens command in a small image: docker run --rm -v "$PWD:/work" ghcr.io/masonlab-one/design-tokens build
# release.yml puts the musl binaries in dist/linux-musl-amd64 and dist/linux-musl-arm64 before building.
# The native binary needs only musl libc (globalization is invariant), so plain Alpine is enough.
FROM alpine:3
ARG TARGETARCH
RUN adduser -D -u 10001 tokens
COPY dist/linux-musl-${TARGETARCH}/design-tokens /usr/local/bin/design-tokens
USER tokens
WORKDIR /work
ENTRYPOINT ["design-tokens"]
CMD ["--help"]
