#!/bin/bash
# Two copies of the game play together: duo.sh
cd "$(dirname "$0")/.."; A=$(Tools/twin.sh a); B=$(Tools/twin.sh b); M="$(pwd -W)/Temp/meet"; rm -rf Temp/meet; mkdir -p Temp/meet Logs
"$A/Tools/play.sh" host -world 1 -meet "$M" > Logs/duo-host.txt & "$B/Tools/play.sh" guest -world 1 -meet "$M" > Logs/duo-guest.txt & wait; cat Logs/duo-host.txt Logs/duo-guest.txt | grep -v VBCS
