"""Contact sheets of the venue previews. python -I contact_sheet.py <previews folder> <out main.png> [<out all.png>]"""
import os, sys, re
from PIL import Image, ImageDraw, ImageFont

ORDER = ["bc_folk_room", "bc_rock_pub", "bc_punk_basement", "bc_cellar_club", "bc_indie_bar", "bc_railway_arch",
         "bc_rock_club_small", "bc_black_box", "bc_metal_club", "bc_pop_club", "bc_ballroom", "bc_rock_club",
         "bc_academy", "bc_theatre", "bc_big_hall", "bc_festival"]
SHOTS = ["stage_far", "behind", "guitar", "crowd_side", "stage_high", "vocals_head"]


def font(size):
    for f in ("C:/Windows/Fonts/segoeui.ttf", "C:/Windows/Fonts/arial.ttf"):
        if os.path.exists(f):
            return ImageFont.truetype(f, size)
    return ImageFont.load_default()


def main():
    folder, out_main = sys.argv[1], sys.argv[2]
    out_all = sys.argv[3] if len(sys.argv) > 3 else None
    files = os.listdir(folder)
    ids = [v for v in ORDER if f"{v}_stage_far.png" in files]
    ids += sorted({re.sub(r"_stage_far\.png$", "", f) for f in files if f.endswith("_stage_far.png")} - set(ids))
    tw, th, lh, cols = 480, 270, 26, 4
    rows = (len(ids) + cols - 1) // cols
    sheet = Image.new("RGB", (cols * tw, rows * (th + lh)), (18, 18, 20))
    d = ImageDraw.Draw(sheet)
    f = font(17)
    for i, v in enumerate(ids):
        im = Image.open(os.path.join(folder, f"{v}_stage_far.png")).convert("RGB").resize((tw, th), Image.LANCZOS)
        x, y = (i % cols) * tw, (i // cols) * (th + lh)
        sheet.paste(im, (x, y))
        d.text((x + 6, y + th + 3), v, fill=(230, 230, 230), font=f)
    sheet.save(out_main)
    if out_all:
        tw2, th2 = 320, 180
        sheet = Image.new("RGB", (len(SHOTS) * tw2, len(ids) * (th2 + lh)), (18, 18, 20))
        d = ImageDraw.Draw(sheet)
        for r, v in enumerate(ids):
            for c, s in enumerate(SHOTS):
                p = os.path.join(folder, f"{v}_{s}.png")
                if os.path.exists(p):
                    sheet.paste(Image.open(p).convert("RGB").resize((tw2, th2), Image.LANCZOS), (c * tw2, r * (th2 + lh)))
            d.text((6, r * (th2 + lh) + th2 + 3), v, fill=(230, 230, 230), font=f)
        sheet.save(out_all)
    print(len(ids), "venues")


if __name__ == "__main__":
    main()
