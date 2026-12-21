using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Hosting.WindowsServices;
using Vigie.Core.Stockage;
using Vigie.Service;

PrioriteBasse.Appliquer();

var builder = Host.CreateApplicationBuilder(args);
builder.Services.AddWindowsService(options =>
{
    options.ServiceName = "Vigie";
});

if (WindowsServiceHelpers.IsWindowsService())
{
    builder.Services.RemoveAll<IHostLifetime>();
    builder.Services.AddSingleton<IHostLifetime, CycleVieServiceVigie>();
}

builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddSingleton<ILecteurDemarrage>(_ => new LecteurDemarrageWindows());
builder.Services.AddSingleton<ICapacitesVeille, CapacitesVeilleWindows>();
builder.Services.AddSingleton<ObservateurAlimentation>();
builder.Services.AddSingleton(sp => new CoordinateurService(
    MagasinVigie.RacineParDefaut,
    sp.GetRequiredService<TimeProvider>(),
    CoordinateurService.DelaiTravailLourdProduction,
    sp.GetRequiredService<ILecteurDemarrage>(),
    sp.GetRequiredService<ICapacitesVeille>(),
    sp.GetRequiredService<ObservateurAlimentation>()));
builder.Services.AddHostedService<ServiceVigie>();

var host = builder.Build();
host.Run();
