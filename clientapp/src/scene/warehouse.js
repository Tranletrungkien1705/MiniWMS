// Kho cao tầng: mỗi kệ là một kho thật, số pallet trên kệ theo tồn thật. Xe tự hành chạy giữa các lối, thang nâng cất hàng.
// data: [{ name, qty, unit, low }] tối đa 6 kho, xếp theo tồn giảm dần
import { AdditiveBlending, BoxGeometry, CanvasTexture, Color, CylinderGeometry, Fog, Group, InstancedMesh, Mesh, MeshBasicMaterial, MeshStandardMaterial, Object3D, PlaneGeometry, RingGeometry, SRGBColorSpace, TorusGeometry } from 'three';
import { mergeGeometries } from 'three/examples/jsm/utils/BufferGeometryUtils.js';
import { RoundedBoxGeometry } from 'three/examples/jsm/geometries/RoundedBoxGeometry.js';
import { box, clamp, dirt, noise, normalsOf, paint, pixels, rnd } from './stage.js';

const FONT = '"Saira Variable", "Be Vietnam Pro", Arial, sans-serif';
const MAX = 6; const LEVELS = 4; const BAYS = 2; const SLOTS = LEVELS * BAYS * 2; const W = 3.3; const H = 1.22; const D = 1.25; // một kệ: 2 khoang, 4 tầng, mỗi khoang 2 pallet
const slotAt = (n) => { const lv = Math.floor(n / (BAYS * 2)); const c = n % (BAYS * 2); return [-W / 2 + 0.47 + c * 0.785 + (c > 1 ? 0.03 : 0), 0.2 + lv * H, 0]; };

/** Mặt thùng: giấy sóng, băng keo, nhãn mã vạch, mũi tên chiều lên. */
const carton = (base, tape, label) => paint(256, 256, (g, w, h) => {
  g.fillStyle = base; g.fillRect(0, 0, w, h); for (let y = 0; y < h; y += 3) { g.fillStyle = `rgba(60,34,10,${0.02 + rnd() * 0.06})`; g.fillRect(0, y, w, 1); }
  for (const [x, y] of [[0, 0], [128, 0], [0, 128], [128, 128]]) { // bốn thùng xếp chồng trên một mặt
    const s = rnd() * 0.12; g.fillStyle = `rgba(40,22,6,${s})`; g.fillRect(x, y, 128, 128); g.strokeStyle = 'rgba(38,20,6,.75)'; g.lineWidth = 3; g.strokeRect(x + 1, y + 1, 126, 126); g.fillStyle = tape; g.fillRect(x + 55, y, 18, 128); g.fillStyle = 'rgba(255,255,255,.18)'; g.fillRect(x + 56, y, 3, 128);
    if (label) { g.fillStyle = '#f7f7f4'; g.fillRect(x + 10, y + 72, 40, 34); g.fillStyle = '#222'; for (let i = 0; i < 13; i++) if (rnd() > 0.35) g.fillRect(x + 13 + i * 2.6, y + 76, 1.5, 16); g.fillRect(x + 13, y + 97, 26, 2); g.fillStyle = 'rgba(50,28,8,.75)'; g.beginPath(); g.moveTo(x + 100, y + 78); g.lineTo(x + 110, y + 92); g.lineTo(x + 104, y + 92); g.lineTo(x + 104, y + 108); g.lineTo(x + 96, y + 108); g.lineTo(x + 96, y + 92); g.lineTo(x + 90, y + 92); g.fill(); }
  }
  dirt(g, w, h, 0.25);
});

export function build({ scene, key, lamp, redraw }) {
  scene.fog = new Fog('#bccbd7', 18, 50); scene.background = new Color('#bccbd7'); scene.environmentIntensity = 0.34;
  scene.traverse((o) => { if (o.isMesh && o.material.type === 'ShadowMaterial') o.visible = false; });
  key.color.set('#eaf4ff'); key.intensity = 1.75; key.position.set(-6, 17, 12); Object.assign(key.shadow.camera, { left: -17, right: 17, top: 12, bottom: -12 }); key.shadow.mapSize.set(2048, 2048); key.shadow.camera.updateProjectionMatrix();
  const std = (o) => new MeshStandardMaterial(o); const put = (geo, mat, parent = scene, cast = true) => { const m = new Mesh(geo, mat); m.castShadow = cast; m.receiveShadow = true; parent.add(m); return m; };
  const N = noise(256, 6, 5); const scratch = normalsOf(noise(256, 40, 3), 256, 0.5, { repeat: [4, 4] });

  /* ---- nền bê tông mài: vết bánh xe, vạch vàng, số lối ---- */
  const S = 2048; const floorTex = paint(S, S / 2, (g, w, h) => {
    g.fillStyle = '#7b868d'; g.fillRect(0, 0, w, h); for (let i = 0; i < 5200; i++) { const v = rnd(); g.fillStyle = v > 0.5 ? `rgba(255,255,255,${rnd() * 0.05})` : `rgba(30,40,46,${rnd() * 0.07})`; const r = 2 + rnd() * rnd() * 60; g.beginPath(); g.ellipse(rnd() * w, rnd() * h, r * 1.6, r, 0, 0, 7); g.fill(); }
    for (let x = 0; x < w; x += 256) { g.fillStyle = 'rgba(30,38,44,.5)'; g.fillRect(x, 0, 2, h); } for (let y = 0; y < h; y += 256) g.fillRect(0, y, w, 2);
    for (let i = 0; i < 60; i++) { g.strokeStyle = `rgba(22,26,30,${0.05 + rnd() * 0.16})`; g.lineWidth = 3 + rnd() * 5; const y = h * (0.42 + rnd() * 0.45); const x = rnd() * w; g.beginPath(); g.moveTo(x, y); g.bezierCurveTo(x + 150, y + rnd() * 30 - 15, x + 260, y + rnd() * 60 - 30, x + 300 + rnd() * 300, y + rnd() * 100 - 50); g.stroke(); }
    const line = (x, y, a, b, c = '#e7b416') => { g.fillStyle = c; g.fillRect(x, y, a, b); for (let i = 0; i < (a + b) / 7; i++) { g.fillStyle = 'rgba(120,128,132,.75)'; g.fillRect(x + rnd() * a, y + rnd() * b, 2 + rnd() * 9, 1 + rnd() * 4); } };
    line(0, h * 0.475, w, 11); line(0, h * 0.79, w, 11); for (let i = 0; i < 26; i++) line(i * 80, h * 0.632, 44, 7, '#f1f4f5');
    for (let i = 0; i < 12; i++) { g.save(); g.translate(90 + i * 170, h * 0.72); g.fillStyle = 'rgba(244,247,248,.8)'; g.beginPath(); g.moveTo(26, 0); g.lineTo(0, -15); g.lineTo(0, -5); g.lineTo(-28, -5); g.lineTo(-28, 5); g.lineTo(0, 5); g.lineTo(0, 15); g.fill(); g.restore(); }
  });
  const floor = put(new PlaneGeometry(52, 26).rotateX(-Math.PI / 2).translate(0, 0, -0.2), std({ map: floorTex, normalMap: scratch, roughness: 0.38, metalness: 0.12 }), scene, false); floor.receiveShadow = true;

  /* ---- vỏ kho: vách tôn, cửa xuất hàng, giàn mái, ống nước chữa cháy, đèn ---- */
  const ribs = paint(512, 256, (g, w, h) => { for (let x = 0; x < w; x += 16) { const l = g.createLinearGradient(x, 0, x + 16, 0); l.addColorStop(0, '#b9c6d0'); l.addColorStop(0.35, '#e8eef2'); l.addColorStop(0.7, '#cfd9e0'); l.addColorStop(1, '#9fafbb'); g.fillStyle = l; g.fillRect(x, 0, 16, h); } dirt(g, w, h, 0.5); }, { repeat: [5, 1] });
  put(new PlaneGeometry(56, 13).translate(0, 6.5, -13), std({ map: ribs, roughness: 0.7, metalness: 0.2 }), scene, false);
  const doorTex = paint(256, 256, (g, w, h) => { g.fillStyle = '#035798'; g.fillRect(0, 0, w, h); for (let y = 0; y < h; y += 32) { g.fillStyle = 'rgba(255,255,255,.14)'; g.fillRect(0, y, w, 3); g.fillStyle = 'rgba(0,14,32,.35)'; g.fillRect(0, y + 28, w, 4); } for (let i = 0; i < 4; i++) { g.fillStyle = '#d9ecfa'; g.fillRect(24 + i * 54, 70, 40, 22); } dirt(g, w, h, 0.8); });
  for (let i = 0; i < 6; i++) { const x = -15 + i * 6; put(box(3.5, 3.9, 0.16, x, 1.95, -12.8), std({ map: doorTex, roughness: 0.5 }), scene, false); put(mergeGeometries([box(0.3, 4.2, 0.5, x - 1.95, 2.1, -12.7), box(0.3, 4.2, 0.5, x + 1.95, 2.1, -12.7), box(4.2, 0.4, 0.6, x, 4.2, -12.7)]), std({ color: '#26323b', roughness: 0.85 }), scene, false); }
  const steel = std({ color: '#7f909c', roughness: 0.45, metalness: 0.65 }); const truss = [];
  for (let z = -11; z < 5; z += 4.4) { truss.push(box(50, 0.14, 0.14, 0, 9.1, z), box(50, 0.14, 0.14, 0, 8.25, z)); for (let i = 0; i < 38; i++) truss.push(box(0.07, 1.1, 0.07, -24.5 + i * 1.3, 8.68, z, i % 2 ? 0.7 : -0.7)); } put(mergeGeometries(truss), steel, scene, false);
  put(mergeGeometries([-8.7, -4.4, 0.2].map((z) => new CylinderGeometry(0.07, 0.07, 50, 10).rotateZ(Math.PI / 2).translate(0, 7.95, z))), std({ color: '#b3261e', roughness: 0.45, metalness: 0.3 }), scene, false);
  const tubes = []; for (let z = -9.2; z < 5; z += 4.4) for (let i = 0; i < 9; i++) tubes.push([-18 + i * 4.5, 7.75, z]); put(mergeGeometries(tubes.map(([x, y, z]) => box(2.7, 0.07, 0.24, x, y, z))), new MeshBasicMaterial({ color: '#f7fcff', fog: false }), scene, false); for (const [x, y, z] of tubes) { const s = lamp(x, y - 0.06, z, 2.3, '#dcefff'); s.scale.set(4.4, 0.75, 1); s.material.opacity = 0.35; }

  /* ---- kệ ---- */
  const uprightTex = paint(64, 256, (g, w, h) => { g.fillStyle = '#0b63a8'; g.fillRect(0, 0, w, h); for (let y = 6; y < h; y += 14) { g.fillStyle = '#06223c'; g.fillRect(20, y, 8, 7); g.fillRect(38, y, 8, 7); } dirt(g, w, h, 0.5); }, { repeat: [1, 3] });
  const upright = std({ map: uprightTex, roughness: 0.42, metalness: 0.4 }); const beam = std({ color: '#e8711c', roughness: 0.42, metalness: 0.25 }); const wire = std({ color: '#b7c2c9', roughness: 0.35, metalness: 0.8 }); const guard = std({ map: paint(64, 64, (g) => { g.fillStyle = '#f2bf18'; g.fillRect(0, 0, 64, 64); g.fillStyle = '#1c1c1c'; for (let i = -64; i < 128; i += 32) { g.beginPath(); g.moveTo(i, 0); g.lineTo(i + 16, 0); g.lineTo(i + 80, 64); g.lineTo(i + 64, 64); g.fill(); } }), roughness: 0.6 });
  const HT = LEVELS * H + 0.5; const ups = []; const beams = []; const mesh = []; const guards = [];
  for (const x of [-W / 2, 0, W / 2]) { for (const z of [-D / 2, D / 2]) ups.push(box(0.1, HT, 0.09, x, HT / 2, z)); for (let i = 0; i < 6; i++) ups.push(box(0.035, 0.035, D * 1.18, x, 0.5 + i * 0.85, 0, 0, i % 2 ? 0.5 : -0.5)); guards.push(box(0.2, 0.42, 0.12, x, 0.21, D / 2 + 0.12)); }
  for (let l = 0; l < LEVELS; l++) for (const z of [-D / 2, D / 2]) beams.push(box(W, 0.13, 0.055, 0, 0.12 + l * H, z)); for (let l = 0; l < LEVELS; l++) { for (let i = 0; i < 22; i++) mesh.push(box(0.012, 0.012, D, -W / 2 + 0.1 + i * 0.148, 0.185 + l * H, 0)); for (let i = 0; i < 5; i++) mesh.push(box(W, 0.012, 0.012, 0, 0.185 + l * H, -D / 2 + 0.15 + i * 0.24)); }
  const G = { up: mergeGeometries(ups), beam: mergeGeometries(beams), mesh: mergeGeometries(mesh), guard: mergeGeometries(guards) };
  const wood = std({ map: pixels(64, (i, x) => { const v = 150 + N[(i * 7) % N.length] * 60 - (x % 16 === 0 ? 70 : 0); return [v, v * 0.76, v * 0.5]; }), roughness: 0.9 });
  const palletG = mergeGeometries([...Array.from({ length: 5 }, (_, i) => box(0.72, 0.025, 0.17, 0, 0.115, -0.42 + i * 0.21)), ...[-0.31, 0, 0.31].map((x) => box(0.09, 0.085, 1, x, 0.055, 0))]);
  const kinds = [carton('#c08a52', 'rgba(222,190,140,.9)', true), carton('#d3b083', 'rgba(3,87,152,.88)', true), carton('#a87440', 'rgba(240,236,226,.85)', true)].map((map) => std({ map, roughness: 0.86 })); kinds.push(std({ map: carton('#dfe9ef', 'rgba(255,255,255,.7)', true), roughness: 0.2, metalness: 0.05 }), std({ map: paint(128, 128, (g) => { g.fillStyle = '#0f6db5'; g.fillRect(0, 0, 128, 128); for (let y = 0; y < 128; y += 32) for (let x = 0; x < 128; x += 64) { g.strokeStyle = '#073f6d'; g.lineWidth = 3; g.strokeRect(x + 3, y + 3, 58, 26); g.fillStyle = 'rgba(255,255,255,.25)'; g.fillRect(x + 20, y + 11, 24, 7); } dirt(g, 128, 128, 0.3); }), roughness: 0.45 }));
  const loadG = new RoundedBoxGeometry(0.68, 0.78, 0.96, 2, 0.02).translate(0, 0.52, 0); const o = new Object3D();
  /** Hàng trên một kệ: fill(n) để lại n pallet. */
  const stock = (parent) => {
    const p = new InstancedMesh(palletG, wood, SLOTS); const loads = kinds.map((m) => new InstancedMesh(loadG, m, SLOTS)); for (const m of [p, ...loads]) { m.castShadow = m.receiveShadow = true; m.frustumCulled = false; parent.add(m); }
    const seeds = Array.from({ length: SLOTS }, () => [Math.floor(rnd() * kinds.length), 0.55 + rnd() * 0.48, rnd() * 0.05 - 0.025]);
    const order = Array.from({ length: SLOTS }, (_, i) => i).sort((a, b) => Math.floor(a / 4) - Math.floor(b / 4) || ((a * 7) % 4) - ((b * 7) % 4)); // tầng dưới đầy trước, như kho thật
    return (n) => { const c = kinds.map(() => 0); let k = 0; for (const s of order.slice(0, n)) { const [x, y, z] = slotAt(s); const [kind, h, r] = seeds[s]; o.position.set(x, y, z + r * 2); o.rotation.set(0, r, 0); o.scale.set(1, 1, 1); o.updateMatrix(); p.setMatrixAt(k++, o.matrix); o.scale.set(1, h, 1); o.position.y = y + 0.13 * (1 - h); o.updateMatrix(); loads[kind].setMatrixAt(c[kind]++, o.matrix); } p.count = k; p.instanceMatrix.needsUpdate = true; loads.forEach((m, i) => { m.count = c[i]; m.instanceMatrix.needsUpdate = true; }); };
  };
  const rack = (x, z) => { const g = new Group(); g.position.set(x, 0, z); scene.add(g); put(G.up, upright, g); put(G.beam, beam, g); put(G.mesh, wire, g, false); put(G.guard, guard, g, false); const goods = new Group(); g.add(goods); return { g, goods, fill: stock(goods) }; };
  for (const z of [-5.4, -9.4]) for (let i = 0; i < 8; i++) rack(-15.4 + i * 4.4, z).fill(6 + Math.floor(rnd() * 10)); // dãy sau chìm trong sương, chỉ là bối cảnh

  const racks = Array.from({ length: MAX }, (_, i) => {
    const r = rack(0, 0); r.g.userData.i = i; put(new BoxGeometry(3.6, HT + 1.2, 0.6).translate(0, HT / 2 + 0.6, 0), new MeshBasicMaterial({ visible: false }), r.g, false); // khe trống giữa các tầng vẫn nhận chuột
    const c = document.createElement('canvas'); c.width = 512; c.height = 176; const map = new CanvasTexture(c); map.colorSpace = SRGBColorSpace; map.anisotropy = 8;
    const sign = new Group(); sign.position.set(0, HT + 0.72, 0.35); r.g.add(sign); put(new RoundedBoxGeometry(3.1, 1.07, 0.09, 2, 0.04), std({ color: '#023b69', roughness: 0.4 }), sign); put(new PlaneGeometry(3.02, 0.99).translate(0, 0, 0.05), new MeshBasicMaterial({ map, toneMapped: false }), sign, false); put(mergeGeometries([-1.2, 1.2].map((x) => new CylinderGeometry(0.012, 0.012, 1.2, 6).translate(x, 1.1, 0))), steel, sign, false);
    const beacon = lamp(1.75, HT + 0.05, 0.6, 0.01, '#ff5a3c', r.g); return { ...r, sign, c, map, beacon, low: 0, out: 0 };
  });
  const drawSign = (r, it) => {
    const g = r.c.getContext('2d'); const { width: w, height: h } = r.c; const l = g.createLinearGradient(0, 0, 0, h); l.addColorStop(0, '#0a6ab5'); l.addColorStop(1, '#034a83'); g.fillStyle = l; g.fillRect(0, 0, w, h); g.fillStyle = '#fff'; g.textBaseline = 'alphabetic'; g.textAlign = 'left';
    let name = it.name; g.font = `500 37px ${FONT}`; while (g.measureText(name).width > w - 48 && name.length > 4) name = `${name.slice(0, -2).trimEnd()}…`; g.fillText(name, 24, 54); g.font = `600 84px ${FONT}`; const q = it.qty.toLocaleString('vi-VN'); g.fillText(q, 22, 146); const x = 34 + g.measureText(q).width; g.font = `400 32px ${FONT}`; g.fillStyle = '#cfe6f8'; g.fillText(it.low ? `${it.low} mã sắp hết` : 'đủ định mức', x, 144); r.map.needsUpdate = true;
  };

  /* ---- xe tự hành ---- */
  const body = std({ color: '#f1f4f6', roughness: 0.32, metalness: 0.15 }); const dark = std({ color: '#1b252d', roughness: 0.6 }); const cyan = new MeshBasicMaterial({ color: '#6fe0ff' }); const cone = paint(64, 256, (g, w, h) => { const l = g.createLinearGradient(0, h, 0, 0); l.addColorStop(0, 'rgba(120,220,255,.55)'); l.addColorStop(1, 'rgba(120,220,255,0)'); g.fillStyle = l; g.beginPath(); g.moveTo(w * 0.36, h); g.lineTo(w * 0.64, h); g.lineTo(w, 0); g.lineTo(0, 0); g.fill(); });
  const robots = [[3.05, 1.75, 0, 1], [4.35, -1.45, 11, 1], [3.05, 1.75, 23, 0], [-2.7, 1.5, 6, 1], [-2.7, -1.6, 19, 1]].map(([z, v, off, load], i) => {
    const g = new Group(); scene.add(g); put(new RoundedBoxGeometry(1.35, 0.26, 0.95, 4, 0.1).translate(0, 0.24, 0), body, g); put(mergeGeometries([box(1.22, 0.12, 0.84, 0, 0.1, 0), new CylinderGeometry(0.14, 0.14, 0.12, 20).translate(0.45, 0.43, 0), box(0.9, 0.03, 0.75, -0.1, 0.385, 0)]), dark, g); put(mergeGeometries([box(1.37, 0.035, 0.6, 0, 0.22, 0), box(0.7, 0.035, 0.97, 0, 0.22, 0), new TorusGeometry(0.142, 0.012, 6, 28).rotateX(Math.PI / 2).translate(0.45, 0.45, 0)]), cyan, g, false);
    const beamM = new Mesh(new PlaneGeometry(1.6, 3).rotateX(-Math.PI / 2).rotateY(-Math.PI / 2).translate(2.15, 0.02, 0), new MeshBasicMaterial({ map: cone, transparent: true, blending: AdditiveBlending, depthWrite: false })); g.add(beamM); lamp(0.7, 0.24, 0, 0.8, '#7be3ff', g);
    if (load) { const p = new Group(); p.position.set(-0.08, 0.34, 0); p.rotation.y = Math.PI / 2; g.add(p); put(palletG, wood, p); put(loadG, kinds[i % kinds.length], p); } g.rotation.y = v > 0 ? 0 : Math.PI; return { g, v, off, z, beamM, wheel: 0 };
  });

  /* ---- thang nâng cất hàng ở lối giữa ---- */
  const crane = new Group(); scene.add(crane); put(mergeGeometries([box(0.12, HT + 0.5, 0.16, -0.3, HT / 2 + 0.25, 0), box(0.12, HT + 0.5, 0.16, 0.3, HT / 2 + 0.25, 0), box(0.8, 0.16, 0.3, 0, HT + 0.5, 0), box(0.86, 0.22, 1.1, 0, 0.13, 0)]), std({ color: '#f0b51a', roughness: 0.42, metalness: 0.3 }), crane);
  const cab = new Group(); crane.add(cab); put(mergeGeometries([box(0.72, 0.09, 0.2, 0, 0, 0.12), box(0.1, 0.05, 1.05, -0.2, -0.02, 0.6), box(0.1, 0.05, 1.05, 0.2, -0.02, 0.6)]), dark, cab); const cargo = new Group(); cargo.position.set(0, 0.02, 0.62); cab.add(cargo); put(palletG, wood, cargo); put(loadG, kinds[1], cargo); lamp(0, 0.1, 0.05, 0.9, '#ffd27a', cab);
  const ring = new Mesh(new RingGeometry(0.93, 1, 48).rotateX(-Math.PI / 2), new MeshBasicMaterial({ color: '#0a6ab5', transparent: true, opacity: 0, depthWrite: false })); scene.add(ring); ring.position.y = 0.015;

  let n = 0; let gap = 4.4;
  return {
    eye: [0, 5.4, 19.5], look: [0, 3.15, -1.2], fov: 23.5, aspect: 2.75, sway: 2.2, hot: racks.map((r) => r.g),
    setData(list) {
      const items = (list || []).slice(0, MAX); n = items.length; gap = n > 5 ? 3.95 : 4.45; const top = Math.max(1, ...items.map((x) => x.qty));
      racks.forEach((r, i) => { const it = items[i]; r.g.visible = !!it; if (!it) return; r.g.position.x = (i - (n - 1) / 2) * gap; r.low = it.low; drawSign(r, it); r.fill(it.qty > 0 ? Math.max(1, Math.round((it.qty / top) * SLOTS)) : 0); }); crane.visible = n > 0; redraw();
      document.fonts?.load?.(`600 84px ${FONT}`).then(() => { racks.forEach((r, i) => items[i] && drawSign(r, items[i])); }, () => {});
    },
    update(t, dt, { open }) {
      const e = 1 - Math.pow(0.9, dt);
      robots.forEach((r) => { const span = 34; const x = ((((r.off + t * r.v) % span) + span) % span) - span / 2; const stop = Math.sin(t * 0.7 + r.off) > 0.93 ? 0.2 : 1; r.wheel += (stop - r.wheel) * e; r.g.position.set(x, Math.sin(t * 17 + r.off) * 0.004, r.z); r.beamM.material.opacity = 0.65 + Math.sin(t * 5 + r.off) * 0.25; });
      const ph = (t * 0.14) % 1; const lv = Math.floor((t * 0.14) % LEVELS); const up = clamp(ph < 0.5 ? ph * 3.2 : (1 - ph) * 3.2, 0, 1); crane.position.set(((n % 2 ? 1 : 0) * gap) / 2 + Math.sin(t * 0.22) * 0.02, 0, 0.95); cab.position.y = 0.35 + lv * H * up * up * (3 - 2 * up); cargo.visible = ph < 0.5; cargo.position.z = 0.62;
      racks.forEach((r, i) => { r.out += ((open === i ? 1 : 0) - r.out) * e; r.goods.position.z = r.out * 0.3; r.sign.position.y = HT + 0.72 + r.out * 0.16; r.sign.scale.setScalar(1 + r.out * 0.09); r.beacon.scale.setScalar(r.low ? 0.5 + Math.max(0, Math.sin(t * 3.4 + i)) * 0.75 : 0.001); });
      const hit = racks[open]; ring.material.opacity += ((hit ? 0.75 : 0) - ring.material.opacity) * e; if (hit) { ring.position.x = hit.g.position.x; ring.scale.set(2.05 + Math.sin(t * 3) * 0.05, 1, 1.25); } redraw();
    },
  };
}
