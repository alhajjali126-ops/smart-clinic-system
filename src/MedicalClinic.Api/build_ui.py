import os
import re
from pathlib import Path


def write_file(path: Path, content: str) -> None:
    path.parent.mkdir(parents=True, exist_ok=True)
    path.write_text(content.lstrip("\n"), encoding="utf-8")


def update_program_cs(base_dir: Path) -> None:
    program_path = base_dir / "Program.cs"
    default_program = """var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();
builder.Services.AddSignalR();

var app = builder.Build();

app.UseDefaultFiles();
app.UseStaticFiles();

app.UseHttpsRedirection();
app.UseAuthorization();

app.MapControllers();
app.MapHub<NotificationHub>("/hubs/notifications");

app.Run();
"""
    if not program_path.exists():
        write_file(program_path, default_program)
        return

    code = program_path.read_text(encoding="utf-8")

    if "app.UseDefaultFiles();" not in code:
        if "app.UseStaticFiles();" in code:
            code = code.replace(
                "app.UseStaticFiles();",
                "app.UseDefaultFiles();\napp.UseStaticFiles();",
                1,
            )
        elif "var app = builder.Build();" in code:
            code = code.replace(
                "var app = builder.Build();",
                "var app = builder.Build();\n\napp.UseDefaultFiles();\napp.UseStaticFiles();",
                1,
            )
        else:
            code = "app.UseDefaultFiles();\napp.UseStaticFiles();\n" + code

    if "app.UseStaticFiles();" not in code:
        if "app.UseDefaultFiles();" in code:
            code = code.replace(
                "app.UseDefaultFiles();",
                "app.UseDefaultFiles();\napp.UseStaticFiles();",
                1,
            )
        else:
            code = "app.UseStaticFiles();\n" + code

    program_path.write_text(code, encoding="utf-8")


INDEX_HTML = """<!DOCTYPE html>
<html lang="ar" dir="rtl">
<head>
  <meta charset="UTF-8" />
  <meta name="viewport" content="width=device-width, initial-scale=1.0" />
  <title>العيادة الطبية الذكية | Smart Medical Clinic</title>
  <link rel="stylesheet" href="styles.css" />
  <script src="https://cdnjs.cloudflare.com/ajax/libs/microsoft-signalr/8.0.7/signalr.min.js" crossorigin="anonymous" referrerpolicy="no-referrer"></script>
</head>
<body>
  <div class="ambient-bg" aria-hidden="true">
    <div class="orb orb-1"></div>
    <div class="orb orb-2"></div>
    <div class="orb orb-3"></div>
  </div>

  <div id="toastContainer" class="toast-container" aria-live="polite" aria-atomic="true"></div>

  <header class="navbar glass-card">
    <div class="brand">
      <div class="pulse-badge" title="نبض النظام الطبي الحيوي">
        <svg class="heartbeat-icon" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2.2" stroke-linecap="round" stroke-linejoin="round">
          <path d="M22 12h-4l-3 9L9 3l-3 9H2" />
        </svg>
      </div>
      <div>
        <div class="brand-title">العيادة الطبية الذكية</div>
        <div class="brand-subtitle">منظومة رعاية صحية متكاملة وفورية</div>
      </div>
    </div>

    <nav class="nav-actions">
      <button type="button" id="scrollDoctorsBtn" class="btn btn-ghost">الأطباء</button>
      <button type="button" id="openNotificationsBtn" class="btn btn-ghost notif-btn">
        <span>الإشعارات</span>
        <span id="unreadNotifCount" class="badge-pill">0</span>
      </button>
      <div id="guestNavControls">
        <button type="button" id="openAuthModalBtn" class="btn btn-primary">تسجيل الدخول / إنشاء حساب</button>
      </div>
      <div id="userNavControls" class="user-chip hidden">
        <span id="navUserName" class="user-chip-name"></span>
        <span id="navUserRole" class="role-tag"></span>
        <button type="button" id="logoutBtn" class="btn btn-danger-outline">خروج</button>
      </div>
    </nav>
  </header>

  <main class="container">
    <section class="hero glass-card anim-fade-in">
      <div class="hero-content">
        <span class="hero-kicker">رعاية طبية رقمية متطورة • اتصال لحظي</span>
        <h1 class="hero-title">صحتك أولويتنا في <span class="gradient-text">العيادة الطبية الذكية</span></h1>
        <p class="hero-desc">
          استعرض نخبة الأطباء المتخصصين، احجز مواعيدك الطبية بسهولة، وتابع حالة الحجوزات والإشعارات اللحظية في بيئة رقمية آمنة وسريعة.
        </p>
        <div class="hero-cta-row">
          <button type="button" id="heroAuthBtn" class="btn btn-primary btn-lg">ابدأ الآن وسجّل دخولك</button>
          <button type="button" id="heroBrowseBtn" class="btn btn-outline btn-lg">تصفح الأطباء المتاحين</button>
        </div>
      </div>

      <div class="stats-grid">
        <div class="stat-card glass-card anim-slide-up">
          <div class="stat-label">الأطباء المتاحون</div>
          <div id="statDoctorsCount" class="stat-value">0</div>
          <div class="stat-meta">تخصصات طبية متنوعة</div>
        </div>
        <div class="stat-card glass-card anim-slide-up">
          <div class="stat-label">التخصصات الطبية</div>
          <div id="statSpecialtiesCount" class="stat-value">0</div>
          <div class="stat-meta">رعاية شاملة ومتكاملة</div>
        </div>
        <div class="stat-card glass-card anim-slide-up">
          <div class="stat-label">حالة الإشعارات الفورية</div>
          <div id="signalrStatusText" class="stat-value stat-value-sm">جاري الاتصال...</div>
          <div id="signalrStatusSub" class="stat-meta">قناة SignalR المباشرة</div>
        </div>
        <div class="stat-card glass-card anim-slide-up">
          <div class="stat-label">الجلسة الحالية</div>
          <div id="statSessionRole" class="stat-value stat-value-sm">زائر</div>
          <div id="statSessionEmail" class="stat-meta">سجّل الدخول للوصول للوحة</div>
        </div>
      </div>
    </section>

    <section id="dashboardSection" class="dashboard-section glass-card anim-slide-up hidden">
      <div class="section-header">
        <div>
          <span class="section-badge">لوحة التحكم الديناميكية</span>
          <h2 id="dashboardTitle" class="section-title">مرحباً بك</h2>
          <p id="dashboardSubtitle" class="section-subtitle"></p>
        </div>
        <div id="dashboardActions" class="section-actions"></div>
      </div>

      <div id="userProfileSummary" class="profile-banner"></div>

      <div id="patientDashboardPanel" class="hidden">
        <div class="patient-grid">
          <div class="panel-box glass-card">
            <h3 class="panel-heading">حجز موعد طبي جديد</h3>
            <form id="bookAppointmentForm" class="form-stack">
              <div class="form-group">
                <label for="bookingDoctorSelect">اختر الطبيب</label>
                <select id="bookingDoctorSelect" required></select>
              </div>
              <div class="form-group">
                <label for="bookingDateInput">تاريخ ووقت الموعد</label>
                <input type="datetime-local" id="bookingDateInput" required />
              </div>
              <div class="form-group">
                <label for="bookingReasonInput">سبب الزيارة / الأعراض</label>
                <textarea id="bookingReasonInput" rows="3" placeholder="اكتب وصفاً مختصراً للحالة أو سبب الموعد..." required></textarea>
              </div>
              <button type="submit" class="btn btn-primary btn-block">تأكيد حجز الموعد</button>
            </form>
          </div>

          <div class="panel-box glass-card">
            <div class="panel-header-inline">
              <h3 class="panel-heading">مواعيدي الطبية</h3>
              <button type="button" id="refreshPatientApptsBtn" class="btn btn-ghost btn-sm">تحديث</button>
            </div>
            <div class="table-responsive">
              <table class="data-table">
                <thead>
                  <tr>
                    <th>الطبيب</th>
                    <th>التخصص</th>
                    <th>الموعد</th>
                    <th>السبب</th>
                    <th>الحالة</th>
                  </tr>
                </thead>
                <tbody id="patientAppointmentsBody">
                  <tr><td colspan="5" class="empty-cell">لا توجد مواعيد مسجلة حالياً.</td></tr>
                </tbody>
              </table>
            </div>
          </div>
        </div>
      </div>

      <div id="staffDashboardPanel" class="hidden">
        <div class="panel-box glass-card">
          <div class="panel-header-inline">
            <h3 class="panel-heading">جدول مواعيد العيادة</h3>
            <button type="button" id="refreshStaffApptsBtn" class="btn btn-ghost btn-sm">تحديث الجدول</button>
          </div>
          <div class="table-responsive">
            <table class="data-table">
              <thead>
                <tr>
                  <th>رقم الموعد</th>
                  <th>المريض</th>
                  <th>الطبيب</th>
                  <th>التاريخ والوقت</th>
                  <th>السبب</th>
                  <th>الحالة</th>
                  <th>الإجراء</th>
                </tr>
              </thead>
              <tbody id="staffAppointmentsBody">
                <tr><td colspan="7" class="empty-cell">لا توجد مواعيد للعرض.</td></tr>
              </tbody>
            </table>
          </div>
        </div>
      </div>
    </section>

    <section id="doctorsSection" class="doctors-section anim-fade-in">
      <div class="section-header doctors-header">
        <div>
          <span class="section-badge">الكادر الطبي</span>
          <h2 class="section-title">الأطباء المتاحون</h2>
          <p class="section-subtitle">ابحث بالاسم أو التخصص الطبي واختر الطبيب المناسب لحجز موعدك</p>
        </div>
        <div class="search-box glass-card">
          <svg class="search-icon" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2">
            <circle cx="11" cy="11" r="8"></circle>
            <path d="m21 21-4.35-4.35"></path>
          </svg>
          <input type="search" id="doctorSearchInput" placeholder="ابحث باسم الطبيب أو التخصص..." autocomplete="off" />
        </div>
      </div>

      <div id="doctorsGrid" class="doctors-grid">
        <div class="loading-state glass-card">جاري تحميل قائمة الأطباء...</div>
      </div>
    </section>

    <section id="notificationsSection" class="notifications-section glass-card anim-slide-up">
      <div class="section-header">
        <div>
          <span class="section-badge">التنبيهات الفورية</span>
          <h2 class="section-title">مركز الإشعارات</h2>
          <p class="section-subtitle">إشعارات مباشرة عبر SignalR وسجل الإشعارات المحفوظة</p>
        </div>
        <button type="button" id="refreshNotificationsBtn" class="btn btn-outline btn-sm">تحديث الإشعارات</button>
      </div>
      <div id="notificationsList" class="notifications-list">
        <div class="empty-state">لا توجد إشعارات حالياً.</div>
      </div>
    </section>
  </main>

  <div id="authModal" class="modal-backdrop hidden" role="dialog" aria-modal="true" aria-labelledby="authModalTitle">
    <div class="modal-card glass-card anim-slide-up">
      <div class="modal-header">
        <h2 id="authModalTitle" class="modal-title">بوابة الحسابات الطبية</h2>
        <button type="button" id="closeAuthModalBtn" class="icon-close-btn" aria-label="إغلاق">&times;</button>
      </div>

      <div class="auth-tabs">
        <button type="button" id="tabLoginBtn" class="auth-tab active">تسجيل الدخول</button>
        <button type="button" id="tabRegisterBtn" class="auth-tab">إنشاء حساب جديد</button>
      </div>

      <div class="quick-demo-box">
        <div class="quick-demo-title">تعبئة سريعة لحسابات التجربة (كلمة المرور: <code>Admin@123</code>)</div>
        <div class="quick-demo-grid">
          <button type="button" class="btn btn-demo" data-demo-email="patient1@clinic.com" data-demo-role="مريض">
            مريض: patient1@clinic.com
          </button>
          <button type="button" class="btn btn-demo" data-demo-email="doctor1@clinic.com" data-demo-role="طبيب">
            طبيب: doctor1@clinic.com
          </button>
          <button type="button" class="btn btn-demo" data-demo-email="receptionist@clinic.com" data-demo-role="استقبال">
            استقبال: receptionist@clinic.com
          </button>
          <button type="button" class="btn btn-demo" data-demo-email="manager@clinic.com" data-demo-role="مدير">
            مدير: manager@clinic.com
          </button>
        </div>
      </div>

      <form id="loginForm" class="form-stack">
        <div class="form-group">
          <label for="loginEmail">البريد الإلكتروني</label>
          <input type="email" id="loginEmail" placeholder="name@clinic.com" required />
        </div>
        <div class="form-group">
          <label for="loginPassword">كلمة المرور</label>
          <input type="password" id="loginPassword" placeholder="••••••••" required />
        </div>
        <button type="submit" class="btn btn-primary btn-block btn-lg">دخول إلى النظام</button>
      </form>

      <form id="registerForm" class="form-stack hidden">
        <div class="form-group">
          <label for="registerFullName">الاسم الكامل</label>
          <input type="text" id="registerFullName" placeholder="أدخل الاسم الكامل" required />
        </div>
        <div class="form-group">
          <label for="registerEmail">البريد الإلكتروني</label>
          <input type="email" id="registerEmail" placeholder="example@clinic.com" required />
        </div>
        <div class="form-group">
          <label for="registerPhone">رقم الهاتف</label>
          <input type="tel" id="registerPhone" placeholder="05xxxxxxxx" />
        </div>
        <div class="form-group">
          <label for="registerPassword">كلمة المرور</label>
          <input type="password" id="registerPassword" placeholder="اختر كلمة مرور قوية" required />
        </div>
        <button type="submit" class="btn btn-primary btn-block btn-lg">إنشاء الحساب</button>
      </form>
    </div>
  </div>

  <script src="app.js"></script>
</body>
</html>
"""

STYLES_CSS = """* {
  font-family: Arial, sans-serif !important;
  box-sizing: border-box;
}

:root {
  --bg-dark: #0b1120;
  --bg-card: rgba(15, 23, 42, 0.66);
  --bg-card-hover: rgba(23, 35, 62, 0.85);
  --bg-input: rgba(11, 17, 32, 0.78);
  --border-glass: rgba(148, 163, 184, 0.18);
  --border-glow: rgba(45, 212, 191, 0.55);
  --text-main: #f1f5f9;
  --text-muted: #94a3b8;
  --accent-teal: #14b8a6;
  --accent-cyan: #06b6d4;
  --accent-blue: #3b82f6;
  --success: #10b981;
  --warning: #f59e0b;
  --danger: #ef4444;
  --radius-lg: 20px;
  --radius-md: 14px;
  --radius-sm: 10px;
  --shadow-glass: 0 12px 36px rgba(2, 6, 23, 0.55);
  --shadow-glow: 0 16px 40px rgba(20, 184, 166, 0.22);
}

html {
  scroll-behavior: smooth;
}

body {
  margin: 0;
  min-height: 100vh;
  background-color: var(--bg-dark);
  color: var(--text-main);
  line-height: 1.65;
  overflow-x: hidden;
  position: relative;
}

.hidden {
  display: none !important;
}

/* كرات الإضاءة الخلفية المتحركة */
.ambient-bg {
  position: fixed;
  inset: 0;
  z-index: 0;
  pointer-events: none;
  overflow: hidden;
}

.orb {
  position: absolute;
  border-radius: 50%;
  filter: blur(85px);
  opacity: 0.42;
  animation: floatOrb 14s ease-in-out infinite alternate;
}

.orb-1 {
  width: 440px;
  height: 440px;
  background: radial-gradient(circle, rgba(20, 184, 166, 0.65), transparent 70%);
  top: -110px;
  right: -80px;
  animation-duration: 15s;
}

.orb-2 {
  width: 390px;
  height: 390px;
  background: radial-gradient(circle, rgba(59, 130, 246, 0.6), transparent 70%);
  bottom: 10%;
  left: -90px;
  animation-duration: 18s;
  animation-delay: -4s;
}

.orb-3 {
  width: 320px;
  height: 320px;
  background: radial-gradient(circle, rgba(6, 182, 212, 0.5), transparent 70%);
  top: 45%;
  right: 35%;
  animation-duration: 12s;
  animation-delay: -7s;
}

@keyframes floatOrb {
  0% {
    transform: translate3d(0, 0, 0) scale(1);
  }
  50% {
    transform: translate3d(28px, -34px, 0) scale(1.08);
  }
  100% {
    transform: translate3d(-24px, 26px, 0) scale(0.96);
  }
}

/* البطاقات الزجاجية وحركات الدخول والتحويم */
.glass-card {
  background: var(--bg-card);
  backdrop-filter: blur(14px);
  -webkit-backdrop-filter: blur(14px);
  border: 1px solid var(--border-glass);
  border-radius: var(--radius-lg);
  box-shadow: var(--shadow-glass);
  transition: transform 0.28s ease, border-color 0.28s ease, box-shadow 0.28s ease, background-color 0.28s ease;
}

.glass-card:hover {
  transform: translateY(-4px);
  border-color: var(--border-glow);
  box-shadow: var(--shadow-glass), var(--shadow-glow);
  background: var(--bg-card-hover);
}

.navbar.glass-card:hover,
.modal-card.glass-card:hover,
.stat-card.glass-card:hover {
  transform: none;
}

.stat-card.glass-card:hover {
  transform: translateY(-4px);
}

@keyframes fadeIn {
  from {
    opacity: 0;
  }
  to {
    opacity: 1;
  }
}

@keyframes slideUp {
  from {
    opacity: 0;
    transform: translateY(20px);
  }
  to {
    opacity: 1;
    transform: translateY(0);
  }
}

.anim-fade-in {
  animation: fadeIn 0.65s ease both;
}

.anim-slide-up {
  animation: slideUp 0.55s ease both;
}

/* أيقونة النبض الطبي الحيوي */
.pulse-badge {
  width: 48px;
  height: 48px;
  border-radius: 14px;
  display: grid;
  place-items: center;
  background: linear-gradient(135deg, rgba(20, 184, 166, 0.24), rgba(6, 182, 212, 0.24));
  border: 1px solid rgba(45, 212, 191, 0.5);
  color: #2dd4bf;
  animation: pulseGlow 2.2s infinite;
  flex-shrink: 0;
}

.heartbeat-icon {
  width: 24px;
  height: 24px;
}

@keyframes pulseGlow {
  0% {
    box-shadow: 0 0 0 0 rgba(20, 184, 166, 0.55);
    transform: scale(1);
  }
  50% {
    box-shadow: 0 0 0 12px rgba(20, 184, 166, 0);
    transform: scale(1.05);
  }
  100% {
    box-shadow: 0 0 0 0 rgba(20, 184, 166, 0);
    transform: scale(1);
  }
}

/* الشريط العلوي والحاوية */
.navbar {
  position: sticky;
  top: 14px;
  z-index: 40;
  max-width: 1280px;
  margin: 14px auto 0;
  padding: 12px 22px;
  display: flex;
  align-items: center;
  justify-content: space-between;
  gap: 16px;
  flex-wrap: wrap;
}

.brand {
  display: flex;
  align-items: center;
  gap: 12px;
}

.brand-title {
  font-size: 1.12rem;
  font-weight: 700;
  color: #ffffff;
}

.brand-subtitle {
  font-size: 0.78rem;
  color: var(--text-muted);
}

.nav-actions {
  display: flex;
  align-items: center;
  gap: 10px;
  flex-wrap: wrap;
}

.user-chip {
  display: flex;
  align-items: center;
  gap: 10px;
  padding: 6px 12px;
  border-radius: 999px;
  background: rgba(30, 41, 59, 0.85);
  border: 1px solid var(--border-glass);
}

.user-chip-name {
  font-size: 0.88rem;
  font-weight: 700;
}

.role-tag {
  font-size: 0.75rem;
  padding: 2px 10px;
  border-radius: 999px;
  background: rgba(20, 184, 166, 0.2);
  color: #5eead4;
  border: 1px solid rgba(20, 184, 166, 0.4);
}

.badge-pill {
  background: var(--accent-teal);
  color: #041014;
  font-weight: 700;
  font-size: 0.75rem;
  padding: 2px 8px;
  border-radius: 999px;
  margin-inline-start: 4px;
}

.container {
  position: relative;
  z-index: 1;
  max-width: 1280px;
  margin: 24px auto 64px;
  padding: 0 18px;
  display: flex;
  flex-direction: column;
  gap: 32px;
}

/* الأزرار */
.btn {
  border: none;
  border-radius: var(--radius-sm);
  padding: 9px 16px;
  font-size: 0.9rem;
  font-weight: 700;
  cursor: pointer;
  display: inline-flex;
  align-items: center;
  justify-content: center;
  gap: 6px;
  transition: transform 0.2s ease, box-shadow 0.2s ease, background-color 0.2s ease, border-color 0.2s ease;
}

.btn:hover {
  transform: translateY(-2px);
}

.btn:active {
  transform: translateY(0);
}

.btn-primary {
  background: linear-gradient(135deg, var(--accent-teal), var(--accent-cyan));
  color: #041217;
  box-shadow: 0 6px 20px rgba(20, 184, 166, 0.32);
}

.btn-primary:hover {
  box-shadow: 0 10px 26px rgba(20, 184, 166, 0.48);
}

.btn-outline {
  background: rgba(15, 23, 42, 0.65);
  color: var(--text-main);
  border: 1px solid rgba(45, 212, 191, 0.45);
}

.btn-outline:hover {
  border-color: #2dd4bf;
  background: rgba(20, 184, 166, 0.14);
}

.btn-ghost {
  background: transparent;
  color: var(--text-main);
  border: 1px solid transparent;
}

.btn-ghost:hover {
  background: rgba(148, 163, 184, 0.12);
  border-color: var(--border-glass);
}

.btn-danger-outline {
  background: rgba(239, 68, 68, 0.12);
  color: #fca5a5;
  border: 1px solid rgba(239, 68, 68, 0.35);
  padding: 6px 12px;
  font-size: 0.82rem;
}

.btn-danger-outline:hover {
  background: rgba(239, 68, 68, 0.24);
}

.btn-success {
  background: linear-gradient(135deg, #10b981, #059669);
  color: #ffffff;
  padding: 6px 12px;
  font-size: 0.82rem;
}

.btn-lg {
  padding: 12px 22px;
  font-size: 0.98rem;
}

.btn-sm {
  padding: 6px 12px;
  font-size: 0.82rem;
}

.btn-block {
  width: 100%;
}

/* قسم Hero */
.hero {
  padding: 34px;
  display: grid;
  grid-template-columns: 1.2fr 1fr;
  gap: 28px;
  align-items: center;
}

.hero-kicker {
  display: inline-block;
  font-size: 0.82rem;
  font-weight: 700;
  color: #5eead4;
  background: rgba(20, 184, 166, 0.14);
  border: 1px solid rgba(20, 184, 166, 0.35);
  padding: 5px 14px;
  border-radius: 999px;
  margin-bottom: 14px;
}

.hero-title {
  margin: 0 0 14px;
  font-size: clamp(1.75rem, 3.2vw, 2.65rem);
  line-height: 1.3;
  color: #ffffff;
}

.gradient-text {
  background: linear-gradient(135deg, #2dd4bf, #38bdf8, #818cf8);
  -webkit-background-clip: text;
  background-clip: text;
  color: transparent;
}

.hero-desc {
  margin: 0 0 24px;
  color: var(--text-muted);
  font-size: 1rem;
  max-width: 620px;
}

.hero-cta-row {
  display: flex;
  gap: 12px;
  flex-wrap: wrap;
}

.stats-grid {
  display: grid;
  grid-template-columns: repeat(2, minmax(0, 1fr));
  gap: 14px;
}

.stat-card {
  padding: 18px;
  border-radius: var(--radius-md);
}

.stat-label {
  font-size: 0.82rem;
  color: var(--text-muted);
  margin-bottom: 6px;
}

.stat-value {
  font-size: 1.85rem;
  font-weight: 700;
  color: #2dd4bf;
  line-height: 1.2;
}

.stat-value-sm {
  font-size: 1.05rem;
  color: #f8fafc;
  padding: 6px 0;
}

.stat-meta {
  font-size: 0.76rem;
  color: var(--text-muted);
  margin-top: 4px;
}

/* العناوين والبحث */
.section-header {
  display: flex;
  align-items: flex-end;
  justify-content: space-between;
  gap: 18px;
  flex-wrap: wrap;
  margin-bottom: 20px;
}

.section-badge {
  display: inline-block;
  font-size: 0.76rem;
  font-weight: 700;
  color: #38bdf8;
  text-transform: uppercase;
  letter-spacing: 0.4px;
  margin-bottom: 4px;
}

.section-title {
  margin: 0;
  font-size: 1.5rem;
  color: #ffffff;
}

.section-subtitle {
  margin: 4px 0 0;
  font-size: 0.9rem;
  color: var(--text-muted);
}

.search-box {
  display: flex;
  align-items: center;
  gap: 10px;
  padding: 10px 16px;
  border-radius: 999px;
  min-width: 290px;
  background: var(--bg-input);
}

.search-box:hover {
  transform: none;
}

.search-icon {
  width: 18px;
  height: 18px;
  color: #2dd4bf;
  flex-shrink: 0;
}

.search-box input {
  background: transparent;
  border: none;
  outline: none;
  color: var(--text-main);
  width: 100%;
  font-size: 0.92rem;
}

/* شبكة الأطباء */
.doctors-grid {
  display: grid;
  grid-template-columns: repeat(auto-fill, minmax(290px, 1fr));
  gap: 18px;
}

.doctor-card {
  padding: 22px;
  display: flex;
  flex-direction: column;
  justify-content: space-between;
  gap: 16px;
  animation: slideUp 0.45s ease both;
}

.doctor-top {
  display: flex;
  align-items: center;
  gap: 14px;
}

.doctor-avatar {
  width: 54px;
  height: 54px;
  border-radius: 16px;
  background: linear-gradient(135deg, rgba(20, 184, 166, 0.25), rgba(59, 130, 246, 0.25));
  border: 1px solid rgba(56, 189, 248, 0.4);
  display: grid;
  place-items: center;
  font-weight: 700;
  font-size: 1.15rem;
  color: #67e8f9;
  flex-shrink: 0;
}

.doctor-name {
  margin: 0;
  font-size: 1.1rem;
  color: #ffffff;
}

.doctor-specialty {
  display: inline-block;
  margin-top: 4px;
  font-size: 0.82rem;
  color: #5eead4;
  background: rgba(20, 184, 166, 0.14);
  padding: 2px 10px;
  border-radius: 999px;
}

.doctor-meta {
  font-size: 0.86rem;
  color: var(--text-muted);
  display: flex;
  flex-direction: column;
  gap: 6px;
}

.doctor-footer {
  display: flex;
  align-items: center;
  justify-content: space-between;
  gap: 10px;
  padding-top: 12px;
  border-top: 1px solid rgba(148, 163, 184, 0.14);
}

.status-available {
  font-size: 0.8rem;
  color: #34d399;
  font-weight: 700;
}

/* لوحة التحكم */
.dashboard-section,
.notifications-section {
  padding: 26px;
}

.profile-banner {
  display: grid;
  grid-template-columns: repeat(auto-fit, minmax(190px, 1fr));
  gap: 12px;
  margin-bottom: 22px;
}

.profile-item {
  background: rgba(11, 17, 32, 0.55);
  border: 1px solid var(--border-glass);
  border-radius: var(--radius-sm);
  padding: 12px 14px;
}

.profile-item span {
  display: block;
  font-size: 0.76rem;
  color: var(--text-muted);
}

.profile-item strong {
  font-size: 0.96rem;
  color: #ffffff;
}

.patient-grid {
  display: grid;
  grid-template-columns: 380px 1fr;
  gap: 20px;
  align-items: start;
}

.panel-box {
  padding: 20px;
}

.panel-box:hover {
  transform: none;
}

.panel-heading {
  margin: 0 0 14px;
  font-size: 1.1rem;
  color: #ffffff;
}

.panel-header-inline {
  display: flex;
  align-items: center;
  justify-content: space-between;
  gap: 10px;
  margin-bottom: 12px;
}

.panel-header-inline .panel-heading {
  margin: 0;
}

/* النماذج والجداول */
.form-stack {
  display: flex;
  flex-direction: column;
  gap: 14px;
}

.form-group {
  display: flex;
  flex-direction: column;
  gap: 6px;
}

.form-group label {
  font-size: 0.86rem;
  color: #cbd5e1;
  font-weight: 700;
}

.form-group input,
.form-group select,
.form-group textarea {
  width: 100%;
  background: var(--bg-input);
  border: 1px solid var(--border-glass);
  border-radius: var(--radius-sm);
  padding: 10px 12px;
  color: var(--text-main);
  font-size: 0.92rem;
  outline: none;
  transition: border-color 0.2s ease, box-shadow 0.2s ease;
}

.form-group input:focus,
.form-group select:focus,
.form-group textarea:focus {
  border-color: var(--accent-teal);
  box-shadow: 0 0 0 3px rgba(20, 184, 166, 0.2);
}

.table-responsive {
  width: 100%;
  overflow-x: auto;
}

.data-table {
  width: 100%;
  border-collapse: collapse;
  font-size: 0.88rem;
}

.data-table th,
.data-table td {
  padding: 12px 14px;
  text-align: right;
  border-bottom: 1px solid rgba(148, 163, 184, 0.14);
}

.data-table th {
  color: #94a3b8;
  font-weight: 700;
  background: rgba(11, 17, 32, 0.5);
}

.data-table tbody tr:hover {
  background: rgba(20, 184, 166, 0.06);
}

.empty-cell,
.empty-state,
.loading-state {
  text-align: center;
  color: var(--text-muted);
  padding: 24px;
}

.status-badge {
  display: inline-block;
  padding: 3px 10px;
  border-radius: 999px;
  font-size: 0.78rem;
  font-weight: 700;
}

.status-confirmed {
  background: rgba(16, 185, 129, 0.18);
  color: #6ee7b7;
  border: 1px solid rgba(16, 185, 129, 0.4);
}

.status-pending {
  background: rgba(245, 158, 11, 0.18);
  color: #fcd34d;
  border: 1px solid rgba(245, 158, 11, 0.4);
}

/* الإشعارات */
.notifications-list {
  display: flex;
  flex-direction: column;
  gap: 10px;
}

.notification-item {
  display: flex;
  align-items: flex-start;
  justify-content: space-between;
  gap: 14px;
  padding: 14px 16px;
  border-radius: var(--radius-md);
  background: rgba(11, 17, 32, 0.62);
  border: 1px solid var(--border-glass);
  animation: slideUp 0.35s ease both;
}

.notification-item.unread {
  border-right: 4px solid var(--accent-teal);
  background: rgba(20, 184, 166, 0.09);
}

.notification-title {
  font-weight: 700;
  font-size: 0.94rem;
  color: #ffffff;
}

.notification-body {
  font-size: 0.86rem;
  color: var(--text-muted);
  margin-top: 3px;
}

.notification-time {
  font-size: 0.76rem;
  color: #64748b;
  white-space: nowrap;
}

/* نافذة تسجيل الدخول والحسابات التجريبية */
.modal-backdrop {
  position: fixed;
  inset: 0;
  z-index: 60;
  background: rgba(2, 6, 23, 0.76);
  backdrop-filter: blur(8px);
  display: flex;
  align-items: center;
  justify-content: center;
  padding: 18px;
}

.modal-card {
  width: 100%;
  max-width: 540px;
  max-height: 92vh;
  overflow-y: auto;
  padding: 24px;
}

.modal-header {
  display: flex;
  align-items: center;
  justify-content: space-between;
  margin-bottom: 16px;
}

.modal-title {
  margin: 0;
  font-size: 1.25rem;
  color: #ffffff;
}

.icon-close-btn {
  width: 34px;
  height: 34px;
  border-radius: 10px;
  border: 1px solid var(--border-glass);
  background: rgba(30, 41, 59, 0.7);
  color: #e2e8f0;
  font-size: 1.3rem;
  line-height: 1;
  cursor: pointer;
}

.auth-tabs {
  display: grid;
  grid-template-columns: 1fr 1fr;
  gap: 8px;
  background: rgba(11, 17, 32, 0.7);
  padding: 5px;
  border-radius: var(--radius-sm);
  margin-bottom: 16px;
}

.auth-tab {
  border: none;
  background: transparent;
  color: var(--text-muted);
  padding: 8px;
  border-radius: 8px;
  font-weight: 700;
  cursor: pointer;
  transition: background-color 0.2s ease, color 0.2s ease;
}

.auth-tab.active {
  background: linear-gradient(135deg, var(--accent-teal), var(--accent-cyan));
  color: #041217;
}

.quick-demo-box {
  background: rgba(11, 17, 32, 0.6);
  border: 1px dashed rgba(45, 212, 191, 0.4);
  border-radius: var(--radius-md);
  padding: 12px;
  margin-bottom: 18px;
}

.quick-demo-title {
  font-size: 0.8rem;
  color: #cbd5e1;
  margin-bottom: 10px;
}

.quick-demo-title code {
  color: #5eead4;
  background: rgba(20, 184, 166, 0.14);
  padding: 2px 6px;
  border-radius: 6px;
}

.quick-demo-grid {
  display: grid;
  grid-template-columns: repeat(2, minmax(0, 1fr));
  gap: 8px;
}

.btn-demo {
  background: rgba(30, 41, 59, 0.88);
  color: #e2e8f0;
  border: 1px solid var(--border-glass);
  font-size: 0.78rem;
  padding: 7px 10px;
  justify-content: flex-start;
  text-align: right;
}

.btn-demo:hover {
  border-color: #2dd4bf;
  background: rgba(20, 184, 166, 0.16);
}

/* إشعارات Toast المنبثقة */
.toast-container {
  position: fixed;
  bottom: 22px;
  left: 22px;
  z-index: 80;
  display: flex;
  flex-direction: column;
  gap: 10px;
  max-width: 370px;
}

.toast {
  padding: 14px 16px;
  border-radius: var(--radius-md);
  background: rgba(15, 23, 42, 0.92);
  backdrop-filter: blur(14px);
  border: 1px solid rgba(45, 212, 191, 0.45);
  box-shadow: 0 14px 32px rgba(0, 0, 0, 0.55);
  color: #f8fafc;
  display: flex;
  flex-direction: column;
  gap: 4px;
  animation: toastIn 0.35s ease both;
}

.toast.toast-error {
  border-color: rgba(239, 68, 68, 0.65);
}

.toast.toast-success {
  border-color: rgba(16, 185, 129, 0.65);
}

.toast-title {
  font-weight: 700;
  font-size: 0.9rem;
  color: #5eead4;
}

.toast.toast-error .toast-title {
  color: #fca5a5;
}

.toast.toast-success .toast-title {
  color: #6ee7b7;
}

.toast-msg {
  font-size: 0.84rem;
  color: #cbd5e1;
}

@keyframes toastIn {
  from {
    opacity: 0;
    transform: translateY(16px) scale(0.96);
  }
  to {
    opacity: 1;
    transform: translateY(0) scale(1);
  }
}

@media (max-width: 960px) {
  .hero {
    grid-template-columns: 1fr;
  }
  .patient-grid {
    grid-template-columns: 1fr;
  }
}

@media (max-width: 600px) {
  .stats-grid,
  .quick-demo-grid {
    grid-template-columns: 1fr;
  }
  .search-box {
    min-width: 100%;
  }
}
"""

APP_JS = """const TOKEN_STORAGE_KEY = "smart_clinic_jwt_token";
const DEMO_PASSWORD = "Admin@123";

const state = {
  token: localStorage.getItem(TOKEN_STORAGE_KEY) || "",
  user: null,
  doctors: [],
  notifications: [],
  signalrConnection: null
};

const el = {
  toastContainer: document.getElementById("toastContainer"),
  scrollDoctorsBtn: document.getElementById("scrollDoctorsBtn"),
  openNotificationsBtn: document.getElementById("openNotificationsBtn"),
  unreadNotifCount: document.getElementById("unreadNotifCount"),
  guestNavControls: document.getElementById("guestNavControls"),
  userNavControls: document.getElementById("userNavControls"),
  navUserName: document.getElementById("navUserName"),
  navUserRole: document.getElementById("navUserRole"),
  logoutBtn: document.getElementById("logoutBtn"),
  openAuthModalBtn: document.getElementById("openAuthModalBtn"),
  heroAuthBtn: document.getElementById("heroAuthBtn"),
  heroBrowseBtn: document.getElementById("heroBrowseBtn"),
  statDoctorsCount: document.getElementById("statDoctorsCount"),
  statSpecialtiesCount: document.getElementById("statSpecialtiesCount"),
  signalrStatusText: document.getElementById("signalrStatusText"),
  signalrStatusSub: document.getElementById("signalrStatusSub"),
  statSessionRole: document.getElementById("statSessionRole"),
  statSessionEmail: document.getElementById("statSessionEmail"),
  doctorSearchInput: document.getElementById("doctorSearchInput"),
  doctorsGrid: document.getElementById("doctorsGrid"),
  dashboardSection: document.getElementById("dashboardSection"),
  dashboardTitle: document.getElementById("dashboardTitle"),
  dashboardSubtitle: document.getElementById("dashboardSubtitle"),
  dashboardActions: document.getElementById("dashboardActions"),
  userProfileSummary: document.getElementById("userProfileSummary"),
  patientDashboardPanel: document.getElementById("patientDashboardPanel"),
  staffDashboardPanel: document.getElementById("staffDashboardPanel"),
  bookingDoctorSelect: document.getElementById("bookingDoctorSelect"),
  bookingDateInput: document.getElementById("bookingDateInput"),
  bookingReasonInput: document.getElementById("bookingReasonInput"),
  bookAppointmentForm: document.getElementById("bookAppointmentForm"),
  patientAppointmentsBody: document.getElementById("patientAppointmentsBody"),
  refreshPatientApptsBtn: document.getElementById("refreshPatientApptsBtn"),
  staffAppointmentsBody: document.getElementById("staffAppointmentsBody"),
  refreshStaffApptsBtn: document.getElementById("refreshStaffApptsBtn"),
  notificationsSection: document.getElementById("notificationsSection"),
  notificationsList: document.getElementById("notificationsList"),
  refreshNotificationsBtn: document.getElementById("refreshNotificationsBtn"),
  authModal: document.getElementById("authModal"),
  closeAuthModalBtn: document.getElementById("closeAuthModalBtn"),
  tabLoginBtn: document.getElementById("tabLoginBtn"),
  tabRegisterBtn: document.getElementById("tabRegisterBtn"),
  loginForm: document.getElementById("loginForm"),
  loginEmail: document.getElementById("loginEmail"),
  loginPassword: document.getElementById("loginPassword"),
  registerForm: document.getElementById("registerForm"),
  registerFullName: document.getElementById("registerFullName"),
  registerEmail: document.getElementById("registerEmail"),
  registerPhone: document.getElementById("registerPhone"),
  registerPassword: document.getElementById("registerPassword")
};

function showToast(title, message, type = "info") {
  const toast = document.createElement("div");
  toast.className = `toast ${type === "error" ? "toast-error" : type === "success" ? "toast-success" : ""}`;
  toast.innerHTML = `
    <div class="toast-title">${escapeHtml(title)}</div>
    <div class="toast-msg">${escapeHtml(message)}</div>
  `;
  el.toastContainer.appendChild(toast);

  setTimeout(() => {
    toast.style.opacity = "0";
    toast.style.transform = "translateY(10px)";
    toast.style.transition = "opacity 0.25s ease, transform 0.25s ease";
    setTimeout(() => toast.remove(), 260);
  }, 4200);
}

function escapeHtml(value) {
  return String(value ?? "")
    .replaceAll("&", "&amp;")
    .replaceAll("<", "&lt;")
    .replaceAll(">", "&gt;")
    .replaceAll('"', "&quot;")
    .replaceAll("'", "&#39;");
}

function formatDateTime(value) {
  if (!value) return "غير محدد";
  const date = new Date(value);
  if (Number.isNaN(date.getTime())) return String(value);
  return date.toLocaleString("ar-EG", {
    year: "numeric",
    month: "short",
    day: "numeric",
    hour: "2-digit",
    minute: "2-digit"
  });
}

async function apiFetch(url, options = {}) {
  const headers = {
    Accept: "application/json",
    ...(options.body ? { "Content-Type": "application/json" } : {}),
    ...(options.headers || {})
  };

  if (state.token) {
    headers["Authorization"] = `Bearer ${state.token}`;
  }

  const response = await fetch(url, {
    ...options,
    headers
  });

  const contentType = response.headers.get("content-type") || "";
  let data = null;
  if (contentType.includes("application/json")) {
    data = await response.json().catch(() => null);
  } else {
    const text = await response.text().catch(() => "");
    data = text ? { message: text } : null;
  }

  if (!response.ok) {
    const errMsg =
      (data && (data.message || data.title || data.error)) ||
      `تعذر تنفيذ الطلب (رمز الحالة: ${response.status})`;
    throw new Error(errMsg);
  }

  return data;
}

/* الأطباء والبحث الفوري */
async function loadDoctors() {
  try {
    const data = await apiFetch("/api/Doctors");
    const list = Array.isArray(data) ? data : (data?.items || data?.data || []);
    state.doctors = list;
    updateHeroStats();
    renderDoctors(list);
    populateBookingDoctors(list);
  } catch (err) {
    el.doctorsGrid.innerHTML = `
      <div class="empty-state glass-card">تعذر جلب قائمة الأطباء حالياً: ${escapeHtml(err.message)}</div>
    `;
  }
}

function updateHeroStats() {
  const docs = state.doctors || [];
  el.statDoctorsCount.textContent = String(docs.length);

  const specialties = new Set(
    docs
      .map((d) => (d.specialty || d.specialization || d.department || "").trim())
      .filter(Boolean)
  );
  el.statSpecialtiesCount.textContent = String(specialties.size);
}

function getDoctorName(doc) {
  return doc.fullName || doc.name || doc.doctorName || "طبيب";
}

function getDoctorSpecialty(doc) {
  return doc.specialty || doc.specialization || doc.department || "طب عام";
}

function getDoctorId(doc) {
  return doc.id ?? doc.doctorId ?? doc.userId ?? "";
}

function renderDoctors(list) {
  if (!list.length) {
    el.doctorsGrid.innerHTML = `<div class="empty-state glass-card">لا توجد نتائج مطابقة للبحث.</div>`;
    return;
  }

  el.doctorsGrid.innerHTML = list
    .map((doc) => {
      const name = getDoctorName(doc);
      const specialty = getDoctorSpecialty(doc);
      const docId = getDoctorId(doc);
      const initials = name.trim().split(/\\s+/).slice(0, 2).map((p) => p[0]).join("") || "ط";
      const bio = doc.bio || doc.description || doc.clinicRoom || "متاح للاستشارات والكشوفات الطبية.";
      const fee = doc.consultationFee ?? doc.fee;

      return `
        <article class="doctor-card glass-card">
          <div>
            <div class="doctor-top">
              <div class="doctor-avatar">${escapeHtml(initials)}</div>
              <div>
                <h3 class="doctor-name">${escapeHtml(name)}</h3>
                <span class="doctor-specialty">${escapeHtml(specialty)}</span>
              </div>
            </div>
          </div>
          <div class="doctor-meta">
            <div>${escapeHtml(bio)}</div>
            ${fee != null ? `<div>رسوم الكشف: <strong>${escapeHtml(fee)}</strong></div>` : ""}
          </div>
          <div class="doctor-footer">
            <span class="status-available">● متاح للحجز</span>
            <button type="button" class="btn btn-outline btn-sm book-doctor-btn" data-doctor-id="${escapeHtml(docId)}">
              حجز موعد
            </button>
          </div>
        </article>
      `;
    })
    .join("");

  el.doctorsGrid.querySelectorAll(".book-doctor-btn").forEach((btn) => {
    btn.addEventListener("click", () => {
      const doctorId = btn.getAttribute("data-doctor-id");
      handleQuickDoctorBooking(doctorId);
    });
  });
}

function filterDoctors() {
  const query = (el.doctorSearchInput.value || "").trim().toLowerCase();
  if (!query) {
    renderDoctors(state.doctors);
    return;
  }
  const filtered = state.doctors.filter((doc) => {
    const name = getDoctorName(doc).toLowerCase();
    const spec = getDoctorSpecialty(doc).toLowerCase();
    return name.includes(query) || spec.includes(query);
  });
  renderDoctors(filtered);
}

function populateBookingDoctors(list) {
  if (!el.bookingDoctorSelect) return;
  el.bookingDoctorSelect.innerHTML = list.length
    ? list
        .map(
          (doc) =>
            `<option value="${escapeHtml(getDoctorId(doc))}">${escapeHtml(getDoctorName(doc))} — ${escapeHtml(getDoctorSpecialty(doc))}</option>`
        )
        .join("")
    : `<option value="">لا يوجد أطباء متاحون</option>`;
}

function handleQuickDoctorBooking(doctorId) {
  if (!state.user) {
    showToast("تنبيه", "يرجى تسجيل الدخول أولاً لحجز موعد طبي.", "error");
    openAuthModal("login");
    return;
  }

  const role = normalizeRole(state.user.role || state.user.userRole || "");
  if (role !== "patient") {
    showToast("معلومة", "حجز المواعيد الذاتية مخصص لحساب المريض (Patient).", "info");
    return;
  }

  if (doctorId) {
    el.bookingDoctorSelect.value = String(doctorId);
  }
  el.dashboardSection.classList.remove("hidden");
  el.dashboardSection.scrollIntoView({ behavior: "smooth", block: "start" });
  el.bookingDateInput?.focus();
}

/* المصادقة وحسابات التجربة */
function openAuthModal(tab = "login") {
  el.authModal.classList.remove("hidden");
  switchAuthTab(tab);
}

function closeAuthModal() {
  el.authModal.classList.add("hidden");
}

function switchAuthTab(tab) {
  const isLogin = tab === "login";
  el.tabLoginBtn.classList.toggle("active", isLogin);
  el.tabRegisterBtn.classList.toggle("active", !isLogin);
  el.loginForm.classList.toggle("hidden", !isLogin);
  el.registerForm.classList.toggle("hidden", isLogin);
}

function extractToken(authResponse) {
  if (!authResponse) return "";
  return (
    authResponse.token ||
    authResponse.accessToken ||
    authResponse.jwt ||
    authResponse.data?.token ||
    authResponse.data?.accessToken ||
    ""
  );
}

async function handleLoginSubmit(e) {
  e.preventDefault();
  const email = el.loginEmail.value.trim();
  const password = el.loginPassword.value;

  try {
    const res = await apiFetch("/api/Auth/login", {
      method: "POST",
      body: JSON.stringify({ email, password })
    });
    const token = extractToken(res);
    if (!token) {
      throw new Error("لم يتم استلام رمز المصادقة JWT من الخادم.");
    }
    setToken(token);
    closeAuthModal();
    showToast("تم تسجيل الدخول", `مرحباً بك مجدداً (${email})`, "success");
    await fetchCurrentUserAndDashboard();
  } catch (err) {
    showToast("فشل تسجيل الدخول", err.message, "error");
  }
}

async function handleRegisterSubmit(e) {
  e.preventDefault();
  const payload = {
    fullName: el.registerFullName.value.trim(),
    email: el.registerEmail.value.trim(),
    phoneNumber: el.registerPhone.value.trim(),
    password: el.registerPassword.value
  };

  try {
    const res = await apiFetch("/api/Auth/register", {
      method: "POST",
      body: JSON.stringify(payload)
    });
    const token = extractToken(res);
    closeAuthModal();
    if (token) {
      setToken(token);
      showToast("تم إنشاء الحساب", "تم تسجيل حسابك وتسجيل دخولك بنجاح.", "success");
      await fetchCurrentUserAndDashboard();
    } else {
      showToast("تم إنشاء الحساب", "تم إنشاء الحساب بنجاح، يمكنك الآن تسجيل الدخول.", "success");
      openAuthModal("login");
      el.loginEmail.value = payload.email;
    }
  } catch (err) {
    showToast("تعذر إنشاء الحساب", err.message, "error");
  }
}

function setToken(token) {
  state.token = token || "";
  if (token) {
    localStorage.setItem(TOKEN_STORAGE_KEY, token);
  } else {
    localStorage.removeItem(TOKEN_STORAGE_KEY);
  }
}

function logout() {
  setToken("");
  state.user = null;
  el.userNavControls.classList.add("hidden");
  el.guestNavControls.classList.remove("hidden");
  el.dashboardSection.classList.add("hidden");
  el.patientDashboardPanel.classList.add("hidden");
  el.staffDashboardPanel.classList.add("hidden");
  el.statSessionRole.textContent = "زائر";
  el.statSessionEmail.textContent = "سجّل الدخول للوصول للوحة";
  showToast("تم تسجيل الخروج", "تم إنهاء الجلسة بنجاح.", "info");
}

function normalizeRole(rawRole) {
  const r = String(rawRole || "").trim().toLowerCase();
  if (r.includes("patient") || r.includes("مريض")) return "patient";
  if (r.includes("doctor") || r.includes("طبيب")) return "doctor";
  if (r.includes("reception") || r.includes("استقبال")) return "receptionist";
  if (r.includes("manager") || r.includes("admin") || r.includes("مدير")) return "manager";
  return r || "user";
}

function roleLabelAr(roleKey) {
  const map = {
    patient: "مريض (Patient)",
    doctor: "طبيب (Doctor)",
    receptionist: "موظف استقبال (Receptionist)",
    manager: "مدير العيادة (Manager)"
  };
  return map[roleKey] || roleKey;
}

/* لوحة التحكم الديناميكية حسب الدور */
async function fetchCurrentUserAndDashboard() {
  if (!state.token) return;
  try {
    const me = await apiFetch("/api/Auth/me");
    const userObj = me?.user || me?.data || me;
    state.user = userObj;

    const fullName = userObj.fullName || userObj.name || userObj.userName || "مستخدم العيادة";
    const email = userObj.email || "";
    const roleKey = normalizeRole(
      userObj.role || userObj.userRole || (Array.isArray(userObj.roles) ? userObj.roles[0] : "")
    );

    el.guestNavControls.classList.add("hidden");
    el.userNavControls.classList.remove("hidden");
    el.navUserName.textContent = fullName;
    el.navUserRole.textContent = roleLabelAr(roleKey);

    el.statSessionRole.textContent = roleLabelAr(roleKey);
    el.statSessionEmail.textContent = email || "جلسة نشطة";

    el.dashboardSection.classList.remove("hidden");
    el.dashboardTitle.textContent = `لوحة تحكم — ${fullName}`;
    el.dashboardSubtitle.textContent = `الصلاحية الحالية: ${roleLabelAr(roleKey)}`;

    const userId = userObj.id ?? userObj.userId ?? userObj.patientId ?? "";
    el.userProfileSummary.innerHTML = `
      <div class="profile-item"><span>الاسم الكامل</span><strong>${escapeHtml(fullName)}</strong></div>
      <div class="profile-item"><span>البريد الإلكتروني</span><strong>${escapeHtml(email || "—")}</strong></div>
      <div class="profile-item"><span>الدور الوظيفي</span><strong>${escapeHtml(roleLabelAr(roleKey))}</strong></div>
      <div class="profile-item"><span>المعرف (ID)</span><strong>${escapeHtml(userId || "—")}</strong></div>
    `;

    if (roleKey === "patient") {
      el.patientDashboardPanel.classList.remove("hidden");
      el.staffDashboardPanel.classList.add("hidden");
      const patientId = userObj.patientId ?? userObj.id ?? userObj.userId;
      await loadPatientAppointments(patientId);
    } else {
      el.patientDashboardPanel.classList.add("hidden");
      el.staffDashboardPanel.classList.remove("hidden");
      await loadAllAppointments();
    }

    await loadNotifications();
  } catch (err) {
    if (String(err.message).includes("401")) {
      setToken("");
      state.user = null;
    } else {
      showToast("تنبيه", `تعذر تحميل بيانات المستخدم: ${err.message}`, "error");
    }
  }
}

async function loadPatientAppointments(patientId) {
  if (!patientId) {
    el.patientAppointmentsBody.innerHTML = `<tr><td colspan="5" class="empty-cell">تعذر تحديد معرف المريض.</td></tr>`;
    return;
  }
  try {
    const data = await apiFetch(`/Patients/${encodeURIComponent(patientId)}/appointments`);
    const list = Array.isArray(data) ? data : (data?.items || data?.data || []);
    if (!list.length) {
      el.patientAppointmentsBody.innerHTML = `<tr><td colspan="5" class="empty-cell">لا توجد مواعيد محجوزة بعد.</td></tr>`;
      return;
    }

    el.patientAppointmentsBody.innerHTML = list
      .map((appt) => {
        const docName = appt.doctorName || appt.doctor?.fullName || appt.doctor?.name || `طبيب #${appt.doctorId || ""}`;
        const spec = appt.specialty || appt.doctorSpecialty || appt.doctor?.specialty || "—";
        const dateStr = formatDateTime(appt.appointmentDate || appt.date || appt.startTime || appt.scheduledAt);
        const reason = appt.reason || appt.notes || "استشارة طبية";
        const status = appt.status || (appt.isConfirmed ? "مؤكد" : "قيد الانتظار");
        const isConfirmed = String(status).toLowerCase().includes("confirm") || String(status).includes("مؤكد");

        return `
          <tr>
            <td><strong>${escapeHtml(docName)}</strong></td>
            <td>${escapeHtml(spec)}</td>
            <td>${escapeHtml(dateStr)}</td>
            <td>${escapeHtml(reason)}</td>
            <td>
              <span class="status-badge ${isConfirmed ? "status-confirmed" : "status-pending"}">
                ${escapeHtml(status)}
              </span>
            </td>
          </tr>
        `;
      })
      .join("");
  } catch (err) {
    el.patientAppointmentsBody.innerHTML = `<tr><td colspan="5" class="empty-cell">خطأ في جلب المواعيد: ${escapeHtml(err.message)}</td></tr>`;
  }
}

async function handleBookAppointment(e) {
  e.preventDefault();
  const doctorId = el.bookingDoctorSelect.value;
  const appointmentDate = el.bookingDateInput.value;
  const reason = el.bookingReasonInput.value.trim();

  if (!doctorId || !appointmentDate) {
    showToast("تنبيه", "يرجى اختيار الطبيب وتاريخ الموعد.", "error");
    return;
  }

  const patientId = state.user?.patientId ?? state.user?.id ?? state.user?.userId ?? null;
  const payload = {
    doctorId: Number.isNaN(Number(doctorId)) ? doctorId : Number(doctorId),
    patientId: patientId && !Number.isNaN(Number(patientId)) ? Number(patientId) : patientId,
    appointmentDate: new Date(appointmentDate).toISOString(),
    date: new Date(appointmentDate).toISOString(),
    reason
  };

  try {
    await apiFetch("/api/Appointments", {
      method: "POST",
      body: JSON.stringify(payload)
    });
    showToast("تم حجز الموعد", "تم إرسال طلب حجز الموعد بنجاح.", "success");
    el.bookingReasonInput.value = "";
    await loadPatientAppointments(patientId);
  } catch (err) {
    showToast("تعذر حجز الموعد", err.message, "error");
  }
}

async function loadAllAppointments() {
  try {
    const data = await apiFetch("/api/Appointments");
    const list = Array.isArray(data) ? data : (data?.items || data?.data || []);
    if (!list.length) {
      el.staffAppointmentsBody.innerHTML = `<tr><td colspan="7" class="empty-cell">لا توجد مواعيد مسجلة في العيادة حالياً.</td></tr>`;
      return;
    }

    el.staffAppointmentsBody.innerHTML = list
      .map((appt) => {
        const id = appt.id ?? appt.appointmentId;
        const patientName = appt.patientName || appt.patient?.fullName || appt.patient?.name || `مريض #${appt.patientId || ""}`;
        const doctorName = appt.doctorName || appt.doctor?.fullName || appt.doctor?.name || `طبيب #${appt.doctorId || ""}`;
        const dateStr = formatDateTime(appt.appointmentDate || appt.date || appt.startTime || appt.scheduledAt);
        const reason = appt.reason || appt.notes || "—";
        const status = appt.status || (appt.isConfirmed ? "مؤكد" : "قيد الانتظار");
        const isConfirmed = String(status).toLowerCase().includes("confirm") || String(status).includes("مؤكد");

        return `
          <tr>
            <td>#${escapeHtml(id)}</td>
            <td>${escapeHtml(patientName)}</td>
            <td>${escapeHtml(doctorName)}</td>
            <td>${escapeHtml(dateStr)}</td>
            <td>${escapeHtml(reason)}</td>
            <td>
              <span class="status-badge ${isConfirmed ? "status-confirmed" : "status-pending"}">
                ${escapeHtml(status)}
              </span>
            </td>
            <td>
              ${
                !isConfirmed
                  ? `<button type="button" class="btn btn-success confirm-appt-btn" data-appt-id="${escapeHtml(id)}">تأكيد الموعد</button>`
                  : `<span style="color:#6ee7b7;font-size:0.82rem;">✓ مؤكد</span>`
              }
            </td>
          </tr>
        `;
      })
      .join("");

    el.staffAppointmentsBody.querySelectorAll(".confirm-appt-btn").forEach((btn) => {
      btn.addEventListener("click", async () => {
        const apptId = btn.getAttribute("data-appt-id");
        await confirmAppointment(apptId);
      });
    });
  } catch (err) {
    el.staffAppointmentsBody.innerHTML = `<tr><td colspan="7" class="empty-cell">تعذر جلب المواعيد: ${escapeHtml(err.message)}</td></tr>`;
  }
}

async function confirmAppointment(appointmentId) {
  try {
    await apiFetch(`/api/Appointments/${encodeURIComponent(appointmentId)}/confirm`, {
      method: "POST"
    });
    showToast("تم تأكيد الموعد", `تم تأكيد الموعد رقم #${appointmentId} بنجاح.`, "success");
    await loadAllAppointments();
  } catch (err) {
    showToast("فشل تأكيد الموعد", err.message, "error");
  }
}

/* الإشعارات و SignalR */
async function loadNotifications() {
  try {
    const data = await apiFetch("/api/Notifications");
    const list = Array.isArray(data) ? data : (data?.items || data?.data || []);
    state.notifications = list;
    renderNotifications();
  } catch {
    renderNotifications();
  }
}

function renderNotifications() {
  const list = state.notifications || [];
  const unreadCount = list.filter((n) => n && n.isRead === false).length;
  el.unreadNotifCount.textContent = String(unreadCount || list.length);

  if (!list.length) {
    el.notificationsList.innerHTML = `<div class="empty-state">لا توجد إشعارات لعرضها حالياً.</div>`;
    return;
  }

  el.notificationsList.innerHTML = list
    .map((n) => {
      const title = n.title || n.subject || "إشعار جديد من العيادة";
      const body = n.message || n.body || n.content || "";
      const time = formatDateTime(n.createdAt || n.timestamp || new Date().toISOString());
      const unreadClass = n.isRead === false ? "unread" : "";
      return `
        <div class="notification-item ${unreadClass}">
          <div>
            <div class="notification-title">${escapeHtml(title)}</div>
            <div class="notification-body">${escapeHtml(body)}</div>
          </div>
          <div class="notification-time">${escapeHtml(time)}</div>
        </div>
      `;
    })
    .join("");
}

function prependLiveNotification(payload) {
  const item =
    typeof payload === "string"
      ? { title: "إشعار لحظي", message: payload, createdAt: new Date().toISOString(), isRead: false }
      : {
          title: payload?.title || payload?.Title || "إشعار لحظي",
          message: payload?.message || payload?.Message || payload?.body || JSON.stringify(payload),
          createdAt: payload?.createdAt || new Date().toISOString(),
          isRead: false
        };

  state.notifications = [item, ...state.notifications];
  renderNotifications();
  showToast(item.title, item.message, "info");
}

async function initSignalR() {
  if (!window.signalR) {
    el.signalrStatusText.textContent = "غير متاح";
    el.signalrStatusSub.textContent = "مكتبة SignalR لم تُحمّل";
    return;
  }

  const connection = new signalR.HubConnectionBuilder()
    .withUrl("/hubs/notifications", {
      accessTokenFactory: () => state.token || ""
    })
    .withAutomaticReconnect()
    .build();

  state.signalrConnection = connection;

  connection.on("ReceiveNotification", (payload) => {
    prependLiveNotification(payload);
  });

  connection.on("NotificationReceived", (payload) => {
    prependLiveNotification(payload);
  });

  connection.onreconnecting(() => {
    el.signalrStatusText.textContent = "إعادة اتصال...";
    el.signalrStatusSub.textContent = "جاري استعادة قناة SignalR";
  });

  connection.onreconnected(() => {
    el.signalrStatusText.textContent = "متصل لحظياً";
    el.signalrStatusSub.textContent = "قناة /hubs/notifications نشطة";
  });

  connection.onclose(() => {
    el.signalrStatusText.textContent = "غير متصل";
    el.signalrStatusSub.textContent = "انقطع الاتصال بالخادم";
  });

  try {
    await connection.start();
    el.signalrStatusText.textContent = "متصل لحظياً";
    el.signalrStatusSub.textContent = "قناة /hubs/notifications نشطة";
  } catch {
    el.signalrStatusText.textContent = "بانتظار الخادم";
    el.signalrStatusSub.textContent = "تأكد من تشغيل مسار /hubs/notifications";
  }
}

/* ربط الأحداث والتهيئة */
function bindEvents() {
  el.scrollDoctorsBtn.addEventListener("click", () => {
    document.getElementById("doctorsSection")?.scrollIntoView({ behavior: "smooth" });
  });

  el.heroBrowseBtn.addEventListener("click", () => {
    document.getElementById("doctorsSection")?.scrollIntoView({ behavior: "smooth" });
  });

  el.openNotificationsBtn.addEventListener("click", () => {
    el.notificationsSection?.scrollIntoView({ behavior: "smooth" });
  });

  el.openAuthModalBtn.addEventListener("click", () => openAuthModal("login"));
  el.heroAuthBtn.addEventListener("click", () => openAuthModal("login"));
  el.closeAuthModalBtn.addEventListener("click", closeAuthModal);

  el.authModal.addEventListener("click", (e) => {
    if (e.target === el.authModal) {
      closeAuthModal();
    }
  });

  el.tabLoginBtn.addEventListener("click", () => switchAuthTab("login"));
  el.tabRegisterBtn.addEventListener("click", () => switchAuthTab("register"));

  document.querySelectorAll("[data-demo-email]").forEach((btn) => {
    btn.addEventListener("click", () => {
      const email = btn.getAttribute("data-demo-email");
      const roleLabel = btn.getAttribute("data-demo-role");
      switchAuthTab("login");
      el.loginEmail.value = email;
      el.loginPassword.value = DEMO_PASSWORD;
      showToast("تعبئة سريعة", `تم تعبئة حساب (${roleLabel}): ${email}`, "info");
    });
  });

  el.loginForm.addEventListener("submit", handleLoginSubmit);
  el.registerForm.addEventListener("submit", handleRegisterSubmit);
  el.logoutBtn.addEventListener("click", logout);

  el.doctorSearchInput.addEventListener("input", filterDoctors);
  el.bookAppointmentForm.addEventListener("submit", handleBookAppointment);

  el.refreshPatientApptsBtn.addEventListener("click", () => {
    const patientId = state.user?.patientId ?? state.user?.id ?? state.user?.userId;
    loadPatientAppointments(patientId);
  });

  el.refreshStaffApptsBtn.addEventListener("click", loadAllAppointments);
  el.refreshNotificationsBtn.addEventListener("click", loadNotifications);
}

document.addEventListener("DOMContentLoaded", async () => {
  bindEvents();
  await loadDoctors();
  await loadNotifications();
  await initSignalR();
  if (state.token) {
    await fetchCurrentUserAndDashboard();
  }
});
"""


def main() -> None:
    base_dir = Path.cwd()
    wwwroot_dir = base_dir / "wwwroot"

    write_file(wwwroot_dir / "index.html", INDEX_HTML)
    write_file(wwwroot_dir / "styles.css", STYLES_CSS)
    write_file(wwwroot_dir / "app.js", APP_JS)
    update_program_cs(base_dir)

    print("تم إنشاء ملفات الواجهة داخل مجلد wwwroot وتحديث Program.cs بنجاح.")


if __name__ == "__main__":
    main()