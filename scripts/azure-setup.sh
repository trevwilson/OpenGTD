#!/usr/bin/env bash
#
# One-time setup for Azure Container Apps infrastructure
#
# This creates:
#   - Resource group
#   - Azure Container Registry (ACR)
#   - Container Apps environment
#   - Staging and production container apps
#
# Prerequisites:
#   - Azure CLI: curl -sL https://aka.ms/InstallAzureCLIDeb | sudo bash
#   - Logged in: az login
#
# Usage:
#   ./scripts/azure-setup.sh              # Create all resources
#   ./scripts/azure-setup.sh --dry-run    # Show what would be created

set -e

# Colors
RED='\033[0;31m'
GREEN='\033[0;32m'
YELLOW='\033[1;33m'
BLUE='\033[0;34m'
BOLD='\033[1m'
NC='\033[0m'

# Configuration - adjust these if needed
RESOURCE_GROUP="opengtd-rg"
LOCATION="eastus"
ACR_NAME="opengtdacr"
ENV_NAME="opengtd-env"
APP_STAGING="opengtd-api-staging"
APP_PROD="opengtd-api-prod"

DRY_RUN=false

# Parse arguments
while [[ $# -gt 0 ]]; do
    case $1 in
        --dry-run|-n)
            DRY_RUN=true
            shift
            ;;
        --help|-h)
            head -20 "$0" | tail -19
            exit 0
            ;;
        *)
            echo -e "${RED}Unknown option: $1${NC}"
            exit 1
            ;;
    esac
done

log_info() { echo -e "${BLUE}==>${NC} $1"; }
log_success() { echo -e "${GREEN}✓${NC} $1"; }
log_warn() { echo -e "${YELLOW}⚠${NC} $1"; }
log_error() { echo -e "${RED}✗${NC} $1"; }

run_cmd() {
    if [[ "$DRY_RUN" == true ]]; then
        echo -e "${YELLOW}[dry-run]${NC} $*"
    else
        "$@"
    fi
}

# Check prerequisites
log_info "Checking prerequisites..."

if ! command -v az &> /dev/null; then
    log_error "Azure CLI not installed"
    echo "    Install: curl -sL https://aka.ms/InstallAzureCLIDeb | sudo bash"
    exit 1
fi

if ! az account show &> /dev/null; then
    log_error "Not logged into Azure. Run: az login"
    exit 1
fi

ACCOUNT=$(az account show --query name -o tsv)
log_success "Azure: logged in to '$ACCOUNT'"

echo ""
echo -e "${BOLD}═══════════════════════════════════════════════════════════════${NC}"
echo -e "${BOLD}  AZURE CONTAINER APPS SETUP${NC}"
echo -e "${BOLD}═══════════════════════════════════════════════════════════════${NC}"
echo ""
echo "  Resource Group:     $RESOURCE_GROUP"
echo "  Location:           $LOCATION"
echo "  Container Registry: $ACR_NAME"
echo "  Environment:        $ENV_NAME"
echo "  Apps:               $APP_STAGING, $APP_PROD"
echo ""
echo -e "${BOLD}═══════════════════════════════════════════════════════════════${NC}"
echo ""

if [[ "$DRY_RUN" == true ]]; then
    log_warn "Dry run mode - showing commands only"
    echo ""
fi

# Create resource group
log_info "Creating resource group '$RESOURCE_GROUP'..."
run_cmd az group create \
    --name "$RESOURCE_GROUP" \
    --location "$LOCATION" \
    --output none
log_success "Resource group ready"

# Create Azure Container Registry
log_info "Creating container registry '$ACR_NAME'..."
run_cmd az acr create \
    --name "$ACR_NAME" \
    --resource-group "$RESOURCE_GROUP" \
    --sku Basic \
    --admin-enabled true \
    --output none
log_success "Container registry ready"

# Create Container Apps environment
log_info "Creating Container Apps environment '$ENV_NAME'..."
run_cmd az containerapp env create \
    --name "$ENV_NAME" \
    --resource-group "$RESOURCE_GROUP" \
    --location "$LOCATION" \
    --output none
log_success "Container Apps environment ready"

# Create staging app
log_info "Creating staging app '$APP_STAGING'..."
if [[ "$DRY_RUN" == false ]]; then
    # Get ACR credentials for initial setup
    ACR_SERVER="$ACR_NAME.azurecr.io"

    az containerapp create \
        --name "$APP_STAGING" \
        --resource-group "$RESOURCE_GROUP" \
        --environment "$ENV_NAME" \
        --image "mcr.microsoft.com/azuredocs/containerapps-helloworld:latest" \
        --ingress external \
        --target-port 8080 \
        --min-replicas 0 \
        --max-replicas 2 \
        --cpu 0.25 \
        --memory 0.5Gi \
        --output none

    # Configure ACR pull with managed identity
    az containerapp registry set \
        --name "$APP_STAGING" \
        --resource-group "$RESOURCE_GROUP" \
        --server "$ACR_SERVER" \
        --identity system \
        --output none
else
    echo -e "${YELLOW}[dry-run]${NC} az containerapp create --name $APP_STAGING ..."
fi
log_success "Staging app ready"

# Create production app
log_info "Creating production app '$APP_PROD'..."
if [[ "$DRY_RUN" == false ]]; then
    az containerapp create \
        --name "$APP_PROD" \
        --resource-group "$RESOURCE_GROUP" \
        --environment "$ENV_NAME" \
        --image "mcr.microsoft.com/azuredocs/containerapps-helloworld:latest" \
        --ingress external \
        --target-port 8080 \
        --min-replicas 0 \
        --max-replicas 2 \
        --cpu 0.25 \
        --memory 0.5Gi \
        --output none

    az containerapp registry set \
        --name "$APP_PROD" \
        --resource-group "$RESOURCE_GROUP" \
        --server "$ACR_SERVER" \
        --identity system \
        --output none
else
    echo -e "${YELLOW}[dry-run]${NC} az containerapp create --name $APP_PROD ..."
fi
log_success "Production app ready"

# Grant ACR pull permission to container apps
log_info "Granting ACR pull permissions..."
if [[ "$DRY_RUN" == false ]]; then
    ACR_ID=$(az acr show --name "$ACR_NAME" --resource-group "$RESOURCE_GROUP" --query id -o tsv)

    for APP in "$APP_STAGING" "$APP_PROD"; do
        PRINCIPAL_ID=$(az containerapp show --name "$APP" --resource-group "$RESOURCE_GROUP" --query identity.principalId -o tsv)
        if [[ -n "$PRINCIPAL_ID" ]]; then
            az role assignment create \
                --assignee "$PRINCIPAL_ID" \
                --role AcrPull \
                --scope "$ACR_ID" \
                --output none 2>/dev/null || true
        fi
    done
else
    echo -e "${YELLOW}[dry-run]${NC} az role assignment create ..."
fi
log_success "ACR permissions configured"

# Get URLs
echo ""
echo -e "${GREEN}═══════════════════════════════════════════════════════════════${NC}"
echo -e "${GREEN}  SETUP COMPLETE${NC}"
echo -e "${GREEN}═══════════════════════════════════════════════════════════════${NC}"
echo ""

if [[ "$DRY_RUN" == false ]]; then
    STAGING_URL=$(az containerapp show --name "$APP_STAGING" --resource-group "$RESOURCE_GROUP" --query properties.configuration.ingress.fqdn -o tsv)
    PROD_URL=$(az containerapp show --name "$APP_PROD" --resource-group "$RESOURCE_GROUP" --query properties.configuration.ingress.fqdn -o tsv)

    echo "  Staging:  https://$STAGING_URL"
    echo "  Prod:     https://$PROD_URL"
    echo "  ACR:      $ACR_NAME.azurecr.io"
    echo ""
    echo "  Next steps:"
    echo "    1. Update frontend .env files with new API URLs"
    echo "    2. Run: ./scripts/deploy.sh --staging"
    echo "    3. Test, then: ./scripts/deploy.sh --prod"
else
    echo "  Run without --dry-run to create resources"
fi
echo ""
