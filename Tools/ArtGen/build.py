import sys, os
sys.path.insert(0, os.path.dirname(__file__))
import core, importlib
for m in ("places", "stalls", "papercuts", "documents"):
    if os.path.exists(os.path.join(os.path.dirname(__file__), m + ".py")): importlib.import_module(m)
core.run(sys.argv[1] if len(sys.argv) > 1 else "")
