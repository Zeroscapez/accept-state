#!/usr/bin/env bash
set -euo pipefail
dest="unity/Assets/AcceptState/Validator"
mkdir -p "$dest"
find "$dest" -name '*.cs' -delete
cp src/AcceptState.Validator/*.cs "$dest/"
echo "Copied $(ls "$dest"/*.cs | wc -l) files to $dest"
