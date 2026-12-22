#!/bin/bash
# Runs Unity without a window. Usage: tools/unity.sh <log name> <unity arguments...>
cd "$(dirname "$0")/.."; W="$(pwd -W)"; L=$1; shift; mkdir -p Logs
"${UNITY:-/c/Program Files/Unity/Hub/Editor/6000.7.1f1/Editor/Unity.exe}" -batchmode -projectPath "$W" -buildTarget Android -logFile "$W/Logs/$L.log" "$@" >/dev/null 2>&1; echo "$L exit $? $(date +%T)"
grep -E "error CS|Shader error|Exception:|\.uss.*(warning|error)|BuildFailed|Build Finished|\[Build\]|\[Setup\]" Logs/$L.log | sort -u | cut -c1-260 | head -40
