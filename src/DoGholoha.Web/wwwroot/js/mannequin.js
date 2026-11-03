const LOOK_W = 768;
const LOOK_H = 1024;

const SLUGS = [
  "linen-shirt",
  "oversized-tee",
  "cream-hoodie",
  "graphite-joggers",
  "straight-jeans",
  "khaki-cargo",
  "white-runner",
  "leather-sneaker",
  "olive-high",
  "charcoal-coat",
  "blue-windbreaker",
  "gold-sunglasses",
  "clear-frame",
  "logo-cap",
  "cashmere-scarf"
];

export const MODELS = [
  {
    id: "navid",
    name: "نوید",
    note: "چشم آبی",
    height: 1.92,
    width: 0.82,
    x: 0,
    z: 2.52,
    thumb: "/images/tryon/navid/base.jpg?v=place2"
  },
  {
    id: "arman",
    name: "آرمان",
    note: "قد معمولی",
    height: 1.86,
    width: 0.78,
    x: -5.05,
    z: 0.55,
    thumb: "/images/tryon/arman/base.jpg?v=place2"
  },
  {
    id: "kian",
    name: "کیان",
    note: "قدبلند · چشم سبز",
    height: 2.0,
    width: 0.76,
    x: 5.05,
    z: 0.55,
    thumb: "/images/tryon/kian/base.jpg?v=eyes2"
  }
];

const BANDS = {
  top: { y0: 0.07, y1: 0.5 },
  outer: { y0: 0.04, y1: 0.6 },
  extra: { y0: 0.14, y1: 0.4 },
  glasses: { y0: 0.03, y1: 0.22 },
  hat: { y0: 0, y1: 0.2 },
  bottom: { y0: 0.46, y1: 0.96 },
  shoes: { y0: 0.78, y1: 1 },
  belt: { y0: 0.44, y1: 0.54 },
  watch: { y0: 0.5, y1: 0.7 }
};

const LAYER_ORDER = ["top", "outer", "extra", "glasses", "hat", "bottom", "belt", "shoes", "watch"];

const cache = new Map();
const cutCache = new Map();

function looksFor(id) {
  const root = `/images/tryon/${id}`;
  const ver = id === "kian" ? "eyes2" : "place2";
  const map = { base: `${root}/base.jpg?v=${ver}` };
  SLUGS.forEach((slug) => {
    map[slug] = slug === "white-runner" ? `${root}/base.jpg?v=${ver}` : `${root}/${slug}.jpg?v=${ver}`;
  });
  return map;
}

function loadLook(src) {
  if (!src) return Promise.resolve(null);
  if (cache.has(src)) return cache.get(src);
  const job = new Promise((resolve) => {
    const img = new Image();
    img.decoding = "async";
    img.onload = () => resolve(img);
    img.onerror = () => resolve(null);
    img.src = src;
  });
  cache.set(src, job);
  return job;
}

function isGreen(r, g, b) {
  return g > 58 && g > r + 8 && g > b + 6 && (g - Math.max(r, b) > 8 || (g > 110 && r < 170 && b < 140));
}

function isPureGreen(r, g, b) {
  return g > 90 && r < 90 && b < 90 && g > r + 40 && g > b + 40;
}

function isStudio(r, g, b) {
  const max = Math.max(r, g, b);
  const min = Math.min(r, g, b);
  const lum = 0.299 * r + 0.587 * g + 0.114 * b;
  return max - min < 22 && lum > 168 && lum < 228;
}

function isLightBackdrop(r, g, b) {
  const max = Math.max(r, g, b);
  const min = Math.min(r, g, b);
  const lum = 0.299 * r + 0.587 * g + 0.114 * b;
  return max - min < 18 && lum > 172;
}

function cornersAreGreen(d) {
  const pts = [0, (LOOK_W - 1) * 4, ((LOOK_H - 1) * LOOK_W) * 4, (LOOK_W * LOOK_H - 1) * 4];
  let hits = 0;
  for (const i of pts) {
    if (isGreen(d[i], d[i + 1], d[i + 2]) || isPureGreen(d[i], d[i + 1], d[i + 2])) hits++;
  }
  return hits >= 2;
}

function coreMask(canvas) {
  if (canvas._personCore) return canvas._personCore;
  const data = canvas.getContext("2d", { willReadFrequently: true }).getImageData(0, 0, LOOK_W, LOOK_H).data;
  const mask = new Uint8Array(LOOK_W * LOOK_H);
  for (let p = 0; p < mask.length; p++) mask[p] = data[p * 4 + 3] > 28 ? 1 : 0;
  canvas._personCore = mask;
  return mask;
}

function removeStudioWhite(d, guideCanvas) {
  const n = LOOK_W * LOOK_H;
  const core = guideCanvas ? coreMask(guideCanvas) : null;

  if (!core) {
    const seen = new Uint8Array(n);
    const stack = [];
    const push = (x, y) => {
      if (x < 0 || y < 0 || x >= LOOK_W || y >= LOOK_H) return;
      if (inShoeGuard(x, y)) return;
      const p = y * LOOK_W + x;
      if (seen[p]) return;
      seen[p] = 1;
      const i = p * 4;
      if (d[i + 3] < 8) return;
      if (isLightBackdrop(d[i], d[i + 1], d[i + 2])) stack.push(p);
    };
    for (let x = 0; x < LOOK_W; x++) {
      push(x, 0);
      push(x, LOOK_H - 1);
    }
    for (let y = 0; y < LOOK_H; y++) {
      push(0, y);
      push(LOOK_W - 1, y);
    }
    while (stack.length) {
      const p = stack.pop();
      d[p * 4 + 3] = 0;
      const x = p % LOOK_W;
      const y = (p / LOOK_W) | 0;
      push(x + 1, y);
      push(x - 1, y);
      push(x, y + 1);
      push(x, y - 1);
    }
    return;
  }

  for (let p = 0; p < n; p++) {
    const i = p * 4;
    if (d[i + 3] < 8 || core[p]) continue;
    if (isLightBackdrop(d[i], d[i + 1], d[i + 2])) d[i + 3] = 0;
  }

  for (let pass = 0; pass < 6; pass++) {
    const kill = [];
    for (let y = 1; y < LOOK_H - 1; y++) {
      const row = y * LOOK_W;
      for (let x = 1; x < LOOK_W - 1; x++) {
        const p = row + x;
        if (core[p]) continue;
        const i = p * 4;
        if (d[i + 3] < 10) continue;
        if (!isLightBackdrop(d[i], d[i + 1], d[i + 2])) continue;
        if (
          d[(p - 1) * 4 + 3] < 8 ||
          d[(p + 1) * 4 + 3] < 8 ||
          d[(p - LOOK_W) * 4 + 3] < 8 ||
          d[(p + LOOK_W) * 4 + 3] < 8
        ) kill.push(p);
      }
    }
    if (!kill.length) break;
    for (const p of kill) d[p * 4 + 3] = 0;
  }
}

function inShoeGuard(x, y) {
  const nx = x / LOOK_W;
  const ny = y / LOOK_H;
  return ny > 0.76 && nx > 0.26 && nx < 0.74;
}

function sourceCrop(img) {
  const sx = img.width * 0.05;
  const sy = img.height * 0.008;
  const sh = img.height - sy * 1.05;
  return [sx, sy, img.width - sx * 2, sh];
}

function cutBackground(img, guideCanvas) {
  if (!img) return null;
  const key = guideCanvas ? `${img.src}#fit` : img.src;
  if (cutCache.has(key)) return cutCache.get(key);

  const c = document.createElement("canvas");
  c.width = LOOK_W;
  c.height = LOOK_H;
  const ctx = c.getContext("2d", { alpha: true });
  ctx.clearRect(0, 0, LOOK_W, LOOK_H);
  ctx.drawImage(img, ...sourceCrop(img), 0, 0, LOOK_W, LOOK_H);

  const data = ctx.getImageData(0, 0, LOOK_W, LOOK_H);
  const d = data.data;
  const n = LOOK_W * LOOK_H;

  for (let y = 0; y < LOOK_H; y++) {
    for (let x = 0; x < LOOK_W; x++) {
      const i = (y * LOOK_W + x) * 4;
      const r = d[i];
      const g = d[i + 1];
      const b = d[i + 2];
      if (inShoeGuard(x, y)) {
        if (isPureGreen(r, g, b)) d[i + 3] = 0;
        continue;
      }
      if (isGreen(r, g, b)) d[i + 3] = 0;
    }
  }

  if (!cornersAreGreen(d)) {
    removeStudioWhite(d, guideCanvas);
  } else {
  const seen = new Uint8Array(n);
  const stack = [];
  const yMax = Math.floor(LOOK_H * 0.78);
  const push = (x, y) => {
    if (x < 0 || y < 0 || x >= LOOK_W || y >= yMax) return;
    if (inShoeGuard(x, y)) return;
    const p = y * LOOK_W + x;
    if (seen[p]) return;
    seen[p] = 1;
    const i = p * 4;
    if (d[i + 3] < 8) return;
    if (isGreen(d[i], d[i + 1], d[i + 2]) || isStudio(d[i], d[i + 1], d[i + 2])) stack.push(p);
  };
  for (let x = 0; x < LOOK_W; x++) push(x, 0);
  for (let y = 0; y < yMax; y++) {
    push(0, y);
    push(LOOK_W - 1, y);
  }
  while (stack.length) {
    const p = stack.pop();
    d[p * 4 + 3] = 0;
    const x = p % LOOK_W;
    const y = (p / LOOK_W) | 0;
    push(x + 1, y);
    push(x - 1, y);
    push(x, y + 1);
    push(x, y - 1);
  }
  }

  for (let i = 0; i < d.length; i += 4) {
    if (d[i + 3] < 10) continue;
    const px = (i / 4) % LOOK_W;
    const py = ((i / 4) / LOOK_W) | 0;
    if (inShoeGuard(px, py)) continue;
    const r = d[i];
    const g = d[i + 1];
    const b = d[i + 2];
    if (g > r + 8 && g > b + 6) {
      d[i + 1] = Math.min(g, Math.round((r + b) * 0.5 + 6));
    }
  }

  ctx.putImageData(data, 0, 0);
  cutCache.set(key, c);
  return c;
}

function stampZone(dst, src, band) {
  if (!src || !band) return;
  const y0 = Math.max(0, Math.round(band.y0 * LOOK_H));
  const y1 = Math.min(LOOK_H, Math.round(band.y1 * LOOK_H));
  const h = y1 - y0;
  if (h <= 0) return;
  const tmp = document.createElement("canvas");
  tmp.width = LOOK_W;
  tmp.height = h;
  const t = tmp.getContext("2d");
  t.drawImage(src, 0, y0, LOOK_W, h, 0, 0, LOOK_W, h);
  dst.drawImage(tmp, 0, y0);
}

function anchorSlot(slots) {
  for (const key of ["top", "outer", "bottom", "shoes"]) {
    if (slots.includes(key)) return key;
  }
  return slots[0];
}

function slotFor(product) {
  const c = Number(product?.category) || 0;
  if (c === 6) return "outer";
  if (c === 1) return "top";
  if (c === 2) return "bottom";
  if (c === 3) return "extra";
  if (c === 5) return "shoes";
  if (c === 4) return "glasses";
  if (c === 8) return "hat";
  if (c === 9) return "belt";
  if (c === 10) return "watch";
  return "extra";
}

export function createMannequin(THREE, { clickables, modelId = "arman" }) {
  const group = new THREE.Group();
  group.name = "livingMan";

  let model = MODELS.find((m) => m.id === modelId) || MODELS[0];
  let looks = looksFor(model.id);

  const canvas = document.createElement("canvas");
  canvas.width = LOOK_W;
  canvas.height = LOOK_H;
  const ctx = canvas.getContext("2d", { alpha: true });
  ctx.clearRect(0, 0, LOOK_W, LOOK_H);

  const texture = new THREE.CanvasTexture(canvas);
  texture.colorSpace = THREE.SRGBColorSpace;
  texture.anisotropy = 8;
  texture.minFilter = THREE.LinearFilter;
  texture.magFilter = THREE.LinearFilter;
  texture.premultiplyAlpha = false;

  const mat = new THREE.MeshBasicMaterial({
    map: texture,
    transparent: true,
    alphaTest: 0.1,
    side: THREE.DoubleSide,
    toneMapped: false,
    depthWrite: true
  });
  const figure = new THREE.Mesh(new THREE.PlaneGeometry(1, 1), mat);
  figure.castShadow = false;
  figure.receiveShadow = false;
  group.add(figure);

  const podium = new THREE.Mesh(
    new THREE.CylinderGeometry(0.4, 0.46, 0.04, 36),
    new THREE.MeshStandardMaterial({ color: 0xcfc6b8, roughness: 0.42, metalness: 0.06 })
  );
  podium.position.y = 0.02;
  podium.receiveShadow = true;
  group.add(podium);

  const ring = new THREE.Mesh(
    new THREE.TorusGeometry(0.4, 0.01, 8, 40),
    new THREE.MeshStandardMaterial({ color: 0xb24a5c, roughness: 0.35, metalness: 0.45 })
  );
  ring.rotation.x = Math.PI / 2;
  ring.position.y = 0.042;
  group.add(ring);

  const shadow = new THREE.Mesh(
    new THREE.CircleGeometry(0.32, 28),
    new THREE.MeshBasicMaterial({ color: 0x1a1d21, transparent: true, opacity: 0.22, depthWrite: false })
  );
  shadow.rotation.x = -Math.PI / 2;
  shadow.position.y = 0.044;
  group.add(shadow);

  const hit = new THREE.Mesh(
    new THREE.CylinderGeometry(0.42, 0.42, 1.95, 14),
    new THREE.MeshBasicMaterial({ visible: false })
  );
  hit.position.y = 1.0;
  hit.userData.mannequin = true;
  hit.userData.modelId = model.id;
  group.add(hit);
  clickables.push(hit);

  const outfit = {
    top: null,
    outer: null,
    bottom: null,
    shoes: null,
    glasses: null,
    hat: null,
    belt: null,
    watch: null,
    extra: null
  };

  let version = 0;

  function layoutFigure() {
    figure.scale.set(model.width, model.height, 1);
    figure.position.y = model.height / 2 + 0.005;
    hit.scale.set(1, model.height / 1.84, 1);
    hit.position.y = model.height / 2;
    hit.userData.modelId = model.id;
  }

  function lookSrc(product) {
    const slug = product?.slug;
    if (!slug) return null;
    if (slug === "white-runner") return looks.base;
    return looks[slug] || null;
  }

  async function cutLook(src, guide) {
    const img = await loadLook(src);
    return img ? cutBackground(img, guide) : null;
  }

  async function paint() {
    const token = ++version;
    const baseCut = await cutLook(looks.base, null);
    if (token !== version || !ctx) return;

    ctx.clearRect(0, 0, LOOK_W, LOOK_H);

    const worn = LAYER_ORDER.filter((key) => outfit[key] && BANDS[key] && lookSrc(outfit[key]));
    const cuts = {};
    for (const key of worn) {
      cuts[key] = await cutLook(lookSrc(outfit[key]), baseCut);
      if (token !== version) return;
    }

    if (!worn.length) {
      if (baseCut) ctx.drawImage(baseCut, 0, 0, LOOK_W, LOOK_H);
    } else if (worn.length === 1 && cuts[worn[0]]) {
      ctx.drawImage(cuts[worn[0]], 0, 0, LOOK_W, LOOK_H);
    } else {
      const anchor = anchorSlot(worn);
      const baseLook = cuts[anchor] || baseCut;
      if (baseLook) ctx.drawImage(baseLook, 0, 0, LOOK_W, LOOK_H);
      for (const key of worn) {
        if (key === anchor || !cuts[key]) continue;
        stampZone(ctx, cuts[key], BANDS[key]);
      }
    }

    texture.needsUpdate = true;
  }

  function wear(product) {
    const slot = slotFor(product);
    if (!lookSrc(product)) return false;
    outfit[slot] = product;
    paint();
    return slot;
  }

  function reset() {
    Object.keys(outfit).forEach((k) => { outfit[k] = null; });
    paint();
  }

  layoutFigure();
  loadLook(looks.base);
  paint();

  return {
    group,
    hit,
    wear,
    reset,
    get modelId() { return model.id; },
    outfit,
    slotFor,
    MODELS
  };
}
