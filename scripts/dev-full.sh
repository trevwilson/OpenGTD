#!/usr/bin/env bash
# Run both backend (with Doppler) and frontend concurrently
# Usage: ./scripts/dev-full.sh

set -e

if ! command -v doppler &> /dev/null; then
    echo "Doppler CLI not installed. Install with: brew install dopplerhq/cli/doppler"
    exit 1
fi

# Check if logged in
if ! doppler me &> /dev/null; then
    echo "Not logged into Doppler. Run: doppler login"
    exit 1
fi

echo "Starting full stack with Doppler secrets..."
echo "Backend: http://localhost:5272"
echo "Frontend: http://localhost:3000"
echo ""

# Run backend and frontend concurrently
# Backend with Doppler, frontend without (it gets secrets via API proxy)
doppler run -- dotnet run --project src/OpenGTD &
BACKEND_PID=$!

cd frontend && npm run dev &
FRONTEND_PID=$!

# Wait for both, kill both on Ctrl+C
trap "kill $BACKEND_PID $FRONTEND_PID 2>/dev/null" EXIT
wait
