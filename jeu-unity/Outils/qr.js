// Encodeur QR minimal (mode octet, version 3-L, 1 bloc) + auto-vérifications.
// Usage : node qr.js "<texte>"  -> écrit qr_matrix.txt (lignes de 0/1) et qr.svg
const fs = require('fs');
const path = require('path');
const text = process.argv[2];
const out = __dirname;

// ---------- GF(256), polynôme 0x11D ----------
function gfMul(x, y) { let z = 0; for (let i = 7; i >= 0; i--) { z = (z << 1) ^ ((z >>> 7) * 0x11D); z ^= ((y >>> i) & 1) * x; } return z & 0xFF; }
function rsDivisor(deg) {
  const r = new Array(deg).fill(0); r[deg - 1] = 1; let root = 1;
  for (let i = 0; i < deg; i++) {
    for (let j = 0; j < r.length; j++) { r[j] = gfMul(r[j], root); if (j + 1 < r.length) r[j] ^= r[j + 1]; }
    root = gfMul(root, 0x02);
  }
  return r;
}
function rsRemainder(data, div) {
  const r = div.map(() => 0);
  for (const b of data) { const f = b ^ r.shift(); r.push(0); div.forEach((c, i) => r[i] ^= gfMul(c, f)); }
  return r;
}
function assertEq(a, b, what) { const sa = JSON.stringify(a), sb = JSON.stringify(b); if (sa !== sb) { console.error('ÉCHEC ' + what + '\n  obtenu ' + sa + '\n  attendu ' + sb); process.exit(1); } console.log('ok  ' + what); }

// Vecteurs de référence : ISO/IEC 18004 annexe I ("01234567", 1-M) et l'exemple "HELLO WORLD" 1-M
assertEq(rsRemainder([16, 32, 12, 86, 97, 128, 236, 17, 236, 17, 236, 17, 236, 17, 236, 17], rsDivisor(10)), [165, 36, 212, 193, 237, 54, 199, 135, 44, 85], 'RS 01234567 1-M');
assertEq(rsRemainder([32, 91, 11, 120, 209, 114, 220, 77, 67, 64, 236, 17, 236, 17, 236, 17], rsDivisor(10)), [196, 35, 39, 119, 235, 215, 231, 226, 93, 23], 'RS HELLO WORLD 1-M');

// ---------- format (ECL + masque) ----------
const ECL_BITS = { L: 1, M: 0, Q: 3, H: 2 };
function formatBits(ecl, mask) {
  const data = (ECL_BITS[ecl] << 3) | mask; let rem = data;
  for (let i = 0; i < 10; i++) rem = (rem << 1) ^ ((rem >>> 9) * 0x537);
  return ((data << 10) | rem) ^ 0x5412;
}
const bin15 = v => v.toString(2).padStart(15, '0');
assertEq(bin15(formatBits('L', 0)), '111011111000100', 'format L/0');
assertEq(bin15(formatBits('M', 0)), '101010000010010', 'format M/0');
assertEq(bin15(formatBits('H', 7)), '000100000111011', 'format H/7'); assertEq(bin15(formatBits('H', 1)), '001001110111110', 'format H/1');

// ---------- encodage ----------
const VER = 3, SIZE = VER * 4 + 17, ECL = 'L', DATA_CW = 55, ECC_CW = 15, ALIGN = [6, 22];
const bytes = [...Buffer.from(text, 'utf8')];
const bits = [];
const put = (v, n) => { for (let i = n - 1; i >= 0; i--) bits.push((v >>> i) & 1); };
put(4, 4); put(bytes.length, 8); bytes.forEach(b => put(b, 8));
const cap = DATA_CW * 8;
if (bits.length > cap) { console.error('trop long pour 3-L : ' + bits.length + ' bits > ' + cap); process.exit(1); }
put(0, Math.min(4, cap - bits.length)); put(0, (8 - bits.length % 8) % 8);
for (let p = 0xEC; bits.length < cap; p ^= 0xEC ^ 0x11) put(p, 8);
const data = []; for (let i = 0; i < bits.length; i += 8) { let v = 0; for (let j = 0; j < 8; j++) v = (v << 1) | bits[i + j]; data.push(v); }
const codewords = data.concat(rsRemainder(data, rsDivisor(ECC_CW)));

// ---------- matrice ----------
const mod = [...Array(SIZE)].map(() => Array(SIZE).fill(false));
const fn = [...Array(SIZE)].map(() => Array(SIZE).fill(false));
const setF = (x, y, d) => { mod[y][x] = d; fn[y][x] = true; };
for (let i = 0; i < SIZE; i++) { setF(6, i, i % 2 === 0); setF(i, 6, i % 2 === 0); }
function finder(cx, cy) {
  for (let dy = -4; dy <= 4; dy++) for (let dx = -4; dx <= 4; dx++) {
    const d = Math.max(Math.abs(dx), Math.abs(dy)), x = cx + dx, y = cy + dy;
    if (x >= 0 && x < SIZE && y >= 0 && y < SIZE) setF(x, y, d !== 2 && d !== 4);
  }
}
finder(3, 3); finder(SIZE - 4, 3); finder(3, SIZE - 4);
for (const ay of ALIGN) for (const ax of ALIGN) {
  if ((ax === 6 && ay === 6) || (ax === 6 && ay === ALIGN[ALIGN.length - 1]) || (ay === 6 && ax === ALIGN[ALIGN.length - 1])) continue;
  for (let dy = -2; dy <= 2; dy++) for (let dx = -2; dx <= 2; dx++) setF(ax + dx, ay + dy, Math.max(Math.abs(dx), Math.abs(dy)) !== 1);
}
function drawFormat(mask) {
  const b = formatBits(ECL, mask), bit = i => ((b >>> i) & 1) === 1;
  for (let i = 0; i <= 5; i++) setF(8, i, bit(i));
  setF(8, 7, bit(6)); setF(8, 8, bit(7)); setF(7, 8, bit(8));
  for (let i = 9; i < 15; i++) setF(14 - i, 8, bit(i));
  for (let i = 0; i < 8; i++) setF(SIZE - 1 - i, 8, bit(i));
  for (let i = 8; i < 15; i++) setF(8, SIZE - 15 + i, bit(i));
  setF(8, SIZE - 8, true);
}
drawFormat(0); // réserve les zones de format
let bi = 0;
for (let right = SIZE - 1; right >= 1; right -= 2) {
  if (right === 6) right = 5;
  for (let v = 0; v < SIZE; v++) for (let j = 0; j < 2; j++) {
    const x = right - j, up = ((right + 1) & 2) === 0, y = up ? SIZE - 1 - v : v;
    if (!fn[y][x] && bi < codewords.length * 8) { mod[y][x] = ((codewords[bi >>> 3] >>> (7 - (bi & 7))) & 1) === 1; bi++; }
  }
}
const MASKS = [(x, y) => (x + y) % 2 === 0, (x, y) => y % 2 === 0, (x, y) => x % 3 === 0, (x, y) => (x + y) % 3 === 0,
  (x, y) => (Math.floor(x / 3) + Math.floor(y / 2)) % 2 === 0, (x, y) => x * y % 2 + x * y % 3 === 0,
  (x, y) => (x * y % 2 + x * y % 3) % 2 === 0, (x, y) => ((x + y) % 2 + x * y % 3) % 2 === 0];
function applyMask(m) { for (let y = 0; y < SIZE; y++) for (let x = 0; x < SIZE; x++) if (!fn[y][x] && MASKS[m](x, y)) mod[y][x] = !mod[y][x]; }
function penalty() {
  let p = 0;
  const lines = [];
  for (let i = 0; i < SIZE; i++) { lines.push(mod[i].slice()); lines.push(mod.map(r => r[i])); }
  for (const l of lines) {
    let run = 1;
    for (let i = 1; i <= SIZE; i++) { if (i < SIZE && l[i] === l[i - 1]) run++; else { if (run >= 5) p += run - 2; run = 1; } }
    const s = l.map(b => b ? '1' : '0').join('');
    for (const pat of ['10111010000', '00001011101']) { let k = s.indexOf(pat); while (k >= 0) { p += 40; k = s.indexOf(pat, k + 1); } }
  }
  for (let y = 0; y < SIZE - 1; y++) for (let x = 0; x < SIZE - 1; x++) { const c = mod[y][x]; if (c === mod[y][x + 1] && c === mod[y + 1][x] && c === mod[y + 1][x + 1]) p += 3; }
  const dark = mod.flat().filter(Boolean).length, tot = SIZE * SIZE;
  p += Math.floor(Math.abs(dark * 20 - tot * 10) / tot) * 10;
  return p;
}
let best = -1, bestP = Infinity;
for (let m = 0; m < 8; m++) { applyMask(m); drawFormat(m); const p = penalty(); if (p < bestP) { bestP = p; best = m; } applyMask(m); }
applyMask(best); drawFormat(best);
console.log('masque choisi ' + best + ' (pénalité ' + bestP + ')');

// ---------- relecture indépendante ----------
// 1) format : on lit la 1re copie et on cherche le code le plus proche parmi les 32
let fb = 0; const rd = (x, y) => mod[y][x] ? 1 : 0;
const fpos = [[8, 0], [8, 1], [8, 2], [8, 3], [8, 4], [8, 5], [8, 7], [8, 8], [7, 8], [5, 8], [4, 8], [3, 8], [2, 8], [1, 8], [0, 8]];
fpos.forEach(([x, y], i) => fb |= rd(x, y) << i);
let fb2 = 0; for (let i = 0; i < 8; i++) fb2 |= rd(SIZE - 1 - i, 8) << i; for (let i = 8; i < 15; i++) fb2 |= rd(8, SIZE - 15 + i) << i;
assertEq(fb2, fb, 'les 2 copies du format sont identiques');
let found = null;
for (const e of 'LMQH') for (let m = 0; m < 8; m++) if (formatBits(e, m) === fb) found = [e, m];
assertEq(found, [ECL, best], 'format relu (ECL, masque)');
// 2) carte des zones réservées, recalculée autrement (règles de la norme pour la version 3)
const reserved = (x, y) => {
  if ((x < 9 && y < 9) || (x >= SIZE - 8 && y < 9) || (x < 9 && y >= SIZE - 8)) return true; // repères + format
  if (x === 6 || y === 6) return true; // synchro
  if (Math.abs(x - 22) <= 2 && Math.abs(y - 22) <= 2) return true; // alignement
  return false;
};
let diff = 0; for (let y = 0; y < SIZE; y++) for (let x = 0; x < SIZE; x++) if (reserved(x, y) !== fn[y][x]) diff++;
assertEq(diff, 0, 'zones réservées conformes');
// 3) lecture en serpentin : colonnes doubles de droite à gauche, montée puis descente
const rbits = []; let upward = true;
for (let col = SIZE - 1; col > 0; col -= 2) {
  if (col === 6) col--;
  const rows = [...Array(SIZE).keys()]; if (upward) rows.reverse();
  for (const y of rows) for (const x of [col, col - 1]) if (!reserved(x, y)) rbits.push(rd(x, y) ^ (MASKS[best](x, y) ? 1 : 0));
  upward = !upward;
}
assertEq(rbits.length, 567, 'nombre de modules de données (version 3 = 567)');
const rcw = []; for (let i = 0; i + 8 <= rbits.length; i += 8) rcw.push(parseInt(rbits.slice(i, i + 8).join(''), 2));
// syndromes Reed-Solomon : tous nuls si le mot de code est valide
let expo = 1, synOk = true;
for (let k = 0; k < ECC_CW; k++) { let s = 0; for (const c of rcw) s = gfMul(s, expo) ^ c; if (s !== 0) synOk = false; expo = gfMul(expo, 2); }
assertEq(synOk, true, 'syndromes Reed-Solomon nuls');
const mode = rcw[0] >>> 4, len = ((rcw[0] & 15) << 4) | (rcw[1] >>> 4);
const dec = []; for (let i = 0; i < len; i++) dec.push(((rcw[1 + i] & 15) << 4) | (rcw[2 + i] >>> 4));
assertEq([mode, Buffer.from(dec).toString('utf8')], [4, text], 'texte décodé');

// ---------- sorties ----------
const rows = mod.map(r => r.map(b => b ? '1' : '0').join(''));
fs.writeFileSync(path.join(out, 'qr_matrix.txt'), rows.join('\n') + '\n');
const Q = 4, N = SIZE + 2 * Q;
let svg = `<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 ${N} ${N}" width="${N * 10}" height="${N * 10}" shape-rendering="crispEdges"><rect width="${N}" height="${N}" fill="#fff"/><path fill="#000" d="`;
mod.forEach((r, y) => r.forEach((b, x) => { if (b) svg += `M${x + Q} ${y + Q}h1v1h-1z`; }));
fs.writeFileSync(path.join(out, 'qr.svg'), svg + '"/></svg>\n');
console.log(rows.map(r => r.replace(/1/g, '██').replace(/0/g, '  ')).join('\n'));
