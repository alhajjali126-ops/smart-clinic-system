using AutoMapper;
using Microsoft.AspNetCore.SignalR;
using MedicalClinic.Core.Interfaces;
using MedicalClinic.Api.Hubs;
using MedicalClinic.Api.Hubs;
using MedicalClinic.Api.Middleware;
using MedicalClinic.Api.Services;
using MedicalClinic.Core.Interfaces;
using MedicalClinic.Infrastructure.Data;
using MedicalClinic.Infrastructure.Repositories;
using MedicalClinic.Infrastructure.Services;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi.Models;
using Serilog;
using System.Text;
using System.Text.Json.Serialization;

var builder = WebApplication.CreateBuilder(args);

builder.Host.UseSerilog((context, configuration) =>
    configuration.ReadFrom.Configuration(context.Configuration));

builder.Services.AddControllers()
    .AddJsonOptions(options =>
    {
        options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter());
        options.JsonSerializerOptions.ReferenceHandler = ReferenceHandler.IgnoreCycles;
    });

builder.Services.AddDbContext<MedicalClinicDbContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("DefaultConnection"))
        .ConfigureWarnings(w => w.Ignore(Microsoft.EntityFrameworkCore.Diagnostics.RelationalEventId.PendingModelChangesWarning)));

builder.Services.AddScoped<IUnitOfWork, UnitOfWork>();
builder.Services.AddScoped<IAuditService, AuditService>();
builder.Services.AddScoped<IQueueService, QueueService>();
builder.Services.AddScoped<INotificationService, NotificationService>();
builder.Services.AddScoped<IEmailService, EmailService>();
builder.Services.AddScoped<IJwtService, JwtService>();
builder.Services.AddScoped<IPasswordService, PasswordService>();
builder.Services.AddScoped<AuthService>();
builder.Services.AddScoped<AppointmentService>();
builder.Services.AddScoped<PatientService>();
builder.Services.AddScoped<DoctorService>();
builder.Services.AddScoped<MedicalRecordService>();
builder.Services.AddScoped<PrescriptionService>();
builder.Services.AddScoped<PaymentService>();
builder.Services.AddScoped<QueueServiceApi>();
builder.Services.AddScoped<NotificationServiceApi>();

builder.Services.AddAutoMapper(typeof(MappingProfile).Assembly);

builder.Services.AddSignalR();

builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        var jwtKey = builder.Configuration["Jwt:Key"] ?? "MedicalClinicSuperSecretKeyForJWTTokenGeneration2024!";
        var jwtIssuer = builder.Configuration["Jwt:Issuer"] ?? "MedicalClinic";
        var jwtAudience = builder.Configuration["Jwt:Audience"] ?? "MedicalClinicUsers";

        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuerSigningKey = true,
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtKey)),
            ValidateIssuer = true,
            ValidIssuer = jwtIssuer,
            ValidateAudience = true,
            ValidAudience = jwtAudience,
            ValidateLifetime = true,
            ClockSkew = TimeSpan.Zero
        };

        options.Events = new JwtBearerEvents
        {
            OnMessageReceived = context =>
            {
                var accessToken = context.Request.Query["access_token"];
                var path = context.HttpContext.Request.Path;
                if (!string.IsNullOrEmpty(accessToken) && path.StartsWithSegments("/hubs"))
                {
                    context.Token = accessToken;
                }
                return Task.CompletedTask;
            }
        };
    });

builder.Services.AddAuthorization(options =>
{
    options.AddPolicy("AdminOnly", policy => policy.RequireRole("Manager", "System"));
    options.AddPolicy("MedicalStaff", policy => policy.RequireRole("Doctor", "Receptionist", "Manager", "System"));
    options.AddPolicy("PatientAccess", policy => policy.RequireRole("Patient", "Doctor", "Receptionist", "Manager", "System"));
});

builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowAll", policy =>
    {
        policy.AllowAnyOrigin()
              .AllowAnyMethod()
              .AllowAnyHeader();
    });
    
    options.AddPolicy("SignalRPolicy", policy =>
    {
        policy.WithOrigins("http://localhost:3000", "https://localhost:3000", "http://localhost:5173", "https://localhost:5173")
              .AllowAnyMethod()
              .AllowAnyHeader()
              .AllowCredentials();
    });
});

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(c =>
{
    c.SwaggerDoc("v1", new OpenApiInfo
    {
        Title = "Medical Clinic API",
        Version = "v1",
        Description = "Comprehensive Medical Clinic Management System API",
        Contact = new OpenApiContact
        {
            Name = "Medical Clinic System",
            Email = "support@clinic.com"
        }
    });

    c.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
    {
        Description = "JWT Authorization header using the Bearer scheme. Example: \"Authorization: Bearer {token}\"",
        Name = "Authorization",
        In = ParameterLocation.Header,
        Type = SecuritySchemeType.ApiKey,
        Scheme = "Bearer"
    });

    c.AddSecurityRequirement(new OpenApiSecurityRequirement
    {
        {
            new OpenApiSecurityScheme
            {
                Reference = new OpenApiReference
                {
                    Type = ReferenceType.SecurityScheme,
                    Id = "Bearer"
                }
            },
            Array.Empty<string>()
        }
    });

    var xmlFile = $"{System.Reflection.Assembly.GetExecutingAssembly().GetName().Name}.xml";
    var xmlPath = Path.Combine(AppContext.BaseDirectory, xmlFile);
    if (File.Exists(xmlPath))
    {
        c.IncludeXmlComments(xmlPath);
    }

    c.EnableAnnotations();
    c.SchemaFilter<EnumSchemaFilter>();
});

builder.Services.AddMemoryCache();
builder.Services.AddHttpContextAccessor();

var app = builder.Build();

app.UseDefaultFiles();
app.UseStaticFiles();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI(c =>
    {
        c.SwaggerEndpoint("/swagger/v1/swagger.json", "Medical Clinic API v1");
        c.RoutePrefix = "swagger";
        c.DocumentTitle = "Medical Clinic API Documentation";
        c.DefaultModelsExpandDepth(-1);
    });
}

app.UseSerilogRequestLogging();

app.UseMiddleware<GlobalExceptionMiddleware>();
app.UseMiddleware<AuditLogMiddleware>();

app.UseHttpsRedirection();

app.UseCors("AllowAll");

app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();
app.MapHub<NotificationHub>("/hubs/notifications");

using (var scope = app.Services.CreateScope())
{
    var context = scope.ServiceProvider.GetRequiredService<MedicalClinicDbContext>();
    context.Database.Migrate();

    // Seed users ship with a placeholder hash; replace it with a real BCrypt hash of "Admin@123"
    const string placeholderHash = "$2a$11$8K1p/a0dURXAm7QiTRqUauV9sN3VJ9Qz8J7Yz5Qz8J7Yz5Qz8J7Yz5Q";
    var seededUsers = context.Users.Where(u => u.PasswordHash == placeholderHash).ToList();
    if (seededUsers.Count > 0)
    {
        var realHash = BCrypt.Net.BCrypt.HashPassword("Admin@123");
        foreach (var u in seededUsers) u.PasswordHash = realHash;
        context.SaveChanges();
    }

    // The 9 approved clinic doctors (doctor1..doctor9@clinic.com). Idempotent: existing rows are updated in place, missing ones are created.
    var approvedDoctors = new (string Email, string First, string Last, string License, string Spec, string Sub, int Years, string Bio, decimal Fee)[]
    {
        ("doctor1@clinic.com", "عبد العزيز", "دوغان", "MED-2020-001", "عظمية", "جراحة العظام والمفاصل", 14, "استشاري عظمية لعلاج المفاصل والعمود الفقري والكسور.", 600m),
        ("doctor2@clinic.com", "سلمان", "حسون", "MED-2018-045", "داخلية", "الطب العام", 15, "استشاري داخلية لحالات الحمى والإعياء والأمراض المزمنة.", 500m),
        ("doctor3@clinic.com", "خضر", "الوادي", "MED-2019-110", "قلبية", "القسطرة القلبية", 12, "استشاري قلبية لتشخيص وعلاج أمراض القلب والضغط.", 800m),
        ("doctor4@clinic.com", "عمر", "العيسى", "MED-2017-087", "أطفال", "طب الأطفال العام", 10, "استشاري أطفال لمتابعة نمو الطفل وأمراض الطفولة.", 400m),
        ("doctor5@clinic.com", "هدى", "الرفاعي", "MED-2021-203", "نسائية", "الحمل والولادة", 11, "استشارية نسائية لمتابعة الحمل وصحة المرأة.", 550m),
        ("doctor6@clinic.com", "إحسان", "داوود", "MED-2016-054", "أسنان", "تقويم وعلاج الأسنان", 8, "طبيب أسنان لعلاج التسوس واللثة وتجميل الأسنان.", 350m),
        ("doctor7@clinic.com", "محفوظ", "الحافظ", "MED-2020-168", "عينية", "الشبكية والنظر", 13, "استشاري عينية لمشاكل النظر وأمراض العين.", 450m),
        ("doctor8@clinic.com", "أحمد", "الحج", "MED-2018-129", "جلدية", "الحساسية الجلدية", 9, "استشاري جلدية لعلاج الطفح والإكزيما وحساسية الجلد.", 400m),
        ("doctor9@clinic.com", "أمجد", "القوسي", "MED-2022-309", "عصبية", "الصداع والصرع", 12, "استشاري عصبية لعلاج الصداع والدوخة والصرع.", 750m)
    };
    // اسم المريض التجريبي (الاسم مخزّن في Users ومرتبط بسجل Patients)
    var demoPatient = context.Users.FirstOrDefault(u => u.Email == "patient1@clinic.com");
    if (demoPatient != null && (demoPatient.FirstName != "علي" || demoPatient.LastName != "الحاج"))
    {
        demoPatient.FirstName = "علي";
        demoPatient.LastName = "الحاج";
        context.SaveChanges();
    }

    string? demoHash = null;
    foreach (var a in approvedDoctors)
    {
        var docUser = context.Users.FirstOrDefault(u => u.Email == a.Email);
        MedicalClinic.Core.Entities.Doctor? doc = null;
        if (docUser == null)
        {
            demoHash ??= BCrypt.Net.BCrypt.HashPassword("Admin@123");
            docUser = new MedicalClinic.Core.Entities.User
            {
                Email = a.Email, PasswordHash = demoHash,
                Role = MedicalClinic.Core.Enums.UserRole.Doctor, IsActive = true, EmailConfirmed = true
            };
            context.Users.Add(docUser);
        }
        else
        {
            doc = context.Doctors.FirstOrDefault(d => d.UserId == docUser.Id);
        }
        docUser.FirstName = a.First;
        docUser.LastName = a.Last;
        if (doc == null)
        {
            doc = new MedicalClinic.Core.Entities.Doctor { UserId = docUser.Id, LicenseNumber = a.License };
            context.Doctors.Add(doc);
            foreach (var day in new[] { DayOfWeek.Sunday, DayOfWeek.Monday, DayOfWeek.Tuesday, DayOfWeek.Wednesday, DayOfWeek.Thursday })
            {
                context.DoctorSchedules.Add(new MedicalClinic.Core.Entities.DoctorSchedule
                {
                    DoctorId = doc.Id, DayOfWeek = day, StartTime = new TimeSpan(9, 0, 0), EndTime = new TimeSpan(14, 0, 0),
                    SlotDurationMinutes = 30, MaxAppointmentsPerSlot = 1, IsActive = true
                });
            }
        }
        doc.Specialization = a.Spec;
        doc.SubSpecialization = a.Sub;
        doc.YearsOfExperience = a.Years;
        doc.Bio = a.Bio;
        doc.Education = null;
        doc.Certifications = null;
        doc.Languages = "العربية، الإنجليزية";
        doc.ConsultationFee = a.Fee;
        doc.FollowUpFee = Math.Round(a.Fee * 0.6m);
        doc.IsAvailable = true;
        context.SaveChanges();
    }
}

app.Run();

public class EnumSchemaFilter : Swashbuckle.AspNetCore.SwaggerGen.ISchemaFilter
{
    public void Apply(Microsoft.OpenApi.Models.OpenApiSchema schema, Swashbuckle.AspNetCore.SwaggerGen.SchemaFilterContext context)
    {
        if (context.Type.IsEnum)
        {
            schema.Enum.Clear();
            Enum.GetNames(context.Type).ToList().ForEach(name => schema.Enum.Add(new Microsoft.OpenApi.Any.OpenApiString(name)));
        }
    }
}
