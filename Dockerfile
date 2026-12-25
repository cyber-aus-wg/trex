# syntax=docker/dockerfile:1
# Trex single distribution image (RT01). Built from published output and runtime assets only:
# the SDK and Go stages stay out of the final image.
#
#   docker build -t trex:201 .
#   docker run --rm trex:201 toolchain verify
#   docker run --rm trex:201 toolchain self-test

# --- Trex CLI from published output -------------------------------------------------
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src
COPY Trex.slnx Directory.Build.props ./
COPY src/ ./src/
RUN dotnet publish src/Trex.Cli/Trex.Cli.csproj -c Release -o /publish --nologo

# --- HDF CLI, built from the pinned hdf-libs source (releases publish schemas only) --
FROM golang:1.27-bookworm AS hdf
RUN git clone --depth 1 --branch v3.9.0 https://github.com/mitre/hdf-libs.git /hdf-libs \
    && cd /hdf-libs/hdf-cli \
    && CGO_ENABLED=0 go build -trimpath \
        -ldflags "-s -w -X github.com/mitre/hdf-libs/hdf-cli/v3/cmd/hdf/cmd.version=3.9.0 -X github.com/mitre/hdf-libs/hdf-cli/v3/cmd/hdf/cmd.commit=v3.9.0" \
        -o /hdf-cli ./cmd/hdf \
    && /hdf-cli --version

# --- Bundled third-party tools, pinned and checksum-verified -------------------------
FROM debian:12-slim AS tools
ARG TRIVY_VERSION=0.77.0
ARG SYFT_VERSION=1.58.0
ARG NAABU_VERSION=2.8.0
ARG CONFTEST_VERSION=0.71.1
ARG OSV_SCANNER_VERSION=2.8.1
ARG GITLEAKS_VERSION=8.30.1
ARG GOSS_VERSION=0.4.10
ARG SAF_VERSION=1.8.0
RUN apt-get update \
    && apt-get install -y --no-install-recommends ca-certificates curl unzip \
    && rm -rf /var/lib/apt/lists/*
# Download one release asset and verify it against its upstream checksums file.
# $1 = checksums URL, $2 = asset name, $3 = asset URL
RUN set -eu; \
    fetch() { \
        curl -fsSL -o "/tmp/$2" "$3"; \
        curl -fsSL -o /tmp/checksums "$1"; \
        (cd /tmp && awk -v f="$2" '$2 == f' /tmp/checksums | sha256sum -c -); \
    }; \
    fetch "https://github.com/aquasecurity/trivy/releases/download/v${TRIVY_VERSION}/trivy_${TRIVY_VERSION}_checksums.txt" \
          "trivy_${TRIVY_VERSION}_Linux-64bit.tar.gz" \
          "https://github.com/aquasecurity/trivy/releases/download/v${TRIVY_VERSION}/trivy_${TRIVY_VERSION}_Linux-64bit.tar.gz" \
    && tar -xzf "/tmp/trivy_${TRIVY_VERSION}_Linux-64bit.tar.gz" -C /usr/local/bin trivy \
    && fetch "https://github.com/anchore/syft/releases/download/v${SYFT_VERSION}/syft_${SYFT_VERSION}_checksums.txt" \
          "syft_${SYFT_VERSION}_linux_amd64.tar.gz" \
          "https://github.com/anchore/syft/releases/download/v${SYFT_VERSION}/syft_${SYFT_VERSION}_linux_amd64.tar.gz" \
    && tar -xzf "/tmp/syft_${SYFT_VERSION}_linux_amd64.tar.gz" -C /usr/local/bin syft \
    && fetch "https://github.com/projectdiscovery/naabu/releases/download/v${NAABU_VERSION}/naabu-checksums.txt" \
          "naabu_${NAABU_VERSION}_linux_amd64.zip" \
          "https://github.com/projectdiscovery/naabu/releases/download/v${NAABU_VERSION}/naabu_${NAABU_VERSION}_linux_amd64.zip" \
    && unzip -j "/tmp/naabu_${NAABU_VERSION}_linux_amd64.zip" 'naabu*' -d /usr/local/bin \
    && fetch "https://github.com/open-policy-agent/conftest/releases/download/v${CONFTEST_VERSION}/checksums.txt" \
          "conftest_${CONFTEST_VERSION}_Linux_x86_64.tar.gz" \
          "https://github.com/open-policy-agent/conftest/releases/download/v${CONFTEST_VERSION}/conftest_${CONFTEST_VERSION}_Linux_x86_64.tar.gz" \
    && tar -xzf "/tmp/conftest_${CONFTEST_VERSION}_Linux_x86_64.tar.gz" -C /usr/local/bin conftest \
    && fetch "https://github.com/google/osv-scanner/releases/download/v${OSV_SCANNER_VERSION}/osv-scanner_SHA256SUMS" \
          "osv-scanner_linux_amd64" \
          "https://github.com/google/osv-scanner/releases/download/v${OSV_SCANNER_VERSION}/osv-scanner_linux_amd64" \
    && install -m 0755 /tmp/osv-scanner_linux_amd64 /usr/local/bin/osv-scanner \
    && fetch "https://github.com/gitleaks/gitleaks/releases/download/v${GITLEAKS_VERSION}/gitleaks_${GITLEAKS_VERSION}_checksums.txt" \
          "gitleaks_${GITLEAKS_VERSION}_linux_x64.tar.gz" \
          "https://github.com/gitleaks/gitleaks/releases/download/v${GITLEAKS_VERSION}/gitleaks_${GITLEAKS_VERSION}_linux_x64.tar.gz" \
    && tar -xzf "/tmp/gitleaks_${GITLEAKS_VERSION}_linux_x64.tar.gz" -C /usr/local/bin gitleaks \
    && fetch "https://github.com/goss-org/goss/releases/download/v${GOSS_VERSION}/goss_${GOSS_VERSION}_SHA256SUMS" \
          "goss_${GOSS_VERSION}_linux_x86_64.tar.gz" \
          "https://github.com/goss-org/goss/releases/download/v${GOSS_VERSION}/goss_${GOSS_VERSION}_linux_x86_64.tar.gz" \
    && tar -xzf "/tmp/goss_${GOSS_VERSION}_linux_x86_64.tar.gz" -C /usr/local/bin goss \
    && rm -f /tmp/checksums /tmp/*.tar.gz /tmp/*.zip /tmp/osv-scanner_linux_amd64
RUN curl -fsSL -o /tmp/saf.deb \
        "https://github.com/mitre/saf/releases/download/${SAF_VERSION}/saf-${SAF_VERSION}-amd64.deb" \
    && dpkg -i /tmp/saf.deb && rm -f /tmp/saf.deb \
    && saf --version

# --- Runtime -------------------------------------------------------------------------
# The Ubuntu-based runtime image: dpkg for the SAF package, .NET 10 host for the CLI.
FROM mcr.microsoft.com/dotnet/runtime:10.0-noble AS runtime
RUN apt-get update \
    && apt-get install -y --no-install-recommends ca-certificates \
    && rm -rf /var/lib/apt/lists/* \
    && groupadd --system trex && useradd --system --gid trex --home-dir /data trex \
    && mkdir -p /data /fixtures/tools && chown -R trex:trex /data
COPY --from=tools /usr/local/bin/trivy /usr/local/bin/syft /usr/local/bin/naabu \
      /usr/local/bin/conftest /usr/local/bin/osv-scanner /usr/local/bin/gitleaks /usr/local/bin/goss \
      /usr/local/bin/
COPY --from=tools /usr/lib/@mitre /usr/lib/@mitre
# The SAF wrapper resolves its bundled node relative to the real script, so link to it
# instead of copying the script (which would break that resolution).
RUN ln -s /usr/lib/@mitre/saf/bin/saf /usr/bin/saf && saf --version
COPY --from=hdf /hdf-cli /usr/local/bin/hdf
COPY --from=build /publish /app
COPY THIRD-PARTY-NOTICES.md /app/THIRD-PARTY-NOTICES.md
COPY tests/fixtures/tools/ /fixtures/tools/
ENV TREX_CONFIG=/data/trex.config.json \
    TREX_EVIDENCE=/data/evidence \
    TREX_FIXTURES=/fixtures/tools \
    HOME=/data
USER trex
# Prefetch the vulnerability databases so packaged scans work offline, as the runtime user.
# A failed prefetch must not block the image: the self-test reports the real state.
RUN trivy fs --severity UNKNOWN /fixtures/tools 2>/dev/null || true
RUN osv-scanner scan source --offline-vulnerabilities --download-offline-databases \
        --format json -L /fixtures/tools/selftest/package-lock.json 2>/dev/null || true
WORKDIR /data
HEALTHCHECK --interval=30s --timeout=5s --retries=3 \
    CMD ["/app/Trex.Cli", "version"]
ENTRYPOINT ["/app/Trex.Cli"]
