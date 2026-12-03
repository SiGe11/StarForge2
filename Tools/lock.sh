#!/bin/bash
# Editor lock for the shared StarForge Editor (enforced by .claude/hooks/editor_lock.py).
# lock.sh quiet [minutes]      quiet window: nothing compiles/plays/builds/commits except the owner
# lock.sh own <session_id> [minutes] [label]   give the Editor to one session (default 60 min); refused while
#   another session's window is live (queue.py window queues for one; queue.py release ends your own)
# lock.sh clear [--force]      QUIET and your own window (queue.py release); --force also another session's (the user's call)
# lock.sh show
cd "$(dirname "$0")/.." || exit 1
mkdir -p Temp
case "$1" in
  quiet) m=${2:-60}; echo "quiet until $(( $(date +%s) + m*60 ))" > Temp/QUIET ;;
  own) [ -n "$2" ] || { echo "usage: lock.sh own <session_id> [minutes] [label]"; exit 1; }
       # compare-and-swap (Tools/queue.py own): refused while another session's window is live, a renewal passes
       python3 Tools/queue.py own "$2" "${3:-60}" ${4:+"$4"} || exit 1 ;;
  clear) rm -f Temp/QUIET
         if [ "$2" = "--force" ]; then rm -f Temp/EDITOR_OWNER
         else python3 Tools/queue.py release || { echo "lock.sh clear --force takes it away (the user's call)"; exit 1; }; fi ;;
  show) for f in QUIET EDITOR_OWNER; do [ -f Temp/$f ] && echo "$f: $(cat Temp/$f)"; done; exit 0 ;;
  *) echo "usage: lock.sh quiet|own|clear|show"; exit 1 ;;
esac
bash "$0" show
