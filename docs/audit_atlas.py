"""Read-only audit of the Zenith God pose, opening and ending atlases. Python 3.10+."""
from pathlib import Path
from struct import unpack_from, iter_unpack, calcsize
from itertools import groupby

ROOT = Path(__file__).resolve().parents[1] / 'Remnant' / 'Sanctum'


def require(ok, message):
    if not ok:
        raise ValueError(message)


def timeline(intro):
    name, header, part = ('Arrival/Rise.bin', '<I6H', 12) if intro else ('Farewell/Fall.bin', '<I7H', 14)
    data = (ROOT / name).read_bytes()
    values = unpack_from(header, data)
    n = calcsize(header)
    if intro:
        signature, frames, _, _, pages, count, step = values
        require(signature == 0x32425A50 and step == 2, name)
    else:
        signature, win, loss, short, step, pages, count, width = values
        require(signature == 0x33425A50 and step == 2 and width == part, name)
        frames = (win + loss + short) // step
    rects = [unpack_from('<B4H', data, n + j*9) for j in range(count)]
    n += 9 * count
    seen, first, peak, refs = set(), {}, 0, 0
    for frame in range(frames):
        size, = unpack_from('<H', data, n)
        n += 2
        active = set()
        for _ in range(size):
            tile, = unpack_from('<H', data, n)
            n += part
            seen.add(tile)
            page = rects[tile][0]
            first.setdefault(page, frame)
            active.add(page)
        peak = max(len(active), peak)
        refs += size
    require(n == len(data) and len(seen) == count and set(first) == set(range(pages)), name)
    print(name, 'references', refs, 'peak pages', peak, 'first frame by page', [first[i] for i in range(pages)])
    return ('Arrival/Sheet' if intro else 'Farewell/Fall'), pages, frames, rects


def audit(prefix, count, frames, rects):
    sizes = []
    for i in range(count):
        with (ROOT / f'{prefix}{i}.png').open('rb') as f:
            header = f.read(24)
        require(header[:8] == b'\x89PNG\r\n\x1a\n' and header[12:16] == b'IHDR', prefix)
        sizes.append(unpack_from('>II', header, 16))
    require({r[0] for r in rects} == set(range(count)), 'unexpected or unused page')
    allocated = 0
    for p, page in groupby(sorted(rects), key=lambda r: r[0]):
        active = []
        width, height = sizes[p]
        for _, x, y, w, h in page:
            require(w > 0 and h > 0 and 0 <= x <= width-w and 0 <= y <= height-h, 'bounds')
            active = [(right, a, b) for right, a, b in active if right > x]
            require(all(y >= b or y+h <= a for _, a, b in active), f'overlap {prefix}{p} {x} {y}')
            active.append((x+w, y, y+h))
            allocated += w*h
    area = sum(w*h for w, h in sizes)
    print(f'{prefix} / {count} pages / {frames} frames / {len(rects)} regions / {allocated}/{area} px / '
          f'{allocated/area:.2%} / {(area-allocated)/262144:.2f} MiB outside regions')
    return area, allocated


if __name__ == '__main__':
    poses = [row[:5] for row in iter_unpack('<15h', (ROOT/'Poses.bin').read_bytes())]
    require(len(poses) == 1335, 'pose count')
    results = [audit('Pose', 8, len(poses), poses), audit(*timeline(True)), audit(*timeline(False))]
    total, used = map(sum, zip(*results))
    print(f'PASS {total/262144:.2f} MiB RGBA, {(total-used)/262144:.2f} MiB outside regions. '
          'Geometric ceiling only. No texture data has been changed.')
