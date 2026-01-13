#!/usr/bin/env bash
# Run the backend with secrets injected from Doppler
# Usage: ./scripts/dev-backend.sh [additional dotnet args]

set -e

if ! command -v doppler &> /dev/null; then
    echo "Doppler CLI not installed. Install with: brew install dopplerhq/cli/doppler"
    echo "Or see: https://docs.doppler.com/docs/install-cli"
    exit 1
fi

# Check if logged in
if ! doppler me &> /dev/null; then
    echo "Not logged into Doppler. Run: doppler login"
    exit 1
fi

echo "Starting backend with Doppler secrets (config: $(doppler configure get config --plain))..."
doppler run -- dotnet run --project src/OpenGTD "$@"
