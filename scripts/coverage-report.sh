#!/bin/bash
# Generate combined code coverage report from all test projects

set -e

SCRIPT_DIR="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
ROOT_DIR="$(cd "$SCRIPT_DIR/.." && pwd)"
OUTPUT_DIR="$ROOT_DIR/coverage"

# Clean previous results
echo "Cleaning previous coverage results..."
rm -rf "$OUTPUT_DIR"
find "$ROOT_DIR/tests" -path "*/TestResults/*.cobertura.xml" -delete 2>/dev/null || true

# Run tests with coverage
echo "Running tests with coverage..."
cd "$ROOT_DIR"
dotnet test --coverage --coverage-output-format cobertura --coverage-settings codecoverage.runsettings "$@"

# Find all cobertura reports
echo "Finding coverage reports..."
REPORTS=$(find "$ROOT_DIR/tests" -name "*.cobertura.xml" -type f 2>/dev/null | tr '\n' ';' | sed 's/;$//')

if [ -z "$REPORTS" ]; then
    echo "Error: No coverage reports found"
    exit 1
fi

echo "Found reports:"
echo "$REPORTS" | tr ';' '\n'

# Generate combined report
echo ""
echo "Generating combined report..."
reportgenerator \
    -reports:"$REPORTS" \
    -targetdir:"$OUTPUT_DIR" \
    -reporttypes:"Cobertura;Html"

echo ""
echo "Coverage report generated at: $OUTPUT_DIR"
echo "Open: $OUTPUT_DIR/index.html"
echo "Combined Cobertura: $OUTPUT_DIR/Cobertura.xml"
