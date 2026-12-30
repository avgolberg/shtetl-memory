import sys, os
sys.path.insert(0, os.path.dirname(__file__))
import core, importlib
# The painted pictures (paintings.py) replaced the drawings of places and stalls; "old" as second argument draws those again.
# documents.py also draws old evidence cards: name the file you want (for example "town_map").
if len(sys.argv) < 2: sys.exit("Say what to draw, for example: build.py menu_")
for m in ("papercuts", "documents") + (("places", "stalls") if "old" in sys.argv[2:] else ()):
    if os.path.exists(os.path.join(os.path.dirname(__file__), m + ".py")): importlib.import_module(m)
core.run(sys.argv[1] if len(sys.argv) > 1 else "")
