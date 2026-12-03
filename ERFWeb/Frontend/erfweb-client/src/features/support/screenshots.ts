// Screenshots for Contact IMS. They are sent with the concern to the IMS email only and never stored, so they are
// shrunk here first: a ~1600 px JPEG is a few hundred KB, which matters on phones and the shared office link.

/** Same limits as the server (Domain SupportScreenshotRules). */
export const SCREENSHOT_MAX_COUNT = 3;
export const SCREENSHOT_MAX_BYTES = 2 * 1024 * 1024;
export const SCREENSHOT_TYPES = 'image/png,image/jpeg,image/webp';

const MAX_WIDTH = 1600;
const QUALITY = 0.85;

function toJpeg(canvas: HTMLCanvasElement): Promise<Blob> {
  return new Promise((resolve, reject) =>
    canvas.toBlob((b) => (b ? resolve(b) : reject(new Error('The image could not be encoded.'))), 'image/jpeg', QUALITY),
  );
}

/** Draws a source onto a canvas at most MAX_WIDTH wide (white behind transparent PNGs) and encodes it as JPEG. */
function drawScaled(source: CanvasImageSource, width: number, height: number, sx = 0, sy = 0, sw = width, sh = height): Promise<Blob> {
  const scale = Math.min(1, MAX_WIDTH / sw);
  const canvas = document.createElement('canvas');
  canvas.width = Math.max(1, Math.round(sw * scale));
  canvas.height = Math.max(1, Math.round(sh * scale));
  const ctx = canvas.getContext('2d');
  if (!ctx) throw new Error('Canvas is not available.');
  ctx.fillStyle = '#ffffff';
  ctx.fillRect(0, 0, canvas.width, canvas.height);
  ctx.drawImage(source, sx, sy, sw, sh, 0, 0, canvas.width, canvas.height);
  return toJpeg(canvas);
}

/** A picked or pasted image, shrunk to a JPEG. Throws when the file is not a readable image. */
export async function shrinkImage(file: Blob): Promise<Blob> {
  const bitmap = await createImageBitmap(file);
  try {
    return await drawScaled(bitmap, bitmap.width, bitmap.height);
  } finally {
    bitmap.close();
  }
}

/**
 * The part of the ERS page the user sees now, as a JPEG. Pop-ups (menus, tooltips, snackbars) and anything marked
 * data-no-capture are left out. Some content cannot be drawn this way (videos, PDF previews, images from other sites)
 * and comes out blank; the user can still upload a screenshot instead.
 */
export async function capturePage(): Promise<Blob> {
  const { toCanvas } = await import('html-to-image');
  const root = document.body;
  const canvas = await toCanvas(root, {
    pixelRatio: 1,
    backgroundColor: getComputedStyle(root).backgroundColor || '#ffffff',
    width: root.scrollWidth,
    height: root.scrollHeight,
    filter: (node) =>
      !(node instanceof HTMLElement) || (!node.classList.contains('v-overlay-container') && !node.hasAttribute('data-no-capture')),
  });
  const top = Math.min(window.scrollY, Math.max(0, canvas.height - window.innerHeight));
  return drawScaled(canvas, canvas.width, canvas.height, 0, top, Math.min(canvas.width, window.innerWidth), Math.min(canvas.height, window.innerHeight));
}
