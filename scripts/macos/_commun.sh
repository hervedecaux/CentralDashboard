# Réglages partagés par les scripts d'installation macOS (à ne pas lancer directement).
# shellcheck disable=SC2034  # variables utilisées par les scripts qui incluent ce fichier

# Dossier du dépôt (deux niveaux au-dessus de ce script).
REPO_DIR="$(cd "$(dirname "${BASH_SOURCE[0]}")/../.." && pwd)"
PROJECT_DIR="$REPO_DIR/src/DashboardPerso"

# Où l'application publiée est installée, et sous quel nom elle est lancée à l'ouverture de session.
APP_DIR="${DASHBOARD_APP_DIR:-$HOME/Applications/DashboardPerso}"
LABEL="local.dashboardperso"
PLIST="$HOME/Library/LaunchAgents/$LABEL.plist"
LOG_DIR="$HOME/Library/Logs/DashboardPerso"
PORT=5080
URL="http://localhost:$PORT"
DATA_DIR="$HOME/Library/Application Support/DashboardPerso"
# Présence de ce fichier = l'application accepte les connexions des autres appareils du wifi (iPhone…).
# Créé par « installer.sh --reseau-local », supprimé par « installer.sh --local-seulement » ; conservé par les mises à jour.
RESEAU_LOCAL_FICHIER="$DATA_DIR/acces-reseau-local"

# Par sécurité, le dossier d'installation (qui est remplacé à chaque mise à jour) doit s'appeler DashboardPerso.
if [[ "$(basename "$APP_DIR")" != "DashboardPerso" ]]; then
    printf 'Dossier d'"'"'installation invalide : %s\n' "$APP_DIR" >&2
    exit 1
fi

# Processeur : Apple Silicon (arm64) ou Intel (x86_64).
case "$(uname -m)" in
    arm64) RID="osx-arm64" ;;
    *)     RID="osx-x64" ;;
esac
RID="${DASHBOARD_RID:-$RID}"

info()   { printf '\033[1;34m›\033[0m %s\n' "$*"; }
ok()     { printf '\033[1;32m✓\033[0m %s\n' "$*"; }
erreur() { printf '\033[1;31m✗\033[0m %s\n' "$*" >&2; }

# Arrête l'application lancée en arrière-plan, si elle tourne.
arreter_agent() {
    launchctl bootout "gui/$(id -u)/$LABEL" 2>/dev/null || true
}

# Affiche les adresses à taper sur l'iPhone (nom .local du Mac et adresse IP wifi).
afficher_adresses_reseau() {
    local nom ip
    nom="$(scutil --get LocalHostName 2>/dev/null || true)"
    ip="$(ipconfig getifaddr en0 2>/dev/null || ipconfig getifaddr en1 2>/dev/null || true)"
    echo "  Sur l'iPhone (même wifi que le Mac), ouvrez dans Safari :"
    [[ -n "$nom" ]] && echo "    http://$nom.local:$PORT"
    [[ -n "$ip" ]]  && echo "    http://$ip:$PORT   (adresse IP, si le nom ci-dessus ne répond pas)"
    [[ -z "$nom$ip" ]] && echo "    http://<adresse IP du Mac>:$PORT   (Réglages Système › Wi-Fi › Détails)"
    return 0
}
