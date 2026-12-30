"""Build the continuous mammal surfaces. Run with Python, NumPy and scikit-image."""
from pathlib import Path
import struct

import numpy as np
from skimage.measure import marching_cubes


# Body half-length, breadth, shoulder height at joint, chest depth, skull center,
# skull radius, lower leg radius, and lower jaw length relative to the skull.
FORMS = {
    "cow": (1.02, .375, 1.10, .425, 1.19, 1.38, .231, .072, 1.50),
    "sheep": (.63, .253, .68, .284, .763, .989, .147, .042, 1.33),
    "horse": (1.01, .345, 1.25, .398, 1.21, 1.95, .212, .061, 1.76),
    "lion": (.91, .278, .824, .306, 1.06, 1.114, .235, .072, .91),
    "tiger": (1.00, .297, .845, .326, 1.136, 1.13, .247, .083, .89),
    "bear": (.963, .416, .876, .431, 1.02, 1.006, .216, .12, 1.43),
    "giraffe": (1.105, .43, 2.26, .522, 1.422, 4.39, .265, .091, 1.73),
    "sika": (.727, .226, .913, .256, .904, 1.35, .148, .041, 1.50),
    "leopard": (.775, .201, .639, .231, .884, .826, .171, .052, .94),
    "fox": (.377, .105, .299, .126, .402, .399, .093, .026, 1.51),
    "rabbit": (.204, .096, .14, .107, .191, .235, .074, .022, 1.02),
}


class Volume:
    def __init__(self, length, top, bounds=None):
        self.step = length / 65
        self.origin = np.array([-1.40 * length, -.075 * length, -.75 * length])
        high = np.array([2.36 * length, top + length * .77, .75 * length])
        if bounds is not None:
            self.origin, high = np.asarray(bounds)
        self.field = np.full(np.ceil((high - self.origin) / self.step).astype(int), 10., np.float32)

    def ellipsoid(self, center, radii, blend, angle=0.):
        self.segment(center, center, radii, radii, blend, angle)

    def segment(self, start, end, radius_a, radius_b, blend, angle=0.):
        a = np.asarray(start)
        b = np.asarray(end)
        ra = np.broadcast_to(radius_a, 3)
        rb = np.broadcast_to(radius_b, 3)
        margin = np.maximum(ra, rb)
        if angle:
            margin = np.repeat(margin.max(), 3)
        margin = margin * (1 + blend / min(ra.min(), rb.min())) + 2 * self.step
        low = (np.minimum(a, b) - margin - self.origin) / self.step
        high = (np.maximum(a, b) + margin - self.origin) / self.step
        region = tuple(slice(max(int(lo), 0), min(int(hi) + 1, size))
                       for lo, hi, size in zip(low, high, self.field.shape))
        x, y, z = [i.astype(np.float32) * self.step + offset
                   for i, offset in zip(np.ogrid[region], self.origin - a)]
        axis = b - a
        t = 0
        if axis @ axis > 0:
            t = np.clip((x * axis[0] + y * axis[1] + z * axis[2]) / (axis @ axis), 0, 1)
        if angle:
            c = np.cos(angle)
            s = np.sin(angle)
            x, y = x * c + y * s, y * c - x * s
        d2 = 0
        for u, v, r, dr in zip((x, y, z), axis, ra, rb - ra):
            d2 = d2 + ((u - v * t) / (r + t * dr)) ** 2
        distance = (np.sqrt(d2) - 1) * (ra.min() + t * (rb.min() - ra.min()))
        old = self.field[region]
        soft = np.maximum(blend - abs(old - distance), 0)
        old[:] = np.minimum(old, distance) - soft * soft / (4 * blend)

    def write(self, stream):
        points, faces, normals, _ = marching_cubes(self.field, level=0, allow_degenerate=False)
        # Merge samples in small cells while retaining the original field gradients.
        cells = np.rint(points / 1.54).astype(int)
        _, ids = np.unique(cells, axis=0, return_inverse=True)
        ids = ids.ravel()
        count = np.bincount(ids)[:, None]

        def average(values):
            return np.stack([np.bincount(ids, v) for v in values.T], axis=1) / count

        p = average(points) * self.step + self.origin
        n = -average(normals)
        n /= np.maximum(1e-6, np.linalg.norm(n, axis=1, keepdims=True))
        triangles = ids[faces]
        a, b, c = triangles.T
        triangles = triangles[(a != b) & (b != c) & (c != a)]
        a, b, c = triangles.T
        outward = np.cross(p[c] - p[a], p[b] - p[a])
        flipped = np.sum(outward * n[a], axis=1) < 0
        triangles[flipped] = triangles[flipped, ::-1]
        stream.write(struct.pack("<ii", len(p), triangles.size))
        stream.write(np.column_stack((p, n)).astype("<f4").tobytes())
        stream.write(triangles.astype("<i4").tobytes())


def sculpt(kind, spec, stream):
    length, w, h, d, hx, hy, r, leg, nose = spec
    v = Volume(length, hy)
    oval = v.ellipsoid
    link = v.segment
    cat = kind in ("tiger", "lion", "leopard", "cat", "panda", "red_panda")
    hoof = kind in ("horse", "cow", "sheep", "giraffe", "sika")
    hare = kind == "rabbit"
    tall = kind == "giraffe"
    blend = w * .34
    # Deep rib cage, tucked flank, rounded hindquarters and spinal ridge.
    oval((.21 * length, h, 0), (.665 * length, d, w), blend)
    oval((-.265 * length, h + .077 * d, 0), (.596 * length, d * (.79 if cat else .91), w * .84), blend)
    oval((-.648 * length, h + d * (.15 if hare else .015), 0), (.36 * length, d, w * .98), blend)
    shoulder = (.612 * length, h + (.43 if tall else .14) * d, 0)
    oval(shoulder, (.343 * length, d * .96, w * .958), blend, .12)
    if kind == "bear":
        oval((.395 * length, h + d * .68, 0), (.44 * length, d * .61, w * .9), blend)
    if kind == "cow":
        oval((-.164, h - .108, 0), (.62, .388, .405), .098)
    # Neck tapers towards the poll, with a shallow curve behind the jaw.
    head = (hx, hy, 0)
    base = np.array(shoulder)
    middle = base * .48 + np.array(head) * .52
    middle[0] -= .087 * length if hoof else 0
    middle[1] += d * .10
    poll = (hx - r * .38, hy + r * .01, 0)
    thickness = .84 if tall else .74 if hoof else .81
    link(base, middle, w * thickness, w * .61, blend)
    link(middle, poll, w * .61, r * .66, blend * .61)
    oval(head, (r * .974, r * (.997 if cat else .813), r * (.995 if cat else .73)), r * .32, -.12)
    drop = .96 if kind == "horse" else .56 if hoof else .31
    end = (hx + nose * r, hy - drop * r, 0)
    breadth = .32 if kind == "fox" else .45 if cat else .40
    link((hx + .26 * r, hy - .12 * r, 0), end, (.60*r, .6*r, .62*r),
         (.25*r, .303*r, breadth*r), .21*r)
    oval((hx + .77 * nose * r, hy - (.83 * drop + .255) * r, 0),
         (.53 * nose * r, .246 * r, breadth * .94 * r), .1 * r, -.27 if hoof else -.12)
    for sign in (-1, 1):
        oval((hx + .27*r, hy - .23*r, sign*.449*r), (.54*r, .42*r, .32*r), r*.15)
        oval((hx + .56*r, hy + .204*r, sign*.526*r), (.32*r, .174*r, .202*r), r*.137, .09)
        if cat:
            oval((hx + .88*r, hy - .45*r, sign*.32*r), (.39*r, .308*r, .32*r), r*.12)
        for rear in (False, True):
            x = (-.635 if rear else .624) * length
            z = sign * w * (.625 if rear else .584)
            top = (x, h + d * .06, z * .78)
            stifle = (x + (.153 if rear else -.065) * length, h * .652, z)
            hock = (x + (-.115 if rear else .019) * length, h * .372, z)
            ankle = (x + (-.072 if rear else .018) * length, leg * 1.53, z)
            upper = w * (.60 if rear else .49)
            oval((x, h - .074 * d, z * .77), (.236 * length, .91 * d, w * .51), w*.26)
            link(top, stifle, upper, leg * (1.51 if rear else 1.22), leg * .59)
            link(stifle, hock, leg * 1.23, leg * .78, leg * .42)
            link(hock, ankle, leg * .77, leg * .59, leg * .28)
            foot = (ankle[0] + .46*leg, leg*.653, z)
            link(ankle, foot, leg*.59, leg*.69, leg*.19)
            if not hoof:
                oval(foot, (leg*1.35, leg*.65, leg*.96), leg*.16)
    stream.write(struct.pack("<9f", *spec))
    v.write(stream)


if __name__ == "__main__":
    target = Path(__file__).resolve().parents[1] / "Assets" / "Mammals.bin"
    with target.open("wb") as output:
        for species, dimensions in FORMS.items():
            sculpt(species, dimensions, output)
            print(species, output.tell(), flush=True)
