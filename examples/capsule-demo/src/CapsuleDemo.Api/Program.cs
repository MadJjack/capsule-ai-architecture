using System.Reflection;
using CapsuleDemo.Api.Features.NotificationManagement;
using CapsuleDemo.Api.Features.ProjectManagement;
using CapsuleDemo.Api.Features.TaskManagement;
using CapsuleDemo.Shared.Contracts;
using CapsuleDemo.Shared.Contracts.Interfaces;
using CapsuleDemo.Shared.Infrastructure;
using CapsuleDemo.Shared.Infrastructure.Behaviors;
using MediatR;

var builder = WebApplication.CreateBuilder(args);

// ── MediatR + global pipeline behaviors ─────────────────────────────────────
// Order matters: Authorization → Validation → Logging → Handler
builder.Services.AddMediatR(cfg =>
{
    cfg.RegisterServicesFromAssembly(Assembly.GetExecutingAssembly());
    cfg.AddBehavior(typeof(IPipelineBehavior<,>), typeof(AuthorizationBehavior<,>));
    cfg.AddBehavior(typeof(IPipelineBehavior<,>), typeof(ValidationBehavior<,>));
    cfg.AddBehavior(typeof(IPipelineBehavior<,>), typeof(LoggingBehavior<,>));
});

// ── Shared services ──────────────────────────────────────────────────────────
builder.Services.AddScoped<ICurrentUser, StubCurrentUser>();
builder.Services.AddSingleton<IEventPublisher, InProcessEventPublisher>();

// ── Capsule registrations ────────────────────────────────────────────────────
builder.Services.AddProjectManagement(builder.Configuration);
builder.Services.AddTaskManagement(builder.Configuration);
builder.Services.AddNotificationManagement(builder.Configuration);

var app = builder.Build();

// ── Capsule endpoints ────────────────────────────────────────────────────────
app.MapProjectManagement();
app.MapTaskManagement();
app.MapNotificationManagement();

// ── Capsule discovery endpoint ───────────────────────────────────────────────
// Returns the manifest for every registered capsule.
app.MapGet("/capsules", (IEnumerable<CapsuleManifest> manifests) =>
    Results.Ok(manifests.Select(m => new
    {
        m.Name,
        Status = m.Status.ToString(),
        m.HttpRoutes,
        PublishedEvents = m.PublishedEvents.Select(t => t.Name),
        ConsumedEvents = m.ConsumedEvents.Select(t => t.Name)
    })));

app.Run();
