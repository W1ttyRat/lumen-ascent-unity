#!/bin/bash
# Films boss entrances and executions as sheets of small pictures, up to four at once. Usage: films.sh 1 2 3 dawnblade ...; a number is a world's boss, a name a class. Pictures land in Shots
cd "$(dirname "$0")/.."; mkdir -p Logs Shots; set -- $(echo "$@"); T=(a b c d); i=0
for x in "$@"; do c=${T[$i]}; i=$((i+1)); [ $i -gt 4 ] && { echo "four at most"; break; }; t=$(Tools/twin.sh $c); (case $x in [0-9]*) A="-world $x";; *) A="-world 1 -hero $x";; esac; rm -f "$t"/Shots/*film-*; timeout 200 bash "$t/Tools/play.sh" scenes $A > "Logs/film-$x.txt"; cp "$t"/Shots/*film-* Shots/) & done; wait
grep -H "ERROR\|error\|lasts\|executions\|DONE\|FAILED" Logs/film-*.txt | cut -c1-260
