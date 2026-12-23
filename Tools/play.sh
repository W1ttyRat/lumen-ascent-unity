#!/bin/bash
# Lets the game play itself without a window and prints errors and the lines that matter. Usage: play.sh tour|bot [extra args]
cd "$(dirname "$0")/.."; mkdir -p Logs; L="Logs/check-$1.log"; M=$1; shift
"/d/Unity/Hub/Editor/6000.7.0f1/Editor/Unity.exe" -batchmode -force-d3d11 -projectPath "$(pwd -W)" -executeMethod Check.Run -check $M -logFile "$L" "$@"; echo "exit $?"
grep -aE "error CS|Shader error|LUMEN|FAILED" "$L" | awk '!s[$0]++' | cut -c1-330 | head -${LINES_MAX:-60}
