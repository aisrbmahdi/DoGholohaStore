import * as THREE from "../lib/three/three.module.js";
import { createMannequin, MODELS } from "./mannequin.js?v=pants1";

const markers = JSON.parse(document.getElementById("store-markers")?.textContent || "[]");
const stage = document.getElementById("storeStage");
const canvas = document.getElementById("storeCanvas");
const panel = document.getElementById("productPanel");
const panelTitle = document.getElementById("panelTitle");
const panelPrice = document.getElementById("panelPrice");
const panelMeta = document.getElementById("panelMeta");
const panelLink = document.getElementById("panelLink");
const panelImage = document.getElementById("panelImage");
const panelAdd = document.getElementById("panelAdd");
const panelClose = document.getElementById("panelClose");
const enterBtn = document.getElementById("enterStore");
const exitBtn = document.getElementById("exitStore");
const panelWear = document.getElementById("panelWear");
const outfitHud = document.getElementById("outfitHud");
const outfitSlots = document.getElementById("outfitSlots");
const outfitReset = document.getElementById("outfitReset");
const hint = document.getElementById("hintBar");
const hintInside = document.getElementById("hintBarInside");
const intro = document.getElementById("storeIntro");
const insideBar = document.getElementById("insideBar");
const crosshair = document.getElementById("storeCrosshair");
const nearbyList = document.getElementById("nearbyList");
const nearbyRail = document.getElementById("nearbyRail");
const nearbyToggle = document.getElementById("nearbyToggle");
const outfitToggle = document.getElementById("outfitToggle");
const storeDock = document.getElementById("storeDock");
const movePad = document.getElementById("movePad");

if (!canvas) console.error("storeCanvas missing");

const isMobile = matchMedia("(max-width: 900px), (pointer: coarse)").matches;
const reduceMotion = matchMedia("(prefers-reduced-motion: reduce)").matches;
const QUALITY_MAX = isMobile ? 2 : 1.5;
const qualityFloor = isMobile ? 1.5 : 0.9;
let pixelRatio = Math.min(window.devicePixelRatio || 1, QUALITY_MAX);

const renderer = new THREE.WebGLRenderer({
  canvas,
  antialias: true,
  powerPreference: "high-performance",
  alpha: false,
  stencil: false,
  depth: true
});
renderer.setPixelRatio(pixelRatio);
renderer.shadowMap.enabled = true;
renderer.shadowMap.type = THREE.PCFSoftShadowMap;
renderer.outputColorSpace = THREE.SRGBColorSpace;
renderer.toneMapping = THREE.ACESFilmicToneMapping;
renderer.toneMappingExposure = 1.08;

const scene = new THREE.Scene();
scene.background = new THREE.Color(0xd8dce2);
scene.fog = new THREE.Fog(0xd8dce2, 18, 38);

const camera = new THREE.PerspectiveCamera(55, 1, 0.12, 45);
camera.position.set(0, 1.65, 7.1);

const clock = new THREE.Clock();
const velocity = new THREE.Vector3();
const direction = new THREE.Vector3();
const forward = new THREE.Vector3();
const right = new THREE.Vector3();
const keys = { w: false, a: false, s: false, d: false };
const raycaster = new THREE.Raycaster();
const pointer = new THREE.Vector2();
const clickables = [];
const productGroups = [];
const textureLoader = new THREE.TextureLoader();

let panelProductId = null;
let selectedProduct = null;
let inside = false;
let dragging = false;
let prevX = 0;
let prevY = 0;
let yaw = 0;
let pitch = 0;
let introT = 0;
let nearbyTick = 0;
let pageVisible = true;
let frames = 0;
let fpsCheck = 0;
let lastNearbyHtml = "";
let categoryListOpen = false;
let categoryToken = 0;
let mannequin = null;
const mannequins = [];

const ENTER_POS = new THREE.Vector3(0, 1.68, 6.35);
const LOOK_AT = new THREE.Vector3(0, 1.38, 2.52);
const ANISO = Math.min(8, renderer.capabilities.getMaxAnisotropy?.() || 1);

const GEO = {
  floor: new THREE.PlaneGeometry(22, 20),
  wallBack: new THREE.BoxGeometry(22, 4.4, 0.22),
  wallSide: new THREE.BoxGeometry(0.22, 4.4, 20),
  ceiling: new THREE.PlaneGeometry(22, 20),
  plinth: new THREE.BoxGeometry(0.78, 0.52, 0.6),
  top: new THREE.BoxGeometry(0.86, 0.035, 0.68),
  frameOuter: new THREE.BoxGeometry(0.76, 1.02, 0.04),
  frameInner: new THREE.BoxGeometry(0.7, 0.96, 0.02),
  photo: new THREE.PlaneGeometry(0.66, 0.9),
  plate: new THREE.PlaneGeometry(0.62, 0.2),
  hit: new THREE.BoxGeometry(0.95, 2.0, 0.85),
  shelf: new THREE.BoxGeometry(1.55, 0.045, 7.2),
  shelfBack: new THREE.BoxGeometry(0.06, 3.2, 7.4),
  tableTop: new THREE.BoxGeometry(2.35, 0.05, 1.15),
  tableBody: new THREE.BoxGeometry(2.1, 0.62, 0.95),
  window: new THREE.PlaneGeometry(3.5, 2.45),
  cove: new THREE.BoxGeometry(3.2, 0.06, 0.55),
  column: new THREE.CylinderGeometry(0.2, 0.22, 4.2, 16),
  vase: new THREE.CylinderGeometry(0.12, 0.16, 0.55, 14),
  plant: new THREE.SphereGeometry(0.28, 12, 10)
};

const mats = {};

function loadMap(url, repeatX = 1, repeatY = 1) {
  const tex = textureLoader.load(url);
  tex.colorSpace = THREE.SRGBColorSpace;
  tex.wrapS = tex.wrapT = THREE.RepeatWrapping;
  tex.anisotropy = ANISO;
  tex.repeat.set(repeatX, repeatY);
  return tex;
}

function initMaterials() {
  mats.floor = new THREE.MeshStandardMaterial({
    map: loadMap("/images/env/boutique-floor.jpg", 6, 5.5),
    roughness: 0.48,
    metalness: 0.04
  });
  mats.wall = new THREE.MeshStandardMaterial({
    map: loadMap("/images/env/boutique-wall.jpg", 3, 1.4),
    roughness: 0.9,
    metalness: 0
  });
  mats.ceiling = new THREE.MeshStandardMaterial({ color: 0xf8f4ec, roughness: 1, metalness: 0 });
  mats.woodDark = new THREE.MeshStandardMaterial({ color: 0x3d2a1c, roughness: 0.62, metalness: 0.06 });
  mats.woodWarm = new THREE.MeshStandardMaterial({ color: 0x8b6438, roughness: 0.55, metalness: 0.05 });
  mats.marble = new THREE.MeshStandardMaterial({ color: 0xefe8dc, roughness: 0.22, metalness: 0.12 });
  mats.brass = new THREE.MeshStandardMaterial({ color: 0xc4a05a, roughness: 0.28, metalness: 0.85 });
  mats.metal = new THREE.MeshStandardMaterial({ color: 0x2c2f34, roughness: 0.38, metalness: 0.72 });
  mats.trim = new THREE.MeshStandardMaterial({ color: 0x5a402c, roughness: 0.7, metalness: 0.08 });
  mats.rug = new THREE.MeshStandardMaterial({
    map: loadMap("/images/env/boutique-rug.jpg", 2.2, 5.5),
    roughness: 0.95,
    metalness: 0
  });
  mats.sky = new THREE.MeshBasicMaterial({ map: loadMap("/images/env/boutique-sky.jpg", 1, 1) });
  mats.emissive = new THREE.MeshStandardMaterial({
    color: 0xfff3df,
    emissive: 0xffe0b0,
    emissiveIntensity: 1.55,
    roughness: 1,
    metalness: 0
  });
  mats.glass = new THREE.MeshStandardMaterial({
    color: 0xdceaf5,
    transparent: true,
    opacity: 0.16,
    roughness: 0.08,
    metalness: 0.15,
    depthWrite: false
  });
  mats.foliage = new THREE.MeshStandardMaterial({ color: 0x4f6b4a, roughness: 0.85, metalness: 0 });
  mats.ceramic = new THREE.MeshStandardMaterial({ color: 0xd8cfc2, roughness: 0.45, metalness: 0.05 });
  mats.photoFallback = new THREE.MeshStandardMaterial({ color: 0xe8dfd2, roughness: 0.75, metalness: 0 });
}

function add(meshObj, cast = false, receive = true) {
  meshObj.castShadow = cast;
  meshObj.receiveShadow = receive;
  scene.add(meshObj);
  return meshObj;
}

function box(w, h, d, mat, x, y, z, cast = false) {
  const m = new THREE.Mesh(new THREE.BoxGeometry(w, h, d), mat);
  m.position.set(x, y, z);
  return add(m, cast, true);
}

function buildBoutique() {
  initMaterials();

  const floor = new THREE.Mesh(GEO.floor, mats.floor);
  floor.rotation.x = -Math.PI / 2;
  add(floor, false, true);

  const rug = new THREE.Mesh(new THREE.PlaneGeometry(3.4, 12.2), mats.rug);
  rug.rotation.x = -Math.PI / 2;
  rug.position.set(0, 0.012, -0.35);
  add(rug, false, true);

  box(3.55, 0.01, 12.35, mats.woodWarm, 0, 0.006, -0.35);

  add(new THREE.Mesh(GEO.wallBack, mats.wall), false, true).position.set(0, 2.2, -9.15);
  const left = new THREE.Mesh(GEO.wallSide, mats.wall);
  left.position.set(-10.6, 2.2, 0.4);
  add(left);
  const right = left.clone();
  right.position.x = 10.6;
  add(right);

  const ceiling = new THREE.Mesh(GEO.ceiling, mats.ceiling);
  ceiling.rotation.x = Math.PI / 2;
  ceiling.position.y = 4.35;
  add(ceiling, false, false);

  // Baseboards & crown
  box(21.5, 0.14, 0.08, mats.trim, 0, 0.07, -9.02);
  box(21.5, 0.1, 0.08, mats.trim, 0, 4.22, -9.02);
  box(0.08, 0.14, 19.2, mats.trim, -10.48, 0.07, 0.35);
  box(0.08, 0.14, 19.2, mats.trim, 10.48, 0.07, 0.35);

  // Ceiling beams + cove lights
  for (let i = -3; i <= 3; i++) {
    box(0.14, 0.16, 18.5, mats.woodDark, i * 2.7, 4.22, 0.2);
  }
  [[-3.4, -1.1], [0, -1.1], [3.4, -1.1], [-3.4, -4.4], [0, -4.4], [3.4, -4.4], [0, 1.6]].forEach(([x, z]) => {
    const cove = new THREE.Mesh(GEO.cove, mats.emissive);
    cove.position.set(x, 4.18, z);
    add(cove, false, false);
    const lamp = new THREE.PointLight(0xffefd4, isMobile ? 10 : 11, 7.2, 2);
    lamp.position.set(x, 3.85, z);
    scene.add(lamp);
  });

  // Storefront windows with sky + glass
  [-5.0, 0, 5.0].forEach((x) => {
    const sky = new THREE.Mesh(GEO.window, mats.sky);
    sky.position.set(x, 2.45, -9.24);
    scene.add(sky);
    const glass = new THREE.Mesh(GEO.window, mats.glass);
    glass.position.set(x, 2.45, -9.05);
    scene.add(glass);
    box(3.7, 0.08, 0.1, mats.brass, x, 3.7, -9.1, true);
    box(3.7, 0.08, 0.1, mats.brass, x, 1.2, -9.1, true);
    box(0.08, 2.55, 0.1, mats.brass, x - 1.78, 2.45, -9.1, true);
    box(0.08, 2.55, 0.1, mats.brass, x + 1.78, 2.45, -9.1, true);
    box(0.05, 2.55, 0.08, mats.brass, x, 2.45, -9.1);
  });

  // Brand sign
  box(4.0, 0.62, 0.08, mats.woodDark, 0, 3.95, -9.0, true);
  const brand = makeBrandPlate();
  brand.position.set(0, 3.95, -8.95);
  scene.add(brand);

  // Architectural columns
  [-6.8, 6.8].forEach((x) => {
    const col = new THREE.Mesh(GEO.column, mats.marble);
    col.position.set(x, 2.1, -5.2);
    add(col, true, true);
    box(0.65, 0.1, 0.65, mats.brass, x, 0.05, -5.2, true);
    box(0.55, 0.08, 0.55, mats.brass, x, 4.18, -5.2);
  });

  // Wall bays
  buildWallBay(-9.7, 1);
  buildWallBay(9.7, -1);

  // Zone signs on side walls
  const leftSign = makeZoneSign("کفش و شلوار");
  leftSign.position.set(-9.55, 3.55, -2.4);
  leftSign.rotation.y = Math.PI / 2;
  leftSign.userData.shelf = { title: "شلوار", slot: "bottom" };
  scene.add(leftSign);
  clickables.push(leftSign);
  const rightSign = makeZoneSign("اکسسوری");
  rightSign.position.set(9.55, 3.55, -2.4);
  rightSign.rotation.y = -Math.PI / 2;
  scene.add(rightSign);
  const centerSign = makeZoneSign("پوشاک");
  centerSign.position.set(0, 3.55, -8.95);
  scene.add(centerSign);

  // Center display tables
  buildTable(-2.75, -0.55);
  buildTable(2.75, -0.55);
  buildTable(0, -3.7, 2.0, 0.95);

  // Checkout desk
  box(2.7, 0.9, 0.88, mats.marble, 3.7, 0.45, 5.9, true);
  box(2.85, 0.04, 1.0, mats.woodDark, 3.7, 0.92, 5.9, true);
  box(0.08, 0.5, 0.7, mats.brass, 2.45, 1.2, 5.9, true);

  // Soft seating
  box(2.1, 0.4, 0.72, mats.rug, -4.4, 0.28, 6.1, true);
  box(2.2, 0.08, 0.8, mats.woodDark, -4.4, 0.08, 6.1);

  // Decor plants
  placeDecor(-7.8, 6.2);
  placeDecor(7.8, 6.2);
  placeDecor(-8.2, -7.4);
  placeDecor(8.2, -7.4);

  // Lighting — cinematic boutique
  scene.add(new THREE.AmbientLight(0xf6efe4, 0.28));
  scene.add(new THREE.HemisphereLight(0xfff7ec, 0x8d7a62, 0.55));

  const sun = new THREE.DirectionalLight(0xfff0d8, 1.45);
  sun.position.set(-5.5, 10, 3.5);
  sun.castShadow = true;
  sun.shadow.mapSize.set(1024, 1024);
  sun.shadow.bias = -0.0002;
  sun.shadow.normalBias = 0.03;
  const cam = sun.shadow.camera;
  cam.near = 1;
  cam.far = 32;
  cam.left = -11;
  cam.right = 11;
  cam.top = 11;
  cam.bottom = -11;
  scene.add(sun);

  const windowFill = new THREE.DirectionalLight(0xd8e6f2, 0.48);
  windowFill.position.set(0, 3.4, -12);
  scene.add(windowFill);

  // Track spots
  [[-2.4, -1.2], [2.4, -1.2], [0, -3.5], [-2.6, 0.9], [2.6, 0.9]].forEach(([x, z]) => {
    const spot = new THREE.SpotLight(0xfff3e2, isMobile ? 20 : 22, 13, Math.PI / 7.5, 0.5, 1.4);
    spot.position.set(x, 4.0, z);
    spot.target.position.set(x * 0.3, 0.4, z - 0.35);
    scene.add(spot);
    scene.add(spot.target);
    box(0.5, 0.05, 0.12, mats.metal, x, 4.12, z);
  });
}

function buildWallBay(x, facing) {
  const z = -2.5;
  const back = new THREE.Mesh(GEO.shelfBack, mats.woodDark);
  back.position.set(x + facing * 0.4, 1.85, z);
  add(back, true, true);
  [0.95, 1.9, 2.85].forEach((y) => {
    const shelf = new THREE.Mesh(GEO.shelf, mats.woodWarm);
    shelf.position.set(x + facing * 0.75, y, z);
    add(shelf, true, true);
  });
  // vertical brass posts
  for (let i = 0; i < 4; i++) {
    box(0.05, 3.15, 0.05, mats.brass, x + facing * 0.55, 1.85, z - 3.0 + i * 2.0, true);
  }
}

function buildTable(x, z, w = 2.35, d = 1.15) {
  const top = new THREE.Mesh(new THREE.BoxGeometry(w, 0.05, d), mats.marble);
  top.position.set(x, 0.78, z);
  add(top, true, true);
  const body = new THREE.Mesh(new THREE.BoxGeometry(w * 0.9, 0.62, d * 0.82), mats.woodDark);
  body.position.set(x, 0.4, z);
  add(body, true, true);
  [[-1, -1], [1, -1], [-1, 1], [1, 1]].forEach(([sx, sz]) => {
    box(0.07, 0.72, 0.07, mats.brass, x + sx * w * 0.38, 0.36, z + sz * d * 0.34, true);
  });
}

function placeDecor(x, z) {
  const vase = new THREE.Mesh(GEO.vase, mats.ceramic);
  vase.position.set(x, 0.28, z);
  add(vase, true, true);
  const leaf = new THREE.Mesh(GEO.plant, mats.foliage);
  leaf.position.set(x, 0.72, z);
  leaf.scale.set(1, 1.15, 1);
  add(leaf, true, false);
}

function makeBrandPlate() {
  const c = document.createElement("canvas");
  c.width = 1024;
  c.height = 160;
  const ctx = c.getContext("2d");
  const g = ctx.createLinearGradient(0, 0, 1024, 0);
  g.addColorStop(0, "#2f2116");
  g.addColorStop(0.5, "#4a3424");
  g.addColorStop(1, "#2f2116");
  ctx.fillStyle = g;
  ctx.fillRect(0, 0, 1024, 160);
  ctx.strokeStyle = "rgba(196,160,90,0.7)";
  ctx.lineWidth = 4;
  ctx.strokeRect(18, 18, 988, 124);
  ctx.fillStyle = "#f3e6d0";
  ctx.font = "700 68px Vazirmatn, Tahoma, sans-serif";
  ctx.textAlign = "center";
  ctx.textBaseline = "middle";
  ctx.fillText("دو قلوها", 512, 88);
  const tex = new THREE.CanvasTexture(c);
  tex.colorSpace = THREE.SRGBColorSpace;
  return new THREE.Mesh(
    new THREE.PlaneGeometry(3.75, 0.5),
    new THREE.MeshStandardMaterial({ map: tex, roughness: 0.55, metalness: 0.08 })
  );
}

// Boutique zoning by category:
// left shelves  = shoes + pants/shorts
// right shelves = accessories / glasses / watches / hats / belts
// center aisle  = clothing + jackets
function zoneForCategory(cat) {
  const c = Number(cat) || 0;
  if (c === 5 || c === 2 || c === 3) return "left"; // sneakers, pants, socks
  if (c === 4 || c === 7 || c === 8 || c === 9 || c === 10) return "right"; // glasses, accessories, hat, belt, watch
  return "center"; // clothing, jacket, fallback
}

function makeShelfSlots(side, count) {
  const slots = [];
  // In front of the bay, facing the aisle. The old x sat inside the shelf box,
  // so pants were hidden behind the plank and clicks missed.
  const x = side === "left" ? -7.92 : 7.92;
  const yaw = side === "left" ? Math.PI / 2 : -Math.PI / 2;
  const cols = Math.max(1, Math.ceil(count / 3));
  const z0 = -6.3;
  const z1 = 0.5;
  for (let i = 0; i < count; i++) {
    const col = Math.floor(i / 3);
    const row = i % 3;
    const z = cols === 1 ? (z0 + z1) / 2 : z0 + ((z1 - z0) * col) / (cols - 1);
    slots.push({
      x,
      y: 0.92 + row * 0.95,
      z,
      yaw,
      wall: true,
      style: side === "left" ? "shoeShelf" : "accShelf"
    });
  }
  return slots;
}

function makeCenterSlots(count) {
  const slots = [];
  const rows = [
    { z: 1.05, xs: [-2.8, -1.0, 1.0, 2.8] },
    { z: -1.15, xs: [-2.8, -1.0, 1.0, 2.8] },
    { z: -3.35, xs: [-2.2, 0, 2.2] },
    { z: -5.4, xs: [-2.6, -0.85, 0.85, 2.6] }
  ];
  for (const row of rows) {
    for (const x of row.xs) {
      slots.push({ x, y: 0, z: row.z, yaw: x < 0 ? 0.06 : -0.06, wall: false, style: "runway" });
    }
  }
  while (slots.length < count) {
    const i = slots.length;
    slots.push({
      x: ((i % 3) - 1) * 1.9,
      y: 0,
      z: -6.5 - Math.floor(i / 3) * 1.1,
      yaw: 0,
      wall: false,
      style: "runway"
    });
  }
  return slots.slice(0, count);
}

function assignSlots(products) {
  const left = [];
  const right = [];
  const center = [];
  products.forEach((p) => {
    const z = zoneForCategory(p.category);
    if (z === "left") left.push(p);
    else if (z === "right") right.push(p);
    else center.push(p);
  });

  // Prefer filling left shelf with shoes/pants; spill overflow to center
  const leftSlots = makeShelfSlots("left", left.length);
  const rightSlots = makeShelfSlots("right", right.length);
  const centerSlots = makeCenterSlots(center.length + Math.max(0, left.length - leftSlots.length) + Math.max(0, right.length - rightSlots.length));

  const placed = [];
  left.forEach((p, i) => {
    if (leftSlots[i]) placed.push({ product: p, slot: leftSlots[i] });
    else placed.push({ product: p, slot: centerSlots.shift() || makeCenterSlots(1)[0] });
  });
  right.forEach((p, i) => {
    if (rightSlots[i]) placed.push({ product: p, slot: rightSlots[i] });
    else placed.push({ product: p, slot: centerSlots.shift() || makeCenterSlots(1)[0] });
  });
  center.forEach((p) => {
    placed.push({ product: p, slot: centerSlots.shift() || makeCenterSlots(1)[0] });
  });
  return placed;
}

function makeZoneSign(text) {
  const c = document.createElement("canvas");
  c.width = 512;
  c.height = 128;
  const ctx = c.getContext("2d");
  ctx.fillStyle = "#3a2a1c";
  ctx.fillRect(0, 0, 512, 128);
  ctx.strokeStyle = "rgba(196,160,90,0.75)";
  ctx.lineWidth = 4;
  ctx.strokeRect(12, 12, 488, 104);
  ctx.fillStyle = "#f2e6d4";
  ctx.font = "700 42px Vazirmatn, Tahoma, sans-serif";
  ctx.textAlign = "center";
  ctx.textBaseline = "middle";
  ctx.fillText(text, 256, 68);
  const tex = new THREE.CanvasTexture(c);
  tex.colorSpace = THREE.SRGBColorSpace;
  return new THREE.Mesh(
    new THREE.PlaneGeometry(2.4, 0.48),
    new THREE.MeshStandardMaterial({ map: tex, roughness: 0.55, metalness: 0.08 })
  );
}

function applyPhoto(tex, mat) {
  tex.colorSpace = THREE.SRGBColorSpace;
  tex.anisotropy = ANISO;
  tex.minFilter = THREE.LinearMipmapLinearFilter;
  tex.magFilter = THREE.LinearFilter;
  tex.generateMipmaps = true;
  mat.map = tex;
  mat.color.set(0xffffff);
  mat.emissiveMap = tex;
  mat.emissive.set(0xffffff);
  mat.emissiveIntensity = 0.12;
  mat.roughness = 0.7;
  mat.metalness = 0;
  mat.needsUpdate = true;
}

function makeProductCard(product, slot) {
  const g = new THREE.Group();
  const photoMat = mats.photoFallback.clone();
  photoMat.side = THREE.DoubleSide;
  const style = slot.style || (slot.wall ? "shelf" : "floor");
  const cat = Number(product.category) || 0;
  const isShoeCat = cat === 5; // sneakers only — wide shelf display
  const isPantsCat = cat === 2 || cat === 3; // pants / socks — tall shelf
  const isAccCat = cat === 4 || cat === 7 || cat === 8 || cat === 9 || cat === 10;

  if (slot.wall || style === "shoe" || style === "shelf" || style === "accessory" || style === "shoeShelf" || style === "accShelf") {
    const isShoe = isShoeCat || style === "shoe";
    const isPants = isPantsCat && !isShoe;
    const isAcc = !isShoe && !isPants && (isAccCat || style === "accessory" || style === "accShelf");

    // Niche / shelf recess
    const niche = new THREE.Mesh(
      new THREE.BoxGeometry(isShoe ? 0.95 : 0.78, isShoe ? 0.08 : 0.06, isShoe ? 0.55 : 0.48),
      mats.woodWarm
    );
    niche.position.set(0, 0.04, 0.05);
    g.add(niche);

    if (isShoe) {
      // Boutique shoe plinth + tilted landscape photo
      const plinth = new THREE.Mesh(
        new THREE.BoxGeometry(0.92, 0.07, 0.48),
        mats.woodDark
      );
      plinth.position.set(0, 0.08, 0.08);
      g.add(plinth);

      const riser = new THREE.Mesh(
        new THREE.BoxGeometry(0.8, 0.09, 0.38),
        mats.marble
      );
      riser.position.set(0, 0.16, 0.12);
      g.add(riser);

      const trim = new THREE.Mesh(
        new THREE.BoxGeometry(0.82, 0.015, 0.015),
        mats.brass
      );
      trim.position.set(0, 0.21, 0.31);
      g.add(trim);

      const frame = new THREE.Mesh(
        new THREE.BoxGeometry(0.9, 0.58, 0.04),
        mats.metal
      );
      frame.position.set(0, 0.54, 0.02);
      frame.rotation.x = -0.18;
      g.add(frame);

      const matte = new THREE.Mesh(
        new THREE.BoxGeometry(0.84, 0.52, 0.01),
        mats.woodWarm
      );
      matte.position.set(0, 0.54, 0.04);
      matte.rotation.x = -0.18;
      g.add(matte);

      const photo = new THREE.Mesh(new THREE.PlaneGeometry(0.8, 0.48), photoMat);
      photo.position.set(0, 0.54, 0.05);
      photo.rotation.x = -0.18;
      g.add(photo);

      const hit = new THREE.Mesh(GEO.hit, new THREE.MeshBasicMaterial({ visible: false }));
      hit.scale.set(0.9, 0.55, 0.5);
      hit.position.set(0, 0.42, 0.12);
      g.add(hit);

      loadImage(product, photoMat);
      g.userData.product = product;
      hit.userData.product = product;
      photo.userData.product = product;
      clickables.push(hit, photo);
      return g;
    }

    if (isPants) {
      // Tall hanging-style pants / shorts shelf card
      const hanger = new THREE.Mesh(
        new THREE.CylinderGeometry(0.012, 0.012, 0.55, 8),
        mats.metal
      );
      hanger.rotation.z = Math.PI / 2;
      hanger.position.set(0, 0.95, 0.05);
      g.add(hanger);

      const frame = new THREE.Mesh(
        new THREE.BoxGeometry(0.58, 0.95, 0.035),
        mats.woodDark
      );
      frame.position.set(0, 0.48, 0.02);
      g.add(frame);

      const photo = new THREE.Mesh(new THREE.PlaneGeometry(0.62, 1.02), photoMat);
      photo.position.set(0, 0.52, 0.08);
      g.add(photo);

      const plate = makeNamePlate(product.name || "شلوار", product.code || formatPrice(product.price));
      plate.position.set(0, -0.08, 0.22);
      plate.scale.set(0.72, 0.72, 1);
      g.add(plate);

      const hit = new THREE.Mesh(
        GEO.hit,
        new THREE.MeshBasicMaterial({ transparent: true, opacity: 0, depthWrite: false })
      );
      hit.scale.set(0.95, 0.85, 0.55);
      hit.position.set(0, 0.5, 0.16);
      g.add(hit);

      loadImage(product, photoMat);
      g.userData.product = product;
      hit.userData.product = product;
      photo.userData.product = product;
      clickables.push(hit, photo);
      return g;
    }

    if (isAcc) {
      // Jewelry / accessory display case with brass frame
      [[-0.22, 0.14], [0.22, 0.14], [-0.22, -0.1], [0.22, -0.1]].forEach(([x, z]) => {
        const foot = new THREE.Mesh(new THREE.CylinderGeometry(0.02, 0.025, 0.06, 8), mats.brass);
        foot.position.set(x, 0.05, z);
        g.add(foot);
      });

      const caseBody = new THREE.Mesh(
        new THREE.BoxGeometry(0.62, 0.09, 0.42),
        mats.woodDark
      );
      caseBody.position.set(0, 0.12, 0.06);
      g.add(caseBody);

      const tray = new THREE.Mesh(
        new THREE.BoxGeometry(0.54, 0.02, 0.34),
        mats.marble
      );
      tray.position.set(0, 0.175, 0.06);
      g.add(tray);

      const ring = new THREE.Mesh(
        new THREE.TorusGeometry(0.14, 0.012, 8, 24),
        mats.brass
      );
      ring.rotation.x = Math.PI / 2;
      ring.position.set(0, 0.19, 0.06);
      g.add(ring);

      const frame = new THREE.Mesh(
        new THREE.BoxGeometry(0.52, 0.52, 0.035),
        mats.brass
      );
      frame.position.set(0, 0.5, 0.01);
      g.add(frame);

      const backing = new THREE.Mesh(
        new THREE.BoxGeometry(0.46, 0.46, 0.012),
        mats.woodWarm
      );
      backing.position.set(0, 0.5, 0.03);
      g.add(backing);

      const photo = new THREE.Mesh(new THREE.PlaneGeometry(0.44, 0.44), photoMat);
      photo.position.set(0, 0.5, 0.04);
      g.add(photo);

      const hit = new THREE.Mesh(GEO.hit, new THREE.MeshBasicMaterial({ visible: false }));
      hit.scale.set(0.7, 0.55, 0.45);
      hit.position.set(0, 0.42, 0.08);
      g.add(hit);

      loadImage(product, photoMat);
      g.userData.product = product;
      hit.userData.product = product;
      photo.userData.product = product;
      clickables.push(hit, photo);
      return g;
    }

    // Generic shelf frame
    const outer = new THREE.Mesh(GEO.frameOuter, mats.brass);
    outer.scale.set(0.88, 0.88, 1);
    outer.position.set(0, 0.48, 0);
    g.add(outer);

    const photo = new THREE.Mesh(GEO.photo, photoMat);
    photo.scale.set(0.88, 0.88, 1);
    photo.position.set(0, 0.48, 0.03);
    photo.rotation.x = -0.05;
    outer.rotation.x = -0.05;
    g.add(photo);

    const hit = new THREE.Mesh(GEO.hit, new THREE.MeshBasicMaterial({ visible: false }));
    hit.scale.set(0.7, 0.55, 0.4);
    hit.position.set(0, 0.45, 0.08);
    g.add(hit);

    loadImage(product, photoMat);
    g.userData.product = product;
    hit.userData.product = product;
    photo.userData.product = product;
    clickables.push(hit, photo);
    return g;
  }

  const isTable = style === "table";
  const plinth = new THREE.Mesh(GEO.plinth, mats.woodDark);
  plinth.position.y = isTable ? 0.12 : 0.26;
  plinth.scale.set(isTable ? 0.75 : 1, isTable ? 0.45 : 1, isTable ? 0.75 : 1);
  plinth.castShadow = true;
  plinth.receiveShadow = true;
  g.add(plinth);

  const top = new THREE.Mesh(GEO.top, mats.marble);
  top.position.y = isTable ? 0.24 : 0.54;
  top.scale.set(isTable ? 0.75 : 1, 1, isTable ? 0.75 : 1);
  top.castShadow = true;
  g.add(top);

  const ring = new THREE.Mesh(
    new THREE.TorusGeometry(isTable ? 0.26 : 0.34, 0.012, 8, 24),
    mats.brass
  );
  ring.rotation.x = Math.PI / 2;
  ring.position.y = 0.02;
  g.add(ring);

  const frameY = isTable ? 0.85 : 1.38;
  const outer = new THREE.Mesh(GEO.frameOuter, mats.metal);
  outer.position.set(0, frameY, 0);
  if (isTable) outer.scale.set(0.78, 0.72, 1);
  outer.castShadow = true;
  g.add(outer);

  const brassEdge = new THREE.Mesh(
    new THREE.BoxGeometry(isTable ? 0.62 : 0.78, isTable ? 0.78 : 1.04, 0.015),
    mats.brass
  );
  brassEdge.position.set(0, frameY, -0.01);
  g.add(brassEdge);

  const photo = new THREE.Mesh(GEO.photo, photoMat);
  photo.position.set(0, frameY, 0.025);
  if (isTable) photo.scale.set(0.78, 0.72, 1);
  g.add(photo);

  const plate = makeNamePlate(product.name || "محصول", formatPrice(product.price));
  plate.position.set(0, isTable ? 0.18 : 0.36, isTable ? 0.24 : 0.31);
  plate.rotation.x = -0.18;
  if (isTable) plate.scale.set(0.85, 0.85, 1);
  g.add(plate);

  const hit = new THREE.Mesh(GEO.hit, new THREE.MeshBasicMaterial({ visible: false }));
  hit.position.y = isTable ? 0.55 : 1.0;
  if (isTable) hit.scale.set(0.8, 0.65, 0.8);
  g.add(hit);

  loadImage(product, photoMat);

  g.userData.product = product;
  hit.userData.product = product;
  photo.userData.product = product;
  clickables.push(hit, photo);
  return g;
}

function loadImage(product, mat) {
  if (!product.imageUrl) return;
  textureLoader.load(product.imageUrl, (tex) => applyPhoto(tex, mat), undefined, () => {
    const alt = String(product.imageUrl).replace(/\.jpg$/i, ".svg");
    if (alt !== product.imageUrl) textureLoader.load(alt, (tex) => applyPhoto(tex, mat));
  });
}

function makeNamePlate(name, price) {
  const c = document.createElement("canvas");
  c.width = 512;
  c.height = 160;
  const ctx = c.getContext("2d");
  ctx.fillStyle = "#2a2118";
  roundRect(ctx, 0, 0, 512, 160, 18);
  ctx.fill();
  ctx.strokeStyle = "rgba(196,160,90,0.65)";
  ctx.lineWidth = 4;
  roundRect(ctx, 10, 10, 492, 140, 14);
  ctx.stroke();
  ctx.fillStyle = "#f4ead8";
  ctx.font = "600 28px Vazirmatn, Tahoma, sans-serif";
  ctx.textAlign = "center";
  ctx.textBaseline = "middle";
  const t = name.length > 20 ? name.slice(0, 20) + "…" : name;
  ctx.fillText(t, 256, 58);
  ctx.fillStyle = "#d4b483";
  ctx.font = "700 24px Vazirmatn, Tahoma, sans-serif";
  ctx.fillText(price, 256, 108);
  const tex = new THREE.CanvasTexture(c);
  tex.colorSpace = THREE.SRGBColorSpace;
  return new THREE.Mesh(
    GEO.plate,
    new THREE.MeshStandardMaterial({ map: tex, roughness: 0.5, metalness: 0.15 })
  );
}

function roundRect(ctx, x, y, w, h, r) {
  ctx.beginPath();
  ctx.moveTo(x + r, y);
  ctx.arcTo(x + w, y, x + w, y + h, r);
  ctx.arcTo(x + w, y + h, x, y + h, r);
  ctx.arcTo(x, y + h, x, y, r);
  ctx.arcTo(x, y, x + w, y, r);
  ctx.closePath();
}

function placeProducts() {
  const list = markers.length ? markers.slice() : [];
  if (!list.length) {
    if (hint) hint.textContent = "محصولی موجود نیست — از پنل مدیریت اضافه کنید";
    return;
  }

  // Sort within zones: shoes first on left, clothing before jackets in center
  list.sort((a, b) => {
    const za = zoneForCategory(a.category);
    const zb = zoneForCategory(b.category);
    const zoneRank = { left: 0, center: 1, right: 2 };
    if (zoneRank[za] !== zoneRank[zb]) return zoneRank[za] - zoneRank[zb];
    const rank = (p) => {
      const c = Number(p.category) || 0;
      if (c === 5) return 0; // sneakers
      if (c === 2) return 1; // pants/shorts
      if (c === 3) return 2; // socks
      if (c === 1) return 3; // clothing
      if (c === 6) return 4; // jackets
      return 5;
    };
    return rank(a) - rank(b);
  });

  assignSlots(list).forEach(({ product, slot }, i) => {
    let s = slot;
    // Lower shelf rows for shoes / pants feel more natural
    if ((Number(product.category) === 5 || Number(product.category) === 2) && s.wall) {
      s = { ...s, style: "shoeShelf", y: Number(product.category) === 5 ? Math.min(s.y, 0.92) : s.y };
    }
    const item = makeProductCard(product, s);
    item.position.set(s.x, s.y, s.z);
    item.rotation.y = s.yaw || (i % 2 === 0 ? 0.04 : -0.04);
    scene.add(item);
    productGroups.push(item);
  });

  if (hint) hint.textContent = `${list.length} محصول در بوتیک — برای شروع وارد شوید`;
}

function formatPrice(n) {
  return new Intl.NumberFormat("fa-IR").format(n) + " تومان";
}

const OUTFIT_LABELS = {
  top: "بالاتنه",
  outer: "کت",
  bottom: "شلوار",
  shoes: "کفش",
  glasses: "عینک",
  hat: "کلاه",
  belt: "کمربند",
  watch: "ساعت",
  extra: "اکسسوری"
};

const SLOT_CATS = {
  top: [1],
  outer: [6],
  bottom: [2],
  shoes: [5],
  glasses: [4],
  hat: [8],
  belt: [9],
  watch: [10],
  extra: [3, 7]
};

const SLOT_QUERY = {
  top: "Clothing",
  outer: "Jacket",
  bottom: "Pants",
  shoes: "Sneakers",
  glasses: "Glasses",
  hat: "Hat",
  belt: "Belt",
  watch: "Watch"
};

function ensureModelPicker() {
  let picker = document.getElementById("modelPicker");
  const hud = document.getElementById("outfitHud");
  if (picker || !hud) return picker;
  const firstTitle = hud.querySelector(".outfit-title");
  const pickTitle = document.createElement("div");
  pickTitle.className = "outfit-title";
  pickTitle.textContent = "انتخاب مدل";
  picker = document.createElement("div");
  picker.id = "modelPicker";
  picker.className = "model-picker";
  if (firstTitle) {
    firstTitle.textContent = "لباس روی تن";
    hud.insertBefore(pickTitle, firstTitle);
    hud.insertBefore(picker, firstTitle);
  } else {
    hud.prepend(picker);
    hud.prepend(pickTitle);
  }
  picker.addEventListener("click", (e) => {
    const btn = e.target.closest("[data-model]");
    if (!btn) return;
    setActiveModel(btn.getAttribute("data-model"));
    const picked = MODELS.find((m) => m.id === mannequin?.modelId);
    showToast(picked ? `پرو روی ${picked.name}` : "مدل عوض شد");
  });
  return picker;
}

function renderModelPicker() {
  const picker = ensureModelPicker();
  if (!picker || !mannequin) return;
  picker.innerHTML = MODELS.map((m) => `
    <button type="button" class="model-pick ${m.id === mannequin.modelId ? "is-on" : ""}" data-model="${m.id}" aria-pressed="${m.id === mannequin.modelId}">
      <span class="model-face"><img src="${m.thumb}" alt="" width="44" height="44" decoding="async"></span>
      <span>${m.name}</span>
    </button>
  `).join("");
}

function setActiveModel(id) {
  const next = mannequins.find((m) => m.modelId === id) || mannequins[0];
  if (!next) return;
  mannequin = next;
  renderOutfit();
}

function renderOutfit() {
  if (!outfitSlots || !mannequin) return;
  renderModelPicker();
  outfitSlots.innerHTML = Object.entries(OUTFIT_LABELS)
    .map(([key, label]) => {
      const item = mannequin.outfit[key];
      return `<button type="button" class="outfit-slot" data-slot="${key}"><span>${label}</span><strong>${item ? item.name : "انتخاب"}</strong></button>`;
    })
    .join("");
}

function productsForCats(cats) {
  return markers.filter((p) => cats.includes(Number(p.category)));
}

function openProductList(title, products) {
  if (!nearbyList || !nearbyRail) return;
  const heading = nearbyRail.querySelector(".nearby-title");
  if (heading) heading.textContent = title;
  categoryListOpen = true;
  nearbyRail.hidden = false;
  nearbyRail.classList.add("is-open");
  storeDock?.classList.add("is-nearby-open");
  nearbyToggle?.setAttribute("aria-expanded", "true");

  if (!products.length) {
    nearbyList.innerHTML = `<p class="nearby-empty">در این بخش هنوز جنسی چیده نشده</p>`;
    return;
  }

  nearbyList.innerHTML = products
    .map((p) => {
      const href = p.href || (p.slug ? `/Products/Details/${encodeURIComponent(p.slug)}` : "");
      return `<button type="button" class="nearby-item" data-id="${p.id}" data-slug="${p.slug || ""}" data-href="${href}">
        <img src="${p.imageUrl || ""}" alt="" width="40" height="40" />
        <span><strong>${p.name}</strong><em>${p.code || formatPrice(p.price)}</em></span>
      </button>`;
    })
    .join("");

  nearbyList.querySelectorAll(".nearby-item").forEach((btn) => {
    btn.addEventListener("click", (e) => {
      e.preventDefault();
      e.stopPropagation();
      const slug = btn.getAttribute("data-slug");
      const found = markers.find((m) => m.slug === slug || String(m.id) === btn.getAttribute("data-id"));
      if (found) openPanel(found);
      else if (btn.getAttribute("data-href")) window.location.href = btn.getAttribute("data-href");
    });
  });
}

async function fetchCategory(name) {
  if (!name) return [];
  try {
    const res = await fetch(`/Products?category=${encodeURIComponent(name)}`, { headers: { Accept: "text/html" } });
    if (!res.ok) return [];
    const html = await res.text();
    const doc = new DOMParser().parseFromString(html, "text/html");
    return [...doc.querySelectorAll(".product-card")].map((card) => {
      const href = card.querySelector("a")?.getAttribute("href") || "";
      const slug = decodeURIComponent(href.split("/").filter(Boolean).pop() || "");
      const known = markers.find((m) => m.slug === slug);
      if (known) return known;
      return {
        id: slug,
        slug,
        name: card.querySelector("h3")?.textContent?.trim() || "محصول",
        imageUrl: card.querySelector("img")?.getAttribute("src") || "",
        code: card.querySelector(".code-chip")?.textContent?.trim() || "",
        price: 0,
        category: 0,
        href: href || `/Products/Details/${encodeURIComponent(slug)}`
      };
    }).filter((p) => p.slug);
  } catch {
    return [];
  }
}

async function showSlotProducts(slot) {
  const cats = SLOT_CATS[slot] || [];
  const title = OUTFIT_LABELS[slot] || "محصول";
  const token = ++categoryToken;
  const local = productsForCats(cats);
  openProductList(title, local);
  const remote = await fetchCategory(SLOT_QUERY[slot]);
  if (token !== categoryToken || !categoryListOpen) return;
  if (remote.length) openProductList(title, remote);
  else if (!local.length) openProductList(title, []);
}

function openPanel(product) {
  if (!product || !panel) return;
  categoryListOpen = false;
  const heading = nearbyRail?.querySelector(".nearby-title");
  if (heading) heading.textContent = "اجناس نزدیک";
  selectedProduct = product;
  panelProductId = product.id;
  panelTitle.textContent = product.name;
  panelPrice.textContent = formatPrice(product.price);
  panelMeta.textContent = product.code ? `کد ${product.code}` : "از بوتیک دو قلوها انتخاب شد";
  panelLink.href = `/Products/Details/${encodeURIComponent(product.slug)}`;
  if (panelImage) {
    panelImage.src = product.imageUrl || "/images/products/linen-shirt.jpg";
    panelImage.alt = product.name || "";
  }
  panel.classList.add("open");
  if (nearbyRail) nearbyRail.classList.remove("is-open");
  storeDock?.classList.remove("is-nearby-open");
  if (nearbyToggle) nearbyToggle.setAttribute("aria-expanded", "false");
  if (hintInside) hintInside.textContent = "پوشیدن روی مدل · افزودن به سبد · جزئیات";
}

function closePanel() {
  panel?.classList.remove("open");
  panelProductId = null;
  selectedProduct = null;
  if (inside && hintInside) {
    hintInside.textContent = isMobile
      ? "بکشید برای نگاه · دکمه‌های حرکت · لمس محصول"
      : "دکمه‌های حرکت یا WASD · بکشید برای نگاه · کلیک روی محصول";
  }
}

function applyLook() {
  camera.rotation.order = "YXZ";
  camera.rotation.y = yaw;
  camera.rotation.x = pitch;
}

function updateNearby() {
  if (!nearbyList || !inside || !nearbyRail || categoryListOpen) return;
  const ranked = productGroups
    .map((g) => ({ p: g.userData.product, d: g.position.distanceToSquared(camera.position) }))
    .sort((a, b) => a.d - b.d)
    .slice(0, 4);

  const html = ranked
    .map(
      ({ p, d }) =>
        `<button type="button" class="nearby-item" data-id="${p.id}">
          <img src="${p.imageUrl || ""}" alt="" width="40" height="40" loading="lazy" decoding="async" />
          <span><strong>${p.name}</strong><em>${formatPrice(p.price)}</em></span>
          <small>${Math.sqrt(d).toFixed(1)}m</small>
        </button>`
    )
    .join("");

  if (html === lastNearbyHtml) return;
  lastNearbyHtml = html;
  nearbyList.innerHTML = html;
  nearbyList.querySelectorAll(".nearby-item").forEach((btn) => {
    btn.addEventListener("click", (e) => {
      e.preventDefault();
      e.stopPropagation();
      const found = markers.find((m) => String(m.id) === String(btn.getAttribute("data-id")));
      if (found) openPanel(found);
    });
  });
}

function enterStore() {
  inside = true;
  closePanel();
  stage?.classList.add("is-inside");
  document.body.classList.add("is-store-playing");
  if (intro) intro.hidden = true;
  if (hint) hint.hidden = true;
  if (insideBar) insideBar.hidden = false;
  if (nearbyRail) {
    nearbyRail.hidden = false;
    nearbyRail.classList.remove("is-open");
  }
  storeDock?.classList.remove("is-nearby-open");
  if (nearbyToggle) nearbyToggle.setAttribute("aria-expanded", "false");
  if (outfitHud) {
    outfitHud.classList.toggle("is-min", isMobile);
    outfitHud.hidden = false;
  }
  if (outfitToggle) {
    outfitToggle.setAttribute("aria-expanded", String(!isMobile));
    outfitToggle.textContent = isMobile ? "لباس روی تن" : "بستن جزئیات";
  }
  if (storeDock) storeDock.hidden = false;
  if (crosshair) {
    crosshair.hidden = false;
    crosshair.setAttribute("aria-hidden", "false");
  }
  camera.position.copy(ENTER_POS);
  camera.lookAt(LOOK_AT);
  const e = new THREE.Euler().setFromQuaternion(camera.quaternion, "YXZ");
  yaw = e.y;
  pitch = e.x;
  velocity.set(0, 0, 0);
  canvas?.focus({ preventScroll: true });
  closePanel();
  if (hintInside) {
    hintInside.textContent = isMobile
      ? "بکشید برای نگاه · مدل مرد را ببینید · لباس را بپوشانید"
      : "WASD حرکت · مدل مرد جلوی ورود · لباس را روی او بپوشانید";
  }
  updateNearby();
  renderOutfit();
}

function exitStore() {
  inside = false;
  dragging = false;
  stage?.classList.remove("is-inside");
  document.body.classList.remove("is-store-playing");
  if (intro) intro.hidden = false;
  if (hint) hint.hidden = true; // keep landing clean — no control hints outside store
  if (insideBar) insideBar.hidden = true;
  if (nearbyRail) nearbyRail.hidden = true;
  if (storeDock) storeDock.hidden = true;
  if (outfitHud) outfitHud.hidden = true;
  if (crosshair) {
    crosshair.hidden = true;
    crosshair.setAttribute("aria-hidden", "true");
  }
  if (nearbyList) nearbyList.innerHTML = "";
  lastNearbyHtml = "";
  closePanel();
  velocity.set(0, 0, 0);
  keys.w = keys.a = keys.s = keys.d = false;
}

panelClose?.addEventListener("click", (e) => {
  e.preventDefault();
  e.stopPropagation();
  closePanel();
});
enterBtn?.addEventListener("click", (e) => {
  e.preventDefault();
  enterStore();
});
nearbyToggle?.addEventListener("click", (e) => {
  e.preventDefault();
  e.stopPropagation();
  if (categoryListOpen && nearbyRail?.classList.contains("is-open")) {
    categoryListOpen = false;
    categoryToken++;
    const heading = nearbyRail.querySelector(".nearby-title");
    if (heading) heading.textContent = "اجناس نزدیک";
    lastNearbyHtml = "";
    nearbyRail.classList.remove("is-open");
    storeDock?.classList.remove("is-nearby-open");
    nearbyToggle.setAttribute("aria-expanded", "false");
    updateNearby();
    return;
  }
  const open = nearbyRail?.classList.toggle("is-open");
  storeDock?.classList.toggle("is-nearby-open", !!open);
  nearbyToggle.setAttribute("aria-expanded", String(!!open));
  if (open) updateNearby();
});
outfitToggle?.addEventListener("click", (e) => {
  e.preventDefault();
  e.stopPropagation();
  if (!outfitHud) return;
  const collapsed = outfitHud.classList.toggle("is-min");
  outfitToggle.setAttribute("aria-expanded", String(!collapsed));
  outfitToggle.textContent = collapsed ? "لباس روی تن" : "بستن جزئیات";
});
exitBtn?.addEventListener("click", (e) => {
  e.preventDefault();
  window.location.href = "/";
});

panelWear?.addEventListener("click", (e) => {
  e.preventDefault();
  e.stopPropagation();
  if (!selectedProduct || !mannequin) {
    showToast("ابتدا یک محصول را انتخاب کنید");
    return;
  }
  const worn = mannequin.wear(selectedProduct);
  renderOutfit();
  if (!worn) {
    showToast("عکس پرو این کالا هنوز آماده نیست");
    return;
  }
  showToast(`${selectedProduct.name} روی مدل نشست`);
  if (hintInside) hintInside.textContent = "لباس روی مدل مرد اعمال شد · دور او بچرخید";
});

document.getElementById("modelPicker")?.addEventListener("click", (e) => {
  const btn = e.target.closest("[data-model]");
  if (!btn) return;
  setActiveModel(btn.getAttribute("data-model"));
  const picked = MODELS.find((m) => m.id === mannequin?.modelId);
  showToast(picked ? `پرو روی ${picked.name}` : "مدل عوض شد");
});

outfitReset?.addEventListener("click", (e) => {
  e.preventDefault();
  mannequin?.reset();
  renderOutfit();
  showToast("لباس مدل به حالت اول برگشت");
});

panelAdd?.addEventListener("click", async (e) => {
  e.preventDefault();
  e.stopPropagation();
  if (!panelProductId) {
    showToast("ابتدا یک محصول را انتخاب کنید");
    return;
  }
  panelAdd.disabled = true;
  panelAdd.textContent = "در حال افزودن…";
  try {
    const res = await fetch("/api/cart/add", {
      method: "POST",
      headers: { "Content-Type": "application/json", Accept: "application/json" },
      body: JSON.stringify({ productId: panelProductId, quantity: 1 })
    });
    const data = await res.json().catch(() => ({}));
    if (res.ok) {
      bumpCartBadge(data.itemCount ?? data.ItemCount);
      showToast("به سبد اضافه شد");
      panelAdd.textContent = "اضافه شد";
      setTimeout(() => {
        panelAdd.textContent = "افزودن به سبد";
        panelAdd.disabled = false;
      }, 900);
    } else {
      showToast(data.error || "خطا در افزودن");
      panelAdd.textContent = "افزودن به سبد";
      panelAdd.disabled = false;
    }
  } catch (err) {
    console.error(err);
    showToast("اتصال برقرار نشد");
    panelAdd.textContent = "افزودن به سبد";
    panelAdd.disabled = false;
  }
});

function bumpCartBadge(count) {
  const chip = document.querySelector(".cart-chip");
  if (!chip) return;
  let em = chip.querySelector(".cart-count");
  if (!em && count > 0) {
    em = document.createElement("em");
    em.className = "cart-count";
    chip.appendChild(em);
  }
  if (em) em.textContent = String(count ?? "");
}

function showToast(msg) {
  let t = document.querySelector(".toast");
  if (!t) {
    t = document.createElement("div");
    t.className = "toast";
    document.body.appendChild(t);
  }
  t.textContent = msg;
  t.classList.add("show");
  clearTimeout(showToast._t);
  showToast._t = setTimeout(() => t.classList.remove("show"), 2200);
}

function onResize() {
  const w = canvas.clientWidth || window.innerWidth;
  const h = canvas.clientHeight || Math.max(520, window.innerHeight - 70);
  camera.aspect = w / Math.max(h, 1);
  camera.updateProjectionMatrix();
  renderer.setSize(w, h, false);
}
window.addEventListener("resize", onResize, { passive: true });
onResize();

document.addEventListener("visibilitychange", () => {
  pageVisible = document.visibilityState === "visible";
  if (pageVisible) clock.getDelta();
});

document.addEventListener("keydown", (e) => {
  if (e.code === "Escape") {
    if (panel?.classList.contains("open")) {
      e.preventDefault();
      closePanel();
      return;
    }
    if (inside) {
      e.preventDefault();
      window.location.href = "/";
    }
    return;
  }
  if (e.code === "KeyE" && panel?.classList.contains("open") && panelProductId) {
    e.preventDefault();
    panelAdd?.click();
    return;
  }
  if (!inside) return;
  if (["KeyW", "ArrowUp", "KeyS", "ArrowDown", "KeyA", "ArrowLeft", "KeyD", "ArrowRight"].includes(e.code)) {
    e.preventDefault();
  }
  if (e.code === "KeyW" || e.code === "ArrowUp") keys.w = true;
  if (e.code === "KeyS" || e.code === "ArrowDown") keys.s = true;
  if (e.code === "KeyA" || e.code === "ArrowLeft") keys.a = true;
  if (e.code === "KeyD" || e.code === "ArrowRight") keys.d = true;
});
document.addEventListener("keyup", (e) => {
  if (e.code === "KeyW" || e.code === "ArrowUp") keys.w = false;
  if (e.code === "KeyS" || e.code === "ArrowDown") keys.s = false;
  if (e.code === "KeyA" || e.code === "ArrowLeft") keys.a = false;
  if (e.code === "KeyD" || e.code === "ArrowRight") keys.d = false;
});

if (movePad) {
  movePad.querySelectorAll("[data-dir]").forEach((btn) => {
    const dir = btn.getAttribute("data-dir");
    const set = (v) => {
      if (dir === "w") keys.w = v;
      if (dir === "s") keys.s = v;
      if (dir === "a") keys.a = v;
      if (dir === "d") keys.d = v;
      btn.classList.toggle("is-pressed", v);
    };
    btn.addEventListener("pointerdown", (e) => {
      e.preventDefault();
      e.stopPropagation();
      btn.setPointerCapture?.(e.pointerId);
      set(true);
    });
    const clear = () => set(false);
    btn.addEventListener("pointerup", clear);
    btn.addEventListener("pointercancel", clear);
    btn.addEventListener("lostpointercapture", clear);
  });
}

function pickFromEvent(e) {
  if (e.target && panel && panel.contains(e.target)) return;
  if (e.target && nearbyList && nearbyList.contains(e.target)) return;
  if (e.target && nearbyRail && nearbyRail.contains(e.target)) return;
  if (e.target && storeDock && storeDock.contains(e.target)) return;
  const rect = canvas.getBoundingClientRect();
  pointer.x = ((e.clientX - rect.left) / rect.width) * 2 - 1;
  pointer.y = -((e.clientY - rect.top) / rect.height) * 2 + 1;
  raycaster.setFromCamera(pointer, camera);
  const hits = raycaster.intersectObjects(clickables, false);
  if (hits.length) {
    if (hits[0].object.userData.mannequin) {
      const id = hits[0].object.userData.modelId;
      setActiveModel(id);
      const picked = MODELS.find((m) => m.id === id);
      showToast(picked ? `پرو روی ${picked.name} · لباس را بپوشانید` : "مدل انتخاب شد");
      return;
    }
    const shelf = hits[0].object.userData.shelf;
    if (shelf?.slot) {
      showSlotProducts(shelf.slot);
      return;
    }
    const p = hits[0].object.userData.product;
    if (p) openPanel(p);
  }
}

outfitSlots?.addEventListener("click", (e) => {
  const btn = e.target.closest("[data-slot]");
  if (!btn) return;
  e.preventDefault();
  e.stopPropagation();
  showSlotProducts(btn.getAttribute("data-slot"));
});

let pointerDownAt = null;
canvas.addEventListener("pointerdown", (e) => {
  if (e.button !== 0) return;
  if (!inside) {
    pickFromEvent(e);
    return;
  }
  pointerDownAt = { x: e.clientX, y: e.clientY, t: performance.now() };
  dragging = true;
  prevX = e.clientX;
  prevY = e.clientY;
  canvas.setPointerCapture?.(e.pointerId);
});

canvas.addEventListener("pointermove", (e) => {
  if (!inside || !dragging) return;
  const dx = e.clientX - prevX;
  const dy = e.clientY - prevY;
  if (Math.hypot(dx, dy) > 1) {
    const sens = isMobile ? 0.0042 : 0.0032;
    yaw -= dx * sens;
    pitch -= dy * (sens * 0.78);
    pitch = Math.max(-1.0, Math.min(1.0, pitch));
    prevX = e.clientX;
    prevY = e.clientY;
    applyLook();
  }
});

canvas.addEventListener("pointerup", (e) => {
  if (pointerDownAt) {
    const dist = Math.hypot(e.clientX - pointerDownAt.x, e.clientY - pointerDownAt.y);
    const dt = performance.now() - pointerDownAt.t;
    if (dist < 10 && dt < 500) pickFromEvent(e);
  }
  pointerDownAt = null;
  dragging = false;
  try {
    canvas.releasePointerCapture?.(e.pointerId);
  } catch {
    /* */
  }
});

buildBoutique();
placeProducts();
MODELS.forEach((def) => {
  const person = createMannequin(THREE, { clickables, modelId: def.id });
  person.group.position.set(def.x, 0, def.z);
  scene.add(person.group);
  mannequins.push(person);
  const spot = new THREE.SpotLight(0xf4f6f8, isMobile ? 9 : 10, 8, Math.PI / 7, 0.45, 1.2);
  spot.position.set(def.x + 0.25, 3.7, def.z + 1.15);
  spot.target.position.set(def.x, 1.1, def.z);
  scene.add(spot);
  scene.add(spot.target);
});
mannequin = mannequins[0];
if (storeDock) storeDock.hidden = false;
enterStore();

function adaptQuality(dt) {
  frames++;
  fpsCheck += dt;
  if (fpsCheck < 1.25) return;
  const fps = frames / fpsCheck;
  frames = 0;
  fpsCheck = 0;
  if (fps < 26 && pixelRatio > qualityFloor) {
    pixelRatio = Math.max(qualityFloor, pixelRatio - 0.12);
    renderer.setPixelRatio(pixelRatio);
  } else if (fps > 52 && pixelRatio < QUALITY_MAX) {
    pixelRatio = Math.min(QUALITY_MAX, pixelRatio + 0.08);
    renderer.setPixelRatio(pixelRatio);
  }
}

function animate() {
  requestAnimationFrame(animate);
  if (!pageVisible) return;

  const dt = Math.min(clock.getDelta(), 0.05);
  adaptQuality(dt);

  if (inside) {
    velocity.x -= velocity.x * 12 * dt;
    velocity.z -= velocity.z * 12 * dt;
    direction.z = Number(keys.w) - Number(keys.s);
    direction.x = Number(keys.d) - Number(keys.a);
    direction.normalize();
    const speed = isMobile ? 28 : 34;
    if (keys.w || keys.s) velocity.z -= direction.z * speed * dt;
    if (keys.a || keys.d) velocity.x -= direction.x * speed * dt;

    forward.set(-Math.sin(yaw), 0, -Math.cos(yaw));
    right.set(Math.cos(yaw), 0, -Math.sin(yaw));
    camera.position.addScaledVector(forward, -velocity.z * dt);
    camera.position.addScaledVector(right, -velocity.x * dt);
    applyLook();
    camera.position.y = 1.62;
    camera.position.x = THREE.MathUtils.clamp(camera.position.x, -9.0, 9.0);
    camera.position.z = THREE.MathUtils.clamp(camera.position.z, -7.2, 7.6);
    mannequins.forEach((person) => {
      const dx = camera.position.x - person.group.position.x;
      const dz = camera.position.z - person.group.position.z;
      const md = Math.hypot(dx, dz);
      if (md < 0.82) {
        const push = (0.82 - Math.max(md, 0.001)) / Math.max(md, 0.001);
        camera.position.x += dx * push;
        camera.position.z += dz * push;
      }
      person.group.rotation.y = Math.atan2(dx, dz);
    });

    nearbyTick += dt;
    if (nearbyTick > 1.0) {
      nearbyTick = 0;
      updateNearby();
    }
  } else if (!reduceMotion) {
    introT += dt;
    camera.position.x = Math.sin(introT * 0.11) * 0.7;
    camera.position.y = 1.68 + Math.sin(introT * 0.2) * 0.03;
    camera.position.z = 7.05 + Math.cos(introT * 0.09) * 0.15;
    camera.lookAt(0, 1.3, -1.2);
  } else {
    camera.position.set(0, 1.68, 7.05);
    camera.lookAt(0, 1.3, -1.2);
  }

  renderer.render(scene, camera);
}
animate();
