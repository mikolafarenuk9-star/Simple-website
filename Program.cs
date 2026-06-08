using System.Net;
using System.Security.Cryptography.X509Certificates;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
// Learn more about configuring OpenAPI at https://aka.ms/aspnet/openapi
builder.Services.AddOpenApi();

var app = builder.Build();

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.UseHttpsRedirection();

var summaries = new[]
{
    "Freezing", "Bracing", "Chilly", "Cool", "Mild", "Warm", "Balmy", "Hot", "Sweltering", "Scorching"
};

app.MapGet("/weatherforecast", () =>
{
    var forecast =  Enumerable.Range(1, 5).Select(index =>
        new WeatherForecast
        (
            DateOnly.FromDateTime(DateTime.Now.AddDays(index)),
            Random.Shared.Next(-20, 55),
            summaries[Random.Shared.Next(summaries.Length)]
        ))
        .ToArray();
    return forecast;
})
.WithName("GetWeatherForecast");


app.MapGet("/api", () =>
{
    var response = new ApiResponse(
        Guid.NewGuid(),
        $"Hey, this was received from [{System.Net.Dns.GetHostName()}]!"
    );
    return Results.Ok(response);
});

bool ftpisLive = app.Configuration.GetValue<bool>("Ftp:IsLive");
string ftpServer = app.Configuration.GetValue<string>("Ftp:Server") ?? "localhost";

app.MapGet("/api/download", async () =>
{
    if (ftpisLive)
    {
        var ftpRequest = (FtpWebRequest)WebRequest.Create($"ftp://{ftpServer}/test_file.txt");
        ftpRequest.Credentials = new NetworkCredential("vsftpd", "password");
        ftpRequest.Method = WebRequestMethods.Ftp.DownloadFile;
        ftpRequest.KeepAlive = false;

        ftpRequest.EnableSsl = true;
        var cert = X509Certificate.CreateFromCertFile("/home/farer/farer_site.pfx");
        ftpRequest.ClientCertificates.Add(cert);

        var resp = await ftpRequest.GetResponseAsync();
        var ftpStream = resp.GetResponseStream();

        return ftpStream != null
            ? Results.File(ftpStream, "application/octet-stream", "ftp_file.txt")
            : Results.NotFound();
    }
    else
    {
        return Results.NotFound();
    }
});

app.Run();


record WeatherForecast(DateOnly Date, int TemperatureC, string? Summary)
{
    public int TemperatureF => 32 + (int)(TemperatureC / 0.5556);
}

public record ApiResponse(Guid Id, string Message);
