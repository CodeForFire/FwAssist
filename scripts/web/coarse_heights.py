"""The heights of a Kartenpaket on a coarser grid, small enough for a phone's browser.

elevation.tif holds the DGM5, one height every 5 m, and is most of a pack: 90 MB of 120. The web app
unpacks a pack in the page's memory, which an iPhone does not give it. Four by four cells become
one of 20 m here, their mean, which is enough for the height differences along a Schlauchstrecke.

Reads and writes only the layout lagebuch-geodata's FORMAT.md fixes: a little-endian classic TIFF,
one Float32 band in 256 x 256 tiles, DEFLATE with the floating-point predictor, north up.
"""
import struct
import zlib

import numpy

FACTOR = 4
TILE = 256
# Heights are kept to 1/16 m: finer is noise in a mean over 20 m, and doubles the size.
STEP = 16
SIZES = {1: 1, 2: 1, 3: 2, 4: 4, 12: 8}
FORMATS = {1: "B", 3: "H", 4: "I", 12: "d"}
WIDTH, HEIGHT, OFFSETS, COUNTS, SCALE = 256, 257, 324, 325, 33550
EXPECTED = {258: 32, 259: 8, 277: 1, 317: 3, 322: TILE, 323: TILE, 339: 3}
# What describes the place and the value for "none", taken over as it is.
KEPT = (33922, 34735, 34736, 34737, 42113)


def read_tags(data):
    if data[:4] != b"II*\0":
        raise ValueError("elevation.tif is not a little-endian TIFF")
    start, = struct.unpack_from("<I", data, 4)
    count, = struct.unpack_from("<H", data, start)
    tags = {}
    for i in range(count):
        tag, kind, n, _ = struct.unpack_from("<HHII", data, start + 2 + 12 * i)
        if kind not in SIZES:
            continue
        at = start + 10 + 12 * i
        if SIZES[kind] * n > 4:
            at, = struct.unpack_from("<I", data, at)
        raw = data[at:at + SIZES[kind] * n]
        tags[tag] = (kind, raw if kind == 2 else struct.unpack(f"<{n}{FORMATS[kind]}", raw))
    return tags


def read_grid(data):
    tags = read_tags(data)
    for tag, value in EXPECTED.items():
        if tags[tag][1][0] not in ((8, 32946) if tag == 259 else (value,)):
            raise ValueError(f"elevation.tif: tag {tag} is {tags[tag][1][0]}, expected {value}")
    width, height = tags[WIDTH][1][0], tags[HEIGHT][1][0]
    across, down = -(-width // TILE), -(-height // TILE)
    none = float(tags[42113][1].rstrip(b"\0 "))
    grid = numpy.full((down * TILE, across * TILE), none, dtype="<f4")
    for i, (at, n) in enumerate(zip(tags[OFFSETS][1], tags[COUNTS][1], strict=True)):
        if n:
            rows = numpy.frombuffer(zlib.decompress(data[at:at + n]), numpy.uint8).reshape(TILE, 4 * TILE)
            planes = numpy.cumsum(rows, axis=1, dtype=numpy.uint8).reshape(TILE, 4, TILE)
            cells = planes[:, ::-1].transpose(0, 2, 1).copy().view("<f4")[:, :, 0]
            grid[i // across * TILE:(i // across + 1) * TILE, i % across * TILE:(i % across + 1) * TILE] = cells
    return tags, grid[:height, :width], none


def coarsen(grid, none, factor=FACTOR):
    """The mean of each block of cells that have a height; none where none of them has."""
    height, width = (-(-side // factor) for side in grid.shape)
    padded = numpy.full((height * factor, width * factor), none, dtype="<f4")
    padded[:grid.shape[0], :grid.shape[1]] = grid
    blocks = padded.reshape(height, factor, width, factor)
    known = blocks != none
    count = known.sum(axis=(1, 3))
    total = numpy.where(known, blocks, 0).sum(axis=(1, 3), dtype="f8")
    means = numpy.round(total / numpy.maximum(count, 1) * STEP) / STEP
    return numpy.where(count > 0, means, none).astype("<f4")


def write(tags, grid, none, factor=FACTOR):
    height, width = grid.shape
    across, down = -(-width // TILE), -(-height // TILE)
    padded = numpy.full((down * TILE, across * TILE), none, dtype="<f4")
    padded[:height, :width] = grid
    tiles = []
    for row in range(down):
        for column in range(across):
            cells = padded[row * TILE:(row + 1) * TILE, column * TILE:(column + 1) * TILE]
            planes = cells.copy().view(numpy.uint8).reshape(TILE, TILE, 4).transpose(0, 2, 1)[:, ::-1].reshape(TILE, 4 * TILE)
            tiles.append(zlib.compress(numpy.diff(planes, axis=1, prepend=numpy.uint8(0)).tobytes(), 9))

    scale = tuple(side * factor for side in tags[SCALE][1][:2]) + tags[SCALE][1][2:]
    out = {tag: (3, (value,)) for tag, value in EXPECTED.items()}
    out |= {WIDTH: (4, (width,)), HEIGHT: (4, (height,)), 262: (3, (1,)), 284: (3, (1,)), SCALE: (12, scale)}
    out |= {tag: tags[tag] for tag in KEPT if tag in tags}
    out |= {OFFSETS: (4, (0,) * len(tiles)), COUNTS: (4, tuple(len(t) for t in tiles))}
    packed = {tag: value if kind == 2 else struct.pack(f"<{len(value)}{FORMATS[kind]}", *value) for tag, (kind, value) in out.items()}

    # Header, directory, the values that do not fit into it, then the tiles.
    first = at = 8 + 2 + 12 * len(out) + 4
    places = {}
    for tag, raw in packed.items():
        if len(raw) > 4:
            places[tag] = at
            at += len(raw) + len(raw) % 2
    offsets = []
    for tile in tiles:
        offsets.append(at)
        at += len(tile)
    packed[OFFSETS] = struct.pack(f"<{len(offsets)}I", *offsets)

    directory = b""
    for tag in sorted(out):
        raw = packed[tag]
        kind = out[tag][0]
        directory += struct.pack("<HHI", tag, kind, len(raw) // SIZES[kind])
        directory += struct.pack("<I", places[tag]) if tag in places else raw.ljust(4, b"\0")
    values = b"".join(packed[tag].ljust(len(packed[tag]) + len(packed[tag]) % 2, b"\0") for tag in places)
    head = b"II*\0" + struct.pack("<IH", 8, len(out)) + directory + struct.pack("<I", 0)
    if len(head) != first:
        raise AssertionError("the directory is not where the offsets say")
    return head + values + b"".join(tiles)


def coarse(data):
    tags, grid, none = read_grid(data)
    return write(tags, coarsen(grid, none), none)


def self_test():
    """A plane with a hole, through write and read and coarser: heights, place and hole come out right."""
    none = -9999.0
    rows, columns = numpy.mgrid[0:530, 0:301]
    plane = (500 + columns * 0.5 + rows * 0.25).astype("<f4")
    plane[:8, :8] = none
    plane[8, 0] = none
    tags = {SCALE: (12, (5.0, 5.0, 0.0)), 33922: (12, (0.0, 0.0, 0.0, 660000.0, 5340000.0, 0.0)), 42113: (2, b"-9999\0")}
    read, grid, _ = read_grid(write(tags, plane, none, factor=1))
    assert (grid == plane).all()
    read, small, _ = read_grid(coarse(write(tags, plane, none, factor=1)))
    assert small.shape == (133, 76)
    assert read[SCALE][1][:2] == (20.0, 20.0) and read[33922] == tags[33922]
    assert (small[:2, :2] == none).all()
    assert abs(small[60, 50] - (500 + 201.5 * 0.5 + 241.5 * 0.25)) <= 1 / STEP
    # One cell of the block has no height: it is left out of the mean, not counted as -9999.
    assert abs(small[2, 0] - 503.3) < 0.2, small[2, 0]


if __name__ == "__main__":
    self_test()
    print("coarse_heights: self-test passed")
