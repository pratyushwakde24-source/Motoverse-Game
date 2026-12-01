#!/usr/bin/env node
/**
 * MOTO-VERSE Procedural PBR Texture Generator
 * Zero-dependency Node.js ES module (fs, path, zlib only).
 * Deterministically generates 512x512 RGB/RGBA PNGs under Assets/MotoVerse/Art/Textures/
 * following docs/specs/MATERIAL_AND_TEXTURE_STRATEGY.md (OpenGL +Y normals, URP MaskMap).
 */

import fs from 'node:fs';
import path from 'node:path';
import zlib from 'node:zlib';
import { fileURLToPath } from 'node:url';

const __filename = fileURLToPath(import.meta.url);
const __dirname = path.dirname(__filename);
const REPO_ROOT = path.resolve(__dirname, '..', '..');
const OUTPUT_DIR = path.join(REPO_ROOT, 'Assets', 'MotoVerse', 'Art', 'Textures');
const SIZE = 512;

// ---------------------------------------------------------------------------
// PNG Encoder (CRC32 + zlib.deflateSync, RGB & RGBA)
// ---------------------------------------------------------------------------

const CRC_TABLE = (() => {
    const table = new Uint32Array(256);
    for (let n = 0; n < 256; n++) {
        let c = n;
        for (let k = 0; k < 8; k++) {
            c = (c & 1) ? (0xedb88320 ^ (c >>> 1)) : (c >>> 1);
        }
        table[n] = c >>> 0;
    }
    return table;
})();

function crc32(buf) {
    let crc = 0xffffffff;
    for (let i = 0; i < buf.length; i++) {
        crc = CRC_TABLE[(crc ^ buf[i]) & 0xff] ^ (crc >>> 8);
    }
    return (crc ^ 0xffffffff) >>> 0;
}

function makeChunk(type, data) {
    const typeBuf = Buffer.from(type, 'ascii');
    const lenBuf = Buffer.allocUnsafe(4);
    lenBuf.writeUInt32BE(data.length, 0);

    const crcInput = Buffer.concat([typeBuf, data]);
    const crcBuf = Buffer.allocUnsafe(4);
    crcBuf.writeUInt32BE(crc32(crcInput), 0);

    return Buffer.concat([lenBuf, typeBuf, data, crcBuf]);
}

function encodePng(width, height, channels, pixels) {
    const signature = Buffer.from([0x89, 0x50, 0x4e, 0x47, 0x0d, 0x0a, 0x1a, 0x0a]);

    const ihdr = Buffer.allocUnsafe(13);
    ihdr.writeUInt32BE(width, 0);
    ihdr.writeUInt32BE(height, 4);
    ihdr[8] = 8; // bit depth
    ihdr[9] = channels === 4 ? 6 : 2; // 6 = RGBA, 2 = RGB
    ihdr[10] = 0; // compression
    ihdr[11] = 0; // filter
    ihdr[12] = 0; // interlace

    const stride = width * channels;
    const raw = Buffer.allocUnsafe((stride + 1) * height);
    for (let y = 0; y < height; y++) {
        const rowStart = y * (stride + 1);
        raw[rowStart] = 0; // Filter type 0 (None)
        pixels.copy(raw, rowStart + 1, y * stride, (y + 1) * stride);
    }

    const compressed = zlib.deflateSync(raw, { level: 6 });

    return Buffer.concat([
        signature,
        makeChunk('IHDR', ihdr),
        makeChunk('IDAT', compressed),
        makeChunk('IEND', Buffer.alloc(0)),
    ]);
}

function writePng(filename, channels, pixels) {
    fs.mkdirSync(OUTPUT_DIR, { recursive: true });
    const outPath = path.join(OUTPUT_DIR, filename);
    const pngBuffer = encodePng(SIZE, SIZE, channels, pixels);
    fs.writeFileSync(outPath, pngBuffer);
    console.log(`Generated ${path.relative(REPO_ROOT, outPath)} (${SIZE}x${SIZE}, ${channels === 4 ? 'RGBA' : 'RGB'}, ${pngBuffer.length} bytes)`);
}

// ---------------------------------------------------------------------------
// Deterministic Math & Noise Utilities
// ---------------------------------------------------------------------------

function clampByte(v) {
    if (v <= 0) return 0;
    if (v >= 255) return 255;
    return Math.round(v);
}

function clamp01(v) {
    if (v <= 0) return 0;
    if (v >= 1) return 1;
    return v;
}

function lerp(a, b, t) {
    return a + (b - a) * t;
}

function smoothstep(edge0, edge1, x) {
    const t = clamp01((x - edge0) / (edge1 - edge0));
    return t * t * (3 - 2 * t);
}

function hash2D(ix, iy, seed) {
    let h = (Math.imul(ix, 374761393) + Math.imul(iy, 668265263) + Math.imul(seed, 1442695041)) | 0;
    h = Math.imul(h ^ (h >>> 13), 1274126177);
    h = h ^ (h >>> 16);
    return (h >>> 0) / 4294967295;
}

function tileableValueNoise(x, y, period, seed) {
    const fx = x * period;
    const fy = y * period;
    const ix0 = Math.floor(fx);
    const iy0 = Math.floor(fy);
    const tx = fx - ix0;
    const ty = fy - iy0;
    const ux = tx * tx * (3 - 2 * tx);
    const uy = ty * ty * (3 - 2 * ty);

    const x0 = ((ix0 % period) + period) % period;
    const y0 = ((iy0 % period) + period) % period;
    const x1 = (x0 + 1) % period;
    const y1 = (y0 + 1) % period;

    const c00 = hash2D(x0, y0, seed);
    const c10 = hash2D(x1, y0, seed);
    const c01 = hash2D(x0, y1, seed);
    const c11 = hash2D(x1, y1, seed);

    return lerp(lerp(c00, c10, ux), lerp(c01, c11, ux), uy);
}

/**
 * Converts a 512x512 float heightfield [0..1] into an OpenGL (+Y up) tangent-space normal map (RGB).
 */
function heightToOpenGLNormal(heightField, strength) {
    const out = Buffer.allocUnsafe(SIZE * SIZE * 3);
    const mask = SIZE - 1;

    for (let y = 0; y < SIZE; y++) {
        const ym = (y - 1) & mask;
        const yp = (y + 1) & mask;
        for (let x = 0; x < SIZE; x++) {
            const xm = (x - 1) & mask;
            const xp = (x + 1) & mask;

            const hL = heightField[y * SIZE + xm];
            const hR = heightField[y * SIZE + xp];
            const hU = heightField[ym * SIZE + x];
            const hD = heightField[yp * SIZE + x];

            const dx = (hR - hL) * strength;
            const dy = (hD - hU) * strength;

            // OpenGL +Y up: image Y increases downward, so +dh/dy_img tilts normal toward +Y
            let nx = -dx;
            let ny = dy;
            let nz = 1.0;
            const invLen = 1.0 / Math.sqrt(nx * nx + ny * ny + nz * nz);
            nx *= invLen;
            ny *= invLen;
            nz *= invLen;

            const idx = (y * SIZE + x) * 3;
            out[idx] = clampByte((nx * 0.5 + 0.5) * 255);
            out[idx + 1] = clampByte((ny * 0.5 + 0.5) * 255);
            out[idx + 2] = clampByte((nz * 0.5 + 0.5) * 255);
        }
    }
    return out;
}

// ---------------------------------------------------------------------------
// 1. Bike Paint Clearcoat (Apex Crimson #C81A28 + Metallic Flake + Racing Stripe)
// ---------------------------------------------------------------------------

function generateBikePaint() {
    const albedo = Buffer.allocUnsafe(SIZE * SIZE * 3);
    const mask = Buffer.allocUnsafe(SIZE * SIZE * 4);

    // Base Apex Crimson #C81A28 = (200, 26, 40)
    const baseR = 200;
    const baseG = 26;
    const baseB = 40;

    for (let y = 0; y < SIZE; y++) {
        const u = y / SIZE;
        for (let x = 0; x < SIZE; x++) {
            const v = x / SIZE;
            const flake = hash2D(x, y, 101);
            const micro = tileableValueNoise(v, u, 32, 102);
            const flakeDelta = (flake - 0.5) * 16 + (micro - 0.5) * 8;

            // Center racing stripe with thin titanium-white pin-stripes
            const distFromCenter = Math.abs(v - 0.5);
            const isCenterCarbonStripe = distFromCenter < 0.042;
            const isPinStripe = distFromCenter >= 0.048 && distFromCenter < 0.056;

            let r, g, b;
            let metallic, ao, clearcoat, smoothness;

            if (isCenterCarbonStripe) {
                // Dark metallic gunmetal stripe (#262A31) within [20..235]
                r = 38 + flakeDelta * 0.4;
                g = 42 + flakeDelta * 0.4;
                b = 49 + flakeDelta * 0.4;
                metallic = 64;
                ao = 242;
                clearcoat = 210;
                smoothness = 200;
            } else if (isPinStripe) {
                // Titanium white pinstripe (#DCDFE6, <= #EBEBEB)
                r = 220 + flakeDelta * 0.25;
                g = 223 + flakeDelta * 0.25;
                b = 230 + flakeDelta * 0.25;
                metallic = 40;
                ao = 248;
                clearcoat = 255;
                smoothness = 225;
            } else {
                r = baseR + flakeDelta;
                g = baseG + flakeDelta * 0.35;
                b = baseB + flakeDelta * 0.45;
                metallic = 160 + (flake - 0.5) * 24;
                ao = 245;
                clearcoat = 255;
                smoothness = 225;
            }

            const aIdx = (y * SIZE + x) * 3;
            albedo[aIdx] = clampByte(r);
            albedo[aIdx + 1] = clampByte(g);
            albedo[aIdx + 2] = clampByte(b);

            const mIdx = (y * SIZE + x) * 4;
            mask[mIdx] = clampByte(metallic);
            mask[mIdx + 1] = clampByte(ao);
            mask[mIdx + 2] = clampByte(clearcoat);
            mask[mIdx + 3] = clampByte(smoothness);
        }
    }

    writePng('tex_bike_paint_albedo.png', 3, albedo);
    writePng('tex_bike_paint_mask.png', 4, mask);
}

// ---------------------------------------------------------------------------
// 2. 2x2 Twill Carbon Fibre (#1A1D22 / #262B32)
// ---------------------------------------------------------------------------

function generateBikeCarbon() {
    const albedo = Buffer.allocUnsafe(SIZE * SIZE * 3);
    const mask = Buffer.allocUnsafe(SIZE * SIZE * 4);
    const height = new Float32Array(SIZE * SIZE);

    const cellPx = 8; // 64 repeats across 512px -> seamless 2x2 twill
    for (let y = 0; y < SIZE; y++) {
        for (let x = 0; x < SIZE; x++) {
            const cx = Math.floor(x / cellPx);
            const cy = Math.floor(y / cellPx);
            const lx = (x % cellPx) / cellPx; // [0..1)
            const ly = (y % cellPx) / cellPx; // [0..1)

            // 2x2 twill pattern: shift diagonal by (cx + cy) mod 4
            const twillPhase = ((cx + cy) % 4 + 4) % 4;
            const isWarpOver = twillPhase < 2;

            // Strand profile (rounded fiber bundle) + fine filament streaks
            const uAcross = isWarpOver ? lx : ly;
            const uAlong = isWarpOver ? ly : lx;
            const crown = Math.sin(uAcross * Math.PI);
            const strandBump = Math.pow(crown, 0.65);
            const filament = Math.sin(uAcross * Math.PI * 6) * 0.06;
            const alongShade = 0.85 + 0.15 * Math.sin(uAlong * Math.PI);

            const h = clamp01(0.25 + 0.68 * strandBump * alongShade + filament);
            height[y * SIZE + x] = h;

            // #1A1D22 = (26,29,34) to #262B32 = (38,43,50)
            const t = isWarpOver ? (0.35 + 0.65 * strandBump) : (0.15 + 0.45 * strandBump);
            const r = lerp(26, 38, t);
            const g = lerp(29, 43, t);
            const b = lerp(34, 50, t);

            const aIdx = (y * SIZE + x) * 3;
            albedo[aIdx] = clampByte(r);
            albedo[aIdx + 1] = clampByte(g);
            albedo[aIdx + 2] = clampByte(b);

            const ao = 185 + h * 65; // >= 185, never crushed
            const mIdx = (y * SIZE + x) * 4;
            mask[mIdx] = 0;
            mask[mIdx + 1] = clampByte(ao);
            mask[mIdx + 2] = 255;
            mask[mIdx + 3] = 115; // smoothness ~0.45
        }
    }

    const normal = heightToOpenGLNormal(height, 2.2);
    writePng('tex_bike_carbon_albedo.png', 3, albedo);
    writePng('tex_bike_carbon_normal.png', 3, normal);
    writePng('tex_bike_carbon_mask.png', 4, mask);
}

// ---------------------------------------------------------------------------
// 3. Brushed Metal (Directional Horizontal Normal + Mask)
// ---------------------------------------------------------------------------

function generateBrushedMetal() {
    const mask = Buffer.allocUnsafe(SIZE * SIZE * 4);
    const height = new Float32Array(SIZE * SIZE);

    for (let y = 0; y < SIZE; y++) {
        // Anisotropic horizontal brush streaks
        const rowStreak = hash2D(0, y, 303);
        const rowBroad = tileableValueNoise(0, y / SIZE, 24, 304);
        for (let x = 0; x < SIZE; x++) {
            const fineAlong = tileableValueNoise(x / SIZE, y / SIZE, 8, 305);
            const grain = (hash2D(x, y, 306) - 0.5) * 0.08;
            const h = clamp01(0.45 + (rowStreak - 0.5) * 0.35 + (rowBroad - 0.5) * 0.25 + (fineAlong - 0.5) * 0.15 + grain);
            height[y * SIZE + x] = h;

            const mIdx = (y * SIZE + x) * 4;
            mask[mIdx] = 230;
            mask[mIdx + 1] = 240;
            mask[mIdx + 2] = 128;
            mask[mIdx + 3] = 180;
        }
    }

    const normal = heightToOpenGLNormal(height, 1.8);
    writePng('tex_bike_metal_brushed_normal.png', 3, normal);
    writePng('tex_bike_metal_brushed_mask.png', 4, mask);
}

// ---------------------------------------------------------------------------
// 4. Brake Disc (Radial Lathe Grooves + Concentric Drilled Cooling Holes)
// ---------------------------------------------------------------------------

function generateBrakeDisc() {
    const albedo = Buffer.allocUnsafe(SIZE * SIZE * 3);
    const mask = Buffer.allocUnsafe(SIZE * SIZE * 4);
    const height = new Float32Array(SIZE * SIZE);

    const cx = SIZE * 0.5;
    const cy = SIZE * 0.5;
    const maxR = SIZE * 0.5;

    // 18 angular spokes of 3 staggered cooling holes
    const numSpokes = 18;
    const holeRadii = [0.52, 0.68, 0.84];
    const holeSize = 0.024;

    for (let y = 0; y < SIZE; y++) {
        for (let x = 0; x < SIZE; x++) {
            const dx = (x - cx) / maxR;
            const dy = (y - cy) / maxR;
            const r = Math.sqrt(dx * dx + dy * dy);
            let angle = Math.atan2(dy, dx);
            if (angle < 0) angle += Math.PI * 2;

            // Radial lathe grooves in braking track (r in [0.42, 0.96])
            const latheWave = Math.sin(r * 280.0) * 0.5 + 0.5;
            const fineLathe = Math.sin(r * 640.0 + hash2D(x, y, 401) * 0.3) * 0.5 + 0.5;
            let h = 0.65 + (latheWave - 0.5) * 0.16 + (fineLathe - 0.5) * 0.08;

            // Concentric drilled cooling holes
            let holeDepth = 0.0;
            for (let ringIdx = 0; ringIdx < holeRadii.length; ringIdx++) {
                const ringR = holeRadii[ringIdx];
                const angularOffset = ringIdx * (Math.PI / numSpokes) * 0.65;
                const step = (Math.PI * 2) / numSpokes;
                const sector = Math.round((angle - angularOffset) / step);
                const holeAngle = sector * step + angularOffset;
                const hx = Math.cos(holeAngle) * ringR;
                const hy = Math.sin(holeAngle) * ringR;
                const dHole = Math.sqrt((dx - hx) * (dx - hx) + (dy - hy) * (dy - hy));
                if (dHole < holeSize * 1.35) {
                    const bevel = 1.0 - smoothstep(holeSize * 0.72, holeSize * 1.35, dHole);
                    holeDepth = Math.max(holeDepth, bevel);
                }
            }

            h = clamp01(h * (1.0 - holeDepth * 0.88));
            height[y * SIZE + x] = h;

            // Machined steel #AEB6C0 = (174, 182, 192), darkened inside drilled holes
            const steelShade = 0.92 + 0.08 * latheWave;
            const holeShade = 1.0 - holeDepth * 0.78;
            const aIdx = (y * SIZE + x) * 3;
            albedo[aIdx] = clampByte(174 * steelShade * holeShade);
            albedo[aIdx + 1] = clampByte(182 * steelShade * holeShade);
            albedo[aIdx + 2] = clampByte(192 * steelShade * holeShade);

            const mIdx = (y * SIZE + x) * 4;
            mask[mIdx] = clampByte(lerp(235, 45, holeDepth));
            mask[mIdx + 1] = clampByte(lerp(240, 42, holeDepth));
            mask[mIdx + 2] = 128;
            mask[mIdx + 3] = clampByte(lerp(188, 64, holeDepth));
        }
    }

    const normal = heightToOpenGLNormal(height, 3.2);
    writePng('tex_bike_brakedisc_albedo.png', 3, albedo);
    writePng('tex_bike_brakedisc_normal.png', 3, normal);
    writePng('tex_bike_brakedisc_mask.png', 4, mask);
}

// ---------------------------------------------------------------------------
// 5. Sport Tyre Rubber (V-Groove Tread Pattern, #1A1C20, Smoothness 82)
// ---------------------------------------------------------------------------

function generateBikeTyre() {
    const albedo = Buffer.allocUnsafe(SIZE * SIZE * 3);
    const mask = Buffer.allocUnsafe(SIZE * SIZE * 4);
    const height = new Float32Array(SIZE * SIZE);

    for (let y = 0; y < SIZE; y++) {
        const v = y / SIZE;
        for (let x = 0; x < SIZE; x++) {
            const u = x / SIZE;
            const microRubber = tileableValueNoise(u, v, 64, 501) * 0.06 + (hash2D(x, y, 502) - 0.5) * 0.04;

            // Sport V-groove tread: symmetric chevron grooves around u=0.5
            const distCenter = Math.abs(u - 0.5);
            const vRepeat = ((v * 6.0 + distCenter * 1.45) % 1.0 + 1.0) % 1.0;

            // Groove active in shoulder bands (0.06 < distCenter < 0.42)
            const inBand = distCenter > 0.055 && distCenter < 0.42;
            const grooveDist = Math.abs(vRepeat - 0.5);
            let groove = 0.0;
            if (inBand && grooveDist < 0.085) {
                groove = 1.0 - smoothstep(0.035, 0.085, grooveDist);
            }

            // Secondary sipes
            const vRepeat2 = ((v * 6.0 + distCenter * 1.45 + 0.5) % 1.0 + 1.0) % 1.0;
            const inOuterBand = distCenter > 0.16 && distCenter < 0.44;
            if (inOuterBand && Math.abs(vRepeat2 - 0.5) < 0.05) {
                groove = Math.max(groove, 0.75 * (1.0 - smoothstep(0.02, 0.05, Math.abs(vRepeat2 - 0.5))));
            }

            const h = clamp01(0.78 - groove * 0.65 + microRubber);
            height[y * SIZE + x] = h;

            // Vulcanized #1A1C20 = (26, 28, 32)
            const shade = 1.0 - groove * 0.22 + microRubber * 0.5;
            const aIdx = (y * SIZE + x) * 3;
            albedo[aIdx] = clampByte(Math.max(20, 26 * shade));
            albedo[aIdx + 1] = clampByte(Math.max(20, 28 * shade));
            albedo[aIdx + 2] = clampByte(Math.max(22, 32 * shade));

            const mIdx = (y * SIZE + x) * 4;
            mask[mIdx] = 0;
            mask[mIdx + 1] = clampByte(lerp(235, 75, groove));
            mask[mIdx + 2] = clampByte(lerp(140, 220, groove));
            mask[mIdx + 3] = clampByte(lerp(82, 48, groove));
        }
    }

    const normal = heightToOpenGLNormal(height, 3.0);
    writePng('tex_bike_tyre_albedo.png', 3, albedo);
    writePng('tex_bike_tyre_normal.png', 3, normal);
    writePng('tex_bike_tyre_mask.png', 4, mask);
}

// ---------------------------------------------------------------------------
// 6. Rider Racing Suit (Charcoal/Crimson Leather + Perforations + Seam Accents)
// ---------------------------------------------------------------------------

function generateRiderSuit() {
    const albedo = Buffer.allocUnsafe(SIZE * SIZE * 3);
    const mask = Buffer.allocUnsafe(SIZE * SIZE * 4);
    const height = new Float32Array(SIZE * SIZE);

    const perfPeriod = 8; // 8px perforation grid (64x64 across 512)
    for (let y = 0; y < SIZE; y++) {
        const v = y / SIZE;
        for (let x = 0; x < SIZE; x++) {
            const u = x / SIZE;
            const leatherGrain = tileableValueNoise(u, v, 48, 601) * 0.14 + tileableValueNoise(u, v, 96, 602) * 0.08;

            // Crimson racing panel band along left/right edges or center stripe
            const isCrimsonPanel = Math.abs(u - 0.5) < 0.14;
            const seamDist = Math.abs(Math.abs(u - 0.5) - 0.14);
            const isSeamChannel = seamDist < 0.008;
            const isStitch = seamDist >= 0.009 && seamDist < 0.014 && ((y % 12) < 7);

            // Perforated micro-grid on charcoal panels
            let perfDepth = 0.0;
            if (!isCrimsonPanel && seamDist > 0.02) {
                const gx = ((x % perfPeriod) / perfPeriod) - 0.5;
                const gy = ((y % perfPeriod) / perfPeriod) - 0.5;
                const dPerf = Math.sqrt(gx * gx + gy * gy);
                if (dPerf < 0.24) {
                    perfDepth = 1.0 - smoothstep(0.10, 0.24, dPerf);
                }
            }

            let h = 0.68 + leatherGrain;
            if (isSeamChannel) h -= 0.35;
            if (isStitch) h += 0.20;
            h -= perfDepth * 0.45;
            h = clamp01(h);
            height[y * SIZE + x] = h;

            let r, g, b;
            if (isStitch) {
                r = 215; g = 218; b = 224;
            } else if (isCrimsonPanel) {
                // Racing crimson leather (#B41C28)
                const s = 0.92 + leatherGrain * 0.5;
                r = 180 * s;
                g = 28 * s;
                b = 40 * s;
            } else {
                // Dark charcoal leather (#25282F)
                const s = (0.92 + leatherGrain * 0.5) * (1.0 - perfDepth * 0.42);
                r = Math.max(20, 37 * s);
                g = Math.max(20, 40 * s);
                b = Math.max(22, 47 * s);
            }
            if (isSeamChannel) {
                r *= 0.65; g *= 0.65; b *= 0.65;
            }

            const aIdx = (y * SIZE + x) * 3;
            albedo[aIdx] = clampByte(r);
            albedo[aIdx + 1] = clampByte(g);
            albedo[aIdx + 2] = clampByte(b);

            const mIdx = (y * SIZE + x) * 4;
            mask[mIdx] = 0;
            mask[mIdx + 1] = clampByte(lerp(235, 70, Math.max(perfDepth, isSeamChannel ? 0.8 : 0)));
            mask[mIdx + 2] = 128;
            mask[mIdx + 3] = clampByte(lerp(145, 75, perfDepth));
        }
    }

    const normal = heightToOpenGLNormal(height, 2.5);
    writePng('tex_rider_suit_albedo.png', 3, albedo);
    writePng('tex_rider_suit_normal.png', 3, normal);
    writePng('tex_rider_suit_mask.png', 4, mask);
}

// ---------------------------------------------------------------------------
// Main
// ---------------------------------------------------------------------------

function main() {
    console.log(`MOTO-VERSE Procedural PBR Texture Generator -> ${OUTPUT_DIR}`);
    generateBikePaint();
    generateBikeCarbon();
    generateBrushedMetal();
    generateBrakeDisc();
    generateBikeTyre();
    generateRiderSuit();
    console.log('All 16 PBR textures generated successfully.');
}

main();
