#!/bin/bash
set -uo pipefail
cd "$(dirname "$0")/.."
mkdir -p qa/results
failed=0
for service in usuarios departamentos incidencias anuncios bitacora; do
  echo "=== ms-$service ==="
  docker build --target builder -t "sige-test-$service" "ms-$service" && docker run --rm "sige-test-$service" npm test 2>&1 | tee "qa/results/unit-$service.log" || failed=1
done
# Uses SDK container; source is copied inside so no root-owned build outputs in working tree.
docker run --rm -v "$PWD/dotnet:/source:ro" mcr.microsoft.com/dotnet/sdk:8.0 sh -c 'cp -a /source /tmp/sige && cd /tmp/sige && dotnet test SigeBackend.sln --logger "console;verbosity=normal"' 2>&1 | tee qa/results/unit-dotnet.log || failed=1
exit "$failed"
