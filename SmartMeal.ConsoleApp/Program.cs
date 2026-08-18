using System.Net.Http.Headers;
using System.Text;
using Grpc.Net.Client;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Serilog;
using SmartMeal.Client.Grpc;
using SmartMeal.Client.Grpc.Protos; 
using SmartMeal.Client.Http;
using SmartMeal.Contracts;

namespace SmartMeal.ConsoleApp;

public class Program
{
    public static async Task Main(string[] args)
    {
        Log.Logger = new LoggerConfiguration()
            .WriteTo.Console()
            .CreateBootstrapLogger();

        try
        {
            var host = Host.CreateDefaultBuilder(args)
                .ConfigureServices((context, services) =>
                {
                    services.AddDbContext<SmartMealContext>(options =>
                        options.UseNpgsql(context.Configuration.GetConnectionString("Default")));

                    if (context.Configuration.GetValue<bool>("UseGrpc"))
                    {
                        services.AddSingleton(_ =>
                        {
                            var address = context.Configuration["ApiSettings:GrpcAddress"]
                                          ?? throw new InvalidOperationException("GrpcAddress is missing");
                            return GrpcChannel.ForAddress(address);
                        });

                        services.AddSingleton<SmsTestService.SmsTestServiceClient>();
                        services.AddSingleton<IMealService, GrpcMealService>();
                    }
                    else
                    {
                        services.AddHttpClient<IMealService, HttpMealService>((sp, client) =>
                        {
                            var config = sp.GetRequiredService<IConfiguration>();

                            var baseUrl = config["ApiSettings:BaseUrl"]
                                ?? throw new InvalidOperationException("ApiSettings:BaseUrl is missing");
                            client.BaseAddress = new Uri(baseUrl);

                            var username = config["ApiSettings:Username"] ?? string.Empty;
                            var password = config["ApiSettings:Password"] ?? string.Empty;
                            var credentials = Convert.ToBase64String(Encoding.UTF8.GetBytes($"{username}:{password}"));
                            client.DefaultRequestHeaders.Authorization =
                                new AuthenticationHeaderValue("Basic", credentials);
                        });
                    }

                    services.AddTransient<AppRunner>();
                })
                .UseSerilog((ctx, cfg) => cfg
                    .ReadFrom.Configuration(ctx.Configuration)
                    .WriteTo.Console()
                    .WriteTo.File(
                        path: "logs/test-sms-console-app-.log",
                        rollingInterval: RollingInterval.Day,
                        outputTemplate: "{Timestamp:yyyy-MM-dd HH:mm:ss} [{Level}] {Message}{NewLine}{Exception}"))
                .Build();

            await host.Services.GetRequiredService<AppRunner>().RunAsync();
        }
        catch (Exception ex)
        {
            Log.Fatal(ex, "Application failed to start or run");
        }
        finally
        {
            await Log.CloseAndFlushAsync();
        }
    }
}