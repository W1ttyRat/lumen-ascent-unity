#!/bin/bash
# Runs one check in several worlds, three at a time, each in its own copy of the project. Usage: many.sh tour|bot 4 5 6 ...
cd "$(dirname "$0")/.."; M=$1; shift; mkdir -p Logs; Tools/twin.sh a > /dev/null & Tools/twin.sh b > /dev/null; wait; W=("$@"); H="$PWD"
lane() { for ((i = $1; i < ${#W[@]}; i += 3)); do "$2/Tools/play.sh" $M -world ${W[$i]} 2>&1 | grep -v VBCS > "$H/Logs/$M-w${W[$i]}.txt"; [ "$2" = "$H" ] || { mkdir -p "$H/Shots"; cp "$2"/Shots/w${W[$i]}-* "$H/Shots/" 2>/dev/null; }; done; }
lane 0 "$H" & lane 1 /d/Unity/LumenTwins/a & lane 2 /d/Unity/LumenTwins/b & wait; for w in "${W[@]}"; do echo "== $M world $w"; head -${LINES_MAX:-14} "Logs/$M-w$w.txt"; done
