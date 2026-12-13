"""Converts the NASA source images (Tools/nasa_dl) into game textures + a procedural cloud map.
blender -b --factory-startup -P convert_space.py"""
import bpy, math, numpy as np
from mathutils import noise, Vector
SRC = "C:/Users/soula/VR_01/Tools/nasa_dl/"
DST = "C:/Users/soula/VR_01/Assets/DeadOrbit/Textures/"

def save(img, path, fmt, w, h):
    img.scale(w, h)
    img.filepath_raw = path
    img.file_format = fmt
    if fmt == 'JPEG':
        bpy.context.scene.render.image_settings.quality = 92
    img.save()

# Earth: NASA Blue Marble "land_shallow_topo" (public domain), 21600x10800 -> 4096x2048
e = bpy.data.images.load(SRC + "Land_shallow_topo_2048.jpg")
save(e, DST + "DO_EarthDay.jpg", 'JPEG', 4096, 2048)
print("earth ok")

# Stars: NASA SVS Deep Star Maps 2020 (public domain), HDR exr -> tonemapped 8-bit
s = bpy.data.images.load(SRC + "starmap_2020_4k.exr")
w, h = s.size
px = np.array(s.pixels[:], dtype=np.float32).reshape(h, w, 4)
rgb = px[:, :, :3] * 1.6
rgb = rgb / (1.0 + rgb)                       # Reinhard
rgb = np.power(np.clip(rgb, 0, 1), 1 / 2.2)
out = bpy.data.images.new("stars", w, h, alpha=False)
px[:, :, :3] = rgb
px[:, :, 3] = 1
out.pixels[:] = px.ravel()
out.filepath_raw = DST + "DO_StarMap.png"
out.file_format = 'PNG'
out.save()
print("stars ok", float(rgb.mean()))

# Clouds: fractal noise on the sphere (seamless), 2048x1024, white in alpha
W, H = 2048, 1024
cl = np.zeros((H, W), dtype=np.float32)
for y in range(H):
    lat = (y + 0.5) / H * math.pi - math.pi / 2
    cy, sy = math.cos(lat), math.sin(lat)
    band = 0.55 + 0.45 * abs(math.sin(lat * 3.0))     # storm belts and calmer subtropics
    row = cl[y]
    for x in range(W):
        lon = (x + 0.5) / W * 2 * math.pi
        p = Vector((cy * math.cos(lon), cy * math.sin(lon), sy)) * 3.2
        q = p + Vector(noise.noise_vector(p * 0.7)) * 0.9          # domain warp: swirls
        v = noise.fractal(q, 0.55, 2.1, 6, noise_basis='PERLIN_ORIGINAL')
        row[x] = v * band
c = np.clip((cl - 0.05) * 1.6, 0, 1) ** 1.3
img = bpy.data.images.new("clouds", W, H, alpha=True)
pix = np.ones((H, W, 4), dtype=np.float32)
pix[:, :, 3] = c
pix[:, :, 0] = pix[:, :, 1] = pix[:, :, 2] = c
img.pixels[:] = pix.ravel()
img.filepath_raw = DST + "DO_EarthClouds.png"
img.file_format = 'PNG'
img.save()
print("clouds ok", float(c.mean()))
