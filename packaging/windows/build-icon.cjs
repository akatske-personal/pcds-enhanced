// Optional artwork step. The regular Windows build uses the checked-in ICO.
const fs = require('node:fs');
const path = require('node:path');
const sharp = require('sharp');

async function frame(size) {
  const image = sharp(path.join(__dirname, 'Launcher.svg'), { density: 288 })
    .resize(size, size).ensureAlpha();
  if (size >= 128) return image.png().toBuffer();

  // Standard Windows icon DIB: bottom-up BGRA followed by a 32-bit aligned AND mask.
  const pixels = await image.flip().raw().toBuffer();
  const stride = Math.ceil(size / 32) * 4;
  const dib = Buffer.alloc(40 + pixels.length + stride * size);
  dib.writeUInt32LE(40, 0);
  dib.writeUInt32LE(size, 4);
  dib.writeUInt32LE(size * 2, 8);
  dib.writeUInt16LE(1, 12);
  dib.writeUInt16LE(32, 14);
  dib.writeUInt32LE(pixels.length, 20);
  for (let y = 0; y < size; y++) {
    for (let x = 0; x < size; x++) {
      const i = (y * size + x) * 4;
      dib[40 + i] = pixels[i + 2];
      dib[41 + i] = pixels[i + 1];
      dib[42 + i] = pixels[i];
      dib[43 + i] = pixels[i + 3];
      if (!pixels[i + 3]) dib[40 + pixels.length + y * stride + (x >> 3)] |= 128 >> (x & 7);
    }
  }
  return dib;
}

async function build() {
  const sizes = [16, 20, 24, 32, 40, 48, 64, 96, 128, 256];
  const frames = await Promise.all(sizes.map(frame));
  const header = Buffer.alloc(6 + frames.length * 16);
  header.writeUInt16LE(1, 2);
  header.writeUInt16LE(frames.length, 4);
  let offset = header.length;
  frames.forEach((data, i) => {
    const entry = 6 + i * 16;
    header[entry] = header[entry + 1] = sizes[i] % 256;
    header.writeUInt16LE(1, entry + 4);
    header.writeUInt16LE(32, entry + 6);
    header.writeUInt32LE(data.length, entry + 8);
    header.writeUInt32LE(offset, entry + 12);
    offset += data.length;
  });
  fs.writeFileSync(path.join(__dirname, 'Launcher.ico'), Buffer.concat([header, ...frames]));
}
build().catch(error => { console.error(error); process.exitCode = 1; });
