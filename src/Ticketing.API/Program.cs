using Booking.Presentation;
using Catalog.Presentation;
using Notification.Module;
using Payment.Module;
using Scalar.AspNetCore;

WebApplicationBuilder builder = WebApplication.CreateBuilder(args);

builder.Services.AddRouting(options => options.LowercaseUrls = true);
builder.Services.AddResponseCaching();
builder.Services.AddControllers();

builder
    .Services.AddCatalogModule(builder.Configuration)
    .AddBookingModule(builder.Configuration)
    .AddPaymentModule(builder.Configuration)
    .AddNotificationModule(builder.Configuration);

builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddHybridCache();
builder.Services.AddOpenApi();

WebApplication app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
    app.MapScalarApiReference();
}

app.UseHttpsRedirection();
app.UseAuthorization();
app.UseResponseCaching();

app.MapControllers();

app.Run();
