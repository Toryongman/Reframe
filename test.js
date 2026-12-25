// node test.js — 답을 아는 그림을 그려 넣고 엔진이 그 답을 찾는지 확인한다
const assert = require('node:assert');
const html = require('node:fs').readFileSync(__dirname + '/Reframe.html', 'utf8');
const R = new Function(html.match(/<script id="core">([\s\S]*?)<\/script>/)[1] + ';return Reframe')();
const w = 320, h = 180;
const paint = f => {
  const d = new Uint8ClampedArray(w * h * 4);
  for (let y = 0; y < h; y++) for (let x = 0; x < w; x++) d.set([...f(x, y), 255], (y * w + x) * 4);
  return R.prepare(d, w, h);
};
const near = (rgb, want, tol = 24) => rgb.every((v, i) => Math.abs(v - want[i]) < tol);

// 사막 장면: 하늘 그라데이션, 모래, 어두운 기둥, 작은 빨간 표지판
const RED = [210, 40, 30];
const scene = paint((x, y) =>
  x >= 200 && x < 216 && y >= 60 && y < 72 ? RED :
  x >= 100 && x < 106 && y > 20 ? [50, 35, 30] :
  y < 90 ? [90 + y, 170 + y / 2, 180] : [220 - (y - 90) / 2, 170, 90]);

const five = R.swatches(scene, 5);
assert.equal(five.length, 5);
assert(five.every(({ share }, i) => !i || share <= five[i - 1].share), '스와치는 많이 쓰인 색부터');
assert(five.some(({ color }) => near(R.toRgb(color), RED)), '면적이 작아도 포인트 컬러는 남아야 한다');
assert.deepEqual(five, R.swatches(scene, 5), '같은 이미지는 같은 결과');

// 넓이를 아는 다섯 색: 비율이 실제 넓이와 맞고, 합은 100%
const AREAS = [[[25, 40, 60], 0.5], [[200, 60, 40], 0.05], [[70, 140, 90], 0.15], [[220, 170, 80], 0.05], [[235, 235, 230], 0.25]];
const mosaic = R.swatches(paint(x => { let t = 0; return AREAS.find(([, a]) => (t += a) > x / w + 1e-9)[0]; }), 5);
assert(Math.abs(mosaic.reduce((t, { share }) => t + share, 0) - 1) < 1e-9);
for (const [rgb, area] of AREAS) {
  const hit = mosaic.find(({ color }) => near(R.toRgb(color), rgb, 6));
  assert(hit && Math.abs(hit.share - area) < 0.005, `${rgb}: ${hit?.share} ≠ ${area}`);
}

for (let k = 5; k <= 10; k++) {
  const key = R.colorKey(scene, k);
  assert.equal(new Set(key.labels).size, k, `컬러키 ${k}색`);
  assert.equal(new Set(R.enlarge(key, 640, 360)).size, k, `확대한 뒤에도 ${k}색`);
}
// 몇 픽셀짜리 면도 확대하면서 잃지 않는다
const speck = { labels: new Uint8Array(w * h), colors: [0, 1], w, h };
speck.labels[90 * w + 160] = 1;
assert.equal(new Set(R.enlarge(speck, w, h)).size, 2);
assert.deepEqual(R.gray([255, 255, 255]), [255, 255, 255]);
assert(R.gray([0, 255, 0])[0] > R.gray([0, 0, 255])[0], '같은 수치라도 초록이 파랑보다 밝다');

// 명암을 빼면: 밝기가 모두 같아지고, 같은 색의 그늘진 면과 밝은 면이 하나로 모이고, 색조는 남는다
const half = v => Math.round(255 * (((v / 255 + 0.055) / 1.055) ** 2.4 / 2) ** (1 / 2.4) * 1.055 - 0.055 * 255); // 빛이 절반으로 준 색
const lit = [190, 140, 90];
assert(near(R.unshade(lit), R.unshade(lit.map(half)), 5), '그늘진 면과 밝은 면은 같은 색');
for (const rgb of [lit, RED, [30, 40, 200], [250, 240, 40], [58, 46, 44], [255, 255, 255], [0, 0, 0]])
  assert(near(R.gray(R.unshade(rgb)), R.gray(R.unshade([128, 128, 128])), 2), '밝기가 같아야 한다: ' + rgb);
const [ur, ug, ub] = R.unshade(RED);
assert(ur > ug + 60 && ur > ub + 60, '빨강은 빨강으로 남는다');

// 단색 이미지: 색이 5개보다 적어도 멈추지 않는다
const flat = paint(() => [120, 120, 120]);
assert.equal(R.colorKey(flat, 5).colors.length, 1);
assert.equal(R.swatches(flat, 5)[0].share, 1);
console.log('모두 통과');
