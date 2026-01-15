#!/usr/bin/env bash
#
# Deploy OpenGTD to staging or production
#
# Usage:
#   ./scripts/deploy.sh                    # Deploy to staging (default)
#   ./scripts/deploy.sh --prod             # Deploy to production (requires tests + confirmation)
#   ./scripts/deploy.sh backend            # Deploy backend only
#   ./scripts/deploy.sh frontend           # Deploy frontend only
#   ./scripts/deploy.sh --test             # Run tests before deploying
#   ./scripts/deploy.sh --dry-run          # Show what would be deployed
#   ./scripts/deploy.sh --prod --skip-tests --yes  # Skip gates (emergency only)
#
# Environments:
#   Staging (default):
#     Backend:  Azure Container Apps (opengtd-api-staging)
#     Frontend: Cloudflare Pages (opengtd.pages.dev)
#     Doppler:  dev config
#
#   Production (--prod):
#     Backend:  Azure Container Apps (opengtd-api-prod)
#     Frontend: Cloudflare Pages (production deployment)
#     Doppler:  prd config
#
# Prerequisites:
#   az CLI:    curl -sL https://aka.ms/InstallAzureCLIDeb | sudo bash
#   wrangler:  npm install -g wrangler
#   doppler:   curl -Ls https://cli.doppler.com/install.sh | sh
#
# First-time setup:
#   ./scripts/azure-setup.sh

set -e

# Colors
RED='\033[0;31m'
GREEN='\033[0;32m'
YELLOW='\033[1;33m'
BLUE='\033[0;34m'
BOLD='\033[1m'
NC='\033[0m'

SCRIPT_DIR="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
PROJECT_ROOT="$(dirname "$SCRIPT_DIR")"
LOG_FILE="$PROJECT_ROOT/.deploy-log"

# Defaults
ENVIRONMENT="staging"
DEPLOY_BACKEND=false
DEPLOY_FRONTEND=false
RUN_TESTS=false
DRY_RUN=false
SKIP_TESTS=false
AUTO_CONFIRM=false

# Azure configuration
RESOURCE_GROUP="opengtd-rg"
ACR_NAME="opengtdacr"

# Environment configs
declare -A ACA_APP=( ["staging"]="opengtd-api-staging" ["prod"]="opengtd-api-prod" )
declare -A DOPPLER_CONFIG=( ["staging"]="dev" ["prod"]="prd" )

# Parse arguments
while [[ $# -gt 0 ]]; do
    case $1 in
        --prod|-p)
            ENVIRONMENT="prod"
            shift
            ;;
        --staging|-s)
            ENVIRONMENT="staging"
            shift
            ;;
        backend)
            DEPLOY_BACKEND=true
            shift
            ;;
        frontend)
            DEPLOY_FRONTEND=true
            shift
            ;;
        --test|-t)
            RUN_TESTS=true
            shift
            ;;
        --dry-run|-n)
            DRY_RUN=true
            shift
            ;;
        --skip-tests)
            SKIP_TESTS=true
            shift
            ;;
        --yes|-y)
            AUTO_CONFIRM=true
            shift
            ;;
        --help|-h)
            head -35 "$0" | tail -34
            exit 0
            ;;
        *)
            echo -e "${RED}Unknown option: $1${NC}"
            echo "Use --help for usage information"
            exit 1
            ;;
    esac
done

# If no specific target, deploy both
if [[ "$DEPLOY_BACKEND" == false && "$DEPLOY_FRONTEND" == false ]]; then
    DEPLOY_BACKEND=true
    DEPLOY_FRONTEND=true
fi

# Production requires tests unless explicitly skipped
if [[ "$ENVIRONMENT" == "prod" && "$RUN_TESTS" == false && "$SKIP_TESTS" == false ]]; then
    RUN_TESTS=true
    echo -e "${YELLOW}Production deployment: tests will run automatically${NC}"
fi

# Helper functions
log_info() { echo -e "${BLUE}==>${NC} $1"; }
log_success() { echo -e "${GREEN}✓${NC} $1"; }
log_warn() { echo -e "${YELLOW}⚠${NC} $1"; }
log_error() { echo -e "${RED}✗${NC} $1"; }

run_cmd() {
    if [[ "$DRY_RUN" == true ]]; then
        echo -e "${YELLOW}[dry-run]${NC} $*"
        return 0
    else
        "$@"
    fi
}

check_command() {
    if ! command -v "$1" &> /dev/null; then
        log_error "$1 is not installed"
        echo "    Install: $2"
        return 1
    fi
}

log_deployment() {
    local status=$1
    local commit=$(git rev-parse --short HEAD 2>/dev/null || echo "unknown")
    local branch=$(git branch --show-current 2>/dev/null || echo "unknown")
    local timestamp=$(date -Iseconds)
    local targets=""
    [[ "$DEPLOY_BACKEND" == true ]] && targets+="backend "
    [[ "$DEPLOY_FRONTEND" == true ]] && targets+="frontend"

    echo "$timestamp | $ENVIRONMENT | $status | $branch@$commit | $targets" >> "$LOG_FILE"
}

# Check prerequisites
log_info "Checking prerequisites..."

MISSING_DEPS=false

if [[ "$DEPLOY_BACKEND" == true ]]; then
    check_command az "curl -sL https://aka.ms/InstallAzureCLIDeb | sudo bash" || MISSING_DEPS=true
    check_command doppler "curl -Ls https://cli.doppler.com/install.sh | sh" || MISSING_DEPS=true
fi

if [[ "$DEPLOY_FRONTEND" == true ]]; then
    check_command wrangler "npm install -g wrangler" || MISSING_DEPS=true
    check_command doppler "curl -Ls https://cli.doppler.com/install.sh | sh" || MISSING_DEPS=true
fi

[[ "$MISSING_DEPS" == true ]] && { log_error "Missing dependencies."; exit 1; }

# Check authentication
log_info "Checking authentication..."

if [[ "$DEPLOY_BACKEND" == true ]]; then
    if ! az account show &> /dev/null; then
        log_error "Not logged into Azure. Run: az login"
        exit 1
    fi
    AZURE_ACCOUNT=$(az account show --query name -o tsv)
    log_success "Azure: $AZURE_ACCOUNT"

    # Check if the container app exists
    if [[ "$DRY_RUN" == false ]]; then
        if ! az containerapp show --name "${ACA_APP[$ENVIRONMENT]}" --resource-group "$RESOURCE_GROUP" &> /dev/null; then
            log_error "Container App '${ACA_APP[$ENVIRONMENT]}' not found"
            echo ""
            echo "Run the setup script first: ./scripts/azure-setup.sh"
            exit 1
        fi
    fi

    if ! doppler me &> /dev/null; then
        log_error "Not logged into Doppler. Run: doppler login"
        exit 1
    fi
    log_success "Doppler: authenticated"
fi

if [[ "$DEPLOY_FRONTEND" == true ]]; then
    if ! wrangler whoami &> /dev/null 2>&1; then
        log_error "Not logged into Cloudflare. Run: wrangler login"
        exit 1
    fi
    log_success "Cloudflare: authenticated"

    if ! doppler me &> /dev/null; then
        log_error "Not logged into Doppler. Run: doppler login"
        exit 1
    fi
    log_success "Doppler: authenticated"
fi

# Get current git info
cd "$PROJECT_ROOT"
GIT_COMMIT=$(git rev-parse --short HEAD 2>/dev/null || echo "unknown")
GIT_BRANCH=$(git branch --show-current 2>/dev/null || echo "unknown")
GIT_DIRTY=$(git diff --quiet 2>/dev/null && echo "" || echo " (uncommitted changes)")
IMAGE_TAG="$GIT_COMMIT"

# Get app URL for display
if [[ "$DEPLOY_BACKEND" == true && "$DRY_RUN" == false ]]; then
    ACA_URL=$(az containerapp show --name "${ACA_APP[$ENVIRONMENT]}" --resource-group "$RESOURCE_GROUP" --query properties.configuration.ingress.fqdn -o tsv 2>/dev/null || echo "pending")
else
    ACA_URL="${ACA_APP[$ENVIRONMENT]}.*.azurecontainerapps.io"
fi

# Show deployment plan
echo ""
echo -e "${BOLD}═══════════════════════════════════════════════════════════════${NC}"
if [[ "$ENVIRONMENT" == "prod" ]]; then
    echo -e "${BOLD}  ${RED}PRODUCTION${NC}${BOLD} DEPLOYMENT${NC}"
else
    echo -e "${BOLD}  STAGING DEPLOYMENT${NC}"
fi
echo -e "${BOLD}═══════════════════════════════════════════════════════════════${NC}"
echo ""
echo -e "  ${BOLD}Source:${NC}      $GIT_BRANCH @ $GIT_COMMIT$GIT_DIRTY"
echo -e "  ${BOLD}Image tag:${NC}   $IMAGE_TAG"
echo ""
echo -e "  ${BOLD}Targets:${NC}"
[[ "$DEPLOY_BACKEND" == true ]] && echo "    Backend  → https://$ACA_URL (Azure: ${ACA_APP[$ENVIRONMENT]})"
[[ "$DEPLOY_FRONTEND" == true ]] && echo "    Frontend → https://opengtd.pages.dev (Doppler: ${DOPPLER_CONFIG[$ENVIRONMENT]})"
echo ""
[[ "$RUN_TESTS" == true ]] && echo -e "  ${BOLD}Tests:${NC}       Will run before deployment"
echo ""
echo -e "${BOLD}═══════════════════════════════════════════════════════════════${NC}"
echo ""

# Dry run exits here
if [[ "$DRY_RUN" == true ]]; then
    log_warn "Dry run mode - showing commands"
    echo ""

    if [[ "$DEPLOY_BACKEND" == true ]]; then
        echo "Backend deployment commands:"
        echo "  az acr build -r $ACR_NAME -t opengtd-api:$IMAGE_TAG ."
        echo "  az containerapp update -n ${ACA_APP[$ENVIRONMENT]} -g $RESOURCE_GROUP \\"
        echo "    --image $ACR_NAME.azurecr.io/opengtd-api:$IMAGE_TAG"
        echo "  doppler secrets download --config ${DOPPLER_CONFIG[$ENVIRONMENT]} ... | az containerapp update ..."
        echo ""
    fi

    if [[ "$DEPLOY_FRONTEND" == true ]]; then
        echo "Frontend deployment commands:"
        if [[ "$ENVIRONMENT" == "prod" ]]; then
            echo "  npm run build:prod"
        else
            echo "  npm run build:dev"
        fi
        echo "  wrangler pages deploy dist --project-name=opengtd"
        echo ""
    fi

    exit 0
fi

# Production confirmation
if [[ "$ENVIRONMENT" == "prod" && "$AUTO_CONFIRM" == false ]]; then
    echo -e "${YELLOW}You are about to deploy to PRODUCTION.${NC}"
    echo ""
    read -p "Type 'deploy prod' to confirm: " confirmation
    if [[ "$confirmation" != "deploy prod" ]]; then
        log_error "Deployment cancelled"
        exit 1
    fi
    echo ""
fi

# Warn about uncommitted changes
if [[ -n "$GIT_DIRTY" ]]; then
    log_warn "You have uncommitted changes"
    if [[ "$ENVIRONMENT" == "prod" && "$AUTO_CONFIRM" == false ]]; then
        read -p "Continue anyway? [y/N] " -n 1 -r
        echo
        [[ ! $REPLY =~ ^[Yy]$ ]] && { log_error "Deployment cancelled"; exit 1; }
    fi
fi

# Run tests
if [[ "$RUN_TESTS" == true ]]; then
    log_info "Running tests..."

    log_info "Unit tests..."
    if ! dotnet test tests/OpenGTD.Tests --verbosity minimal; then
        log_error "Unit tests failed"
        log_deployment "FAILED (unit tests)"
        exit 1
    fi
    log_success "Unit tests passed"

    log_info "Integration tests..."
    if ! dotnet test tests/OpenGTD.IntegrationTests --verbosity minimal; then
        log_error "Integration tests failed"
        log_deployment "FAILED (integration tests)"
        exit 1
    fi
    log_success "Integration tests passed"

    if [[ "$ENVIRONMENT" == "prod" ]]; then
        log_info "E2E tests..."
        if ! dotnet test tests/OpenGTD.E2E --verbosity minimal; then
            log_error "E2E tests failed"
            log_deployment "FAILED (e2e tests)"
            exit 1
        fi
        log_success "E2E tests passed"
    fi

    echo ""
fi

# Deploy backend
if [[ "$DEPLOY_BACKEND" == true ]]; then
    log_info "Deploying backend to Azure Container Apps..."

    # Build and push image locally (ACR Tasks not available on Basic SKU)
    ACR_SERVER="$ACR_NAME.azurecr.io"
    FULL_IMAGE="$ACR_SERVER/opengtd-api:$IMAGE_TAG"

    log_info "Logging into ACR..."
    if ! az acr login --name "$ACR_NAME" --output none; then
        log_error "ACR login failed"
        log_deployment "FAILED (acr login)"
        exit 1
    fi

    log_info "Building container image locally (tag: $IMAGE_TAG)..."
    if ! docker build -t "$FULL_IMAGE" -f Dockerfile . ; then
        log_error "Container build failed"
        log_deployment "FAILED (container build)"
        exit 1
    fi
    log_success "Container image built"

    log_info "Pushing image to ACR..."
    if ! docker push "$FULL_IMAGE"; then
        log_error "Image push failed"
        log_deployment "FAILED (image push)"
        exit 1
    fi
    log_success "Image pushed to ACR"

    # Update container app with new image
    log_info "Updating container app with new image..."
    if ! az containerapp update \
        --name "${ACA_APP[$ENVIRONMENT]}" \
        --resource-group "$RESOURCE_GROUP" \
        --image "$ACR_NAME.azurecr.io/opengtd-api:$IMAGE_TAG" \
        --output none; then
        log_error "Container app update failed"
        log_deployment "FAILED (container update)"
        exit 1
    fi
    log_success "Container app updated"

    # Ensure ingress target port matches the app (8080)
    log_info "Configuring ingress for port 8080..."
    if ! az containerapp ingress update \
        --name "${ACA_APP[$ENVIRONMENT]}" \
        --resource-group "$RESOURCE_GROUP" \
        --target-port 8080 \
        --output none; then
        log_error "Ingress update failed"
        log_deployment "FAILED (ingress update)"
        exit 1
    fi
    log_success "Ingress configured"

    # Inject secrets from Doppler
    log_info "Syncing secrets from Doppler (config: ${DOPPLER_CONFIG[$ENVIRONMENT]})..."

    # Get secrets from Doppler - handle values with spaces by setting each individually
    SECRET_KEYS="CONNECTIONSTRINGS__DEFAULTCONNECTION AUTHENTICATION__APIKEY CLERK_SECRET_KEY VITE_POWERSYNC_JWT_SECRET VITE_POWERSYNC_JWT_KID"
    SECRETS_SET=false

    for key in $SECRET_KEYS; do
        value=$(doppler secrets get "$key" --plain --config "${DOPPLER_CONFIG[$ENVIRONMENT]}" 2>/dev/null || true)
        if [[ -n "$value" ]]; then
            if ! az containerapp update \
                --name "${ACA_APP[$ENVIRONMENT]}" \
                --resource-group "$RESOURCE_GROUP" \
                --set-env-vars "$key=$value" \
                --output none 2>/dev/null; then
                log_warn "Failed to set $key"
            else
                SECRETS_SET=true
            fi
        fi
    done

    if [[ "$SECRETS_SET" == true ]]; then
        log_success "Secrets synced"
    else
        log_warn "No matching secrets found in Doppler"
    fi

    # Get the final URL
    ACA_URL=$(az containerapp show \
        --name "${ACA_APP[$ENVIRONMENT]}" \
        --resource-group "$RESOURCE_GROUP" \
        --query properties.configuration.ingress.fqdn -o tsv)

    log_success "Backend deployed to https://$ACA_URL"
    echo ""
fi

# Deploy frontend
if [[ "$DEPLOY_FRONTEND" == true ]]; then
    log_info "Deploying frontend to Cloudflare Pages..."

    cd "$PROJECT_ROOT/frontend"

    if [[ "$ENVIRONMENT" == "prod" ]]; then
        log_info "Building with production config (Doppler: prd)..."
        if ! npm run build:prod; then
            log_error "Frontend build failed"
            log_deployment "FAILED (frontend build)"
            exit 1
        fi
    else
        log_info "Building with staging config (Doppler: dev)..."
        if ! npm run build:dev; then
            log_error "Frontend build failed"
            log_deployment "FAILED (frontend build)"
            exit 1
        fi
    fi

    log_info "Uploading to Cloudflare Pages..."
    if ! wrangler pages deploy dist --project-name=opengtd --branch=react-rewrite; then
        log_error "Frontend deployment failed"
        log_deployment "FAILED (frontend upload)"
        exit 1
    fi

    cd "$PROJECT_ROOT"
    log_success "Frontend deployed to https://opengtd.pages.dev"
    echo ""
fi

# Log successful deployment
log_deployment "SUCCESS"

# Summary
echo ""
echo -e "${GREEN}═══════════════════════════════════════════════════════════════${NC}"
echo -e "${GREEN}  DEPLOYMENT SUCCESSFUL${NC}"
echo -e "${GREEN}═══════════════════════════════════════════════════════════════${NC}"
echo ""
echo "  Environment: $ENVIRONMENT"
echo "  Commit:      $GIT_COMMIT"
echo "  Image:       opengtd-api:$IMAGE_TAG"
echo ""
[[ "$DEPLOY_BACKEND" == true ]] && echo "  Backend:     https://$ACA_URL"
[[ "$DEPLOY_FRONTEND" == true ]] && echo "  Frontend:    https://opengtd.pages.dev"
echo ""
echo "  Useful commands:"
echo "    az containerapp logs show -n ${ACA_APP[$ENVIRONMENT]} -g $RESOURCE_GROUP --follow"
echo "    az containerapp revision list -n ${ACA_APP[$ENVIRONMENT]} -g $RESOURCE_GROUP -o table"
echo "    tail -20 $LOG_FILE"
echo ""
