import os
from PIL import Image

SRC = r"C:\Users\Tysci\.gemini\antigravity\brain\bff3316a-003e-47a7-8d5c-25343830412b\.user_uploaded\media_1798406142794_f29df7f9.jpg"
OUT_DIR = r"c:\Users\Tysci\OneDrive\Documents\GOOGLE AI APPS\Gravebound\installer"
os.makedirs(OUT_DIR, exist_ok=True)

img = Image.open(SRC).convert("RGBA")
sizes = [(16, 16), (32, 32), (48, 48), (64, 64), (128, 128), (256, 256)]
img.save(os.path.join(OUT_DIR, "Gravebound.ico"), format="ICO", sizes=sizes)
img.resize((160, 160), Image.Resampling.LANCZOS).save(os.path.join(OUT_DIR, "banner.png"))
print("Generated Gravebound.ico and banner.png")
