#!/bin/bash
# Editor lock for the shared StarForge Editor (enforced by .claude/hooks/editor_lock.py).
# lock.sh quiet [minutes]      quiet window: nothing compiles/plays/builds/commits except the owner
# lock.sh own <session_id> [minutes] [label]   give the Editor to one session (default 60 min)
# lock.sh clear | show
cd "$(dirname "$0")/.." || exit 1
mkdir -p Temp
case "$1" in
  quiet) m=${2:-60}; echo "quiet until $(( $(date +%s) + m*60 ))" > Temp/QUIET ;;
  own) [ -n "$2" ] || { echo "usage: lock.sh own <session_id> [minutes] [label]"; exit 1; }
       m=${3:-60}; echo "$2 $(( $(date +%s) + m*60 )) ${4:-}" > Temp/EDITOR_OWNER ;;
  clear) rm -f Temp/QUIET Temp/EDITOR_OWNER ;;
  show) for f in QUIET EDITOR_OWNER; do [ -f Temp/$f ] && echo "$f: $(cat Temp/$f)"; done; exit 0 ;;
  *) echo "usage: lock.sh quiet|own|clear|show"; exit 1 ;;
esac
bash "$0" show
