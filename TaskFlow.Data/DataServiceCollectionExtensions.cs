using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using TaskFlow.Data.Context;
using TaskFlow.Data.Ef;
using TaskFlow.Data.Storage;

namespace TaskFlow.Data;

public static class DataServiceCollectionExtensions
{
    /// <summary>
    /// ONE line in Program.cs registers the real data layer:
    ///   builder.Services.AddTaskFlowData(connectionString, uploadsFolder);
    /// (the DbContext, IUnitOfWork, IUserDirectory and IFileStorage that the services of member 2 ask for)
    /// </summary>
    public static IServiceCollection AddTaskFlowData(this IServiceCollection services, string connectionString, string uploadsPath)
    {
        services.AddDbContext<AppDbContext>(options => options.UseSqlServer(connectionString));
        services.AddScoped<IUnitOfWork, EfUnitOfWork>();
        services.AddScoped<IUserDirectory, EfUserDirectory>();
        services.AddSingleton<IFileStorage>(_ => new LocalFileStorage(uploadsPath));
        return services;
    }
}
