#!/bin/bash
# Two copies of the game play together: duo.sh, or duo.sh <world> [copy copy] for a later world
cd "$(dirname "$0")/.."; W=${1:-1}; L=${1:+-later $1}; X=${2:-a}; Y=${3:-b}; A=$(Tools/twin.sh $X); B=$(Tools/twin.sh $Y); mkdir -p Logs; M="$(pwd -W)/Temp/meet$W"; rm -rf Temp/meet$W; mkdir -p Temp/meet$W
"$A/Tools/play.sh" host -world 1 $L -meet "$M" > Logs/duo-host$W.txt & "$B/Tools/play.sh" guest -world 1 $L -meet "$M" > Logs/duo-guest$W.txt & wait; cat Logs/duo-host$W.txt Logs/duo-guest$W.txt | grep -v VBCS
