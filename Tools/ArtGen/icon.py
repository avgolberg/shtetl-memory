"""Program icon: the house and the paper rose from the main menu. Writes Assets/Sprites/Story/icon.png"""
import math
from PIL import Image, ImageDraw
N = 1024
im = Image.new("RGBA", (N, N), (0, 0, 0, 0)); d = ImageDraw.Draw(im)
d.rounded_rectangle((20, 20, N - 20, N - 20), 190, fill="#2f2233")
d.rounded_rectangle((70, 70, N - 70, N - 70), 150, fill="#f3dfae")
for k in range(12):  # the rose stands behind the roof like a sun
    a = k * math.pi / 6; x, y = 512 + 205 * math.cos(a), 330 + 205 * math.sin(a)
    d.ellipse((x - 52, y - 52, x + 52, y + 52), fill="#d99a4e")
d.ellipse((332, 150, 692, 510), fill="#d99a4e"); d.ellipse((392, 210, 632, 450), fill="#f3dfae")
d.polygon([(512, 270), (872, 610), (152, 610)], fill="#5a2620")
d.rectangle((235, 600, 789, 890), fill="#8a4a32")
for x in range(235, 789, 79): d.polygon([(x, 610), (x + 79, 610), (x + 40, 655)], fill="#f3dfae")
d.rounded_rectangle((440, 700, 584, 890), 72, fill="#ffde82"); d.rectangle((440, 780, 584, 890), fill="#ffde82")
for x in (290, 634): d.rectangle((x, 710, x + 100, 810), fill="#ffde82"); d.line((x + 50, 710, x + 50, 810), fill="#8a4a32", width=12); d.line((x, 760, x + 100, 760), fill="#8a4a32", width=12)
d.rectangle((150, 884, 874, 954), fill="#2f2233")
im.resize((512, 512), Image.LANCZOS).save("Assets/Sprites/Story/icon.png")
