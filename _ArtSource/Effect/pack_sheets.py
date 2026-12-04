# 사용: python pack_sheets.py <frames 폴더> <시트 출력 폴더> [미리보기 출력 폴더]
# 프레임을 가로 COLUMNS 칸 격자로 붙인다. Unity 쪽은 칸 크기로 자른다.
import os, sys
from PIL import Image

COLUMNS = 4

frames_dir, out_dir = sys.argv[1], sys.argv[2]
preview_dir = sys.argv[3] if len(sys.argv) > 3 else None
os.makedirs(out_dir, exist_ok=True)
for name in sorted(os.listdir(frames_dir)):
    folder = os.path.join(frames_dir, name)
    if not os.path.isdir(folder):
        continue
    files = sorted(f for f in os.listdir(folder) if f.endswith(".png"))
    images = [Image.open(os.path.join(folder, f)).convert("RGBA") for f in files]
    w, h = images[0].size
    columns = min(COLUMNS, len(images))
    rows = (len(images) + columns - 1) // columns
    sheet = Image.new("RGBA", (w * columns, h * rows), (0, 0, 0, 0))
    for i, image in enumerate(images):
        sheet.paste(image, ((i % columns) * w, (i // columns) * h))
    sheet.save(os.path.join(out_dir, name + ".png"))
    print(name, len(images), w, columns, rows)
    if preview_dir:
        os.makedirs(preview_dir, exist_ok=True)
        back = Image.new("RGBA", sheet.size, (40, 44, 60, 255))
        back.alpha_composite(sheet)
        back.save(os.path.join(preview_dir, name + ".png"))
