// "Opening": the app's own icon stands on the polished floor of the Stage. Its light fills the room as far as the work has come.
// buttons, the rows of parts, links and the technical details.
static const Look BTN{13.5f, 600, TEXT, 1.5f, false, false, true}, HEAD{19, 600, TEXT, 1.45f}, BODY{13, 400, SOFT, 1.6f}, TINY{12, 400, MUT, 1.5f, false, false, true}, SMALLNUM{12, 400, MUT, 1.5f, false, true, true}, PATHS{12, 400, TEXT, 1.5f, true, true, true};

static void press(const Button& b, float x, float y, float w, float h, float round, bool off = false) {
  Box r = place(x, y, w, h); bool over = hover == b.act && !off, down = pressed == b.act && !off, big = b.kind == MAIN || b.kind == DANGER; Look k = BTN; k.mid = true; float a = off ? .45f : 1;
  if (big) { if (!off) soft(r, round, b.kind == MAIN ? MAINC : 0xD23440, .16f, 8, 3); fill(r, round, b.kind == MAIN ? MAINC : 0xC92F3C, a); if (over) fill(r, round, down ? 0 : 0xFFFFFF, down ? .14f : .18f); k.col = b.kind == MAIN ? MAINT : 0xFFFFFF; }
  else { k.weight = 500; fill(r, round, SURF, SURFA * (down ? .6f : over ? 1.8f : 1) * a); edge(r, round, SURF, .09f); }
  tag(b.label, x + 6, y + (h - rows(k)) / 2, w - 12, k, off ? .75f : 1); control(b.act, r, b.label, round, off);
}
static float least(const Button& b, float min) { return std::max(min, wide(b.label, BTN) + 36); }
static float atEnd(const Say& y, float right, float top, float h, float round) { for (size_t i = 0; i < y.acts.size(); i++) { float w = least(y.acts[i], 104); right -= w; press(y.acts[i], right, top, w, h, round, y.off && !i); right -= 10; } return right; }  // the main button at the end side; gives back where they begin

static bool stays(const Part& x) { return x.st == HERE || x.st == SAME || x.st == SHARED || x.st == DOUBT; }
enum { LINE, BRIEF, TALL };  // name, note and size on one line; name and size; the note below the name
static void row(const Part& x, int i, float X, float Y, float w, float h, int form, bool live, bool bar) {
  Str name = partText(x), big = mb(x.mb); int act = PART + i; bool sel = S.sel == x.name, full = x.p >= .999; Look n{12.5f, 600, TEXT, 1.5f, false, false, true}; float in = 24, a = wide(name, n), c = wide(big, SMALLNUM), lh = rows(n), t = form == TALL ? Y + 2 : Y + (h - lh) / 2;
  if (live && (hover == act || sel)) fill(place(X - 8, Y, w + 16, h), 8, SURF, .09f);
  mark(x.st == GONE ? "x" : stays(x) ? "stay" : full ? "ok" : "down", mx(X + 8) - 8, t + lh / 2 - 8, 16, full && !stays(x) && x.st != GONE ? GOOD : MUT);
  tag(name, X + in, t, std::min(a + 1, w - in - c - 8), n); tag(big, X + w - c - 1, t + (lh - rows(SMALLNUM)) / 2, c + 1, SMALLNUM); if (form == LINE) tag(x.note, X + in + a + 12, t + (lh - rows(TINY)) / 2, w - in - a - c - 24, TINY); if (form == TALL) tag(x.note, X + in, t + lh, w - in, TINY);
  if (bar && !stays(x) && x.p > 0 && x.p < 1) { fill(place(X, Y + h - 2, w, 2), 1, SURF, .12f); fill(place(X, Y + h - 2, w * (float)(x.st == GONE ? 1 - x.p : x.p), 2), 1, TEXT); }
  if (live) control(act, place(X - 8, Y, w + 16, h), name + L", " + big + L", " + x.note, 8);
}
static int list(const std::vector<Part>& P, float X, float Y, float w, float room, bool live, bool bar, float most = 30) {  // gives back the form it took
  int n = (int)P.size(); bool line = n * 22 <= room; for (auto& x : P) line = line && 24 + wide(partText(x), {12.5f, 600, TEXT, 1.5f, false, false, true}) + 12 + wide(x.note, TINY) + 12 + wide(mb(x.mb), SMALLNUM) < w;
  if (line) { float h = std::min(most, room / n); for (int i = 0; i < n; i++) row(P[i], i, X, Y + i * h, w, h, LINE, live, bar && n > 1); return LINE; }
  int r = (n + 1) / 2; float h = std::min(26.f, room / r), c = (w - 28) / 2; if (h < 19) cut++; for (int i = 0; i < n; i++) row(P[i], i, X + i % 2 * (c + 28), Y + i / 2 * h, c, h, BRIEF, live, bar); return BRIEF;
}

static float head(const Say& y, float x, float t, float w, Look k = HEAD) { float in = y.mark ? 30.f : 0; if (y.mark) mark(y.mark == OK ? "ok" : y.mark == WARN ? "warn" : "bad", mx(x + 11) - 11, t + 3, 22, y.mark == OK ? GOOD : y.mark == WARN ? WARM : EVIL); return para(y.title, x + in, t, w - in, k); }
static Str told(const Say& y, const std::vector<Part>& P, bool noted) { if (!noted) for (auto& p : P) if (!S.sel.empty() && p.name == S.sel) return partText(p) + (S.ar ? L"، " : L": ") + p.note; return y.body; }  // where the rows have no room for a note, the chosen one takes the place of the text
static void more(float x, float t) { Look k = TINY; k.col = TEXT; float a = link(DETAILS, detailsText(), x, t, k); if (S.details) link(COPY, copyText(), x + a + 18, t, k); }
static void accept(float x, float t, float w) { Look u = TINY; u.col = TEXT; float a = wide(acceptText(), TINY), b = wide(termsText(), u); bool two = a + b + 2 > w; tag(acceptText(), x, t, a + 1, TINY); link(TERMS, termsText(), two ? x : x + a + 1, two ? t + 19 : t, u); }
static void wipe(float x, float t) { Look k = BODY; k.col = TEXT; k.one = true; flip(WIPE, S.wipe, wipeText(), x, t, k, 0xC92F3C, SURF == 0xFFFFFF ? 0x4A4B55 : 0x8A90A0, 0xFFFFFF); }
static void technical(const Say& y, float x, float bottom, float w) { if (!S.details || y.details.empty()) return; Look k{12, 400, 0xF0F1F5, 1.6f, true, true}; float h = high(y.details, w - 32, k); Box r = RectF(x, bottom - h - 24, x + w, bottom); soft(r, 10, 0, .5f, 12, 4); fill(r, 10, 0x15161C); edge(r, 10, 0xFFFFFF, .16f); k.end = S.ar; say(y.details, RectF(r.left + 16, r.top + 12, r.right - 16, r.bottom), k); }

static void choices(const std::vector<Part>& P, float x, float y, float w, float end) {  // the folder, the shortcut and what goes in
  bool can = S.at(L"choose") != L"0"; Box f = place(x, y, w, 46); fill(f, 12, WELL, WELLA); edge(f, 12, SURF, .12f); mark("folder", mx(x + 24) - 10, y + 13, 20, TEXT); Button b{changeText(), BROWSE, SMALL}; float bw = can ? least(b, 76) : 0; const bool slim = w < 600;  // a slim window gives the path the whole line
  tag(S.at(L"folder"), x + 44, y + 14, w - 44 - (slim ? 12 : bw + 16), PATHS); if (can) press(b, x + w - bw - (slim ? 0 : 6), slim ? y + 54 : y + 6, bw, 34, 9);
  y += 62; Look k = BODY; k.col = TEXT; k.one = true; flip(SHORTCUT, S.shortcut, shortcutText(), x, y, k, SURF == 0xFFFFFF ? 0x3FA97F : 0x07683B, SURF == 0xFFFFFF ? 0x4A4B55 : 0x8A90A0, 0xFFFFFF); y += slim ? 40.f : 32;
  auto Q = P; for (auto& p : Q) if (p.st == HERE || p.st == SAME) p.mb = 0; list(Q, x, y, w, end - y, false, false);
}
static float lit() {  // how much of the light is on: it comes with an install and leaves with a removal
  const Str& p = S.page; bool rm = S.mode == L"rm"; if (p == L"x-done" || p == L"x-doubt" || p == L"x-left" || p == L"left" || p == L"fail" || p == L"unback" || p == L"win" || p == L"noapp") return 0;
  if (p == L"net" || p == L"cancel" || p == L"back" || ends(p, L"-run")) return (float)(rm ? 1 - S.shown : S.shown); return 1;
}
static Str percent() { wchar_t n[8]; swprintf_s(n, L"%d%%", (int)(S.shown * 100 + .5)); return n; }
static void fresh() { arts.clear(); }

static void paint(const Say& y, const std::vector<Part>& P) {
  const float x = 24, w = W - 48, foot = H - 66; float p = y.panel ? 0 : lit(), f = roundf((S.ar ? 1 - p : p) * W);
  if (p < 1) show(art(21, W), 0, 0, W); if (p > 0) { Box c = S.ar ? RectF(f, 0, W, H) : RectF(0, 0, f, H); rt->PushAxisAlignedClip(c, D2D1_ANTIALIAS_MODE_ALIASED); show(art(20, W), 0, 0, W); rt->PopAxisAlignedClip(); }
  if (p > .002f && p < .998f) { for (int s = -1; s < 2; s += 2) rt->FillRectangle(s < 0 ? RectF(f - 26, 0, f, 262) : RectF(f, 0, f + 26, 262), ramp({f, 0}, {f + s * 26, 0}, {{0, col(0xFFFFFF, .3f)}, {.3f, col(0xFFFFFF, .1f)}, {1, col(0xFFFFFF, 0)}}).Get()); rt->FillRectangle(RectF(f - 1, 0, f + 1, 312), ramp({0, 0}, {0, 312}, {{0, col(0xFFFFFF, .5f)}, {.2f, col(0xFFFFFF)}, {.8f, col(0xFFFFFF)}, {1, col(0xFFFFFF, 0)}}).Get()); }  // the edge of the light, as on a picture that is being downloaded
  float stop = caption(0, TOP, SOFT, 0xFFFFFF, 0xFFFFFF, TINY); if (icon) rt->DrawBitmap(icon.Get(), place(14, 12, 20, 20), 1, D2D1_BITMAP_INTERPOLATION_MODE_LINEAR); Look ti{12.5f, 600, TEXT, 1.5f, false, false, true}; tag(setupText(), 43, 12, stop - 50, ti);
  float t = y.panel ? 60.f : 318;
  if (y.panel == 2) { t += head(y, x, t, w) + 12; Box r = place(x, t, w, foot - 18 - t); fill(r, 14, WELL, WELLA); edge(r, 14, SURF, .1f); reader(r, {14, 600, 0xFFFFFF, 1.7f}, {13, 400, 0xD6D8E2, 1.75f}, 0xFFFFFF); }
  else if (y.panel == 1) { t += head(y, x, t, w) + 4; t += para(y.body, x, t, w, BODY) + 16; choices(P, x, t, w, foot - 16); }
  else if (y.run) {
    Look k{44, 600, 0xFFFFFF, 1.05f, false, true, true}; float in = 0; if (S.page != L"back") { in = std::max(112.f, wide(percent(), k) + 18); k.end = S.ar; tag(percent(), x, 322, in - 14, k); }
    Look h = HEAD, b = BODY; h.one = b.one = true; h.size = 17; tag(y.title, x + in, 320, w - in, h); tag(nowLine(S), x + in, 347, w - in, b); list(P, x, 392, w, foot - 12 - 392, true, true, 34);
  } else {
    bool low = y.terms || y.wipe; float end = foot - (low ? 38 : 14), body = 0; float used = high(y.title, w - (y.mark ? 30 : 0), HEAD) + 13 + high(told(y, P, P.size() <= 2), w, BODY) + (y.details.empty() ? 0 : 26) + (P.size() > 2 ? 78 : P.size() * 32.f); t += std::clamp((end - t - used) * .4f, 0.f, 30.f); t += head(y, x, t, w) + 5; float extra = y.details.empty() ? 0 : 26.f; int n = (int)P.size(); float lowest = n > 2 ? (n + 1) / 2 * 20.f : n * 22.f;
    bool noted = n <= 2; Str s = told(y, P, noted); body = para(s, x, t, w, BODY); t += body + 8; if (extra) { more(x, t); t += extra; } if (end - t < lowest) cut++; list(P, x, t + 2, w, end - t - 2, true, false, 32);
    if (y.terms) accept(x, foot - 30, w); if (y.wipe) wipe(x, foot - 32);
  }
  technical(y, 16, 308, W - 32);
  size_t n = y.acts.size(); float a = n == 2 ? 288.f : w; for (size_t i = 0; i < n; i++) press(y.acts[i], i ? x + a + 10 : x, foot, i ? w - a - 10 : a, 46, 14, y.off && !i);
  edge(RectF(0, 0, W, H), 0, 0xFFFFFF, .1f);
}
