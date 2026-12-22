// Converts the supplied 13 x 10 glyph cells to a dependency-free TrueType font.
const fs = require("node:fs");
const path = require("node:path");
const atlas = fs.readFileSync(path.join(__dirname, "pxfntfree10-atlas.txt"), "utf8").trim().split(/\r?\n/);
const rows = ["ABCDEFGHIJ", "KLMNOPQRST", "UVWXYZabcd", "efghijklmn", "opqrstuvwx", "yz01234567", "89"];
const glyphs = new Map();
for (let row = 0; row < rows.length; row++) {
    for (let column = 0; column < rows[row].length; column++) {
        const x = column * 13;
        glyphs.set(rows[row][column], atlas.slice(row * 10, row * 10 + 10).map(line => line.slice(x, x + 13)));
    }
}

// The supplied sheet has letters and digits only. Match its grid for punctuation.
const punctuation = {
    "!": "#/#/#/#/#/./#", '"': "#.#/#.#/#.#", "#": ".#.#./#####/.#.#./#####/.#.#.",
    "$": "..#../.####/#.#../.###./..#.#/####./..#..", "%": "##..#/##.#./..#../.#.##/#..##",
    "&": ".##../#..#./.##../#.#.#/#..#./.##.#", "'": "#/#/#", "(": ".#/##/#/#/#/##/.#",
    ")": "#./##/.#/.#/.#/##/#.", "*": "#.#/.#./#.#", "+": "..#../..#../#####/..#../..#..",
    ",": ".#/##/#.", "-": "####", ".": "##/##", "/": "....#/...#./...#./..#../.#.../.#.../#....",
    ":": "##/##/../##/##", ";": ".#/.#/../.#/##/#.", "<": "...#/..#./.#../#.../.#../..#./...#",
    "=": "#####/...../#####", ">": "#.../.#../..#./...#/..#./.#../#...",
    "?": ".###./#...#/....#/...#./..#../...../..#..", "@": ".###./#...#/#.###/#.#.#/#.###/#..../.####",
    "[": "###/#../#../#../#../#../###", "\\": "#..../.#.../.#.../..#../...#./...#./....#",
    "]": "###/..#/..#/..#/..#/..#/###", "^": "..#../.#.#./#...#", "_": "#####",
    "`": "#./.#", "{": "..#/.#./.#./#../.#./.#./..#", "|": "#/#/#/#/#/#/#",
    "}": "#../.#./.#./..#/.#./.#./#..", "~": ".##../#..##",
};
for (const [character, pattern] of Object.entries(punctuation)) {
    const pixels = pattern.split("/");
    const baseline = ".,_".includes(character) ? 8 : ":;".includes(character) ? 7 : 6;
    const top = "'\"`^".includes(character) ? 0 : baseline - pixels.length + 1;
    const cell = Array(10).fill("");
    for (let i = 0; i < pixels.length; i++) cell[top + i] = pixels[i];
    glyphs.set(character, cell);
}
glyphs.set(" ", Array(10).fill(""));

const units = 100;
const align4 = length => (length + 3) & ~3;
const buf = length => Buffer.alloc(length);
const u16 = (data, offset, value) => data.writeUInt16BE(value & 0xffff, offset);
const s16 = (data, offset, value) => data.writeInt16BE(value, offset);
const u32 = (data, offset, value) => data.writeUInt32BE(value >>> 0, offset);
const checksum = data => {
    let sum = 0;
    for (let i = 0; i < data.length; i += 4) sum = (sum + data.readUInt32BE(i)) >>> 0;
    return sum;
};
function pad(data) {
    const result = buf(align4(data.length));
    data.copy(result);
    return result;
}

function makeGlyph(cell) {
    const rectangles = [];
    for (let y = 0; y < cell.length; y++) {
        for (const run of (cell[y] || "").matchAll(/#+/g))
            rectangles.push([run.index, 7 - y, run.index + run[0].length, 8 - y]);
    }
    if (!rectangles.length) return { data: buf(0), advance: 400, width: 0, contours: 0 };
    const left = Math.min(...rectangles.map(box => box[0]));
    const right = Math.max(...rectangles.map(box => box[2]));
    const bottom = Math.min(...rectangles.map(box => box[1]));
    const top = Math.max(...rectangles.map(box => box[3]));
    const points = [];
    for (const [x0, y0, x1, y1] of rectangles)
        for (const [x, y] of [[x0,y0],[x0,y1],[x1,y1],[x1,y0]]) points.push([(x-left)*units, y*units]);

    const data = buf(12 + rectangles.length * 2 + points.length * 5);
    s16(data, 0, rectangles.length);
    s16(data, 4, bottom * units);
    s16(data, 6, (right - left) * units);
    s16(data, 8, top * units);
    for (let i = 0; i < rectangles.length; i++) u16(data, 10 + i * 2, i * 4 + 3);
    let offset = 12 + rectangles.length * 2;
    for (let i = 0; i < points.length; i++) data[offset++] = 1;
    for (let axis = 0; axis < 2; axis++) {
        let previous = 0;
        for (const point of points) {
            s16(data, offset, point[axis] - previous);
            previous = point[axis];
            offset += 2;
        }
    }
    return { data: pad(data), advance: (right-left+1)*units, width: (right-left)*units, contours: rectangles.length };
}

const missing = ["#####", "#...#", "#...#", "#...#", "#...#", "#...#", "#####"];
const ordered = [makeGlyph(missing)];
for (let code = 32; code <= 126; code++) ordered.push(makeGlyph(glyphs.get(String.fromCharCode(code)) || missing));
const tables = {};
tables.glyf = Buffer.concat(ordered.map(glyph => glyph.data));
tables.loca = buf((ordered.length + 1) * 4);
tables.hmtx = buf(ordered.length * 4);
let position = 0;
for (let i = 0; i < ordered.length; i++) {
    u32(tables.loca, i * 4, position);
    u16(tables.hmtx, i * 4, ordered[i].advance);
    position += ordered[i].data.length;
}
u32(tables.loca, ordered.length * 4, position);

const head = tables.head = buf(54);
u32(head, 0, 0x10000); u32(head, 4, 0x10000); u32(head, 12, 0x5f0f3cf5);
u16(head, 16, 3); u16(head, 18, 1000);
s16(head, 38, -200); s16(head, 40, 1300); s16(head, 42, 800);
u16(head, 46, 8); s16(head, 48, 2); s16(head, 50, 1);
const hhea = tables.hhea = buf(36);
u32(hhea, 0, 0x10000); s16(hhea, 4, 800); s16(hhea, 6, -200); s16(hhea, 8, 100);
u16(hhea, 10, Math.max(...ordered.map(glyph => glyph.advance))); s16(hhea, 16, 1300); s16(hhea, 18, 1);
u16(hhea, 34, ordered.length);
const maxp = tables.maxp = buf(32);
u32(maxp, 0, 0x10000); u16(maxp, 4, ordered.length);
u16(maxp, 6, Math.max(...ordered.map(glyph => glyph.contours * 4)));
u16(maxp, 8, Math.max(...ordered.map(glyph => glyph.contours))); u16(maxp, 14, 1);
const os2 = tables["OS/2"] = buf(78);
s16(os2, 2, 620); u16(os2, 4, 400); u16(os2, 6, 5);
u32(os2, 42, 1); os2.write("NLCT", 58, "ascii"); u16(os2, 62, 0x40);
u16(os2, 64, 32); u16(os2, 66, 126); s16(os2, 68, 800); s16(os2, 70, -200);
s16(os2, 72, 100); u16(os2, 74, 800); u16(os2, 76, 200);
tables.post = buf(32);
u32(tables.post, 0, 0x30000);

const cmap = tables.cmap = buf(44);
u16(cmap, 2, 1); u16(cmap, 4, 3); u16(cmap, 6, 1); u32(cmap, 8, 12);
u16(cmap, 12, 4); u16(cmap, 14, 32); u16(cmap, 18, 4); u16(cmap, 20, 4);
u16(cmap, 22, 1); u16(cmap, 26, 126); u16(cmap, 28, 0xffff);
u16(cmap, 32, 32); u16(cmap, 34, 0xffff); s16(cmap, 36, -31); s16(cmap, 38, 1);

const names = [[1, "Casino Pixel"], [2, "Regular"], [3, "NinelifeCat-CasinoPixel"],
    [4, "Casino Pixel Regular"], [5, "Version 1.0"], [6, "CasinoPixel-Regular"]];
const nameBytes = names.map(([, value]) => Buffer.from(value, "utf16le").swap16());
const nameHeader = 6 + names.length * 12;
const name = tables.name = buf(nameHeader + nameBytes.reduce((sum, value) => sum + value.length, 0));
u16(name, 2, names.length); u16(name, 4, nameHeader);
let nameOffset = 0;
for (let i = 0; i < names.length; i++) {
    const index = 6 + i * 12;
    u16(name, index, 3); u16(name, index + 2, 1); u16(name, index + 4, 0x409);
    u16(name, index + 6, names[i][0]); u16(name, index + 8, nameBytes[i].length); u16(name, index + 10, nameOffset);
    nameBytes[i].copy(name, nameHeader + nameOffset);
    nameOffset += nameBytes[i].length;
}

const tags = Object.keys(tables).sort();
const searchPower = 2 ** Math.floor(Math.log2(tags.length));
const header = buf(12 + tags.length * 16);
u32(header, 0, 0x10000); u16(header, 4, tags.length); u16(header, 6, searchPower * 16);
u16(header, 8, Math.log2(searchPower)); u16(header, 10, (tags.length - searchPower) * 16);
let tableOffset = header.length;
let headOffset = 0;
const body = tags.map((tag, index) => {
    const record = 12 + index * 16;
    const data = pad(tables[tag]);
    header.write(tag, record, "ascii");
    u32(header, record + 4, checksum(data));
    u32(header, record + 8, tableOffset);
    u32(header, record + 12, tables[tag].length);
    if (tag === "head") headOffset = tableOffset;
    tableOffset += data.length;
    return data;
});
const font = Buffer.concat([header, ...body]);
u32(font, headOffset + 8, (0xb1b0afba - checksum(font)) >>> 0);
const output = path.join(__dirname, "../Assets/Resources/CasinoPixel.ttf");
fs.writeFileSync(output, font);
console.log(`Built ${ordered.length - 1} characters: ${output}`);
