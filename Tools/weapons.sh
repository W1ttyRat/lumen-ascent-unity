#!/bin/bash
# Photographs what every weapon of every class leaves behind, four classes at once. Pictures land in Shots/weapon-<kind>.png
cd "$(dirname "$0")/.."; mkdir -p Logs Shots
for p in a:dawnblade b:stoneheart c:starweaver d:lanternkeeper; do h=${p#*:}; t=$(Tools/twin.sh ${p%%:*}); rm -f "$t"/Shots/weapon-*; (timeout 200 bash "$t/Tools/play.sh" weapons -world 1 -hero $h > Logs/weapon-$h.txt; cp "$t"/Shots/weapon-* Shots/) & done; wait
grep -H "ERROR\|error\|DONE\|FAILED" Logs/weapon-*.txt | cut -c1-260
