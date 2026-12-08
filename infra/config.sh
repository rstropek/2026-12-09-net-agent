# Shared defaults for deploy.sh / verify.sh / destroy.sh.
# Every value can be overridden via environment variable, e.g.
#   PARTICIPANTS=0 ./deploy.sh        # trainer VM only (vm-bcnet-00)
RESOURCE_GROUP="${RESOURCE_GROUP:-rg-bcnet-workshop}"
LOCATION="${LOCATION:-swedencentral}"
PARTICIPANTS="${PARTICIPANTS:-4}"           # +1 VM for the trainer (vm-bcnet-00)
VM_SIZE="${VM_SIZE:-Standard_D4s_v5}"
NAME_PREFIX="${NAME_PREFIX:-bcnet}"
ADMIN_USER="${ADMIN_USER:-dev}"
STACK_NAME="${STACK_NAME:-stack-bcnet-workshop}"
# Workshop repo (must be public). steps/step-0 -> ~/workshop, steps/ -> ~/steps
STARTER_REPO="${STARTER_REPO:-https://github.com/rstropek/2026-12-09-net-agent.git}"
STARTER_REF="${STARTER_REF:-main}"
