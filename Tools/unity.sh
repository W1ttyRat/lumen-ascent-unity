#!/bin/bash
# Runs one editor method in batch mode and prints only errors and the lines that matter. Usage: unity.sh <Class.Method> [extra args]
cd "$(dirname "$0")/.."; M=$1; shift; L="Logs/$M.log"; mkdir -p Logs
"/d/Unity/Hub/Editor/6000.7.0f1/Editor/Unity.exe" -batchmode -force-d3d11 -projectPath "$(pwd -W)" -executeMethod $M -logFile "$L" -quit "$@"; echo "exit $?"
grep -aE "error CS|Shader error|Exception|LUMEN|DONE|FAILED|^  at .*Assets" "$L" | sort -u | cut -c1-260 | head -${LINES_MAX:-30}
