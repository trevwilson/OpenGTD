#!/usr/bin/env bash
#
# One-time setup for Azure Container Apps infrastructure
#
# This creates (idempotently):
#   - Resource group
#   - Azure Container Registry (ACR)
#   - Container Apps environment (with Log Analytics workspace)
#   - Staging and production container apps
#
# Prerequisites:
#   - Azure CLI: curl -sL https://aka.ms/InstallAzureCLIDeb | sudo bash
#   - Logged in: az login
#
# Usage:
#   ./scripts/azure-setup.sh              # Create all resources
#   ./scripts/azure-setup.sh --dry-run    # Show what would be created
#   ./scripts/azure-setup.sh --status     # Check current resource status

set -e

# Colors
RED='\033[0;31m'
GREEN='\033[0;32m'
YELLOW='\033[1;33m'
BLUE='\033[0;34m'
BOLD='\033[1m'
NC='\033[0m'

# Configuration
RESOURCE_GROUP="opengtd-rg"
LOCATION="eastus"
ACR_NAME="opengtdacr"
ENV_NAME="opengtd-env"
LOG_ANALYTICS_NAME="opengtd-logs"
APP_STAGING="opengtd-api-staging"
APP_PROD="opengtd-api-prod"

DRY_RUN=false
STATUS_ONLY=false

# Parse arguments
while [[ $# -gt 0 ]]; do
    case $1 in
        --dry-run|-n)
            DRY_RUN=true
            shift
            ;;
        --status|-s)
            STATUS_ONLY=true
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
log_skip() { echo -e "${YELLOW}↷${NC} $1 (already exists)"; }

# Check if a resource exists
resource_exists() {
    local type=$1
    local name=$2

    case $type in
        "group")
            az group show --name "$name" &>/dev/null
            ;;
        "acr")
            az acr show --name "$name" --resource-group "$RESOURCE_GROUP" &>/dev/null
            ;;
        "log-analytics")
            az monitor log-analytics workspace show --workspace-name "$name" --resource-group "$RESOURCE_GROUP" &>/dev/null
            ;;
        "containerapp-env")
            az containerapp env show --name "$name" --resource-group "$RESOURCE_GROUP" &>/dev/null
            ;;
        "containerapp")
            az containerapp show --name "$name" --resource-group "$RESOURCE_GROUP" &>/dev/null
            ;;
    esac
}

# Check if container app has operation in progress
check_app_operation() {
    local app_name=$1
    local state=$(az containerapp show --name "$app_name" --resource-group "$RESOURCE_GROUP" --query "properties.provisioningState" -o tsv 2>/dev/null || echo "NotFound")
    echo "$state"
}

# Check if revision is healthy (fallback when app-level state lags)
check_revision_health() {
    local app_name=$1
    local health=$(az containerapp revision list --name "$app_name" --resource-group "$RESOURCE_GROUP" \
        --query "[0].properties.healthState" -o tsv 2>/dev/null || echo "Unknown")
    echo "$health"
}

# Wait for container app operation to complete
wait_for_app() {
    local app_name=$1
    local max_wait=300  # 5 minutes
    local waited=0

    while [[ $waited -lt $max_wait ]]; do
        local state=$(check_app_operation "$app_name")
        case $state in
            "Succeeded"|"NotFound")
                return 0
                ;;
            "Failed")
                log_error "Container app $app_name is in Failed state"
                return 1
                ;;
            "InProgress"|"Updating"|"Creating")
                # Check if revision is actually healthy (Azure status can lag)
                local rev_health=$(check_revision_health "$app_name")
                if [[ "$rev_health" == "Healthy" ]]; then
                    echo ""
                    log_warn "App state is '$state' but revision is healthy - proceeding"
                    return 0
                fi
                echo -ne "\r  Waiting for $app_name... ($state) ${waited}s"
                sleep 5
                waited=$((waited + 5))
                ;;
            *)
                # Unknown state, assume it's okay
                return 0
                ;;
        esac
    done

    echo ""
    log_error "Timeout waiting for $app_name (state: $(check_app_operation "$app_name"))"
    return 1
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
SUBSCRIPTION=$(az account show --query id -o tsv)
log_success "Azure: logged in to '$ACCOUNT'"

# Check and register required providers
log_info "Checking Azure resource providers..."
REQUIRED_PROVIDERS=("Microsoft.App" "Microsoft.OperationalInsights" "Microsoft.ContainerRegistry")

for provider in "${REQUIRED_PROVIDERS[@]}"; do
    state=$(az provider show --namespace "$provider" --query "registrationState" -o tsv 2>/dev/null || echo "NotRegistered")
    if [[ "$state" == "Registered" ]]; then
        log_success "$provider: registered"
    elif [[ "$state" == "Registering" ]]; then
        log_warn "$provider: registration in progress (this can take a few minutes)"
    else
        if [[ "$DRY_RUN" == true ]]; then
            echo -e "${YELLOW}[dry-run]${NC} az provider register --namespace $provider"
        else
            log_info "Registering $provider..."
            az provider register --namespace "$provider" --wait
            log_success "$provider: registered"
        fi
    fi
done

# Status check mode
if [[ "$STATUS_ONLY" == true ]]; then
    echo ""
    echo -e "${BOLD}Resource Status:${NC}"
    echo ""

    if resource_exists "group" "$RESOURCE_GROUP"; then
        echo -e "  Resource Group:     ${GREEN}✓${NC} $RESOURCE_GROUP"
    else
        echo -e "  Resource Group:     ${RED}✗${NC} $RESOURCE_GROUP (not found)"
    fi

    if resource_exists "acr" "$ACR_NAME"; then
        echo -e "  Container Registry: ${GREEN}✓${NC} $ACR_NAME"
    else
        echo -e "  Container Registry: ${RED}✗${NC} $ACR_NAME (not found)"
    fi

    if resource_exists "log-analytics" "$LOG_ANALYTICS_NAME"; then
        echo -e "  Log Analytics:      ${GREEN}✓${NC} $LOG_ANALYTICS_NAME"
    else
        echo -e "  Log Analytics:      ${RED}✗${NC} $LOG_ANALYTICS_NAME (not found)"
    fi

    if resource_exists "containerapp-env" "$ENV_NAME"; then
        echo -e "  CA Environment:     ${GREEN}✓${NC} $ENV_NAME"
    else
        echo -e "  CA Environment:     ${RED}✗${NC} $ENV_NAME (not found)"
    fi

    for app in "$APP_STAGING" "$APP_PROD"; do
        if resource_exists "containerapp" "$app"; then
            state=$(check_app_operation "$app")
            if [[ "$state" == "Succeeded" ]]; then
                url=$(az containerapp show --name "$app" --resource-group "$RESOURCE_GROUP" --query properties.configuration.ingress.fqdn -o tsv 2>/dev/null)
                echo -e "  $app: ${GREEN}✓${NC} https://$url"
            else
                echo -e "  $app: ${YELLOW}⚠${NC} (state: $state)"
            fi
        else
            echo -e "  $app: ${RED}✗${NC} (not found)"
        fi
    done

    echo ""
    exit 0
fi

# Show plan
echo ""
echo -e "${BOLD}═══════════════════════════════════════════════════════════════${NC}"
echo -e "${BOLD}  AZURE CONTAINER APPS SETUP${NC}"
echo -e "${BOLD}═══════════════════════════════════════════════════════════════${NC}"
echo ""
echo "  Subscription:       $SUBSCRIPTION"
echo "  Resource Group:     $RESOURCE_GROUP"
echo "  Location:           $LOCATION"
echo "  Container Registry: $ACR_NAME"
echo "  Log Analytics:      $LOG_ANALYTICS_NAME"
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
if resource_exists "group" "$RESOURCE_GROUP"; then
    log_skip "Resource group '$RESOURCE_GROUP'"
else
    log_info "Creating resource group '$RESOURCE_GROUP'..."
    if [[ "$DRY_RUN" == false ]]; then
        az group create --name "$RESOURCE_GROUP" --location "$LOCATION" --output none
    else
        echo -e "${YELLOW}[dry-run]${NC} az group create --name $RESOURCE_GROUP --location $LOCATION"
    fi
    log_success "Resource group created"
fi

# Create Azure Container Registry
if resource_exists "acr" "$ACR_NAME"; then
    log_skip "Container Registry '$ACR_NAME'"
else
    log_info "Creating Container Registry '$ACR_NAME'..."
    if [[ "$DRY_RUN" == false ]]; then
        az acr create \
            --name "$ACR_NAME" \
            --resource-group "$RESOURCE_GROUP" \
            --sku Basic \
            --admin-enabled true \
            --output none
    else
        echo -e "${YELLOW}[dry-run]${NC} az acr create --name $ACR_NAME ..."
    fi
    log_success "Container Registry created"
fi

# Create Log Analytics workspace (required for Container Apps environment)
if resource_exists "log-analytics" "$LOG_ANALYTICS_NAME"; then
    log_skip "Log Analytics workspace '$LOG_ANALYTICS_NAME'"
else
    log_info "Creating Log Analytics workspace '$LOG_ANALYTICS_NAME'..."
    if [[ "$DRY_RUN" == false ]]; then
        az monitor log-analytics workspace create \
            --workspace-name "$LOG_ANALYTICS_NAME" \
            --resource-group "$RESOURCE_GROUP" \
            --location "$LOCATION" \
            --output none
    else
        echo -e "${YELLOW}[dry-run]${NC} az monitor log-analytics workspace create --workspace-name $LOG_ANALYTICS_NAME ..."
    fi
    log_success "Log Analytics workspace created"
fi

# Create Container Apps environment
if resource_exists "containerapp-env" "$ENV_NAME"; then
    log_skip "Container Apps environment '$ENV_NAME'"
else
    log_info "Creating Container Apps environment '$ENV_NAME'..."
    if [[ "$DRY_RUN" == false ]]; then
        # Get Log Analytics credentials
        LOG_ANALYTICS_ID=$(az monitor log-analytics workspace show \
            --workspace-name "$LOG_ANALYTICS_NAME" \
            --resource-group "$RESOURCE_GROUP" \
            --query customerId -o tsv)
        LOG_ANALYTICS_KEY=$(az monitor log-analytics workspace get-shared-keys \
            --workspace-name "$LOG_ANALYTICS_NAME" \
            --resource-group "$RESOURCE_GROUP" \
            --query primarySharedKey -o tsv)

        az containerapp env create \
            --name "$ENV_NAME" \
            --resource-group "$RESOURCE_GROUP" \
            --location "$LOCATION" \
            --logs-workspace-id "$LOG_ANALYTICS_ID" \
            --logs-workspace-key "$LOG_ANALYTICS_KEY" \
            --output none
    else
        echo -e "${YELLOW}[dry-run]${NC} az containerapp env create --name $ENV_NAME ..."
    fi
    log_success "Container Apps environment created"
fi

# Create container apps
for APP in "$APP_STAGING" "$APP_PROD"; do
    if resource_exists "containerapp" "$APP"; then
        # Check if there's an operation in progress
        state=$(check_app_operation "$APP")
        if [[ "$state" == "InProgress" || "$state" == "Updating" || "$state" == "Creating" ]]; then
            log_warn "Container app '$APP' has operation in progress (state: $state)"
            if [[ "$DRY_RUN" == false ]]; then
                log_info "Waiting for operation to complete..."
                if ! wait_for_app "$APP"; then
                    log_error "Cannot proceed - app is stuck. Try: az containerapp delete -n $APP -g $RESOURCE_GROUP"
                    exit 1
                fi
                echo ""
            fi
        else
            log_skip "Container app '$APP'"
        fi
    else
        log_info "Creating container app '$APP'..."
        if [[ "$DRY_RUN" == false ]]; then
            az containerapp create \
                --name "$APP" \
                --resource-group "$RESOURCE_GROUP" \
                --environment "$ENV_NAME" \
                --image "mcr.microsoft.com/azuredocs/containerapps-helloworld:latest" \
                --ingress external \
                --target-port 80 \
                --min-replicas 0 \
                --max-replicas 2 \
                --cpu 0.5 \
                --memory 1Gi \
                --output none

            # Wait for creation to complete before configuring registry
            log_info "Waiting for app creation to complete..."
            if ! wait_for_app "$APP"; then
                log_error "App creation failed or timed out"
                exit 1
            fi
            echo ""
        else
            echo -e "${YELLOW}[dry-run]${NC} az containerapp create --name $APP ..."
        fi
        log_success "Container app '$APP' created"
    fi
done

# Configure ACR access for container apps
if [[ "$DRY_RUN" == false ]]; then
    log_info "Configuring ACR access for container apps..."
    ACR_SERVER="$ACR_NAME.azurecr.io"

    for APP in "$APP_STAGING" "$APP_PROD"; do
        # Check current state first
        state=$(check_app_operation "$APP")
        if [[ "$state" != "Succeeded" ]]; then
            log_warn "Waiting for $APP to be ready..."
            if ! wait_for_app "$APP"; then
                log_error "Cannot configure ACR - app not ready"
                exit 1
            fi
            echo ""
        fi

        # Check if registry is already configured
        current_server=$(az containerapp show --name "$APP" --resource-group "$RESOURCE_GROUP" \
            --query "properties.configuration.registries[0].server" -o tsv 2>/dev/null || echo "")

        if [[ "$current_server" == "$ACR_SERVER" ]]; then
            log_skip "ACR access for '$APP'"
        else
            log_info "Setting up ACR access for '$APP'..."
            az containerapp registry set \
                --name "$APP" \
                --resource-group "$RESOURCE_GROUP" \
                --server "$ACR_SERVER" \
                --identity system \
                --no-wait \
                --output none

            # Brief pause then check with our smarter wait function
            sleep 5
            wait_for_app "$APP"
            echo ""
            log_success "ACR access configured for '$APP'"
        fi
    done

    # Grant ACR pull permissions
    log_info "Granting ACR pull permissions..."
    ACR_ID=$(az acr show --name "$ACR_NAME" --resource-group "$RESOURCE_GROUP" --query id -o tsv)

    for APP in "$APP_STAGING" "$APP_PROD"; do
        PRINCIPAL_ID=$(az containerapp show --name "$APP" --resource-group "$RESOURCE_GROUP" \
            --query identity.principalId -o tsv 2>/dev/null || echo "")

        if [[ -n "$PRINCIPAL_ID" ]]; then
            # Check if role already assigned
            existing=$(az role assignment list --assignee "$PRINCIPAL_ID" --role AcrPull --scope "$ACR_ID" --query "[0].id" -o tsv 2>/dev/null || echo "")
            if [[ -z "$existing" ]]; then
                az role assignment create \
                    --assignee "$PRINCIPAL_ID" \
                    --role AcrPull \
                    --scope "$ACR_ID" \
                    --output none 2>/dev/null || true
                log_success "ACR pull permission granted for '$APP'"
            else
                log_skip "ACR pull permission for '$APP'"
            fi
        fi
    done
fi

# Summary
echo ""
echo -e "${GREEN}═══════════════════════════════════════════════════════════════${NC}"
echo -e "${GREEN}  SETUP COMPLETE${NC}"
echo -e "${GREEN}═══════════════════════════════════════════════════════════════${NC}"
echo ""

if [[ "$DRY_RUN" == false ]]; then
    STAGING_URL=$(az containerapp show --name "$APP_STAGING" --resource-group "$RESOURCE_GROUP" \
        --query properties.configuration.ingress.fqdn -o tsv 2>/dev/null || echo "pending")
    PROD_URL=$(az containerapp show --name "$APP_PROD" --resource-group "$RESOURCE_GROUP" \
        --query properties.configuration.ingress.fqdn -o tsv 2>/dev/null || echo "pending")

    echo "  Staging:  https://$STAGING_URL"
    echo "  Prod:     https://$PROD_URL"
    echo "  ACR:      $ACR_NAME.azurecr.io"
    echo ""
    echo "  Next steps:"
    echo "    1. Update frontend .env files with new API URLs"
    echo "    2. Run: ./scripts/deploy.sh"
    echo "    3. Test, then: ./scripts/deploy.sh --prod"
    echo ""
    echo "  Check status anytime: ./scripts/azure-setup.sh --status"
else
    echo "  Run without --dry-run to create resources"
fi
echo ""
