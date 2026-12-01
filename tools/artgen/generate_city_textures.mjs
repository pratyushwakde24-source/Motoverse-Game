#!/usr/bin/env node
/**
 * MOTO-VERSE Procedural City PBR Texture Generator
 * Zero-dependency Node.js ES module (node:fs, node:path, node:zlib, node:url).
 * Deterministically generates 512x512 RGB/RGBA PNGs under:
 *   Assets/MotoVerse/Art/Environments/City/Textures/
 * following docs/specs/MATERIAL_AND_TEXTURE_STRATEGY.md (OpenGL +Y normals, URP MaskMap).
 */

import fs from 'node:fs';
import path from 'node:path';
import zlib from 'node:zlib';
import { fileURLToPath } from 'node:url';

const __filename = fileURLToPath(import.meta.url);
const __dirname = path.dirname(__filename);
const REPO_ROOT = path.resolve(__dirname, '..', '..');
const OUTPUT_DIR = path.join(REPO_ROOT, 'Assets', 'MotoVerse', 'Art', 'Environments', 'City', 'Textures');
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

function clampAlbedoByte(v) {
    // Energy conservation bounds [20..235] (#141414..#EBEBEB)
    if (v < 20) return 20;
    if (v > 235) return 235;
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

function fbmTileable(x, y, basePeriod, octaves, seed) {
    let sum = 0;
    let amp = 0.5;
    let norm = 0;
    let period = basePeriod;
    for (let o = 0; o < octaves; o++) {
        sum += amp * tileableValueNoise(x, y, period, seed + o * 31);
        norm += amp;
        amp *= 0.5;
        period *= 2;
    }
    return sum / norm;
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
// 1. City Asphalt (Albedo, OpenGL Normal, MaskMap)
// ---------------------------------------------------------------------------

function generateCityAsphalt() {
    const albedo = Buffer.allocUnsafe(SIZE * SIZE * 3);
    const mask = Buffer.allocUnsafe(SIZE * SIZE * 4);
    const height = new Float32Array(SIZE * SIZE);

    // Base dark weathered asphalt #24272D = (36, 39, 45)
    const baseR = 36;
    const baseG = 39;
    const baseB = 45;

    for (let y = 0; y < SIZE; y++) {
        const v = y / SIZE;
        for (let x = 0; x < SIZE; x++) {
            const u = x / SIZE;

            const grain = hash2D(x, y, 301);
            const medNoise = fbmTileable(u, v, 16, 3, 302);
            const macroWear = tileableValueNoise(u, v, 4, 303);

            // Subtle aggregate heightfield
            const h = clamp01(0.45 * grain + 0.40 * medNoise + 0.15 * macroWear);
            height[y * SIZE + x] = h;

            // Subtle tyre-wear darkening in mid-lanes
            const wearFactor = 1.0 - 0.08 * Math.sin(u * Math.PI * 2.0) * Math.sin(u * Math.PI * 2.0);
            const delta = (grain - 0.5) * 10 + (medNoise - 0.5) * 8;

            let r = baseR * wearFactor + delta;
            let g = baseG * wearFactor + delta;
            let b = baseB * wearFactor + delta;

            // Crisp double yellow center line (around u = 0.5)
            const distCenter = Math.abs(u - 0.5);
            const isDoubleYellow = distCenter >= 0.009 && distCenter <= 0.023;

            // White dashed lane border accent near edges (u near 0.035 or 0.965)
            const dashPhase = (v * 4.0) % 1.0;
            const isDashOn = dashPhase < 0.52;
            const isWhiteBorder = isDashOn && (Math.abs(u - 0.035) < 0.011 || Math.abs(u - 0.965) < 0.011);

            let ao = 235 - Math.round((1.0 - h) * 8); // ~235
            let porosity = clampByte(180 + (macroWear - 0.5) * 28); // ~180
            let smoothness = clampByte(110 + (macroWear - 0.5) * 12); // ~110

            if (isDoubleYellow) {
                const paintMask = 0.92 - (1.0 - grain) * 0.08;
                r = lerp(r, 214, paintMask);
                g = lerp(g, 162, paintMask);
                b = lerp(b, 34, paintMask);
                smoothness = 128;
            } else if (isWhiteBorder) {
                const paintMask = 0.90 - (1.0 - grain) * 0.08;
                r = lerp(r, 218, paintMask);
                g = lerp(g, 222, paintMask);
                b = lerp(b, 228, paintMask);
                smoothness = 125;
            }

            const aIdx = (y * SIZE + x) * 3;
            albedo[aIdx] = clampAlbedoByte(r);
            albedo[aIdx + 1] = clampAlbedoByte(g);
            albedo[aIdx + 2] = clampAlbedoByte(b);

            const mIdx = (y * SIZE + x) * 4;
            mask[mIdx] = 0;            // R = Metallic (dielectric)
            mask[mIdx + 1] = clampByte(ao); // G = AO ~235
            mask[mIdx + 2] = porosity; // B = Puddle porosity ~180
            mask[mIdx + 3] = smoothness; // A = Smoothness ~110
        }
    }

    writePng('tex_city_asphalt_albedo.png', 3, albedo);
    writePng('tex_city_asphalt_normal.png', 3, heightToOpenGLNormal(height, 2.4));
    writePng('tex_city_asphalt_mask.png', 4, mask);
}

// ---------------------------------------------------------------------------
// 2. City Sidewalk Paving Tiles (Albedo + OpenGL Normal)
// ---------------------------------------------------------------------------

function generateCitySidewalk() {
    const albedo = Buffer.allocUnsafe(SIZE * SIZE * 3);
    const height = new Float32Array(SIZE * SIZE);

    // Concrete paving tiles #6E7278 = (110, 114, 120)
    const baseR = 110;
    const baseG = 114;
    const baseB = 120;
    const tiles = 4;

    for (let y = 0; y < SIZE; y++) {
        const v = y / SIZE;
        const ty = v * tiles;
        const tileY = Math.floor(ty);
        const fy = ty - tileY;

        for (let x = 0; x < SIZE; x++) {
            const u = x / SIZE;
            const tx = u * tiles;
            const tileX = Math.floor(tx);
            const fx = tx - tileX;

            // Per-tile subtle tonal variation
            const tileTint = (hash2D(tileX, tileY, 401) - 0.5) * 10;
            const concreteNoise = fbmTileable(u, v, 16, 3, 402);
            const fineGrain = hash2D(x, y, 403);

            // Expansion joint distance to tile edge
            const edgeDist = Math.min(fx, 1.0 - fx, fy, 1.0 - fy);
            const jointMask = 1.0 - smoothstep(0.012, 0.032, edgeDist);

            const surfaceH = 0.72 + (concreteNoise - 0.5) * 0.16 + (fineGrain - 0.5) * 0.06;
            const h = lerp(surfaceH, 0.12, jointMask);
            height[y * SIZE + x] = clamp01(h);

            const shade = lerp(1.0, 0.52, jointMask);
            const delta = tileTint + (concreteNoise - 0.5) * 14 + (fineGrain - 0.5) * 6;

            const idx = (y * SIZE + x) * 3;
            albedo[idx] = clampAlbedoByte((baseR + delta) * shade);
            albedo[idx + 1] = clampAlbedoByte((baseG + delta) * shade);
            albedo[idx + 2] = clampAlbedoByte((baseB + delta) * shade);
        }
    }

    writePng('tex_city_sidewalk_albedo.png', 3, albedo);
    writePng('tex_city_sidewalk_normal.png', 3, heightToOpenGLNormal(height, 3.2));
}

// ---------------------------------------------------------------------------
// 3. City Glass Skyscraper Curtain-Wall Facade (Albedo, MaskMap, Emission)
// ---------------------------------------------------------------------------

function generateCityGlassFacade() {
    const albedo = Buffer.allocUnsafe(SIZE * SIZE * 3);
    const mask = Buffer.allocUnsafe(SIZE * SIZE * 4);
    const emission = Buffer.allocUnsafe(SIZE * SIZE * 3);

    const cols = 4;
    const rows = 4;

    for (let y = 0; y < SIZE; y++) {
        const v = y / SIZE;
        const ry = v * rows;
        const row = Math.floor(ry);
        const fy = ry - row;

        for (let x = 0; x < SIZE; x++) {
            const u = x / SIZE;
            const cx = u * cols;
            const col = Math.floor(cx);
            const fx = cx - col;

            // Mullion grid: outer frame + thin transom
            const isVerticalMullion = fx < 0.065 || fx > 0.935;
            const isHorizontalSpandrel = fy < 0.14 || fy > 0.92;
            const isMidTransom = Math.abs(fy - 0.52) < 0.025;
            const isMullion = isVerticalMullion || isHorizontalSpandrel || isMidTransom;

            const idx3 = (y * SIZE + x) * 3;
            const idx4 = (y * SIZE + x) * 4;

            if (isMullion) {
                // Dark anodized aluminum mullion (#2A2F38)
                const grain = (hash2D(x, y, 501) - 0.5) * 4;
                albedo[idx3] = clampAlbedoByte(42 + grain);
                albedo[idx3 + 1] = clampAlbedoByte(47 + grain);
                albedo[idx3 + 2] = clampAlbedoByte(56 + grain);

                mask[idx4] = 190;     // Metallic
                mask[idx4 + 1] = 210; // AO
                mask[idx4 + 2] = 40;  // Detail
                mask[idx4 + 3] = 135; // Smoothness

                emission[idx3] = 0;
                emission[idx3 + 1] = 0;
                emission[idx3 + 2] = 0;
            } else {
                // Architectural tinted curtain-wall glass with subtle vertical sky gradient
                const skyGrad = 1.0 - fy * 0.28;
                const paneVar = (hash2D(col, row, 502) - 0.5) * 10;
                albedo[idx3] = clampAlbedoByte(28 * skyGrad + paneVar * 0.4);
                albedo[idx3 + 1] = clampAlbedoByte(44 * skyGrad + paneVar * 0.6);
                albedo[idx3 + 2] = clampAlbedoByte(62 * skyGrad + paneVar * 0.8);

                mask[idx4] = 166;     // Metallic (~0.65)
                mask[idx4 + 1] = 245; // AO
                mask[idx4 + 2] = 220; // Detail
                mask[idx4 + 3] = 230; // Smoothness (~0.90)

                // Lit office windows (~58% occupancy, warm tungsten & cool office/monitor)
                const winRand = hash2D(col, row, 503);
                if (winRand > 0.42) {
                    const colorType = hash2D(col, row, 504);
                    // Subtle ceiling-light falloff & horizontal blind bands
                    const blind = 0.82 + 0.18 * Math.sin(fy * Math.PI * 14.0);
                    const vFalloff = (0.65 + 0.35 * (1.0 - fy)) * blind;
                    const intensity = (0.55 + 0.45 * hash2D(col, row, 505)) * vFalloff;

                    let er, eg, eb;
                    if (colorType < 0.48) {
                        // Warm tungsten office
                        er = 255; eg = 198; eb = 120;
                    } else if (colorType < 0.82) {
                        // Crisp neutral office white
                        er = 215; eg = 232; eb = 248;
                    } else {
                        // Cool cyan monitor / studio glow
                        er = 120; eg = 212; eb = 242;
                    }

                    emission[idx3] = clampByte(er * intensity);
                    emission[idx3 + 1] = clampByte(eg * intensity);
                    emission[idx3 + 2] = clampByte(eb * intensity);
                } else {
                    emission[idx3] = 0;
                    emission[idx3 + 1] = 0;
                    emission[idx3 + 2] = 0;
                }
            }
        }
    }

    writePng('tex_city_glass_facade_albedo.png', 3, albedo);
    writePng('tex_city_glass_facade_mask.png', 4, mask);
    writePng('tex_city_glass_facade_emission.png', 3, emission);
}

// ---------------------------------------------------------------------------
// 4. City Ground-Floor Storefront (Cafe / Retail / Moto-Showroom + Neon)
// ---------------------------------------------------------------------------

function generateCityStorefront() {
    const albedo = Buffer.allocUnsafe(SIZE * SIZE * 3);
    const emission = Buffer.allocUnsafe(SIZE * SIZE * 3);

    for (let y = 0; y < SIZE; y++) {
        const v = y / SIZE; // 0 = top, 1 = bottom
        for (let x = 0; x < SIZE; x++) {
            const u = x / SIZE;
            const idx = (y * SIZE + x) * 3;

            const grain = (hash2D(x, y, 601) - 0.5) * 4;
            const bayU = (u * 2.0) % 1.0;
            const bayIndex = Math.floor(u * 2.0);

            const isTopFascia = v < 0.24;
            const isPlinth = v > 0.90;
            const isPier = bayU < 0.06 || bayU > 0.94;

            if (isTopFascia) {
                // Dark charcoal signboard fascia (#22262E) with glowing neon sign bar
                let r = 34 + grain;
                let g = 38 + grain;
                let b = 46 + grain;
                let er = 0, eg = 0, eb = 0;

                // Neon signage band centered in fascia
                const inSignX = bayU > 0.14 && bayU < 0.86;
                const inSignY = v > 0.08 && v < 0.17;
                if (inSignX && inSignY) {
                    // Segmented neon lettering/logo bars
                    const letterCell = Math.floor(bayU * 18);
                    const cellFrac = (bayU * 18) - letterCell;
                    const isLetter = cellFrac > 0.22 && cellFrac < 0.78 && hash2D(letterCell, bayIndex, 602) > 0.22;
                    const isUnderline = v > 0.148 && v < 0.165;

                    if (isLetter || isUnderline) {
                        if (bayIndex === 0) {
                            // Cyan-blue moto showroom neon
                            r = 90; g = 210; b = 235;
                            er = 60; eg = 220; eb = 255;
                        } else {
                            // Warm amber-crimson cafe/retail neon
                            r = 235; g = 145; b = 65;
                            er = 255; eg = 135; eb = 45;
                        }
                    }
                }

                albedo[idx] = clampAlbedoByte(r);
                albedo[idx + 1] = clampAlbedoByte(g);
                albedo[idx + 2] = clampAlbedoByte(b);
                emission[idx] = er;
                emission[idx + 1] = eg;
                emission[idx + 2] = eb;
            } else if (isPlinth || isPier) {
                // Structural dark concrete/steel frame (#262A32)
                albedo[idx] = clampAlbedoByte(38 + grain);
                albedo[idx + 1] = clampAlbedoByte(42 + grain);
                albedo[idx + 2] = clampAlbedoByte(50 + grain);
                emission[idx] = 0;
                emission[idx + 1] = 0;
                emission[idx + 2] = 0;
            } else {
                // Display window interior: warm illuminated retail / showroom glow
                const winV = (v - 0.24) / (0.90 - 0.24);
                const ceilingGlow = 1.0 - smoothstep(0.0, 0.85, winV) * 0.55;
                const shelfBand = (winV > 0.52 && winV < 0.62) ? 0.65 : 1.0;

                if (bayIndex === 0) {
                    // Moto showroom cool-warm spotlight interior
                    albedo[idx] = clampAlbedoByte(145 * ceilingGlow * shelfBand);
                    albedo[idx + 1] = clampAlbedoByte(162 * ceilingGlow * shelfBand);
                    albedo[idx + 2] = clampAlbedoByte(182 * ceilingGlow * shelfBand);
                    emission[idx] = clampByte(150 * ceilingGlow * shelfBand);
                    emission[idx + 1] = clampByte(175 * ceilingGlow * shelfBand);
                    emission[idx + 2] = clampByte(205 * ceilingGlow * shelfBand);
                } else {
                    // Cafe / boutique warm amber interior
                    albedo[idx] = clampAlbedoByte(185 * ceilingGlow * shelfBand);
                    albedo[idx + 1] = clampAlbedoByte(140 * ceilingGlow * shelfBand);
                    albedo[idx + 2] = clampAlbedoByte(88 * ceilingGlow * shelfBand);
                    emission[idx] = clampByte(215 * ceilingGlow * shelfBand);
                    emission[idx + 1] = clampByte(150 * ceilingGlow * shelfBand);
                    emission[idx + 2] = clampByte(75 * ceilingGlow * shelfBand);
                }
            }
        }
    }

    writePng('tex_city_storefront_albedo.png', 3, albedo);
    writePng('tex_city_storefront_emission.png', 3, emission);
}

// ---------------------------------------------------------------------------
// Main
// ---------------------------------------------------------------------------

function main() {
    generateCityAsphalt();
    generateCitySidewalk();
    generateCityGlassFacade();
    generateCityStorefront();
    console.log('Done: generated all 10 City PBR textures.');
}

main();
