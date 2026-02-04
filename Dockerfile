# Build stage - uses pre-built base with Playwright
FROM cookie-scanner-base:1.0 AS build
WORKDIR /src

# Copy project files (without tests)
COPY src/CookieScanner/CookieScanner.csproj CookieScanner/
COPY src/CookieScannerCli/CookieScannerCli.csproj CookieScannerCli/

# Restore dependencies (mostly cached in base)
RUN dotnet restore CookieScannerCli/CookieScannerCli.csproj

# Copy source code (without tests)
COPY src/CookieScanner/ CookieScanner/
COPY src/CookieScannerCli/ CookieScannerCli/

# Build and publish
RUN dotnet publish CookieScannerCli/CookieScannerCli.csproj -c Release -o /app/publish

# Runtime stage
FROM mcr.microsoft.com/dotnet/runtime:9.0 AS runtime

# Install Playwright browser dependencies
RUN apt-get update && apt-get install -y \
    libnss3 \
    libnspr4 \
    libatk1.0-0 \
    libatk-bridge2.0-0 \
    libcups2 \
    libdrm2 \
    libdbus-1-3 \
    libxkbcommon0 \
    libatspi2.0-0 \
    libxcomposite1 \
    libxdamage1 \
    libxfixes3 \
    libxrandr2 \
    libgbm1 \
    libasound2 \
    libpango-1.0-0 \
    libcairo2 \
    && rm -rf /var/lib/apt/lists/*

WORKDIR /app

# Copy published app
COPY --from=build /app/publish .
# Copy Playwright browsers from base image
COPY --from=build /root/.cache/ms-playwright /root/.cache/ms-playwright

# Create logs directory (per Process Class Spec)
RUN mkdir -p /logs

# Set entrypoint - reads from stdin
ENTRYPOINT ["dotnet", "CookieScannerCli.dll"]
