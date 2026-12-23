#!/bin/bash
# Checks all four classes at once, each in its own copy of the project. Usage: classes.sh; pictures land in each copy's Shots
cd "$(dirname "$0")/.."; mkdir -p Logs
for p in a:dawnblade b:stoneheart c:starweaver d:lanternkeeper; do h=${p#*:}; t=$(Tools/twin.sh ${p%%:*}); (LINES_MAX=300 timeout 500 bash "$t/Tools/play.sh" classes -hero $h > Logs/class-$h.txt) & done; wait
grep -h "ERROR\|WRONG\|error\|DONE\|FAILED" Logs/class-*.txt
