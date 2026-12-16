#!/usr/bin/env bash
set -euo pipefail
DIR="$(cd "$(dirname "$0")" && pwd)"
CSC="/c/Windows/Microsoft.NET/Framework64/v4.0.30319/csc.exe"
if [ ! -f "$CSC" ]; then
  CSC="/c/Windows/Microsoft.NET/Framework/v4.0.30319/csc.exe"
fi
if [ ! -f "$CSC" ]; then
  echo "Could not find the .NET Framework C# compiler (csc.exe)." >&2
  exit 1
fi

SRC=()
for f in "$DIR"/src/*.cs; do
  SRC+=("$(cygpath -w "$f")")
done

MSYS_NO_PATHCONV=1 "$CSC" -nologo -target:winexe -platform:anycpu -optimize+ -codepage:65001 \
  -r:System.dll -r:System.Core.dll -r:System.Drawing.dll -r:System.Windows.Forms.dll \
  -win32manifest:"$(cygpath -w "$DIR/app.manifest")" -win32icon:"$(cygpath -w "$DIR/assets/app.ico")" \
  -out:"$(cygpath -w "$DIR/FolderSizeExplorer.exe")" \
  "${SRC[@]}"

cp "$DIR/app.config" "$DIR/FolderSizeExplorer.exe.config"
echo "Built $DIR/FolderSizeExplorer.exe"
