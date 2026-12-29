// Optional maintainer tool. Supply the directory containing draw.mjs.
// All colors and dimensions are fictional. The desktop app uses the resulting PNGs offline.
import { pathToFileURL } from 'node:url';
import { resolve } from 'node:path';
import { spawnSync } from 'node:child_process';
import { writeFileSync } from 'node:fs';

const modules = process.argv[2];
if (!modules) throw Error('Supply a trusted local framing renderer directory');
const load = name => import(pathToFileURL(resolve(modules, name)));
const { drawFraming } = await load('draw.mjs');
const { DEFAULTS } = await load('defaults.mjs');
const designs = [
  ['Walnut', 'Ivory mat', 1.5, 4, ['#986548','#5A3522','#2D180F'], '#F5EEDD','#917554','Brass'],
  ['Black ash', 'Linen mat', 1, 3, ['#484749','#242526','#111313'], '#F7F6F2','#353B40','Graphite'],
  ['Natural oak', 'Navy mat', 1.5, 4.5, ['#E3BD81','#BA8958','#704721'], '#243C50','#EAD8B1','Sand'],
  ['White maple', 'Sage mat', 1.25, 3.5, ['#FFFCF3','#E7E3D6','#A19C8C'], '#A5BAB0','#FCF6EC','Pearl']
];

const raster = `
import sys, gi
gi.require_version('Rsvg','2.0')
from gi.repository import Rsvg
handle = Rsvg.Handle.new_from_data(sys.stdin.buffer.read())
handle.get_pixbuf().savev(sys.argv[1], "png", [], [])
`;
const samples = [];
for (const width of [20, 24, 28, 30]) {
  const height = width / 2;
  for (const [name, mat, rail, border, wood, outer, inner, trim] of designs) {
    const values = {
      ...DEFAULTS, framing_name: name, border, moulding_width: rail,
      wood_1: wood[0], wood_2: wood[1], wood_3: wood[2], texture: 'none',
      profile: name === 'Walnut' ? 'rounded-stepped' : 'modern-square',
      mat_count: '2', mat_1: outer, mat_2: inner, reveal_1: '0.22'
    };
    const svg = drawFraming({ values, iw: width, ih: height, imageHref: 'placeholder', fit: 'piece' });
    const image = svg.match(/<image [^>]*x="([\d.]+)" y="([\d.]+)" width="([\d.]+)" height="([\d.]+)"[^>]*\/>/);
    if (!image || +image[3] !== width * 10 || +image[4] !== height * 10)
      throw Error('Unexpected opening for ' + name);
    // Same art coordinates and scale for both sides, with room for the largest frame.
    const w = width + 12, h = height + 12;
    const stage = svg.replace(image[0], '').replace(/viewBox="[^"]+" width="[^"]+" height="[^"]+"/,
      `viewBox="${+image[1]-60} ${+image[2]-60} ${w*10} ${h*10}" width="${w*24}" height="${h*24}"`);
    const file = name.toLowerCase().replaceAll(' ', '-') + '-' + width + '.png';
    const result = spawnSync('python3', ['-c', raster, 'Desktop/Frames/' + file], { input: stage, timeout: 30000 });
    if (result.error || result.status !== 0) throw Error(result.stderr?.toString() || result.error);
    samples.push({ name, mat, width, height, rail, border, file, outer, inner, trim });
  }
}
writeFileSync('Desktop/Frames/index.json', JSON.stringify(samples, null, 2) + '\n');
