#!/usr/bin/env bash
set -euo pipefail

CONFIGURATION="${1:-Debug}"
RUN_FORMAT="${RUN_FORMAT:-false}"
RUN_TESTS="${RUN_TESTS:-false}"
DOTNET_ROLL_FORWARD="${DOTNET_ROLL_FORWARD:-Major}"

dotnet restore Jellyfin.Plugin.MetadataProvider/Jellyfin.Plugin.MetadataProvider.csproj
dotnet restore tests/Jellyfin.Plugin.MetadataProvider.Tests/Jellyfin.Plugin.MetadataProvider.Tests.csproj

if [ "$RUN_FORMAT" = "true" ]; then
  dotnet format MetadataProvider.sln --verify-no-changes --no-restore
else
  echo "Skipping dotnet format. Run with RUN_FORMAT=true to enforce formatting."
fi

dotnet build Jellyfin.Plugin.MetadataProvider/Jellyfin.Plugin.MetadataProvider.csproj -c "$CONFIGURATION" --no-restore
dotnet build tests/Jellyfin.Plugin.MetadataProvider.Tests/Jellyfin.Plugin.MetadataProvider.Tests.csproj -c "$CONFIGURATION" --no-restore

if [ "$RUN_TESTS" = "true" ]; then
  DOTNET_ROLL_FORWARD="$DOTNET_ROLL_FORWARD" dotnet test tests/Jellyfin.Plugin.MetadataProvider.Tests/Jellyfin.Plugin.MetadataProvider.Tests.csproj -c "$CONFIGURATION" --no-build --no-restore
else
  echo "Skipping dotnet test. Run with RUN_TESTS=true to execute tests."
fi
