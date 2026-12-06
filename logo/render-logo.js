// Renders the Super Build store image (logo/super-build.png) with a small signed-distance-field ray marcher.
// No dependencies: run `node logo/render-logo.js` from the repo root. Uses every CPU core.
'use strict';
const { Worker, isMainThread, parentPort, workerData } = require('worker_threads');
const os = require('os');
const fs = require('fs');
const path = require('path');
const zlib = require('zlib');

// Image size and supersampling per axis. PREVIEW=1 renders a quick 256 px draft.
const PREVIEW = process.env.PREVIEW === '1';
const W = PREVIEW ? 256 : 1024, H = W, SS = PREVIEW ? 1 : 3;

// ---------------------------------------------------------------- scene ----

const ORANGE = [1.0, 0.42, 0.06];
const GEAR_Y = 0.32, TEXT_Y = -1.02;

// Whole emblem turned a little to show its depth.
const YAW = -0.24, PITCH = 0.14;
const cy = Math.cos(YAW), sy = Math.sin(YAW), cp = Math.cos(PITCH), sp = Math.sin(PITCH);

// Angular stencil-style letters on a 4 x 6 grid, as polylines.
const P_SHAPE = [[0, 0], [0, 6], [3, 6], [4, 5], [4, 4], [3, 3], [0, 3]];
const FONT = {
  S: [[[4, 6], [1, 6], [0, 5], [0, 4], [1, 3], [3, 3], [4, 2], [4, 1], [3, 0], [0, 0]]],
  U: [[[0, 6], [0, 1], [1, 0], [3, 0], [4, 1], [4, 6]]],
  P: [P_SHAPE],
  E: [[[4, 6], [0, 6], [0, 0], [4, 0]], [[0, 3], [3, 3]]],
  R: [P_SHAPE, [[2, 3], [4, 0]]],
  B: [[[0, 0], [0, 6], [3, 6], [4, 5], [4, 4], [3, 3], [4, 2], [4, 1], [3, 0], [0, 0]], [[0, 3], [3, 3]]],
  I: [[[2, 0], [2, 6]], [[1, 6], [3, 6]], [[1, 0], [3, 0]]],
  L: [[[0, 6], [0, 0], [4, 0]]],
  D: [[[0, 0], [0, 6], [2.5, 6], [4, 4.5], [4, 1.5], [2.5, 0], [0, 0]]],
};
const TEXT = 'SUPER BUILD';
const ADVANCE = 5.6, SPACE = 3.2, STROKE = 0.5;
const segs = []; // [ax, ay, bx, by] in world units, text centred on 0
{
  let x = 0;
  const raw = [];
  for (const ch of TEXT) {
    if (ch === ' ') { x += SPACE; continue; }
    for (const line of FONT[ch])
      for (let i = 0; i + 1 < line.length; i++)
        raw.push([line[i][0] + x, line[i][1], line[i + 1][0] + x, line[i + 1][1]]);
    x += ADVANCE;
  }
  const width = x - (ADVANCE - 4);
  const scale = 2.5 / width;
  for (const s of raw)
    segs.push([(s[0] - width / 2) * scale, (s[1] - 3) * scale, (s[2] - width / 2) * scale, (s[3] - 3) * scale]);
  var TEXT_STROKE = STROKE * scale, TEXT_HALF_W = 1.3, TEXT_HALF_H = 3 * scale + TEXT_STROKE + 0.05;
}

function extrude(d2, z, h) {
  const wx = d2, wy = Math.abs(z) - h;
  return Math.min(Math.max(wx, wy), 0) + Math.hypot(Math.max(wx, 0), Math.max(wy, 0));
}
function box2(px, py, hx, hy) {
  const dx = Math.abs(px) - hx, dy = Math.abs(py) - hy;
  return Math.hypot(Math.max(dx, 0), Math.max(dy, 0)) + Math.min(Math.max(dx, dy), 0);
}

let matId = 0, retDist = 1e9;

function map(wx, wy, wz) {
  // World to emblem space (inverse of yaw then pitch).
  const x1 = cy * wx - sy * wz, z1 = sy * wx + cy * wz;
  const x = x1, y = cp * wy + sp * z1, z = -sp * wy + cp * z1;

  // Gear: toothed ring with a raised inner lip and bolts, framing the reticle.
  const gx = x, gy = y - GEAR_Y;
  const r = Math.hypot(gx, gy), a = Math.atan2(gy, gx);
  const R0 = 0.84, TL = 0.18, N = 12, sect = 2 * Math.PI / N;
  const a2 = a - sect * Math.round(a / sect);
  const qx = r * Math.cos(a2), qy = r * Math.sin(a2);
  const taper = 0.085 - 0.03 * Math.min(Math.max((qx - R0) / TL, 0), 1);
  const tooth = box2(qx - (R0 + TL / 2), qy, TL / 2 - 0.02, taper - 0.02) - 0.02;
  let d2 = Math.min(r - R0, tooth);
  d2 = Math.max(d2, -(r - 0.56));
  let gear = extrude(d2 + 0.025, z, 0.10) - 0.025;
  const lip = extrude(Math.abs(r - 0.60) - 0.04, z, 0.15) - 0.015;
  gear = Math.min(gear, lip);
  let id = 1;
  // Bolts on the front face.
  const s6 = 2 * Math.PI / 6, a3 = a + s6 / 2 - s6 * Math.round((a + s6 / 2) / s6);
  const bx = r * Math.cos(a3) - 0.73, by = r * Math.sin(a3);
  const bolt = extrude(Math.hypot(bx, by) - 0.038, z - 0.115, 0.03) - 0.006;
  if (bolt < gear) { gear = bolt; id = 2; }
  let d = gear;

  // Reticle: ring, four bars and a dot, inside the gear's hole.
  const ring = Math.hypot(r - 0.40, z) - 0.028;
  let ax = Math.abs(gx), ay = Math.abs(gy);
  if (ay > ax) { const t = ax; ax = ay; ay = t; }
  const bdx = Math.abs(ax - 0.31) - 0.19, bdy = ay - 0.014, bdz = Math.abs(z) - 0.014;
  const bar = Math.hypot(Math.max(bdx, 0), Math.max(bdy, 0), Math.max(bdz, 0)) +
    Math.min(Math.max(bdx, bdy, bdz), 0) - 0.008;
  const dot = Math.hypot(gx, gy, z) - 0.036;
  const ret = Math.min(ring, bar, dot);
  retDist = Math.min(retDist, ret);
  if (ret < d) { d = ret; id = 3; }

  // Lettering.
  const tx = x, ty = y - TEXT_Y;
  const bound = Math.hypot(Math.max(Math.abs(tx) - TEXT_HALF_W, 0), Math.max(Math.abs(ty) - TEXT_HALF_H, 0), Math.max(Math.abs(z) - 0.1, 0));
  let text;
  if (bound > 0.08) text = bound;
  else {
    let m = 1e9;
    for (let i = 0; i < segs.length; i++) {
      const s = segs[i];
      const pax = tx - s[0], pay = ty - s[1], bax = s[2] - s[0], bay = s[3] - s[1];
      let h = (pax * bax + pay * bay) / (bax * bax + bay * bay);
      h = h < 0 ? 0 : h > 1 ? 1 : h;
      const ex = pax - bax * h, ey = pay - bay * h;
      const dd = ex * ex + ey * ey;
      if (dd < m) m = dd;
    }
    text = extrude(Math.sqrt(m) - TEXT_STROKE + 0.012, z, 0.065) - 0.012;
  }
  if (text < d) { d = text; id = 4; }

  matId = id;
  return d;
}

// -------------------------------------------------------------- shading ----

const norm = v => { const l = Math.hypot(v[0], v[1], v[2]); return [v[0] / l, v[1] / l, v[2] / l]; };
const dot3 = (a, b) => a[0] * b[0] + a[1] * b[1] + a[2] * b[2];
const KEY = norm([-0.55, 0.75, 0.65]), RIM = norm([0.8, 0.35, -0.55]), FILL = norm([0.7, -0.2, 0.8]);

function normalAt(x, y, z) {
  const e = 0.0007;
  const n = [
    map(x + e, y, z) - map(x - e, y, z),
    map(x, y + e, z) - map(x, y - e, z),
    map(x, y, z + e) - map(x, y, z - e)];
  return norm(n);
}
function shadow(px, py, pz, l) {
  let res = 1, t = 0.01;
  for (let i = 0; i < 48 && t < 4; i++) {
    const h = map(px + l[0] * t, py + l[1] * t, pz + l[2] * t);
    if (h < 0.0005) return 0;
    res = Math.min(res, 10 * h / t);
    t += Math.min(Math.max(h, 0.01), 0.2);
  }
  return Math.max(res, 0);
}
function ao(px, py, pz, n) {
  let occ = 0, w = 1;
  for (let i = 1; i <= 5; i++) {
    const h = 0.03 * i;
    occ += (h - map(px + n[0] * h, py + n[1] * h, pz + n[2] * h)) * w;
    w *= 0.6;
  }
  return Math.min(Math.max(1 - 2.5 * occ, 0), 1);
}
function env(r) {
  const up = Math.min(Math.max((r[1] + 0.15) / 0.8, 0), 1);
  const base = 0.03 + 0.5 * up * up;
  const soft = 2.2 * Math.pow(Math.max(dot3(r, KEY), 0), 14);
  const warm = 1.1 * Math.pow(Math.max(dot3(r, RIM), 0), 6);
  return [base * 0.9 + soft + warm * ORANGE[0], base * 0.95 + soft + warm * ORANGE[1], base * 1.05 + soft + warm * ORANGE[2]];
}
function background(u, v) {
  // u, v in -1..1. Dark slate with a warm halo behind the gear.
  const t = (v + 1) / 2;
  let c = [0.018 + 0.05 * t, 0.02 + 0.055 * t, 0.026 + 0.065 * t];
  const hx = u + 0.05, hy = v - 0.18;
  const halo = Math.exp(-(hx * hx + hy * hy) * 3.2) * 0.22;
  const vig = 1 - 0.55 * Math.min(1, (u * u + v * v) * 0.5);
  return [(c[0] + halo * ORANGE[0]) * vig, (c[1] + halo * ORANGE[1]) * vig, (c[2] + halo * ORANGE[2]) * vig];
}

const MATS = {
  1: { albedo: [0.10, 0.105, 0.115], spec: 0.9, shin: 60, env: 0.38 },  // gunmetal
  2: { albedo: [0.55, 0.56, 0.58], spec: 1.2, shin: 90, env: 0.7 },   // bolts
  3: { albedo: ORANGE, spec: 0.8, shin: 80, env: 0.25, emit: 0.45 },   // reticle
  4: { albedo: [0.78, 0.79, 0.81], spec: 1.0, shin: 70, env: 0.6 },   // lettering
};

const CAM = [0, 0.25, 5.8], TARGET = [0, 0.02, 0], FOV = 34 * Math.PI / 180;
const fw = norm([TARGET[0] - CAM[0], TARGET[1] - CAM[1], TARGET[2] - CAM[2]]);
const rt = norm([-fw[2], 0, fw[0]]); // fw x world up
const upv = [rt[1] * fw[2] - rt[2] * fw[1], rt[2] * fw[0] - rt[0] * fw[2], rt[0] * fw[1] - rt[1] * fw[0]];
const tanF = Math.tan(FOV / 2);

function trace(u, v) {
  const rd = norm([fw[0] + (u * rt[0] + v * upv[0]) * tanF, fw[1] + (u * rt[1] + v * upv[1]) * tanF, fw[2] + (u * rt[2] + v * upv[2]) * tanF]);
  retDist = 1e9;
  let t = 3.0, hit = false;
  for (let i = 0; i < 200 && t < 9; i++) {
    const d = map(CAM[0] + rd[0] * t, CAM[1] + rd[1] * t, CAM[2] + rd[2] * t);
    if (d < 0.0003 * t) { hit = true; break; }
    t += d * 0.9;
  }
  const glowAmt = 0.28 * Math.exp(-retDist * 18);
  if (!hit) {
    const b = background(u, v);
    return [b[0] + glowAmt * ORANGE[0], b[1] + glowAmt * ORANGE[1], b[2] + glowAmt * ORANGE[2]];
  }
  const px = CAM[0] + rd[0] * t, py = CAM[1] + rd[1] * t, pz = CAM[2] + rd[2] * t;
  map(px, py, pz);
  const m = MATS[matId];
  const n = normalAt(px, py, pz);
  const vdir = [-rd[0], -rd[1], -rd[2]];
  const ndv = Math.max(dot3(n, vdir), 0);
  const fres = 0.08 + 0.92 * Math.pow(1 - ndv, 5);
  const occ = ao(px, py, pz, n);
  const lights = [[KEY, [1.0, 0.96, 0.9], 1.7, true], [RIM, ORANGE, 1.4, false], [FILL, [0.45, 0.55, 0.8], 0.4, false]];
  let c = [0, 0, 0];
  for (const [l, col, k, shadowed] of lights) {
    const ndl = Math.max(dot3(n, l), 0);
    if (ndl <= 0) continue;
    const sh = shadowed ? shadow(px + n[0] * 0.002, py + n[1] * 0.002, pz + n[2] * 0.002, l) : 1;
    const h = norm([l[0] + vdir[0], l[1] + vdir[1], l[2] + vdir[2]]);
    const spec = m.spec * Math.pow(Math.max(dot3(n, h), 0), m.shin) * (0.3 + fres);
    for (let i = 0; i < 3; i++) c[i] += (m.albedo[i] * ndl + spec * (0.5 + 0.5 * m.albedo[i])) * col[i] * k * sh;
  }
  const rv = [rd[0] - 2 * dot3(rd, n) * n[0], rd[1] - 2 * dot3(rd, n) * n[1], rd[2] - 2 * dot3(rd, n) * n[2]];
  const e = env(rv);
  for (let i = 0; i < 3; i++) {
    c[i] += e[i] * m.env * (0.35 + 0.65 * fres) * (0.4 + 0.6 * m.albedo[i]);
    c[i] += 0.05 * m.albedo[i];
    c[i] *= occ;
    if (m.emit) c[i] += m.emit * m.albedo[i];
    c[i] += glowAmt * 0.35 * ORANGE[i];
  }
  return c;
}

function tone(x) {
  x *= 1.05;
  const y = (x * (2.51 * x + 0.03)) / (x * (2.43 * x + 0.59) + 0.14);
  return Math.round(255 * Math.pow(Math.min(Math.max(y, 0), 1), 1 / 2.2));
}

function renderRows(y0, y1) {
  const out = Buffer.alloc((y1 - y0) * W * 3);
  let o = 0;
  for (let py = y0; py < y1; py++) {
    for (let px = 0; px < W; px++) {
      let r = 0, g = 0, b = 0;
      for (let sy2 = 0; sy2 < SS; sy2++)
        for (let sx = 0; sx < SS; sx++) {
          const u = ((px + (sx + 0.5) / SS) / W) * 2 - 1;
          const v = 1 - ((py + (sy2 + 0.5) / SS) / H) * 2;
          const c = trace(u, v);
          r += c[0]; g += c[1]; b += c[2];
        }
      const k = 1 / (SS * SS);
      out[o++] = tone(r * k); out[o++] = tone(g * k); out[o++] = tone(b * k);
    }
  }
  return out;
}

// ------------------------------------------------------------------ png ----

function crc32(buf) {
  let c, crc = 0xffffffff;
  for (let n = 0; n < buf.length; n++) {
    c = (crc ^ buf[n]) & 0xff;
    for (let k = 0; k < 8; k++) c = c & 1 ? 0xedb88320 ^ (c >>> 1) : c >>> 1;
    crc = (crc >>> 8) ^ c;
  }
  return (crc ^ 0xffffffff) >>> 0;
}
function chunk(type, data) {
  const len = Buffer.alloc(4); len.writeUInt32BE(data.length);
  const td = Buffer.concat([Buffer.from(type), data]);
  const crc = Buffer.alloc(4); crc.writeUInt32BE(crc32(td));
  return Buffer.concat([len, td, crc]);
}
function png(rgb) {
  const raw = Buffer.alloc((W * 3 + 1) * H);
  for (let y = 0; y < H; y++) {
    const ro = y * (W * 3 + 1), so = y * W * 3;
    raw[ro] = 1; // "sub" filter: smooth gradients compress far better
    for (let i = 0; i < W * 3; i++) raw[ro + 1 + i] = (rgb[so + i] - (i >= 3 ? rgb[so + i - 3] : 0)) & 0xff;
  }
  const ihdr = Buffer.alloc(13);
  ihdr.writeUInt32BE(W, 0); ihdr.writeUInt32BE(H, 4);
  ihdr[8] = 8; ihdr[9] = 2; ihdr[10] = 0; ihdr[11] = 0; ihdr[12] = 0;
  return Buffer.concat([
    Buffer.from([0x89, 0x50, 0x4e, 0x47, 0x0d, 0x0a, 0x1a, 0x0a]),
    chunk('IHDR', ihdr), chunk('IDAT', zlib.deflateSync(raw, { level: 9 })), chunk('IEND', Buffer.alloc(0))]);
}

// --------------------------------------------------------------- driver ----

if (isMainThread) {
  const outFile = path.join(__dirname, process.argv[2] || 'super-build.png');
  const workers = os.cpus().length, band = 8;
  const rgb = Buffer.alloc(W * H * 3);
  let next = 0, done = 0;
  const started = Date.now();
  for (let w = 0; w < workers; w++) {
    const worker = new Worker(__filename, { workerData: null });
    const give = () => {
      if (next >= H) { worker.terminate(); return; }
      const y0 = next, y1 = Math.min(H, next + band);
      next = y1;
      worker.postMessage([y0, y1]);
    };
    worker.on('message', ([y0, buf]) => {
      Buffer.from(buf).copy(rgb, y0 * W * 3);
      done += buf.length / (W * 3);
      if (done >= H) {
        fs.writeFileSync(outFile, png(rgb));
        console.log(`Wrote ${outFile} (${(fs.statSync(outFile).size / 1048576).toFixed(2)} MB) in ${((Date.now() - started) / 1000).toFixed(0)} s`);
      }
      give();
    });
    give();
  }
} else {
  parentPort.on('message', ([y0, y1]) => {
    const buf = renderRows(y0, y1);
    parentPort.postMessage([y0, buf], [buf.buffer]);
  });
}
