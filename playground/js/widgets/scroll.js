// UixScrollView (TODO-0016, horizontal axis TODO-0436): a scrolling viewport with thin themed bars (scrollbar.track / scrollbar.thumb).
//
// Pure ports (C# is the source of truth; BetterUIX.Controls/Controls/UixScrollLogic.cs and UixScrollAxes.cs):
//   scrollMaxOffset / scrollCanScroll / scrollClamp / scrollThumbLength / scrollThumbStart / scrollOffsetForThumb / scrollWheel /
//   scrollPage / scrollTrackPageDirection = UixScrollLogic (one axis, unscaled px)
//   scrollBars / scrollVerticalTrack / scrollHorizontalTrack / scrollHitTest / scrollWheelAxis = UixScrollAxes (both axes)
// Constants (UixScrollView / UixScrollLogic; ThumbWidth / ThumbHoverWidth are interfaces.js SCROLLBAR):
import { SCROLLBAR } from '../interfaces.js';

/** UixScrollView.Gutter: the strip along the right (and, horizontal axis on, the bottom) edge a bar takes. */
export const SCROLL_GUTTER = 12;
/** UixScrollView.EdgeInset: the thumb's distance from the viewport edges. */
export const SCROLL_EDGE_INSET = 2;
/** UixScrollLogic.MinThumb / WheelStep / PageFraction. */
export const SCROLL_MIN_THUMB = 24;
export const SCROLL_WHEEL_STEP = 48;
export const SCROLL_PAGE_FRACTION = 0.9;

const num = (v) => (Number.isNaN(v) ? 0 : v);

/** UixScrollLogic.MaxOffset. */
export function scrollMaxOffset(content, viewport) {
  return Math.max(0, num(content) - Math.max(0, num(viewport)));
}

/** UixScrollLogic.CanScroll: more than half a pixel to scroll. */
export function scrollCanScroll(content, viewport) {
  return scrollMaxOffset(content, viewport) > 0.5;
}

/** UixScrollLogic.Clamp. */
export function scrollClamp(offset, content, viewport) {
  return Math.min(Math.max(num(offset), 0), scrollMaxOffset(content, viewport));
}

/** UixScrollLogic.ThumbLength. */
export function scrollThumbLength(viewport, content, track, minThumb = SCROLL_MIN_THUMB) {
  const t = Math.max(0, num(track));
  const c = num(content);
  const v = Math.max(0, num(viewport));
  if (t <= 0 || c <= v || c <= 0) return t;
  return Math.min(Math.max(t * v / c, Math.min(Math.max(0, minThumb), t)), t);
}

/** UixScrollLogic.ThumbStart. */
export function scrollThumbStart(offset, content, viewport, track, thumb) {
  const max = scrollMaxOffset(content, viewport);
  const range = Math.max(0, track - thumb);
  return max <= 0 || range <= 0 ? 0 : range * scrollClamp(offset, content, viewport) / max;
}

/** UixScrollLogic.OffsetForThumb. */
export function scrollOffsetForThumb(thumbStart, content, viewport, track, thumb) {
  const max = scrollMaxOffset(content, viewport);
  const range = Math.max(0, track - thumb);
  return max <= 0 || range <= 0 ? 0 : Math.min(Math.max(num(thumbStart), 0), range) / range * max;
}

/** UixScrollLogic.Wheel: notches > 0 = wheel up = towards the start. */
export function scrollWheel(offset, notches, content, viewport, step = SCROLL_WHEEL_STEP) {
  return scrollClamp(offset - num(notches) * step, content, viewport);
}

/** UixScrollLogic.Page. */
export function scrollPage(offset, direction, content, viewport) {
  return scrollClamp(offset + Math.sign(direction) * Math.max(0, viewport) * SCROLL_PAGE_FRACTION, content, viewport);
}

/** UixScrollLogic.TrackPageDirection. */
export function scrollTrackPageDirection(pointer, thumbStart, thumbLength) {
  return pointer < thumbStart ? -1 : pointer >= thumbStart + thumbLength ? 1 : 0;
}

/**
 * UixScrollAxes.Bars: which bars show (CSS overflow: auto; each bar takes room from the other axis while it shows) and the extents the
 * offsets clamp against. horizontal false = the vertical-only view.
 */
export function scrollBars(contentWidth, contentHeight, viewportWidth, viewportHeight, horizontal,
  verticalBarSpace = SCROLL_GUTTER, horizontalBarSpace = SCROLL_GUTTER) {
  const cw = num(contentWidth);
  const ch = num(contentHeight);
  if (!horizontal) return { vertical: scrollCanScroll(ch, viewportHeight), horizontal: false, extentWidth: cw, extentHeight: ch };
  const vs = Math.max(0, num(verticalBarSpace));
  const hs = Math.max(0, num(horizontalBarSpace));
  let v = scrollCanScroll(ch, viewportHeight);
  let h = scrollCanScroll(cw + (v ? vs : 0), viewportWidth);
  v = scrollCanScroll(ch + (h ? hs : 0), viewportHeight);
  h = scrollCanScroll(cw + (v ? vs : 0), viewportWidth);
  return { vertical: v, horizontal: h, extentWidth: cw + (v ? vs : 0), extentHeight: ch + (h ? hs : 0) };
}

/** UixScrollAxes.VerticalTrack: the viewport height minus the insets and, horizontal bar shown, the corner. */
export function scrollVerticalTrack(viewportHeight, horizontalBar, gutter = SCROLL_GUTTER, inset = SCROLL_EDGE_INSET) {
  return Math.max(0, num(viewportHeight) - 2 * inset - (horizontalBar ? Math.max(0, gutter) : 0));
}

/** UixScrollAxes.HorizontalTrack: the viewport width minus the insets and, vertical bar shown, the corner. */
export function scrollHorizontalTrack(viewportWidth, verticalBar, gutter = SCROLL_GUTTER, inset = SCROLL_EDGE_INSET) {
  return Math.max(0, num(viewportWidth) - 2 * inset - (verticalBar ? Math.max(0, gutter) : 0));
}

/** UixScrollAxes.HitTest: 'none' | 'vertical' | 'horizontal' | 'corner' for a point in viewport-local px (w x h). */
export function scrollHitTest(x, y, w, h, bars, gutter = SCROLL_GUTTER) {
  const g = Math.max(0, gutter);
  if (!(x >= 0 && x < w && y >= 0 && y < h)) return 'none';
  const inRight = x >= w - g;
  const inBottom = bars.horizontal && y >= h - g;
  if (inRight && inBottom) return bars.vertical ? 'corner' : 'horizontal';
  if (inRight) return 'vertical';
  return inBottom ? 'horizontal' : 'none';
}

/** UixScrollAxes.WheelAxis: shift scrolls the horizontal axis, the plain wheel the vertical one (each falls back to the other). */
export function scrollWheelAxis(shift, horizontal, bars) {
  if (!horizontal) return bars.vertical ? 'vertical' : 'none';
  if (shift) return bars.horizontal ? 'horizontal' : bars.vertical ? 'vertical' : 'none';
  return bars.vertical ? 'vertical' : bars.horizontal ? 'horizontal' : 'none';
}

/**
 * A live UixScrollView: root [data-uix="scrollview"] (the viewport, position relative, overflow hidden), its .uix-scrollview__content
 * (moved by the offsets) and the bars rendered here (track + thumb per axis, classes scrollbar.track / scrollbar.thumb). data-horizontal
 * turns the horizontal axis on. Wheel scrolls (shift + wheel horizontally), thumbs drag, a press on a track pages, the corner takes presses.
 */
export function initScrollView(root) {
  const content = root.querySelector('.uix-scrollview__content');
  if (!content) return;
  const horizontal = root.hasAttribute('data-horizontal');
  const make = (axis) => {
    const track = document.createElement('i');
    track.className = `uix-scrollview__track uix-scrollview__track--${axis}`;
    track.dataset.uixStyle = 'scrollbar.track';
    const thumb = document.createElement('i');
    thumb.className = `uix-scrollview__thumb uix-scrollview__thumb--${axis}`;
    thumb.dataset.uixStyle = 'scrollbar.thumb';
    root.append(track, thumb);
    return { track, thumb };
  };
  const v = make('v');
  const hz = horizontal ? make('h') : null;
  const s = { x: 0, y: 0, bars: { vertical: false, horizontal: false, extentWidth: 0, extentHeight: 0 }, hot: 'none', drag: null };
  const size = () => ({ vw: root.clientWidth, vh: root.clientHeight });

  const layout = () => {
    const { vw, vh } = size();
    s.bars = scrollBars(horizontal ? content.scrollWidth : 0, content.scrollHeight, vw, vh, horizontal);
    s.y = scrollClamp(s.y, s.bars.extentHeight, vh);
    s.x = horizontal ? scrollClamp(s.x, s.bars.extentWidth, vw) : 0;
    content.style.transform = `translate(${-Math.round(s.x)}px, ${-Math.round(s.y)}px)`;
    const thick = (hot) => (hot ? SCROLLBAR.thumbHoverWidth : SCROLLBAR.thumbWidth);
    const show = (bar, on) => { bar.track.hidden = !on; bar.thumb.hidden = !on; };
    show(v, s.bars.vertical);
    if (s.bars.vertical) {
      const hot = s.drag?.axis === 'vertical' || s.hot === 'vertical';
      const w = thick(hot);
      const track = scrollVerticalTrack(vh, s.bars.horizontal);
      const len = scrollThumbLength(vh, s.bars.extentHeight, track);
      const start = scrollThumbStart(s.y, s.bars.extentHeight, vh, track, len);
      const x = vw - SCROLL_EDGE_INSET - w;
      Object.assign(v.track.style, { left: `${x}px`, top: `${SCROLL_EDGE_INSET}px`, width: `${w}px`, height: `${track}px`, opacity: hot ? 1 : 0 });
      Object.assign(v.thumb.style, { left: `${x}px`, top: `${SCROLL_EDGE_INSET + start}px`, width: `${w}px`, height: `${len}px` });
      v.thumb.classList.toggle('is-hot', hot);
    }
    if (hz) {
      show(hz, s.bars.horizontal);
      if (s.bars.horizontal) {
        const hot = s.drag?.axis === 'horizontal' || s.hot === 'horizontal';
        const t = thick(hot);
        const track = scrollHorizontalTrack(vw, s.bars.vertical);
        const len = scrollThumbLength(vw, s.bars.extentWidth, track);
        const start = scrollThumbStart(s.x, s.bars.extentWidth, vw, track, len);
        const y = vh - SCROLL_EDGE_INSET - t;
        Object.assign(hz.track.style, { left: `${SCROLL_EDGE_INSET}px`, top: `${y}px`, width: `${track}px`, height: `${t}px`, opacity: hot ? 1 : 0 });
        Object.assign(hz.thumb.style, { left: `${SCROLL_EDGE_INSET + start}px`, top: `${y}px`, width: `${len}px`, height: `${t}px` });
        hz.thumb.classList.toggle('is-hot', hot);
      }
    }
  };

  const local = (e) => {
    const r = root.getBoundingClientRect();
    // Viewport-local: inside the border (the bars and content are placed in the padding box).
    return { x: e.clientX - r.left - root.clientLeft, y: e.clientY - r.top - root.clientTop };
  };

  root.addEventListener('wheel', (e) => {
    const shift = horizontal && e.shiftKey;
    const axis = scrollWheelAxis(shift, horizontal, s.bars);
    if (axis === 'none') return;
    e.preventDefault();
    // Browsers report shift + wheel as deltaX on some platforms: take whichever delta moved.
    const delta = e.deltaY || e.deltaX;
    const notches = -Math.sign(delta);
    const { vw, vh } = size();
    if (axis === 'vertical') s.y = scrollWheel(s.y, notches, s.bars.extentHeight, vh);
    else s.x = scrollWheel(s.x, notches, s.bars.extentWidth, vw);
    layout();
  }, { passive: false });

  root.addEventListener('pointerdown', (e) => {
    if (e.button !== 0) return;
    const p = local(e);
    const { vw, vh } = size();
    const part = scrollHitTest(p.x, p.y, vw, vh, s.bars);
    if (part === 'none' || (part === 'vertical' && !s.bars.vertical)) return;
    e.preventDefault();
    if (part === 'corner') return;
    if (part === 'vertical') {
      const track = scrollVerticalTrack(vh, s.bars.horizontal);
      const len = scrollThumbLength(vh, s.bars.extentHeight, track);
      const start = scrollThumbStart(s.y, s.bars.extentHeight, vh, track, len);
      const dir = scrollTrackPageDirection(p.y - SCROLL_EDGE_INSET, start, len);
      if (dir) s.y = scrollPage(s.y, dir, s.bars.extentHeight, vh);
      else s.drag = { axis: 'vertical', pointer: p.y, start };
    } else {
      const track = scrollHorizontalTrack(vw, s.bars.vertical);
      const len = scrollThumbLength(vw, s.bars.extentWidth, track);
      const start = scrollThumbStart(s.x, s.bars.extentWidth, vw, track, len);
      const dir = scrollTrackPageDirection(p.x - SCROLL_EDGE_INSET, start, len);
      if (dir) s.x = scrollPage(s.x, dir, s.bars.extentWidth, vw);
      else s.drag = { axis: 'horizontal', pointer: p.x, start };
    }
    if (s.drag) root.setPointerCapture(e.pointerId);
    layout();
  });

  root.addEventListener('pointermove', (e) => {
    const p = local(e);
    const { vw, vh } = size();
    if (s.drag?.axis === 'vertical') {
      const track = scrollVerticalTrack(vh, s.bars.horizontal);
      const len = scrollThumbLength(vh, s.bars.extentHeight, track);
      s.y = scrollOffsetForThumb(s.drag.start + p.y - s.drag.pointer, s.bars.extentHeight, vh, track, len);
    } else if (s.drag?.axis === 'horizontal') {
      const track = scrollHorizontalTrack(vw, s.bars.vertical);
      const len = scrollThumbLength(vw, s.bars.extentWidth, track);
      s.x = scrollOffsetForThumb(s.drag.start + p.x - s.drag.pointer, s.bars.extentWidth, vw, track, len);
    }
    s.hot = scrollHitTest(p.x, p.y, vw, vh, s.bars);
    layout();
  });
  const end = () => { s.drag = null; layout(); };
  root.addEventListener('pointerup', end);
  root.addEventListener('pointercancel', end);
  root.addEventListener('pointerleave', () => { s.hot = 'none'; if (!s.drag) layout(); });

  new ResizeObserver(layout).observe(root);
  layout();
}
