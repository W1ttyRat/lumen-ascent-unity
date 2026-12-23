#!/bin/bash
# Two copies of the game play together: duo.sh, or duo.sh <world> [copy copy] for a later world
cd "$(dirname "$0")/.."; W=${1:-1}; L=${1:+-later $1}; X=${2:-a}; Y=${3:-b}; A=$(Tools/twin.sh $X); B=$(Tools/twin.sh $Y); mkdir -p Logs; M="$(pwd -W)/Logs/meet$W"; rm -rf Logs/meet$W; mkdir -p Logs/meet$W
LINES_MAX=300 "$A/Tools/play.sh" host -world 1 $L -meet "$M" > Logs/duo-host$W.txt & LINES_MAX=300 "$B/Tools/play.sh" guest -world 1 $L -meet "$M" > Logs/duo-guest$W.txt & wait; cat Logs/duo-host$W.txt Logs/duo-guest$W.txt | grep -v VBCS
