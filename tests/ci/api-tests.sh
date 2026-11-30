#!/usr/bin/env bash
# Runs the API test scripts against a real SQL Server, the way CI does.
# Needs: SA_PASSWORD (sa login), SQL_HOST (default localhost,1433), a built API in
# backend/TerraNova.Api/bin/Release/net10.0, and SQLCMD: a command that runs a query as sa
# (CI passes "docker exec <container> /opt/mssql-tools18/bin/sqlcmd ...").
set -euo pipefail
cd "$(dirname "$0")/../.."
SQL_HOST="${SQL_HOST:-localhost,1433}"
API_DIR=backend/TerraNova.Api/bin/Release/net10.0
LOG_DIR="${LOG_DIR:-$(mktemp -d)}"; mkdir -p "$LOG_DIR"
PID=""

stop_api() { [ -n "$PID" ] && kill "$PID" 2>/dev/null && wait "$PID" 2>/dev/null || true; PID=""; }
trap stop_api EXIT

# start_api <database> <user> <password> <demo:true|false> <log name>
start_api() {
  stop_api
  ConnectionStrings__CadenaSql="Server=$SQL_HOST;Database=$1;User Id=$2;Password=$3;TrustServerCertificate=True;Encrypt=False" \
  Jwt__Clave="ci-only-signing-key-0123456789abcdef0123456789" \
  Demo__Habilitado="$4" Documentos__Carpeta="$LOG_DIR/docs-$1" \
  ASPNETCORE_ENVIRONMENT=Production ASPNETCORE_URLS=http://localhost:5160 \
    dotnet "$API_DIR/TerraNova.Api.dll" > "$LOG_DIR/$5.log" 2>&1 &
  PID=$!
  for _ in $(seq 1 120); do
    curl -sf -o /dev/null http://localhost:5160/api/Demo/Config && return 0
    kill -0 "$PID" 2>/dev/null || { cat "$LOG_DIR/$5.log"; return 1; }
    sleep 2
  done
  cat "$LOG_DIR/$5.log"; return 1
}

# SQL Server takes a while to accept connections after the container starts
for _ in $(seq 1 60); do $SQLCMD -Q "SELECT 1" > /dev/null 2>&1 && break; sleep 3; done

run() { echo "::group::$1"; python3 "tests/$1" ${2:-}; echo "::endgroup::"; }

# 1) Database that does not exist yet: the API creates it from master (local first run).
#    Each script registers advertisers and the limit is 5 per hour per IP, so the API restarts
#    between scripts (the limiter is in memory).
for t in api_fase2.py api_fase3.py api_fase4.py; do
  start_api TerraNovaCI sa "$SA_PASSWORD" false "${t%.py}"
  run "$t"
done
run api_demo.py --deshabilitada

# 2) Hosting scenario: empty database created by the panel, login that only owns it, demo on.
DB_PASS="Ci$(date +%s)!x"
$SQLCMD -Q "CREATE DATABASE TerraNovaCIDemo; CREATE LOGIN ciuser WITH PASSWORD='$DB_PASS';"
$SQLCMD -d TerraNovaCIDemo -Q "CREATE USER ciuser FOR LOGIN ciuser; ALTER ROLE db_owner ADD MEMBER ciuser;"
start_api TerraNovaCIDemo ciuser "$DB_PASS" true demo
run api_demo.py
echo "logs: $LOG_DIR"
