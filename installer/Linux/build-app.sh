#!/bin/sh
set -eu
source_dir=$(CDPATH='' cd "$(dirname "$0")" && pwd)
target=${1:-"$source_dir/This Is The Police Languages"}
temporary=$(mktemp "$(dirname "$target")/.police-launcher.XXXXXX")
trap 'rm -f -- "$temporary"' EXIT
"${CC:-cc}" -std=c11 -O2 -Wall -Wextra -Werror -no-pie "$source_dir/launcher.c" -o "$temporary"
chmod 755 "$temporary"
mv -T -- "$temporary" "$target"
