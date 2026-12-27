"use strict";
/* العيادة الطبية الذكية - واجهة SPA مرتبطة بـ MedicalClinic.Api (JWT + SignalR) */

const TOKEN_KEY = "smart_clinic_jwt_token";

const S = {
  token: localStorage.getItem(TOKEN_KEY) || "",
  user: null,
  profile: null,
  doctors: [],
  appts: new Map(),
  list: [],
  paid: new Set(),
  spec: "",
  q: "",
  apptFilter: "all",
  docFilter: "",
  slot: null,
  preDoctor: null,
  pendingBook: null,
  hub: null,
  poll: null,
  seen: null,
  toastKeys: new Map(),
  refresh: null,
  isLoggingOut: false
};

/* ---------- أدوات عامة ---------- */
const $ = (s, r = document) => r.querySelector(s);
const $$ = (s, r = document) => [...r.querySelectorAll(s)];
const sleep = (ms) => new Promise((r) => setTimeout(r, ms));
const esc = (v) => String(v ?? "").replace(/[&<>"']/g, (c) => ({ "&": "&amp;", "<": "&lt;", ">": "&gt;", '"': "&quot;", "'": "&#39;" }[c]));
const ic = (n) => `<i data-lucide="${n}"></i>`;
const icons = () => { if (window.lucide) window.lucide.createIcons(); };
const money = (n) => new Intl.NumberFormat("ar-EG-u-nu-latn", { maximumFractionDigits: 2 }).format(Number(n) || 0);
const hm = (v) => String(v || "").slice(11, 16);
const t5 = (v) => String(v || "").slice(0, 5);
const ymd = (d) => `${d.getFullYear()}-${String(d.getMonth() + 1).padStart(2, "0")}-${String(d.getDate()).padStart(2, "0")}`;
const fmtDT = (v) => {
  if (!v) return "-";
  const d = new Date(v);
  if (isNaN(d)) return String(v);
  return new Intl.DateTimeFormat("ar-EG-u-nu-latn", { weekday: "short", day: "numeric", month: "short", hour: "2-digit", minute: "2-digit" }).format(d);
};
const fmtD = (v) => {
  const d = new Date(v);
  return isNaN(d) ? "-" : new Intl.DateTimeFormat("ar-EG-u-nu-latn", { day: "numeric", month: "short", year: "numeric" }).format(d);
};

const ROLE_AR = { Patient: "مريض", Doctor: "طبيب", Receptionist: "موظف استقبال", Manager: "مدير العيادة", System: "مدير النظام" };
const STATUS_AR = { Scheduled: "قيد المراجعة", Confirmed: "مؤكد", InProgress: "جارٍ الكشف", Completed: "مكتمل", Cancelled: "ملغى", NoShow: "لم يحضر" };
const TYPE_AR = { Consultation: "استشارة", FollowUp: "مراجعة", Emergency: "طارئ", RoutineCheckup: "فحص دوري", SpecialistReferral: "تحويل لأخصائي" };
const RECORD_AR = { Prescription: "وصفة", LabResult: "نتيجة مخبرية", ImagingReport: "تقرير أشعة", ConsultationNote: "ملاحظات كشف", DischargeSummary: "ملخص خروج", VaccinationRecord: "سجل تطعيم", AllergyRecord: "سجل حساسية" };
const DAYS = ["Sunday", "Monday", "Tuesday", "Wednesday", "Thursday", "Friday", "Saturday"];
const DAY_AR = { Sunday: "الأحد", Monday: "الاثنين", Tuesday: "الثلاثاء", Wednesday: "الأربعاء", Thursday: "الخميس", Friday: "الجمعة", Saturday: "السبت" };
const dayName = (v) => (typeof v === "number" ? DAYS[v] : v);

const MSG = {
  "Invalid email or password": "البريد الإلكتروني أو كلمة المرور غير صحيحة.",
  "Email already registered": "هذا البريد الإلكتروني مسجّل مسبقًا.",
  "Patient not found": "لم يتم العثور على المريض.",
  "Doctor not found": "لم يتم العثور على الطبيب.",
  "Appointment not found": "لم يتم العثور على الموعد."
};

/* قواعد الفرز الذكي: keys = مطابقة التخصص عند الأطباء، words = كلمات الأعراض، risk = خطورة القاعدة (0 عادية، 1 متوسطة، 2 مرتفعة) */
const SYMPTOMS = [
  { label: "صداع أو دوخة", ar: "العصبية", icon: "brain", keys: ["عصبية", "عصب", "أعصاب"], risk: 1,
    words: ["صداع", "دوخه", "دوار", "صرع", "خدر", "تنميل", "رعشه", "نسيان", "headache", "dizz"] },
  { label: "ألم صدر أو خفقان", ar: "القلبية", icon: "heart-pulse", keys: ["قلبية", "قلب"], risk: 2,
    words: ["قلب", "خفقان", "نبض", "خفقه", "الم في الصدر", "الم الصدر", "الم صدر", "ضغط", "chest pain", "palpit"] },
  { label: "سعال أو ضيق نفس", ar: "الداخلية", icon: "wind", keys: ["داخلية", "باطنية", "صدر", "رئ"], risk: 1,
    words: ["سعال", "كحه", "ضيق نفس", "ضيق التنفس", "نهجان", "ربو", "بلغم", "تنفس", "cough"] },
  { label: "آلام مفاصل أو عظام", ar: "العظمية", icon: "bone", keys: ["عظمية", "عظام", "مفاصل"], risk: 0,
    words: ["مفاصل", "مفصل", "عظام", "كسر", "التواء", "ظهر", "ركبه", "كتف", "رقبه", "عضلات", "انزلاق", "خشونه"] },
  { label: "طفح أو حساسية جلدية", ar: "الجلدية", icon: "droplets", keys: ["جلدية", "جلد"], risk: 0,
    words: ["طفح", "جلد", "حكه", "حبوب", "احمرار", "اكزيما", "صدفيه", "قشره", "بقع", "حروق", "rash"] },
  { label: "مرض طفل", ar: "الأطفال", icon: "baby", keys: ["أطفال", "طفل"], risk: 0,
    words: ["طفل", "طفلي", "رضيع", "ابني", "ابنتي", "بنتي", "مولود", "اطفال"] },
  { label: "ألم أو ضعف نظر", ar: "العيونية", icon: "eye", keys: ["عينية", "عيون", "عين"], risk: 0,
    words: ["النظر", "رؤيه", "عيني", "العين", "بصر", "ضبابيه", "دموع", "eye"] },
  { label: "ألم أسنان أو لثة", ar: "الأسنان", icon: "smile", keys: ["أسنان", "اسنان", "سن"], risk: 0,
    words: ["سن", "اسنان", "لثة", "ضرس", "الم اسنان", "تسوس", "قلع", "حشو", "tooth"] },
  { label: "حرارة أو إعياء عام", ar: "الداخلية", icon: "thermometer", keys: ["داخلية", "باطنية", "عام", "عائلة"], risk: 0,
    words: ["حراره", "حمي", "اعياء", "تعب", "ارهاق", "اسهال", "قيء", "غثيان", "مغص", "معده", "الم بطن", "زكام", "رشح", "التهاب حلق", "انفلونزا", "سكر", "fever"] }
];
const GENERAL_KEYS = SYMPTOMS[SYMPTOMS.length - 1].keys;

/* تطبيع النص العربي: حذف التشكيل وتوحيد الألف والياء والتاء المربوطة */
const arNorm = (s) => String(s || "").toLowerCase()
  .replace(/[\u064B-\u065F\u0670\u0640]/g, "")
  .replace(/[أإآٱ]/g, "ا").replace(/ى/g, "ي").replace(/ة/g, "ه")
  .replace(/[^\u0621-\u064Aa-z0-9\s]/g, " ").replace(/\s+/g, " ").trim();
SYMPTOMS.forEach((s) => { s.words = s.words.map(arNorm); });
/* علامات خطورة تجعل الأولوية "تحتاج متابعة سريعة" مهما كان التخصص */
const RED_FLAGS = ["فقدان الوعي", "إغماء", "نزيف", "ضيق نفس شديد", "صعوبة في التنفس", "صعوبة التنفس", "اختناق", "ألم شديد في الصدر", "شلل", "تشنج", "قيء دموي", "دم في البراز", "حرارة 40", "ارتفاع شديد في الحرارة", "فقدان البصر", "كسر", "ازرقاق"].map(arNorm);
/* كلمات تدل على شدة الأعراض أو استمرارها */
const SEVERE_WORDS = ["شديد", "حاد", "مفاجئ", "لا يحتمل", "لا اطيق", "منذ اسبوع", "منذ اسابيع", "يزداد", "يسوء", "مستمر"].map(arNorm);

/* ---------- الاتصال بالـ API ---------- */
function errText(j, status) {
  if (!j) return `تعذر تنفيذ الطلب (رمز ${status}).`;
  let m = j.message || j.detail || j.title || "";
  const e = j.errors;
  if (e) {
    const arr = Array.isArray(e) ? e : Object.values(e).flat();
    if (arr.length) m = arr.join(" - ");
  }
  return MSG[m] || m || `تعذر تنفيذ الطلب (رمز ${status}).`;
}

async function api(path, opts = {}) {
  const headers = { Accept: "application/json" };
  if (opts.body !== undefined) headers["Content-Type"] = "application/json";
  if (S.token && !opts.public) headers.Authorization = "Bearer " + S.token;
  let res;
  try {
    res = await fetch(path, { method: opts.method || "GET", headers, body: opts.body !== undefined ? JSON.stringify(opts.body) : undefined });
  } catch {
    throw new Error("تعذر الاتصال بالخادم. تأكد من أن الخدمة تعمل.");
  }
  let json = null;
  try { json = await res.json(); } catch { /* لا يوجد جسم JSON */ }
  if (res.status === 401 && S.token && !opts.public) {
    expireSession();
    throw new Error("انتهت الجلسة، سجّل الدخول من جديد.");
  }
  if (res.status === 403) throw new Error("لا تملك صلاحية تنفيذ هذا الإجراء.");
  if (!res.ok || (json && json.success === false)) throw new Error(errText(json, res.status));
  return json && "data" in json ? json.data : json;
}

function setToken(t) {
  S.token = t || "";
  if (t) localStorage.setItem(TOKEN_KEY, t);
  else localStorage.removeItem(TOKEN_KEY);
}

/* ---------- واجهة: إشعارات منبثقة وتحميل ---------- */
function toast(title, msg = "", type = "info") {
  const t = document.createElement("div");
  t.className = "toast " + type;
  t.setAttribute("role", type === "err" ? "alert" : "status");
  const icon = type === "ok" ? "circle-check" : type === "err" ? "circle-alert" : "bell";
  t.innerHTML = `${ic(icon)}<div><b>${esc(title)}</b>${msg ? `<p>${esc(msg)}</p>` : ""}</div>`;
  $("#toasts").appendChild(t);
  icons();
  setTimeout(() => { t.classList.add("out"); setTimeout(() => t.remove(), 300); }, 5200);
}

function notify(title, msg) {
  const k = title + "|" + msg;
  const now = Date.now();
  if (S.toastKeys.has(k) && now - S.toastKeys.get(k) < 60000) return;
  S.toastKeys.set(k, now);
  toast(title, msg, "info");
}

function busy(btn, on) {
  if (!btn) return;
  if (on) {
    btn.dataset.html = btn.innerHTML;
    btn.disabled = true;
    btn.innerHTML = `<span class="spinner"></span><span>جارٍ التنفيذ</span>`;
  } else {
    btn.disabled = false;
    if (btn.dataset.html) btn.innerHTML = btn.dataset.html;
    icons();
  }
}

function countTo(el, target) {
  const dur = 900, start = performance.now();
  const tick = (t) => {
    const p = Math.min(1, (t - start) / dur);
    el.textContent = String(Math.round(target * (1 - Math.pow(1 - p, 3))));
    if (p < 1) requestAnimationFrame(tick);
  };
  requestAnimationFrame(tick);
}

function initReveal() {
  const items = $$(".sr");
  items.forEach((el, i) => { el.style.transitionDelay = Math.min(i, 5) * 70 + "ms"; });
  if (!("IntersectionObserver" in window)) { items.forEach((el) => el.classList.add("in")); return; }
  const io = new IntersectionObserver((entries) => {
    entries.forEach((e) => { if (e.isIntersecting) { e.target.classList.add("in"); io.unobserve(e.target); } });
  }, { threshold: 0.12 });
  items.forEach((el) => io.observe(el));
}

/* ---------- النافذة العامة ---------- */
function openModal(title, html, mount) {
  $("#modalTitle").textContent = title;
  $("#modalBody").innerHTML = html;
  $("#modal").hidden = false;
  icons();
  if (mount) mount($("#modalBody"));
  const f = $("#modalBody input:not([type=checkbox]), #modalBody textarea, #modalBody select");
  if (f) f.focus();
}
function closeModal() {
  $("#modal").hidden = true;
  $("#modalBody").innerHTML = "";
}
function confirmBox(title, text, okLabel, fn) {
  openModal(title, `<p>${esc(text)}</p><p class="form-error" id="cbErr"></p>
    <div class="form-actions"><button type="button" class="btn btn-ghost" data-close>إلغاء</button><button type="button" class="btn btn-wine" id="cbOk">${esc(okLabel)}</button></div>`, (m) => {
    $("[data-close]", m).onclick = closeModal;
    $("#cbOk", m).onclick = async (ev) => {
      const b = ev.currentTarget;
      busy(b, true);
      try { await fn(); closeModal(); } catch (x) { $("#cbErr").textContent = x.message; busy(b, false); }
    };
  });
}

/* ---------- الأطباء والصفحة الرئيسية ---------- */
const dName = (d) => ((d.fullName && d.fullName.trim()) || `${d.firstName || ""} ${d.lastName || ""}`.trim() || "طبيب").replace(/^Dr\.?\s+/i, "");
const dTitle = (d) => { const n = dName(d); return n.startsWith("د.") ? n : "د. " + n; };
const dInitial = (d) => (dName(d).replace(/^د\.\s*/, "")[0] || "د");
const specIcon = (s) => {
  const v = (s || "").toLowerCase();
  const hit = SYMPTOMS.find((x) => x.keys.some((k) => v.includes(k)));
  return hit ? hit.icon : "stethoscope";
};

function nextShift(d) {
  const sc = (d.schedules || []).filter((x) => x.isActive !== false);
  if (!sc.length) return null;
  const today = new Date().getDay();
  for (let i = 0; i < 7; i++) {
    const name = DAYS[(today + i) % 7];
    const s = sc.find((x) => dayName(x.dayOfWeek) === name);
    if (s) return { day: i === 0 ? "اليوم" : DAY_AR[name], from: t5(s.startTime), to: t5(s.endTime) };
  }
  return null;
}

function firstWorkDate(d) {
  const sc = (d && d.schedules || []).filter((x) => x.isActive !== false).map((x) => dayName(x.dayOfWeek));
  const now = new Date();
  for (let i = 0; i < 14; i++) {
    const dt = new Date(now.getFullYear(), now.getMonth(), now.getDate() + i);
    if (!sc.length || sc.includes(DAYS[dt.getDay()])) return ymd(dt);
  }
  return ymd(now);
}

async function loadDoctors() {
  try {
    const r = await api("/api/doctors?pageNumber=1&pageSize=100", { public: true });
    S.doctors = (r && r.items) || [];
    renderLanding();
  } catch (e) {
    $("#docGrid").innerHTML = `<div class="empty">تعذر جلب الأطباء: ${esc(e.message)}</div>`;
    $("#specGrid").innerHTML = "";
  }
}

function renderLanding() {
  const docs = S.doctors;
  const specs = new Set(docs.map((d) => d.specialization).filter(Boolean));
  const set = (id, v) => { const el = $(id); if (el.dataset.done) el.textContent = String(v); else { el.dataset.done = "1"; countTo(el, v); } };
  set("#statDoctors", docs.length);
  set("#statSpecs", specs.size);
  set("#statAvail", docs.filter((d) => d.isAvailable).length);
  renderSpecs();
  renderDocs();
  populateDoctorSelect();
  if (!$("#symptoms").children.length) renderSymptoms();
  icons();
}

/* حسابات الدخول السريع: الأطباء التسعة ثابتون ومرتبطون بـ doctor1..doctor9@clinic.com */
const DEMO_PASS = "Admin@123";
const DEMO_DOCTORS = [
  ["د. عبد العزيز دوغان", "عظمية"], ["د. سلمان حسون", "داخلية"], ["د. خضر الوادي", "قلبية"],
  ["د. عمر العيسى", "أطفال"], ["د. هدى الرفاعي", "نسائية"], ["د. إحسان داوود", "أسنان"],
  ["د. محفوظ الحافظ", "عينية"], ["د. أحمد الحج", "جلدية"], ["د. أمجد القوسي", "عصبية"]
];
const DEMO_ROLES = { Patient: "patient1@clinic.com", Receptionist: "receptionist@clinic.com", Manager: "manager@clinic.com" };

function populateDoctorSelect() {
  const sel = $("#loginDoctorSelect");
  if (!sel || sel.dataset.filled) return;
  sel.dataset.filled = "1";
  sel.innerHTML = `<option value="">-- اختر الطبيب --</option>` +
    DEMO_DOCTORS.map(([n, s], i) => `<option value="doctor${i + 1}@clinic.com">${i + 1}. ${esc(n)} - ${esc(s)}</option>`).join("");
}

function renderSpecs() {
  const map = new Map();
  S.doctors.forEach((d) => { const k = d.specialization || "عام"; map.set(k, (map.get(k) || 0) + 1); });
  if (!map.size) { $("#specGrid").innerHTML = `<div class="empty">لا توجد تخصصات مسجلة بعد.</div>`; return; }
  $("#specGrid").innerHTML = [...map].map(([k, n]) => `
    <button type="button" class="spec-card casc ${S.spec === k ? "active" : ""}" data-spec="${esc(k)}">
      <span class="chip-icon">${ic(specIcon(k))}</span>
      <strong>${esc(k)}</strong>
      <small>${n} ${n === 1 ? "طبيب" : "أطباء"}</small>
    </button>`).join("");
}

function renderDocs() {
  const q = S.q.trim().toLowerCase();
  const list = S.doctors.filter((d) => {
    if (S.spec && d.specialization !== S.spec) return false;
    if (!q) return true;
    return dName(d).toLowerCase().includes(q) || (d.specialization || "").toLowerCase().includes(q);
  });
  $("#clearFilter").hidden = !(S.spec || q);
  if (!list.length) { $("#docGrid").innerHTML = `<div class="empty" style="grid-column:1/-1">لا توجد نتائج مطابقة لبحثك.</div>`; return; }
  $("#docGrid").innerHTML = list.map((d) => {
    const days = (d.schedules || []).filter((x) => x.isActive !== false)
      .map((x) => `<span class="day">${DAY_AR[dayName(x.dayOfWeek)] || ""} ${t5(x.startTime)} - ${t5(x.endTime)}</span>`).join("");
    return `
    <article class="doc-card casc">
      <div class="doc-top">
        <div class="doc-avatar">${esc(dInitial(d))}</div>
        <div><h3>${esc(dTitle(d))}</h3><span class="doc-spec">${esc(d.specialization || "")}${d.subSpecialization ? " - " + esc(d.subSpecialization) : ""}</span></div>
      </div>
      <div class="doc-meta">
        <span>${ic("award")}${Number(d.yearsOfExperience) || 0} سنة خبرة</span>
        <span>${ic("banknote")}رسوم الكشف ${money(d.consultationFee)}</span>
        ${d.languages ? `<span>${ic("languages")}${esc(d.languages)}</span>` : ""}
      </div>
      ${d.bio ? `<p class="doc-bio">${esc(d.bio)}</p>` : ""}
      <div class="days">${days || `<span class="muted">لم تُحدَّد أيام الدوام بعد</span>`}</div>
      <div class="doc-foot">
        <span class="avail ${d.isAvailable ? "" : "off"}"><span class="pulse-dot"></span>${d.isAvailable ? "متاح للحجز" : "غير متاح حاليًا"}</span>
        <button type="button" class="btn btn-wine btn-sm" data-book="${esc(d.id)}" ${d.isAvailable ? "" : "disabled"}>${ic("calendar-check")}<span>احجز موعدًا</span></button>
      </div>
    </article>`;
  }).join("");
  icons();
}

/* الفرز الذكي */
function renderSymptoms() {
  $("#symptoms").innerHTML = SYMPTOMS.map((s, i) => `<button type="button" class="chip" data-sym="${i}">${ic(s.icon)}${esc(s.label)}</button>`).join("");
  icons();
}

/* محرك التحليل: يعطي كل تخصص درجة (اختيار الشريحة = 3، وكل كلمة عرض مطابقة في النص = 2)، ثم يحدد الأولوية ويرشّح الأطباء */
function analyzeTriage(chips, text) {
  const t = arNorm(text);
  const found = SYMPTOMS.map((s, i) => {
    const hits = s.words.filter((w) => t.includes(w));
    return { i, s, hits, score: (chips.includes(i) ? 3 : 0) + hits.length * 2 };
  }).filter((x) => x.score > 0).sort((a, b) => (b.score - a.score) || (b.s.risk - a.s.risk));
  const red = RED_FLAGS.filter((w) => t.includes(w));
  const severe = SEVERE_WORDS.filter((w) => t.includes(w));
  const reasons = [];
  if (red.length) reasons.push("ورد في وصفك ما يدل على خطورة: " + red.join("، "));
  if (severe.length) reasons.push("وصفت الأعراض بأنها شديدة أو مستمرة.");
  const high = found.find((x) => x.s.risk >= 2);
  if (high) reasons.push("أعراض " + high.s.ar + " تستدعي تقييمًا سريعًا.");
  const mid = found.some((x) => x.s.risk >= 1) && severe.length > 0;
  const many = found.length >= 3 && severe.length > 0;
  const urgent = red.length > 0 || !!high || mid || many;
  return { found, urgent, reasons };
}

function runTriage(silent) {
  const box = $("#triageResult");
  const chips = $$("[data-sym].active").map((x) => Number(x.dataset.sym));
  const text = $("#symText") ? $("#symText").value : "";
  box.classList.add("filled");
  if (!chips.length && !text.trim()) {
    if (!silent) box.innerHTML = `<p class="muted">اختر عرضًا واحدًا على الأقل أو اكتب ما تشعر به ثم اضغط تحليل الأعراض.</p>`;
    else { box.classList.remove("filled"); box.innerHTML = `<p class="muted">لم تُحدَّد أعراض بعد.</p>`; }
    return;
  }
  const r = analyzeTriage(chips, text);
  if (!r.found.length) { box.innerHTML = `<p class="muted">لم نتعرف على أعراض محددة في وصفك. جرّب كلمات أبسط أو اختر من الشرائح أعلاه.</p>`; return; }
  const avail = S.doctors.filter((d) => d.isAvailable);
  const top = r.found[0].s;
  const has = (d, keys) => keys.some((k) => (d.specialization || "").toLowerCase().includes(k));
  let pool = avail.filter((d) => has(d, top.keys));
  let note = "";
  if (!pool.length) { pool = avail.filter((d) => has(d, GENERAL_KEYS)); note = "لا يتوفر طبيب في هذا التخصص حاليًا، وهؤلاء أقرب بديل."; }
  if (!pool.length) { pool = avail; note = "لا يوجد تخصص مطابق حاليًا، وهؤلاء من أطبائنا المتاحين."; }
  const docs = [...pool].sort((a, b) => (b.yearsOfExperience || 0) - (a.yearsOfExperience || 0)).slice(0, 3);
  const matched = [...new Set(r.found.flatMap((x) => x.hits))].slice(0, 6);
  const prio = r.urgent
    ? `<span class="badge b-Scheduled">الأولوية: تحتاج متابعة سريعة</span>`
    : `<span class="badge b-Confirmed">الأولوية: عادية</span>`;
  const why = r.reasons.length ? r.reasons : ["لا توجد علامات خطورة ظاهرة في المعطيات المدخلة."];
  box.innerHTML = `
    <div>${prio}</div>
    <strong style="display:block;margin-top:10px">التخصص المقترح: ${esc(top.ar)}</strong>
    ${matched.length ? `<p class="muted">الأعراض المرصودة: ${matched.map(esc).join("، ")}</p>` : ""}
    ${why.map((x) => `<p class="muted">${esc(x)}</p>`).join("")}
    ${r.urgent ? `<p class="muted">إن كانت الأعراض شديدة أو مفاجئة فتوجّه إلى أقرب قسم طوارئ دون انتظار الحجز.</p>` : ""}
    ${note ? `<p class="muted">${esc(note)}</p>` : ""}
    ${docs.length ? docs.map((d) => {
      const ns = nextShift(d);
      return `<div class="rec-doc">
        <div class="doc-avatar">${esc(dInitial(d))}</div>
        <div style="flex:1"><strong>${esc(dTitle(d))}</strong><span class="muted">${esc(d.specialization || "")} - ${ns ? `أقرب دوام: ${esc(ns.day)} ${esc(ns.from)} - ${esc(ns.to)}` : "راجع أيام الدوام"}</span></div>
        <button type="button" class="btn btn-gold btn-sm" data-book="${esc(d.id)}">${ic("calendar-check")}<span>احجز موعدًا</span></button>
      </div>`;
    }).join("") : `<p class="muted">لا يوجد أطباء متاحون حاليًا، حاول لاحقًا.</p>`}
    <p class="muted"><small>هذا تقدير أولي للمساعدة في اختيار التخصص وليس تشخيصًا طبيًا.</small></p>`;
  icons();
}

function clearTriage() {
  $$("[data-sym]").forEach((x) => x.classList.remove("active"));
  if ($("#symText")) $("#symText").value = "";
  const box = $("#triageResult");
  box.classList.remove("filled");
  box.innerHTML = `<p class="muted">لم تُحدَّد أعراض بعد.</p>`;
}

/* ---------- المصادقة وحركة الانكشاف الملكية ---------- */
function openAuth(tab = "login") {
  const a = $("#auth");
  clearTimeout(S.openT); clearTimeout(S.hideT);
  a.hidden = false;
  a.classList.remove("sealed", "opening");
  populateDoctorSelect();
  $("#doctorSelectWrap").hidden = true;
  $$(".role-chip").forEach((c) => c.classList.remove("active"));
  switchTab(tab);
  setTimeout(() => { const f = $(tab === "login" ? "#loginEmail" : "#regFirst"); if (f) f.focus(); }, 60);
}
function closeAuth() { $("#auth").hidden = true; }
function switchTab(tab) {
  const login = tab === "login";
  $("#tabLogin").classList.toggle("active", login);
  $("#tabRegister").classList.toggle("active", !login);
  $("#loginForm").hidden = !login;
  $("#registerForm").hidden = login;
  $("#authTitle").textContent = login ? "أهلًا بك" : "إنشاء حساب مريض";
}
const setErr = (id, m) => { $(id).textContent = m || ""; };

function revealCascade() {
  $$(".casc").forEach((el, i) => el.style.setProperty("--i", Math.min(i, 8)));
  document.body.classList.remove("hold");
  document.body.classList.add("cascading");
  setTimeout(() => document.body.classList.remove("cascading"), 2200);
}

async function onAuthenticated(d) {
  setToken(d.accessToken);
  localStorage.setItem("clinic_user", JSON.stringify(d.user));
  $("#dash").innerHTML = '<div class="empty">جارٍ تحميل اللوحة…</div>';
  const a = $("#auth");
  document.body.classList.add("is-auth");
  $("#userName").textContent = `${d.user.firstName} ${d.user.lastName}`.trim();
  $("#userRole").textContent = ROLE_AR[d.user.role] || d.user.role;
  $("#userAvatar").textContent = (d.user.firstName || "م")[0];
  $("#dashboard").hidden = false;
  $("#sealName").textContent = $("#userName").textContent;
  a.hidden = false;
  a.classList.add("sealed");
  clearTimeout(S.openT); clearTimeout(S.hideT);
  S.openT = setTimeout(() => a.classList.add("opening"), 500);
  S.hideT = setTimeout(() => { a.hidden = true; a.classList.remove("sealed", "opening"); }, 950);
  $("#loginForm").reset();
  $("#registerForm").reset();
  revealCascade();
  bootSession(d.user.role).catch((e) => {
    resetSession();
    toast("تعذّر فتح اللوحة", e.message || "حاول مرة أخرى.", "err");
    openAuth("login");
  });
  setTimeout(() => {
    const id = S.pendingBook;
    if (id) { S.pendingBook = null; quickBook(id); }
    else $("#dashboard").scrollIntoView({ behavior: "smooth" });
  }, 150);
}

async function bootSession(roleHint) {
  const profilePath = (r) => r === "Patient" ? "/api/patients/me" : r === "Doctor" ? "/api/doctors/me" : null;
  const [me, prof] = await Promise.all([
    api("/api/auth/me"),
    profilePath(roleHint) ? api(profilePath(roleHint)) : Promise.resolve(null)
  ]);
  S.user = me;
  S.profile = prof;
  if (!roleHint && profilePath(me.role)) S.profile = await api(profilePath(me.role));
  document.body.classList.add("is-auth");
  const name = `${me.firstName} ${me.lastName}`.trim();
  $("#userName").textContent = name;
  $("#userRole").textContent = ROLE_AR[me.role] || me.role;
  $("#userAvatar").textContent = (me.firstName || "م")[0];
  $("#dashboard").hidden = false;
  loadNotifs(); // بالخلفية دون انتظار الإحصائيات
  await renderDashboard();
  startRealtime();
}

function resetSession() {
  setToken("");
  localStorage.removeItem("clinic_user");
  S.user = null; S.profile = null; S.refresh = null; S.seen = null; S.list = [];
  stopRealtime();
  document.body.classList.remove("is-auth", "hold", "cascading");
  $("#dashboard").hidden = true;
  ["#home", "#specialties", "#doctors", "#triage", "#stats"].forEach((s) => { const el = $(s); if (el) el.hidden = false; });
  $("#dash").innerHTML = "";
  $("#notifPanel").hidden = true;
}
function expireSession() {
  if (!S.token) return;
  resetSession();
  toast("انتهت الجلسة", "سجّل الدخول من جديد للمتابعة.", "err");
  openAuth("login");
}
function handleLogout() {
  if (!S.token && !S.user) return;
  const tk = S.token;
  resetSession();
  window.scrollTo({ top: 0, behavior: "smooth" });
  toast("تم تسجيل الخروج بنجاح", "", "ok");
  if (tk) { try { fetch("/api/auth/logout", { method: "POST", headers: { Authorization: "Bearer " + tk }, keepalive: true }).catch(() => {}); } catch { /* تجاهل */ } }
}
const logout = handleLogout;
document.addEventListener("click", (e) => {
  const b = e.target.closest && e.target.closest("#logoutBtn");
  if (!b) return;
  e.preventDefault();
  handleLogout();
}, true);

/* ---------- لوحات التحكم حسب الدور ---------- */
async function renderDashboard() {
  const r = S.user.role;
  $("#dashTitle").textContent = `لوحة ${ROLE_AR[r] || "التحكم"}`;
  $("#dashSub").textContent = `مرحبًا ${S.user.firstName} ${S.user.lastName}`;
  S.refresh = null;
  
  // إخفاء/إظهار الأقسام العامة حسب الدور
  const isStaff = r === "Doctor" || r === "Receptionist";
  ["#home", "#specialties", "#doctors", "#triage", "#stats"].forEach((s) => { const el = $(s); if (el) el.hidden = isStaff; });
  const dashEl = $("#dashboard");
  if (dashEl) dashEl.hidden = false;
  
  if (r === "Patient") await dashPatient();
  else if (r === "Doctor") await dashDoctor();
  else if (r === "Receptionist") await dashReception();
  else await dashManager();
  $$("#dash [data-count]").forEach((el) => countTo(el, Number(el.dataset.target) || 0));
  icons();
}

const kpis = (items) => `<div class="kpis col-12">${items.map((k) => `<div class="kpi casc">${ic(k.i)}<b data-count data-target="${Number(k.v) || 0}">0</b><span>${esc(k.l)}</span></div>`).join("")}</div>`;
const cardHead = (icon, title, extra = "") => `<div class="card-head"><h3>${ic(icon)}${esc(title)}</h3>${extra}</div>`;
const loader = `<div class="loader"><span class="spinner"></span>جارٍ التحميل</div>`;

function norm(a) {
  const bad = (v) => !v || /^unknown/i.test(v) || !v.trim();
  const d = S.doctors.find((x) => x.id === a.doctorId);
  if (bad(a.doctorName) && d) a.doctorName = dTitle(d);
  if (bad(a.doctorSpecialization) && d) a.doctorSpecialization = d.specialization;
  if (bad(a.patientName) && S.user && S.user.role === "Patient") a.patientName = `${S.user.firstName} ${S.user.lastName}`;
  S.appts.set(a.id, a);
  return a;
}
const badge = (s) => `<span class="badge b-${esc(s)}">${esc(STATUS_AR[s] || s)}</span>`;
const abtn = (act, id, label, icon, cls = "btn-ghost") => `<button type="button" class="btn ${cls} btn-sm" data-act="${act}" data-id="${esc(id)}">${ic(icon)}<span>${label}</span></button>`;

/* المريض */
async function dashPatient() {
  const types = Object.entries(TYPE_AR).map(([k, v]) => `<option value="${k}">${v}</option>`).join("");
  $("#dash").innerHTML = `
  <div class="dash-grid">
    <div class="card casc col-5" id="bookCard">
      ${cardHead("calendar-check", "حجز موعد جديد")}
      <form class="form" id="bookForm" novalidate>
        <label class="field"><span>الطبيب</span><select id="bkDoctor"></select></label>
        <div class="grid-2">
          <label class="field"><span>التاريخ</span><input type="date" id="bkDate"></label>
          <label class="field"><span>نوع الزيارة</span><select id="bkType">${types}</select></label>
        </div>
        <div><span class="muted">الأوقات المتاحة</span><div id="bkSlots"><span class="muted">اختر الطبيب والتاريخ.</span></div></div>
        <label class="field"><span>سبب الزيارة</span><textarea id="bkComplaint" maxlength="1000" placeholder="اكتب باختصار ما تشعر به"></textarea></label>
        <p class="form-error" id="bkError" role="alert"></p>
        <button class="btn btn-gold btn-block" id="bkSubmit" type="submit">${ic("circle-check")}<span>تأكيد الحجز</span></button>
      </form>
    </div>
    <div class="card casc col-7">
      ${cardHead("calendar-days", "مواعيدي", `<button type="button" class="btn btn-ghost btn-sm" data-act="refresh">${ic("refresh-cw")}<span>تحديث</span></button>`)}
      <div id="apptBox">${loader}</div>
    </div>
    <div class="card casc col-6">${cardHead("file-text", "سجلي الطبي")}<div id="recBox">${loader}</div></div>
    <div class="card casc col-6">${cardHead("pill", "وصفاتي الطبية")}<div id="rxBox">${loader}</div></div>
  </div>`;
  initBooking();
  S.refresh = loadPatientLists;
  await loadPatientLists();
}

function initBooking() {
  const avail = S.doctors.filter((d) => d.isAvailable);
  const sel = $("#bkDoctor");
  sel.innerHTML = avail.length
    ? avail.map((d) => `<option value="${esc(d.id)}">${esc(dTitle(d))} - ${esc(d.specialization || "")}</option>`).join("")
    : `<option value="">لا يوجد أطباء متاحون</option>`;
  if (S.preDoctor && avail.some((d) => d.id === S.preDoctor)) sel.value = S.preDoctor;
  S.preDoctor = null;
  const date = $("#bkDate");
  date.min = ymd(new Date());
  const setDefault = () => { date.value = firstWorkDate(S.doctors.find((d) => d.id === sel.value)); loadSlots(); };
  sel.onchange = setDefault;
  date.onchange = loadSlots;
  $("#bkSlots").onclick = (e) => {
    const b = e.target.closest(".slot");
    if (!b || b.disabled) return;
    $$(".slot", $("#bkSlots")).forEach((x) => x.classList.remove("sel"));
    b.classList.add("sel");
    S.slot = { start: b.dataset.start, end: b.dataset.end };
  };
  $("#bookForm").onsubmit = submitBooking;
  if (avail.length) setDefault();
}

async function loadSlots() {
  const id = $("#bkDoctor").value, date = $("#bkDate").value, box = $("#bkSlots");
  S.slot = null;
  if (!id || !date) { box.innerHTML = `<span class="muted">اختر الطبيب والتاريخ.</span>`; return; }
  box.innerHTML = `<span class="spinner"></span>`;
  try {
    const slots = await api(`/api/appointments/doctor/${id}/available-slots?date=${date}`);
    const now = new Date();
    const list = (slots || []).filter((s) => new Date(s.startTime) > now);
    const firstAvail = list.find((s) => s.isAvailable && !s.isBooked);
    const alertHtml = firstAvail ? `<div class="next-slot-alert">
      <span>أقرب موعد متاح: <b>${esc(hm(firstAvail.startTime))}</b></span>
      <button type="button" class="btn btn-gold btn-sm" id="pickNextSlot" data-next-start="${esc(firstAvail.startTime)}">تحديد تلقائي</button>
    </div>` : "";

    box.innerHTML = alertHtml + (list.length
      ? `<div class="slots" id="bkSlotsGrid">${list.map((s) => `<button type="button" class="slot ${s.isBooked ? "booked" : ""}" data-start="${esc(s.startTime)}" data-end="${esc(s.endTime)}" ${s.isAvailable && !s.isBooked ? "" : "disabled"}>${esc(hm(s.startTime))}${s.isBooked ? '<span class="booked-badge">🚫 محجوز</span>' : ""}</button>`).join("")}</div>`
      : `<span class="muted">لا توجد أوقات متاحة في هذا اليوم، جرّب يومًا آخر.</span>`);

    const pickBtn = $("#pickNextSlot");
    if (pickBtn) {
      pickBtn.onclick = () => {
        const btn = $$(".slot", box).find((x) => x.dataset.start === pickBtn.dataset.nextStart);
        if (btn && !btn.disabled) {
          $$(".slot", box).forEach((x) => x.classList.remove("sel"));
          btn.classList.add("sel");
          S.slot = { start: btn.dataset.start, end: btn.dataset.end };
        }
      };
    }
  } catch (e) {
    box.innerHTML = `<span class="form-error">${esc(e.message)}</span>`;
  }
}

async function submitBooking(e) {
  e.preventDefault();
  setErr("#bkError", "");
  const doctorId = $("#bkDoctor").value;
  if (!doctorId) return setErr("#bkError", "اختر الطبيب أولًا.");
  if (!S.slot) return setErr("#bkError", "اختر وقتًا من الأوقات المتاحة.");
  const mins = Math.round((new Date(S.slot.end) - new Date(S.slot.start)) / 60000) || 30;
  const btn = $("#bkSubmit");
  busy(btn, true);
  try {
    const a = await api("/api/appointments", {
      method: "POST",
      body: { patientId: S.profile.id, doctorId, appointmentDateTime: S.slot.start, durationMinutes: mins, type: $("#bkType").value, chiefComplaint: $("#bkComplaint").value.trim() || null }
    });
    toast("تم إرسال طلب الحجز", "بانتظار تأكيد موظف الاستقبال، وسيصلك إشعار فور القبول.", "ok");
    $("#bkComplaint").value = "";
    showPass(a);
    loadSlots();
    loadPatientLists();
  } catch (ex) {
    setErr("#bkError", ex.message);
  } finally {
    busy(btn, false);
  }
}

async function loadPatientLists() {
  const pid = S.profile.id;
  const [ap, rc, rx] = await Promise.allSettled([
    api(`/api/patients/${pid}/appointments`),
    api(`/api/patients/${pid}/medical-records`),
    api(`/api/patients/${pid}/prescriptions`)
  ]);
  const fail = (r) => `<div class="empty">تعذر التحميل: ${esc(r.reason && r.reason.message)}</div>`;
  if (!$("#apptBox")) return;

  if (ap.status === "fulfilled") {
    const list = (ap.value || []).map(norm).sort((a, b) => new Date(b.appointmentDateTime) - new Date(a.appointmentDateTime));
    $("#apptBox").innerHTML = list.length ? `<div class="table-wrap"><table><thead><tr><th>الطبيب</th><th>الموعد</th><th>النوع</th><th>الحالة</th><th></th></tr></thead><tbody>
      ${list.map((a) => `<tr>
        <td><b>${esc(a.doctorName || "-")}</b><br><small class="muted">${esc(a.doctorSpecialization || "")}</small></td>
        <td>${esc(fmtDT(a.appointmentDateTime))}</td>
        <td>${esc(TYPE_AR[a.type] || a.type)}</td>
        <td>${badge(a.status)}${a.status === "Cancelled" && a.cancellationReason ? `<br><small class="muted">${esc(a.cancellationReason)}</small>` : ""}</td>
        <td>${abtn("qr", a.id, "البطاقة", "qr-code")}</td></tr>`).join("")}
      </tbody></table></div>` : `<div class="empty">لا توجد مواعيد بعد. احجز موعدك الأول من النموذج المجاور.</div>`;
  } else $("#apptBox").innerHTML = fail(ap);

  if (rc.status === "fulfilled") {
    const list = (rc.value || []).sort((a, b) => new Date(b.createdAt) - new Date(a.createdAt));
    $("#recBox").innerHTML = list.length ? `<div class="list">${list.map((r) => `
      <div class="list-item"><b>${esc(r.title)}</b><small>${esc(RECORD_AR[r.type] || r.type)} - ${esc(fmtD(r.createdAt))}</small>
      ${r.diagnosis ? `<p>التشخيص: ${esc(r.diagnosis)}</p>` : ""}${r.treatmentPlan ? `<p>خطة العلاج: ${esc(r.treatmentPlan)}</p>` : ""}</div>`).join("")}</div>`
      : `<div class="empty">لا توجد سجلات طبية بعد.</div>`;
  } else $("#recBox").innerHTML = fail(rc);

  if (rx.status === "fulfilled") {
    const list = (rx.value || []).sort((a, b) => new Date(b.prescribedDate) - new Date(a.prescribedDate));
    $("#rxBox").innerHTML = list.length ? `<div class="list">${list.map((p) => `
      <div class="list-item"><b>${esc(p.medicationName)}</b>
      <p>${[p.dosage, p.frequency, p.durationDays ? p.durationDays + " يومًا" : ""].filter(Boolean).map(esc).join(" - ")}</p>
      ${p.instructions ? `<p>${esc(p.instructions)}</p>` : ""}<small>${esc(fmtD(p.prescribedDate))}</small></div>`).join("")}</div>`
      : `<div class="empty">لا توجد وصفات طبية بعد.</div>`;
  } else $("#rxBox").innerHTML = fail(rx);
  icons();
}

/* جدول المواعيد للكادر */
const FILTERS = [["all", "الكل"], ["Scheduled", "قيد المراجعة"], ["Confirmed", "مؤكدة"], ["InProgress", "جارية"], ["Completed", "مكتملة"], ["Cancelled", "ملغاة"]];
const ORDER = { Scheduled: 0, Confirmed: 1, InProgress: 2, Completed: 3, Cancelled: 4, NoShow: 5 };

function staffCard(title, icon) {
  return `<div class="card casc col-12">
    ${cardHead(icon, title, `<div class="filters" id="apptFilters"></div>`)}
    <div id="staffTable">${loader}</div></div>`;
}

function actionsFor(a) {
  const r = S.user.role, out = [];
  if (r === "Doctor") {
    if (a.status === "Scheduled" || a.status === "Confirmed") out.push(abtn("start", a.id, "بدء الكشف", "play"));
    out.push(abtn("notes", a.id, "تشخيص ووصفة", "file-text", "btn-gold"));
    if (a.status === "Scheduled" || a.status === "Confirmed" || a.status === "InProgress") out.push(abtn("complete", a.id, "إتمام الموعد", "check"));
    out.push(abtn("followup", a.id, "متابعة المراجعة", "clipboard-list", "btn-ghost"));
  } else {
    if (a.status === "Scheduled") { out.push(abtn("confirm", a.id, "قبول", "check", "btn-gold")); out.push(abtn("reject", a.id, "رفض", "x", "btn-wine")); }
    if (["Confirmed", "InProgress", "Completed"].includes(a.status)) {
      out.push(S.paid.has(a.id) ? `<span class="badge b-paid">${ic("badge-check")}مدفوع</span>` : abtn("pay", a.id, "دفع نقدي", "banknote", "btn-gold"));
    }
  }
  out.push(abtn("qr", a.id, "البطاقة", "qr-code"));
  return `<div class="row-actions">${out.join("")}</div>`;
}

function renderStaff() {
  if (!$("#staffTable")) return;
  const docOpts = new Map();
  S.doctors.forEach((d) => docOpts.set(d.id, dTitle(d)));
  S.list.forEach((a) => { if (a.doctorId && !docOpts.has(a.doctorId)) docOpts.set(a.doctorId, a.doctorName || "-"); });
  const docSelect = S.user.role === "Doctor" ? "" : `<select id="doctorFilterSelect" class="filter-select" aria-label="تصفية حسب الطبيب"><option value="">كل الأطباء</option>${[...docOpts].map(([id, n]) => `<option value="${esc(id)}" ${S.docFilter === id ? "selected" : ""}>${esc(n)}</option>`).join("")}</select>`;
  $("#apptFilters").innerHTML = FILTERS.map(([k, l]) => `<button type="button" class="chip ${S.apptFilter === k ? "active" : ""}" data-filter="${k}">${l}</button>`).join("") + docSelect;
  const rows = S.list.filter((a) => (S.apptFilter === "all" || a.status === S.apptFilter) && (!S.docFilter || a.doctorId === S.docFilter))
    .sort((a, b) => (ORDER[a.status] - ORDER[b.status]) || (new Date(a.appointmentDateTime) - new Date(b.appointmentDateTime)));
  if (!rows.length) { $("#staffTable").innerHTML = `<div class="empty">لا توجد مواعيد ضمن هذا التصنيف.</div>`; return; }
  const doc = S.user.role === "Doctor";
  $("#staffTable").innerHTML = `<div class="table-wrap"><table><thead><tr>
    <th>المريض</th>${doc ? "<th>سبب الزيارة</th>" : "<th>الطبيب</th>"}<th>الموعد</th>${doc ? "" : "<th>الرسوم</th>"}<th>الحالة</th><th>إجراءات</th></tr></thead><tbody>
    ${rows.map((a) => `<tr>
      <td><b>${esc(a.patientName || "-")}</b><br><small class="muted">${esc(a.patientNumber || "")}</small></td>
      ${doc ? `<td>${esc(a.chiefComplaint || "-")}</td>` : `<td>${esc(a.doctorName || "-")}<br><small class="muted">${esc(a.doctorSpecialization || "")}</small></td>`}
      <td>${esc(fmtDT(a.appointmentDateTime))}</td>
      ${doc ? "" : `<td>${money(a.fee)}</td>`}
      <td>${badge(a.status)}</td>
      <td>${actionsFor(a)}</td></tr>`).join("")}
    </tbody></table></div>`;
  icons();
}

async function loadStaff() {
  const r = S.user.role;
  let list;
  if (r === "Doctor") list = await api(`/api/doctors/${S.profile.id}/appointments`);
  else { const p = await api("/api/appointments?pageNumber=1&pageSize=200"); list = (p && p.items) || []; }
  S.list = (list || []).map(norm);
  if (r !== "Doctor") await loadPaid();
  renderStaff();
}

async function loadPaid() {
  const ids = [...new Set(S.list.filter((a) => ["Confirmed", "InProgress", "Completed"].includes(a.status)).map((a) => a.patientId))];
  const rs = await Promise.allSettled(ids.map((id) => api(`/api/patients/${id}/payments`)));
  rs.forEach((x) => {
    if (x.status === "fulfilled") (x.value || []).forEach((p) => { if (p.status === "Paid" && p.appointmentId) S.paid.add(p.appointmentId); });
  });
}

function localKpis() {
  const today = ymd(new Date());
  const l = S.list;
  return [
    { i: "calendar-days", v: l.filter((a) => String(a.appointmentDateTime).startsWith(today)).length, l: "مواعيد اليوم" },
    { i: "clock", v: l.filter((a) => a.status === "Scheduled").length, l: "بانتظار المراجعة" },
    { i: "circle-check", v: l.filter((a) => a.status === "Confirmed").length, l: "مواعيد مؤكدة" },
    { i: "badge-check", v: l.filter((a) => a.status === "Completed").length, l: "مواعيد مكتملة" }
  ];
}

/* مؤشرات إضافية للاستقبال والمدير (مدفوعات وعدد المرضى) */
async function statsExtra() {
  const paidN = S.list.filter((a) => S.paid.has(a.id)).length;
  const revenue = S.list.filter((a) => S.paid.has(a.id)).reduce((s, a) => s + (Number(a.fee) || 0), 0);
  const patients = new Set(S.list.map((a) => a.patientId).filter(Boolean)).size;
  return [
    { i: "users", v: patients, l: "عدد المرضى" },
    { i: "banknote", v: paidN, l: "مواعيد مدفوعة" },
    { i: "wallet", v: Math.round(revenue), l: "إجمالي المدفوع" }
  ];
}

function paintKpis(extra = []) {
  const box = $("#kpiBox");
  if (!box) return;
  box.innerHTML = kpis([...localKpis(), ...extra]);
  $$("[data-count]", box).forEach((el) => countTo(el, Number(el.dataset.target) || 0));
  icons();
}

function staffTopBar() { return ""; }

async function dashDoctor() {
  $("#dash").innerHTML = staffTopBar() + `<div class="dash-grid"><div id="kpiBox" class="col-12">${loader}</div>${staffCard("جدول مواعيدي", "calendar-days")}</div>`;
  bindStaffTopBar();
  S.refresh = async () => { await loadStaff(); paintKpis(); };
  await S.refresh();
}

async function dashReception() {
  $("#dash").innerHTML = staffTopBar() + `<div class="dash-grid"><div id="kpiBox" class="col-12">${loader}</div>${staffCard("إدارة الحجوزات والمدفوعات", "clipboard-list")}</div>`;
  bindStaffTopBar();
  S.refresh = async () => { await loadStaff(); paintKpis(await statsExtra()); };
  await S.refresh();
}

function bindStaffTopBar() { /* الشريط العلوي الرئيسي هو الوحيد */ }

/* المدير */
async function dashManager() {
  $("#dash").innerHTML = `<div class="dash-grid"><div id="kpiBox" class="col-12">${loader}</div>
    <div class="card casc col-8" id="docMgmt"></div>
    <div class="card casc col-4" id="specMgmt"></div>
    ${staffCard("نظرة عامة على الحجوزات", "clipboard-list")}</div>`;
  paintManagerPanels();
  S.refresh = async () => { await loadStaff(); paintKpis([{ i: "stethoscope", v: S.doctors.length, l: "عدد الأطباء" }, ...(await statsExtra())]); };
  await S.refresh();
}

function paintManagerPanels() {
  $("#docMgmt").innerHTML = `${cardHead("stethoscope", "إدارة الأطباء", `<button type="button" class="btn btn-gold btn-sm" data-act="adddoc">${ic("plus")}<span>إضافة طبيب</span></button>`)}
    ${S.doctors.length ? `<div class="table-wrap"><table><thead><tr><th>الطبيب</th><th>التخصص</th><th>الرسوم</th><th>التوفر</th><th></th></tr></thead><tbody>
    ${S.doctors.map((d) => `<tr>
      <td><b>${esc(dTitle(d))}</b><br><small class="muted">${Number(d.yearsOfExperience) || 0} سنة خبرة</small></td>
      <td>${esc(d.specialization || "")}</td><td>${money(d.consultationFee)}</td>
      <td>${abtn("toggle", d.id, d.isAvailable ? "متاح" : "غير متاح", d.isAvailable ? "circle-check" : "circle-alert", d.isAvailable ? "btn-gold" : "btn-ghost")}</td>
      <td><div class="row-actions">${abtn("editdoc", d.id, "تعديل", "pencil")}${abtn("deldoc", d.id, "حذف", "trash-2", "btn-wine")}</div></td></tr>`).join("")}
    </tbody></table></div>` : `<div class="empty">لا يوجد أطباء بعد.</div>`}`;
  const map = new Map();
  S.doctors.forEach((d) => { const k = d.specialization || "عام"; map.set(k, (map.get(k) || 0) + 1); });
  $("#specMgmt").innerHTML = `${cardHead("layout-dashboard", "إدارة التخصصات", `<button type="button" class="btn btn-wine btn-sm" data-act="resetRecords">${ic("trash-2")}<span>مسح الحجوزات والسجلات التجريبية</span></button>`)}
    ${map.size ? `<div class="list">${[...map].map(([k, n]) => `<div class="list-item" style="display:flex;justify-content:space-between;align-items:center;gap:10px">
      <div><b>${esc(k)}</b><small>${n} ${n === 1 ? "طبيب" : "أطباء"}</small></div>
      <button type="button" class="btn btn-ghost btn-sm" data-act="renspec" data-id="${esc(k)}">${ic("pencil")}<span>إعادة تسمية</span></button></div>`).join("")}</div>`
      : `<div class="empty">لا توجد تخصصات.</div>`}`;
  icons();
}

async function managerReload() {
  await loadDoctors();
  paintManagerPanels();
  if (S.refresh) await S.refresh();
}

/* ---------- الإجراءات (تفويض الأحداث) ---------- */
async function setStatus(id, status, extra = {}) {
  await api(`/api/appointments/${id}`, { method: "PUT", body: { status, ...extra } });
}

async function payCash(id) {
  const a = S.appts.get(id);
  const doc = S.doctors.find((d) => d.id === a.doctorId);
  const amount = Number(a.fee) || Number(doc && doc.consultationFee) || 0;
  if (!(amount > 0)) throw new Error("لا توجد رسوم محددة لهذا الموعد.");
  const p = await api("/api/payments", { method: "POST", body: { patientId: a.patientId, appointmentId: a.id, amount, insuranceCoveredAmount: 0, patientPaidAmount: amount, method: "Cash" } });
  await api(`/api/payments/${p.id}/process`, { method: "POST", body: { status: "Paid" } });
  S.paid.add(a.id);
}

function rejectModal(id) {
  openModal("رفض الحجز", `<form class="form" id="rejForm"><label class="field"><span>سبب الرفض (يظهر للمريض)</span><textarea id="rejReason" maxlength="500" required></textarea></label>
    <p class="form-error" id="rejErr" role="alert"></p>
    <div class="form-actions"><button type="button" class="btn btn-ghost" data-close>إلغاء</button><button type="submit" class="btn btn-wine">${ic("x")}<span>تأكيد الرفض</span></button></div></form>`, (m) => {
    $("[data-close]", m).onclick = closeModal;
    $("#rejForm", m).onsubmit = async (e) => {
      e.preventDefault();
      const reason = $("#rejReason").value.trim();
      if (!reason) return setErr("#rejErr", "اكتب سبب الرفض.");
      const b = $("button[type=submit]", m);
      busy(b, true);
      try { await setStatus(id, "Cancelled", { cancellationReason: reason }); closeModal(); toast("تم رفض الحجز", "أُرسل إشعار للمريض.", "ok"); S.refresh && S.refresh(); }
      catch (x) { setErr("#rejErr", x.message); busy(b, false); }
    };
  });
}

async function notesModal(id) {
  const a = S.appts.get(id);
  let existingRecord = null;
  let existingRx = null;
  try {
    const records = await api(`/api/patients/${a.patientId}/medical-records`);
    existingRecord = (records || []).find(r => r.appointmentId === a.id && r.type === "ConsultationNote");
    const prescriptions = await api(`/api/patients/${a.patientId}/prescriptions`);
    existingRx = (prescriptions || []).find(p => p.appointmentId === a.id);
  } catch { /* تجاهل */ }

  const hasRecord = !!existingRecord;
  const diagValue = hasRecord ? existingRecord.diagnosis || "" : "";
  const descValue = hasRecord ? existingRecord.description || "" : "";
  const planValue = hasRecord ? existingRecord.treatmentPlan || "" : "";
  const rxNameValue = existingRx ? existingRx.medicationName || "" : "";
  const rxDoseValue = existingRx ? existingRx.dosage || "" : "";
  const rxFreqValue = existingRx ? existingRx.frequency || "" : "";
  const rxDaysValue = existingRx ? existingRx.durationDays || "" : "";
  const rxInstValue = existingRx ? existingRx.instructions || "" : "";

  openModal(`تشخيص ووصفة - ${a.patientName || ""}`, `
    ${hasRecord ? `<div class="diag-badge glass" style="margin-bottom:16px;padding:12px 16px;border-radius:12px;display:flex;align-items:center;gap:12px;flex-wrap:wrap;border:1px solid var(--ok);background:rgba(74,222,128,0.12)">
      <span class="badge b-Completed" style="font-size:0.9rem">${ic("circle-check")} تم التشخيص</span>
      <button type="button" class="btn btn-gold btn-sm" id="editDiagBtn">${ic("edit")}<span>تعديل التشخيص/الوصفة</span></button>
    </div>` : ""}
    <form class="form" id="noteForm" novalidate>
      <label class="field"><span>التشخيص</span><textarea id="ntDiag" maxlength="2000" required>${esc(diagValue)}</textarea></label>
      <label class="field"><span>ملاحظات الكشف</span><textarea id="ntDesc" maxlength="5000">${esc(descValue)}</textarea></label>
      <label class="field"><span>خطة العلاج</span><textarea id="ntPlan" maxlength="2000">${esc(planValue)}</textarea></label>
      <div class="sub-title">وصفة طبية (اختيارية)</div>
      <div class="grid-2">
        <label class="field"><span>اسم الدواء</span><input id="rxName" maxlength="200" value="${esc(rxNameValue)}"></label>
        <label class="field"><span>الجرعة</span><input id="rxDose" maxlength="100" value="${esc(rxDoseValue)}"></label>
        <label class="field"><span>عدد المرات</span><input id="rxFreq" maxlength="100" placeholder="مثال: ثلاث مرات يوميًا" value="${esc(rxFreqValue)}"></label>
        <label class="field"><span>المدة بالأيام</span><input id="rxDays" type="number" min="1" max="365" value="${esc(rxDaysValue)}"></label>
      </div>
      <label class="field"><span>تعليمات الاستخدام</span><textarea id="rxInst" maxlength="1000">${esc(rxInstValue)}</textarea></label>
      <label class="check"><input type="checkbox" id="ntFinish" ${a.status === "Completed" ? "" : "checked"}>إنهاء الموعد بعد الحفظ</label>
      <p class="form-error" id="ntErr" role="alert"></p>
      <div class="form-actions">
        <button type="button" class="btn btn-ghost" data-close>إلغاء</button>
        ${hasRecord ? `<button type="button" class="btn btn-gold" id="saveEditBtn">${ic("check")}<span>حفظ التعديلات</span></button>` : `<button type="submit" class="btn btn-gold">${ic("check")}<span>حفظ وإرسال للمريض</span></button>`}
      </div>
    </form>
    ${!hasRecord ? `<div class="followup-section" style="margin-top:20px;padding-top:16px;border-top:1px dashed var(--edge)">
      <button type="button" class="btn btn-gold" id="followupBtn">${ic("clipboard-list")}<span>متابعة المراجعة</span></button>
    </div>` : ""}`, (m) => {
    $("[data-close]", m).onclick = closeModal;
    const editBtn = $("#editDiagBtn", m);
    if (editBtn) {
      editBtn.onclick = () => {
        $("#ntDiag", m).disabled = false;
        $("#ntDesc", m).disabled = false;
        $("#ntPlan", m).disabled = false;
        $("#rxName", m).disabled = false;
        $("#rxDose", m).disabled = false;
        $("#rxFreq", m).disabled = false;
        $("#rxDays", m).disabled = false;
        $("#rxInst", m).disabled = false;
        editBtn.hidden = true;
        $("#saveEditBtn", m).hidden = false;
      };
    }
    const saveEditBtn = $("#saveEditBtn", m);
    if (saveEditBtn) {
      saveEditBtn.onclick = async () => {
        const diag = $("#ntDiag", m).value.trim();
        if (!diag) return setErr("#ntErr", "اكتب التشخيص.");
        busy(saveEditBtn, true);
        try {
          if (existingRecord) {
            await api(`/api/medicalrecords/${existingRecord.id}`, { method: "PUT", body: {
              title: "كشف طبي - " + fmtD(a.appointmentDateTime),
              description: $("#ntDesc", m).value.trim() || diag,
              diagnosis: diag,
              treatmentPlan: $("#ntPlan", m).value.trim() || null,
              isConfidential: false
            }});
          }
          const med = $("#rxName", m).value.trim();
          if (med) {
            if (existingRx) {
              await api(`/api/prescriptions/${existingRx.id}`, { method: "PUT", body: {
                medicationName: med,
                dosage: $("#rxDose", m).value.trim() || null,
                frequency: $("#rxFreq", m).value.trim() || null,
                durationDays: Number($("#rxDays", m).value) || 0,
                instructions: $("#rxInst", m).value.trim() || null
              }});
            } else {
              await api("/api/prescriptions", { method: "POST", body: {
                patientId: a.patientId, doctorId: S.profile.id, appointmentId: a.id,
                medicationName: med, dosage: $("#rxDose", m).value.trim() || null,
                frequency: $("#rxFreq", m).value.trim() || null,
                durationDays: Number($("#rxDays", m).value) || 0,
                instructions: $("#rxInst", m).value.trim() || null,
                startDate: new Date().toISOString()
              }});
            }
          }
          if ($("#ntFinish", m).checked) await setStatus(a.id, "Completed");
          closeModal();
          toast("تم حفظ التعديلات", "أُحدث التشخيص والوصفة بنجاح.", "ok");
          S.refresh && S.refresh();
        } catch (x) { setErr("#ntErr", x.message); busy(saveEditBtn, false); }
      };
    }
    const followupBtn = $("#followupBtn", m);
    if (followupBtn) {
      followupBtn.onclick = () => { closeModal(); followupModal(id); };
    }
    const form = $("#noteForm", m);
    if (form && !hasRecord) {
      form.onsubmit = async (e) => {
        e.preventDefault();
        const diag = $("#ntDiag", m).value.trim();
        if (!diag) return setErr("#ntErr", "اكتب التشخيص.");
        const b = $("button[type=submit]", m);
        busy(b, true);
        try {
          await api("/api/medicalrecords", { method: "POST", body: {
            patientId: a.patientId, doctorId: S.profile.id, appointmentId: a.id, type: "ConsultationNote",
            title: "كشف طبي - " + fmtD(a.appointmentDateTime), description: $("#ntDesc", m).value.trim() || diag,
            diagnosis: diag, treatmentPlan: $("#ntPlan", m).value.trim() || null, isConfidential: false } });
          const med = $("#rxName", m).value.trim();
          if (med) {
            await api("/api/prescriptions", { method: "POST", body: {
              patientId: a.patientId, doctorId: S.profile.id, appointmentId: a.id, medicationName: med,
              dosage: $("#rxDose", m).value.trim() || null, frequency: $("#rxFreq", m).value.trim() || null,
              durationDays: Number($("#rxDays", m).value) || 0, instructions: $("#rxInst", m).value.trim() || null,
              startDate: new Date().toISOString() } });
          }
          if ($("#ntFinish", m).checked) await setStatus(a.id, "Completed");
          closeModal();
          toast("تم حفظ التشخيص", med ? "أُرسلت الوصفة الطبية للمريض." : "أُضيف إلى السجل الطبي للمريض.", "ok");
          S.refresh && S.refresh();
        } catch (x) { setErr("#ntErr", x.message); busy(b, false); }
      };
    }
  });
}

function followupModal(appointmentId) {
  const a = S.appts.get(appointmentId);
  openModal(`متابعة مراجعة - ${a.patientName || ""}`, `<form class="form" id="followupForm" novalidate>
    <label class="field"><span>ملاحظات المتابعة وتطور الحالة</span><textarea id="fuNotes" maxlength="5000" required placeholder="اكتب ملاحظات المتابعة، تطور الحالة، أي تغييرات في العلاج، إلخ..."></textarea></label>
    <p class="form-error" id="fuErr" role="alert"></p>
    <div class="form-actions"><button type="button" class="btn btn-ghost" data-close>إلغاء</button><button type="submit" class="btn btn-gold">${ic("check")}<span>إضافة متابعة</span></button></div></form>`, (m) => {
    $("[data-close]", m).onclick = closeModal;
    $("#followupForm", m).onsubmit = async (e) => {
      e.preventDefault();
      const notes = $("#fuNotes", m).value.trim();
      if (!notes) return setErr("#fuErr", "اكتب ملاحظات المتابعة.");
      const b = $("button[type=submit]", m);
      busy(b, true);
      try {
        await api("/api/medicalrecords", { method: "POST", body: {
          patientId: a.patientId, doctorId: S.profile.id, appointmentId: a.id, type: "ConsultationNote",
          title: "متابعة مراجعة - " + fmtD(new Date()), description: notes, diagnosis: null, treatmentPlan: null, isConfidential: false } });
        closeModal();
        toast("تمت إضافة المتابعة", "أُضيفت ملاحظة المتابعة إلى السجل الطبي.", "ok");
        S.refresh && S.refresh();
      } catch (x) { setErr("#fuErr", x.message); busy(b, false); }
    };
  });
}

function doctorForm(d) {
  const f = d || {};
  const specs = [...new Set(S.doctors.map((x) => x.specialization).filter(Boolean))];
  const create = !d;
  return `<form class="form" id="docForm" novalidate>
    ${create ? `<div class="grid-2">
      <label class="field"><span>الاسم الأول</span><input id="dfFirst" required></label>
      <label class="field"><span>اسم العائلة</span><input id="dfLast" required></label>
      <label class="field"><span>البريد الإلكتروني</span><input id="dfEmail" type="email" dir="ltr" required></label>
      <label class="field"><span>كلمة المرور (8 أحرف على الأقل)</span><input id="dfPass" type="password" dir="ltr" required></label>
      <label class="field"><span>الجنس</span><select id="dfGender"><option value="Male">ذكر</option><option value="Female">أنثى</option></select></label>
      <label class="field"><span>رقم الترخيص</span><input id="dfLic" required></label></div>` : ""}
    <div class="grid-2">
      <label class="field"><span>التخصص</span><input id="dfSpec" list="specList" value="${esc(f.specialization || "")}" required></label>
      <label class="field"><span>سنوات الخبرة</span><input id="dfYears" type="number" min="0" value="${Number(f.yearsOfExperience) || 0}"></label>
      <label class="field"><span>رسوم الكشف</span><input id="dfFee" type="number" min="0" step="any" value="${Number(f.consultationFee) || 0}"></label>
      <label class="field"><span>رسوم المراجعة</span><input id="dfFee2" type="number" min="0" step="any" value="${Number(f.followUpFee) || 0}"></label>
      <label class="field"><span>اللغات</span><input id="dfLang" value="${esc(f.languages || "")}"></label>
    </div>
    <datalist id="specList">${specs.map((s) => `<option value="${esc(s)}">`).join("")}</datalist>
    <label class="field"><span>نبذة عن الطبيب</span><textarea id="dfBio" maxlength="2000">${esc(f.bio || "")}</textarea></label>
    ${create ? `<div class="sub-title">أيام الدوام</div>
      <div class="checks">${DAYS.map((x) => `<label class="check"><input type="checkbox" name="dfDay" value="${x}" ${["Friday", "Saturday"].includes(x) ? "" : "checked"}>${DAY_AR[x]}</label>`).join("")}</div>
      <div class="grid-2"><label class="field"><span>من الساعة</span><input id="dfFrom" type="time" value="09:00"></label>
      <label class="field"><span>إلى الساعة</span><input id="dfTo" type="time" value="15:00"></label></div>` : ""}
    <p class="form-error" id="dfErr" role="alert"></p>
    <div class="form-actions"><button type="button" class="btn btn-ghost" data-close>إلغاء</button><button type="submit" class="btn btn-gold">${ic("check")}<span>${create ? "إضافة الطبيب" : "حفظ التعديلات"}</span></button></div></form>`;
}

function addDoctorModal() {
  openModal("إضافة طبيب جديد", doctorForm(null), (m) => {
    $("[data-close]", m).onclick = closeModal;
    $("#docForm", m).onsubmit = async (e) => {
      e.preventDefault();
      const v = (id) => $(id).value.trim();
      if (!v("#dfFirst") || !v("#dfLast") || !v("#dfEmail") || !v("#dfLic") || !v("#dfSpec")) return setErr("#dfErr", "أكمل الحقول الإلزامية.");
      if (v("#dfPass").length < 8) return setErr("#dfErr", "كلمة المرور يجب ألا تقل عن 8 أحرف.");
      const b = $("button[type=submit]", m);
      busy(b, true);
      try {
        const reg = await api("/api/auth/register", { method: "POST", public: true, body: {
          firstName: v("#dfFirst"), lastName: v("#dfLast"), email: v("#dfEmail"), password: v("#dfPass"), confirmPassword: v("#dfPass"),
          gender: $("#dfGender").value, role: "Doctor" } });
        const doc = await api("/api/doctors", { method: "POST", body: {
          userId: reg.user.id, licenseNumber: v("#dfLic"), specialization: v("#dfSpec"), yearsOfExperience: Number(v("#dfYears")) || 0,
          consultationFee: Number(v("#dfFee")) || 0, followUpFee: Number(v("#dfFee2")) || 0, bio: v("#dfBio") || null, languages: v("#dfLang") || null } });
        const days = $$("input[name=dfDay]:checked", m).map((x) => x.value);
        for (const day of days) {
          await api("/api/doctors/schedules", { method: "POST", body: { doctorId: doc.id, dayOfWeek: day, startTime: (v("#dfFrom") || "09:00") + ":00", endTime: (v("#dfTo") || "15:00") + ":00", slotDurationMinutes: 30, maxAppointmentsPerSlot: 1 } });
        }
        closeModal();
        toast("تمت إضافة الطبيب", `${v("#dfFirst")} ${v("#dfLast")} أصبح ضمن فريق العيادة.`, "ok");
        await managerReload();
      } catch (x) { setErr("#dfErr", x.message); busy(b, false); }
    };
  });
}

function editDoctorModal(id) {
  const d = S.doctors.find((x) => x.id === id);
  if (!d) return;
  openModal(`تعديل بيانات ${dTitle(d)}`, doctorForm(d), (m) => {
    $("[data-close]", m).onclick = closeModal;
    $("#docForm", m).onsubmit = async (e) => {
      e.preventDefault();
      const v = (i) => $(i).value.trim();
      if (!v("#dfSpec")) return setErr("#dfErr", "حدّد التخصص.");
      const b = $("button[type=submit]", m);
      busy(b, true);
      try {
        await api(`/api/doctors/${id}`, { method: "PUT", body: { specialization: v("#dfSpec"), yearsOfExperience: Number(v("#dfYears")) || 0, consultationFee: Number(v("#dfFee")) || 0, followUpFee: Number(v("#dfFee2")) || 0, bio: v("#dfBio") || null, languages: v("#dfLang") || null } });
        closeModal();
        toast("تم حفظ التعديلات", "", "ok");
        await managerReload();
      } catch (x) { setErr("#dfErr", x.message); busy(b, false); }
    };
  });
}

function renameSpecModal(oldName) {
  openModal("إعادة تسمية التخصص", `<form class="form" id="rnForm"><label class="field"><span>الاسم الجديد لتخصص «${esc(oldName)}»</span><input id="rnName" value="${esc(oldName)}" required></label>
    <p class="form-error" id="rnErr" role="alert"></p>
    <div class="form-actions"><button type="button" class="btn btn-ghost" data-close>إلغاء</button><button type="submit" class="btn btn-gold">${ic("check")}<span>حفظ</span></button></div></form>`, (m) => {
    $("[data-close]", m).onclick = closeModal;
    $("#rnForm", m).onsubmit = async (e) => {
      e.preventDefault();
      const name = $("#rnName").value.trim();
      if (!name) return setErr("#rnErr", "اكتب اسم التخصص.");
      const b = $("button[type=submit]", m);
      busy(b, true);
      try {
        for (const d of S.doctors.filter((x) => (x.specialization || "عام") === oldName)) {
          await api(`/api/doctors/${d.id}`, { method: "PUT", body: { specialization: name } });
        }
        closeModal();
        toast("تمت إعادة التسمية", "", "ok");
        await managerReload();
      } catch (x) { setErr("#rnErr", x.message); busy(b, false); }
    };
  });
}

/* بطاقة الموعد الذكية مع QR */
function showPass(a) {
  if (!a) return;
  norm(a);
  const sid = String(a.id).slice(0, 8).toUpperCase();
  const code = `APT-${sid}`;
  openModal("بطاقة الموعد الذكية", `
    <div class="ticket">
      <div class="ticket-top"><span class="brand-mark">${ic("heart-pulse")}</span><div><strong>العيادة الطبية الذكية</strong><small>بطاقة موعد رقم ${esc(sid)}</small></div></div>
      <div class="ticket-rows">
        <div><span>المريض</span><b>${esc(a.patientName || "-")}</b></div>
        <div><span>الطبيب</span><b>${esc(a.doctorName || "-")}</b></div>
        <div><span>التخصص</span><b>${esc(a.doctorSpecialization || "-")}</b></div>
        <div><span>الموعد</span><b>${esc(fmtDT(a.appointmentDateTime))}</b></div>
        <div><span>الحالة</span><b>${esc(STATUS_AR[a.status] || a.status)}</b></div>
        <div><span>الرسوم</span><b>${money(a.fee)}</b></div>
      </div>
      <div class="ticket-cut"></div>
      <div class="ticket-qr"><div class="qr-box" id="qrBox"></div><p class="ticket-note">أبرز الرمز لموظف الاستقبال عند الوصول لتسجيل حضورك.</p></div>
    </div>
    <div class="form-actions"><button type="button" class="btn btn-ghost" id="printPass">${ic("printer")}<span>طباعة</span></button><button type="button" class="btn btn-gold" data-close>إغلاق</button></div>`, (m) => {
    $("[data-close]", m).onclick = closeModal;
    $("#printPass", m).onclick = () => window.print();
    const box = $("#qrBox", m);
    if (window.QRCode) new window.QRCode(box, { text: code, width: 150, height: 150, colorDark: "#1E0F08", colorLight: "#F6EDE1", correctLevel: window.QRCode.CorrectLevel.L });
    else box.innerHTML = `<span class="qr-code-text">${esc(sid)}</span>`;
  });
}

function quickBook(id) {
  if (!S.user) {
    S.pendingBook = id;
    toast("أكمل الحجز بحساب مريض", "سجّل الدخول أو أنشئ حساب مريض جديد وسنكمل الحجز مباشرة.", "info");
    openAuth("login");
    return;
  }
  if (S.user.role !== "Patient") { toast("الحجز للمرضى فقط", "استخدم حساب مريض لحجز موعد.", "info"); return; }
  S.preDoctor = id;
  const sel = $("#bkDoctor");
  if (sel) { sel.value = id; sel.onchange && sel.onchange(); }
  $("#dashboard").scrollIntoView({ behavior: "smooth" });
}

document.addEventListener("click", async (e) => {
  const t = e.target;

  const demo = t.closest("[data-email]");
  if (demo) {
    $("#loginEmail").value = demo.dataset.email;
    $("#loginPass").value = "Admin@123";
    setErr("#loginError", "");
    $("#loginSubmit").focus();
    return;
  }

  const book = t.closest("[data-book]");
  if (book) return quickBook(book.dataset.book);

  const sym = t.closest("[data-sym]");
  if (sym) {
    sym.classList.toggle("active");
    return runTriage(true);
  }

  const spec = t.closest("[data-spec]");
  if (spec) {
    S.spec = S.spec === spec.dataset.spec && !spec.dataset.go ? "" : spec.dataset.spec;
    renderSpecs(); renderDocs(); icons();
    $("#doctors").scrollIntoView({ behavior: "smooth" });
    return;
  }

  const flt = t.closest("[data-filter]");
  if (flt) { S.apptFilter = flt.dataset.filter; return renderStaff(); }

  if (!t.closest(".bell-wrap")) $("#notifPanel").hidden = true;

  const b = t.closest("[data-act]");
  if (!b) return;
  const id = b.dataset.id, act = b.dataset.act;

  if (act === "qr") return showPass(S.appts.get(id));
  if (act === "refresh") return S.refresh && S.refresh();
  if (act === "reject") return rejectModal(id);
  if (act === "notes") return notesModal(id);
  if (act === "followup") return followupModal(id);
  if (act === "adddoc") return addDoctorModal();
  if (act === "editdoc") return editDoctorModal(id);
  if (act === "renspec") return renameSpecModal(id);
  if (act === "resetRecords") {
    return confirmBox("مسح الحجوزات والسجلات التجريبية", "سيتم مسح جميع المواعيد، السجلات الطبية، الوصفات، المدفوعات، قوائم الانتظار، والإشعارات. الأطباء والتخصصات والمستخدمون سيبقون كما هم. هل تريد المتابعة؟", "مسح الكل", async () => {
      await api("/api/Admin/reset-records", { method: "DELETE" });
      toast("تم مسح السجلات التجريبية", "تم حذف المواعيد والسجلات والوصفات والمدفوعات والإشعارات.", "ok");
      await managerReload();
    });
  }
  if (act === "deldoc") {
    const d = S.doctors.find((x) => x.id === id);
    return confirmBox("حذف الطبيب", `سيتم حذف ${d ? dTitle(d) : "الطبيب"} من قائمة الأطباء. هل تريد المتابعة؟`, "حذف", async () => {
      await api(`/api/doctors/${id}`, { method: "DELETE" });
      toast("تم حذف الطبيب", "", "ok");
      await managerReload();
    });
  }
  if (act === "pay") {
    const a = S.appts.get(id);
    const doc = S.doctors.find((d) => d.id === a.doctorId);
    const amount = Number(a.fee) || Number(doc && doc.consultationFee) || 0;
    return confirmBox("تحصيل دفعة نقدية", `سيتم تسجيل دفعة نقدية بقيمة ${money(amount)} للمريض ${a.patientName || ""}.`, "تأكيد التحصيل", async () => {
      await payCash(id);
      toast("تم تسجيل الدفع", "أُرسل إشعار تأكيد للمريض.", "ok");
      renderStaff();
    });
  }

  busy(b, true);
  try {
    if (act === "confirm") { await setStatus(id, "Confirmed"); toast("تم قبول الحجز", "أُرسل إشعار فوري للمريض.", "ok"); }
    else if (act === "start") { await setStatus(id, "InProgress"); toast("بدأ الكشف", "", "ok"); }
    else if (act === "complete") { await setStatus(id, "Completed"); toast("تم إتمام الموعد", "", "ok"); }
    else if (act === "toggle") {
      const d = S.doctors.find((x) => x.id === id);
      await api(`/api/doctors/${id}`, { method: "PUT", body: { isAvailable: !d.isAvailable } });
      await managerReload();
      return;
    }
    S.refresh && (await S.refresh());
  } catch (x) {
    toast("تعذر تنفيذ الإجراء", x.message, "err");
    busy(b, false);
  }
});

/* ---------- الإشعارات اللحظية (SignalR) مع تحديث دوري احتياطي ---------- */
function setLive(state) {
  const c = $("#liveChip");
  c.classList.remove("on", "poll");
  if (state === "on") { c.classList.add("on"); $("#liveText").textContent = "مباشر"; }
  else if (state === "poll") { c.classList.add("poll"); $("#liveText").textContent = "تحديث دوري"; }
  else $("#liveText").textContent = "غير متصل";
}

async function startRealtime() {
  stopRealtime();
  S.poll = setInterval(pollTick, 20000);
  if (!window.signalR) { setLive("poll"); return; }
  const hub = new window.signalR.HubConnectionBuilder().withUrl("/hubs/notifications", { accessTokenFactory: () => S.token }).withAutomaticReconnect().build();
  S.hub = hub;
  hub.on("ReceiveNotification", (p) => {
    notify((p && (p.title || p.Title)) || "إشعار جديد", (p && (p.message || p.Message)) || "");
    S.quiet = Date.now() + 5000;
    loadNotifs();
    S.refresh && S.refresh();
  });
  hub.on("AppointmentUpdated", () => { notify("تحديث في المواعيد", "تم تحديث جدول المواعيد."); S.refresh && S.refresh(); });
  hub.on("QueueUpdated", () => { S.refresh && S.refresh(); });
  hub.onreconnecting(() => setLive("poll"));
  hub.onreconnected(() => { setLive("on"); joinGroups(); });
  hub.onclose(() => setLive("poll"));
  try { await hub.start(); setLive("on"); joinGroups(); } catch { setLive("poll"); }
}

async function joinGroups() {
  if (!S.hub || !S.user || S.user.role !== "Doctor") return;
  try {
    await S.hub.invoke("JoinDoctorGroup", S.user.id);
    if (S.profile) await S.hub.invoke("JoinDoctorGroup", S.profile.id);
  } catch { /* تجاهل */ }
}

function stopRealtime() {
  if (S.poll) clearInterval(S.poll);
  S.poll = null;
  if (S.hub) { S.hub.stop().catch(() => {}); S.hub = null; }
  setLive("off");
}

async function pollTick() {
  if (!S.user) return;
  await loadNotifs();
  if (["Receptionist", "Manager", "System"].includes(S.user.role) && $("#modal").hidden && S.refresh) S.refresh().catch(() => {});
}

async function loadNotifs() {
  if (!S.user) return;
  try {
    const list = (await api("/api/notifications")) || [];
    list.sort((a, b) => new Date(b.createdAt) - new Date(a.createdAt));
    const unread = list.filter((n) => !n.isRead);
    if (S.seen === null) S.seen = new Set(unread.map((n) => n.id));
    else {
      const fresh = unread.filter((n) => !S.seen.has(n.id));
      fresh.forEach((n) => { S.seen.add(n.id); if (!(S.quiet && Date.now() < S.quiet)) notify(n.title, n.message); });
      if (fresh.length && S.refresh) S.refresh().catch(() => {});
    }
    const c = $("#bellCount");
    c.hidden = !unread.length;
    c.textContent = String(unread.length);
    $("#notifList").innerHTML = list.length
      ? list.slice(0, 30).map((n) => `<div class="notif-item ${n.isRead ? "" : "unread"}" data-nid="${esc(n.id)}"><button type="button" class="notif-del" data-del="${esc(n.id)}" aria-label="حذف">×</button><b>${esc(n.title)}</b><p>${esc(n.message)}</p><small>${esc(fmtDT(n.createdAt))}</small></div>`).join("")
      : `<div class="empty" style="margin:12px">لا توجد إشعارات.</div>`;
  } catch { /* تجاهل أخطاء الإشعارات */ }
}

/* ---------- ربط الأحداث والتهيئة ---------- */
function bind() {
  const loginBtn = $("#loginBtn");
  if (loginBtn && !loginBtn.dataset.bound) { loginBtn.dataset.bound = "1"; loginBtn.onclick = () => openAuth("login"); }
  const authClose = $("#authClose");
  if (authClose && !authClose.dataset.bound) { authClose.dataset.bound = "1"; authClose.onclick = closeAuth; }
  const tabLogin = $("#tabLogin");
  if (tabLogin && !tabLogin.dataset.bound) { tabLogin.dataset.bound = "1"; tabLogin.onclick = () => switchTab("login"); }
  const tabRegister = $("#tabRegister");
  if (tabRegister && !tabRegister.dataset.bound) { tabRegister.dataset.bound = "1"; tabRegister.onclick = () => switchTab("register"); }
  const modalClose = $("#modalClose");
  if (modalClose && !modalClose.dataset.bound) { modalClose.dataset.bound = "1"; modalClose.onclick = closeModal; }
  $("#modal").addEventListener("mousedown", (e) => { if (e.target.id === "modal") closeModal(); });
  $("#heroBook").onclick = () => {
    if (!S.user) return openAuth("login");
    if (S.user.role === "Patient") $("#dashboard").scrollIntoView({ behavior: "smooth" });
    else toast("الحجز للمرضى فقط", "استخدم حساب مريض لحجز موعد.", "info");
  };
  $("#docSearch").addEventListener("input", (e) => { S.q = e.target.value; renderDocs(); });
  $("#clearFilter").onclick = () => { S.q = ""; S.spec = ""; $("#docSearch").value = ""; renderSpecs(); renderDocs(); icons(); };
  $("#symGo").onclick = () => runTriage(false);
  $("#symClear").onclick = clearTriage;
  $("#symText").addEventListener("keydown", (e) => { if (e.key === "Enter" && !e.shiftKey) { e.preventDefault(); runTriage(false); } });
  document.addEventListener("change", (e) => {
    if (e.target.id === "doctorFilterSelect") { S.docFilter = e.target.value; renderStaff(); }
    if (e.target.id === "loginDoctorSelect") { handleDoctorSelect(e.target.value); }
  });

  // Role chips in login modal
  $$(".role-chip").forEach(chip => {
    if (!chip.dataset.bound) {
      chip.dataset.bound = "1";
      chip.onclick = () => handleRoleSelect(chip.dataset.role);
    }
  });

  const bellBtn = $("#bellBtn");
  if (bellBtn && !bellBtn.dataset.bound) {
    bellBtn.dataset.bound = "1";
    bellBtn.onclick = async () => {
      const p = $("#notifPanel");
      p.hidden = !p.hidden;
      if (!p.hidden) await loadNotifs();
    };
  }
  const readAllBtn = $("#readAllBtn");
  if (readAllBtn && !readAllBtn.dataset.bound) { readAllBtn.dataset.bound = "1"; readAllBtn.onclick = async () => { try { await api("/api/notifications/read-all", { method: "POST" }); S.seen = null; await loadNotifs(); } catch (x) { toast("تعذر التنفيذ", x.message, "err"); } }; }
  const notifList = $("#notifList");
  if (notifList && !notifList.dataset.bound) { notifList.dataset.bound = "1"; notifList.onclick = async (e) => {
    const del = e.target.closest("[data-del]");
    if (del) { e.stopPropagation(); try { await api(`/api/notifications/${del.dataset.del}`, { method: "DELETE" }); S.seen = null; await loadNotifs(); } catch (x) { toast("تعذر الحذف", x.message, "err"); } return; }
    const it = e.target.closest("[data-nid]"); if (!it || !it.classList.contains("unread")) return; try { await api(`/api/notifications/${it.dataset.nid}/read`, { method: "POST" }); await loadNotifs(); } catch { /* تجاهل */ } }; }
  const clearAllBtn = $("#clearAllBtn");
  if (clearAllBtn && !clearAllBtn.dataset.bound) { clearAllBtn.dataset.bound = "1"; clearAllBtn.onclick = async () => { try { await api("/api/notifications", { method: "DELETE" }); S.seen = null; await loadNotifs(); } catch (x) { toast("تعذر الحذف", x.message, "err"); } }; }

  const loginForm = $("#loginForm");
  if (loginForm && !loginForm.dataset.bound) { loginForm.dataset.bound = "1"; loginForm.addEventListener("submit", async (e) => {
    e.preventDefault();
    setErr("#loginError", "");
    const email = $("#loginEmail").value.trim(), password = $("#loginPass").value;
    if (!email || !password) return setErr("#loginError", "أدخل البريد الإلكتروني وكلمة المرور.");
    const btn = $("#loginSubmit");
    busy(btn, true);
    try {
      const d = await api("/api/auth/login", { method: "POST", public: true, body: { email, password, rememberMe: true } });
      await onAuthenticated(d);
    } catch (x) { setErr("#loginError", x.message); }
    finally { busy(btn, false); }
  }); }

  const registerForm = $("#registerForm");
  if (registerForm && !registerForm.dataset.bound) { registerForm.dataset.bound = "1"; registerForm.addEventListener("submit", async (e) => {
    e.preventDefault();
    setErr("#regError", "");
    const v = (id) => $(id).value.trim();
    if (!v("#regFirst") || !v("#regLast") || !v("#regEmail")) return setErr("#regError", "أكمل الاسم والبريد الإلكتروني.");
    if ($("#regPass").value.length < 8) return setErr("#regError", "كلمة المرور يجب ألا تقل عن 8 أحرف.");
    if ($("#regPass").value !== $("#regPass2").value) return setErr("#regError", "كلمتا المرور غير متطابقتين.");
    const btn = $("#regSubmit");
    busy(btn, true);
    try {
      const d = await api("/api/auth/register", { method: "POST", public: true, body: {
        firstName: v("#regFirst"), lastName: v("#regLast"), email: v("#regEmail"), phoneNumber: v("#regPhone") || null,
        gender: $("#regGender").value, password: $("#regPass").value, confirmPassword: $("#regPass2").value, role: "Patient" } });
      await onAuthenticated(d);
    } catch (x) { setErr("#regError", x.message); }
    finally { busy(btn, false); }
  }); }

  document.addEventListener("keydown", (e) => {
    if (e.key !== "Escape") return;
    if (!$("#modal").hidden) closeModal();
    else if (!$("#auth").hidden && !$("#auth").classList.contains("sealed")) closeAuth();
    $("#notifPanel").hidden = true;
  });
}

function handleRoleSelect(role) {
  const wrap = $("#doctorSelectWrap");
  const sel = $("#loginDoctorSelect");
  $$(".role-chip").forEach((c) => c.classList.toggle("active", c.dataset.role === role));
  setErr("#loginError", "");
  sel.value = "";
  if (role === "Doctor") {
    wrap.hidden = false;
    $("#loginEmail").value = "";
    $("#loginPass").value = "";
    sel.focus();
  } else {
    wrap.hidden = true;
    $("#loginEmail").value = DEMO_ROLES[role] || "";
    $("#loginPass").value = DEMO_PASS;
  }
}

function handleDoctorSelect(email) {
  if (!email) return;
  $("#loginEmail").value = email;
  $("#loginPass").value = DEMO_PASS;
  setErr("#loginError", "");
  $("#loginSubmit").focus();
}

document.addEventListener("DOMContentLoaded", async () => {
  bind();
  initReveal();
  icons();
  await loadDoctors();
  if (S.token) {
    try { await bootSession(); } catch { resetSession(); }
  }
});
