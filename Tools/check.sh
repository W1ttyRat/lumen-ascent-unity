#!/bin/bash
# Type-checks the scripts in a few seconds with Unity's own compiler, without starting the editor.
cd "$(dirname "$0")/.."; E="/d/Unity/Hub/Editor/6000.7.0f1/Editor/Data"; R=$(ls -t $(find Library/Bee/artifacts -name "Assembly-CSharp.rsp") | head -1); C=$(find "$E" -name csc.dll | head -1); D=$(find "$E" -name dotnet.exe | head -1)
mkdir -p Temp; grep -v '^"\?Assets/\|^-out\|^-refout\|^/out\|^-analyzer\|^/analyzer\|^-additionalfile\|^/additionalfile' "$R" > Temp/check.rsp 2>/dev/null || { mkdir -p Temp; grep -v '^"\?Assets/\|^-out\|^-refout\|^/out\|analyzer\|additionalfile' "$R" > Temp/check.rsp; }
find Assets/Scripts -name "*.cs" | sed 's/.*/"&"/' >> Temp/check.rsp; echo '-out:"Temp/check.dll"' >> Temp/check.rsp
"$D" "$C" @Temp/check.rsp -nologo 2>&1 | grep -E "error" | sort -u | cut -c1-230 | head -${1:-40}; echo checked
