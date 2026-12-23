#!/bin/bash
# Makes or refreshes a copy of the project next to it, so that several checks can run at the same time: twin.sh <name> prints its folder
cd "$(dirname "$0")/.."; T="/d/Unity/LumenTwins/$1"; mkdir -p "$T"; [ -d "$T/Library" ] || cp -r Library "$T/"
for d in Assets Packages ProjectSettings Tools; do robocopy "$(pwd -W)/$d" "$(cygpath -w "$T")\\$d" //MIR //NFL //NDL //NJH //NJS //NP //MT:16 > /dev/null; done; echo "$T"
