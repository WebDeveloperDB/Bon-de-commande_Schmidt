using BonDeCommande.API.Context;
using BonDeCommande.API.Data;
using MES.Utilitaires.API.Logging;
using MES.Utilitaires.API.Logging.Model;
using MES.Utilitaires.API.Model;
using MES.Utilitaires.Logging;
using MES.Utilitaires.Model;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Localization;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi.Models;
using System.Diagnostics;
using System.Globalization;
using System.Text;
using QuestPDF.Infrastructure;
using BonDeCommande.API.Services;
using BonDeCommande.API.Models;
using System.Text.Json.Serialization;

QuestPDF.Settings.License = LicenseType.Community;
QuestPDF.Settings.CheckIfAllTextGlyphsAreAvailable = false;
QuestPDF.Settings.EnableCaching = true;

using PdfSharp.Fonts;
using BonDeCommande.API.Pdf;

var builder = WebApplication.CreateBuilder(args);

// Configure PDFSharp Font Resolver
GlobalFontSettings.FontResolver = new FileFontResolver();

var supportedCultures = new[] { "fr-FR", "de-DE", "en-US" };
builder.Services.Configure<RequestLocalizationOptions>(options =>
{
    var cultures = supportedCultures.Select(c => new CultureInfo(c)).ToList();
    options.DefaultRequestCulture = new RequestCulture("fr-FR");
    options.SupportedCultures = cultures;
    options.SupportedUICultures = cultures;
});

if (!builder.Environment.EnvironmentName.StartsWith("DEBUG"))
{
    String configModel = "appsettings.{0}.json";
    //Load environment infos
    builder.Configuration.AddJsonFile(String.Format(configModel, "variables"));

    //Load config for current environment
    builder.Configuration.AddJsonFile(String.Format(configModel, builder.Configuration["variables:MES_ENVIRONMENT"] ?? throw new Exception("Missing MES_ENVIRONMENT variable")));
}

HostingEnvironment environment = new HostingEnvironment(
    builder.Configuration["variables:MES_ENVIRONMENT"] ?? throw new Exception("missing MES_ENVIRONMENT variable !"),
    builder.Configuration["variables:MES_SITE"] ?? throw new Exception("missing MES_SITE variable !"),
    builder.Configuration["variables:MES_LEVEL"] ?? throw new Exception("missing MES_LEVEL variable !"));

String secret = builder.Configuration["JWTSettings:SecretKey"] ?? throw new NullReferenceException("Missing secret in settings !");


///TODO:Change var to match your need
//Use siteA or levelA or both if you need to setup on multiple server depending your needs
String alias = environment.Site.ToString();
String logConnectionString = builder.Configuration[String.Format("ConnectionStrings_{0}:Log", alias)] ?? "";
TypeInfoLog maxLogLevel = environment.GetLogLevel();
String logTableName = "TAB_LOG_BonDeCommande";//Default log table
String logIncomingTableName = "TAB_LOG_BonDeCommande_IncomingMessages";//Standard incoming log table
String logOutgoingTableName = "TAB_LOG_BonDeCommande_OutgoingMessages";//Standard outgoing log table
String logScheme = "dbo";//Tables scheme, default dbo
String logSource = "BonDeCommande";//Application event source, ie app name
String logFile = "MSM Alertes";//Application event log file, default MSM Alertes
bool enableWindowsEventLog = false;
bool preferApplicationEventLog = builder.Environment.EnvironmentName.StartsWith("DEBUG", StringComparison.OrdinalIgnoreCase);
try
{
    if (!OperatingSystem.IsWindows())
    {
        enableWindowsEventLog = false;
    }
    else if (preferApplicationEventLog)
    {
        logSource = "Application";
        logFile = "Application";
    }

    if (enableWindowsEventLog && (!EventLog.Exists(logFile) || !EventLog.SourceExists(logSource)))
    {
        // Fallback to built-in Windows log if custom log/source isn't registered.
        logSource = "Application";
        logFile = "Application";
    }

    if (enableWindowsEventLog && (!EventLog.Exists(logFile) || !EventLog.SourceExists(logSource)))
    {
        enableWindowsEventLog = false;
    }
}
catch
{
    logSource = "Application";
    logFile = "Application";
    enableWindowsEventLog = false;
}
Type logEntity = typeof(ApiLog);//Class used to log in default table through entityFramework, in order to add property create your own class derived from ApiLog class

builder.Services.AddScoped<ControllerSettings>(s => new ControllerSettings(maxLogLevel, logConnectionString, logTableName, logScheme, "DateHeure", logEntity, logFile, logSource));

///TODO:Change to match your need, if necessery, duplicate thoses line & MESDbContext class to add more db
String dataConnectionString = builder.Configuration[String.Format("ConnectionStrings_{0}:Data", alias)] ?? "";
builder.Services.AddScoped<MESDbContext>(s => new MESDbContext(dataConnectionString));

builder.Services.AddCors(options =>
{
    options.AddPolicy("DefaultPolicy",
    builder =>
    {
        builder.WithOrigins("https://localhost:7080", "http://localhost:5288")
        .AllowAnyHeader()
        .AllowAnyMethod()
        .WithExposedHeaders("X-Email-Sent-To", "Content-Disposition", "X-Warning");
    });
});

// Add services to the container.

builder.Services.AddControllers().AddJsonOptions(options =>
{
    options.JsonSerializerOptions.Converters.Add(new TypeJsonConverter());
    options.JsonSerializerOptions.ReferenceHandler = System.Text.Json.Serialization.ReferenceHandler.IgnoreCycles;
    options.JsonSerializerOptions.DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull;
});


builder.Services.AddAuthentication(options =>
{
    options.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
    options.DefaultChallengeScheme = JwtBearerDefaults.AuthenticationScheme;
}).AddJwtBearer(jwtBearerOptions =>
{
    jwtBearerOptions.TokenValidationParameters = new TokenValidationParameters
    {
        ValidateIssuerSigningKey = true,
        IssuerSigningKey = new SymmetricSecurityKey(Encoding.ASCII.GetBytes(secret)),
        ValidateIssuer = false,
        ValidateAudience = false,
        ClockSkew = TimeSpan.Zero
    };
});

// Learn more about configuring Swagger/OpenAPI at https://aka.ms/aspnetcore/swashbuckle
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(c =>
{
    // Bearer token authentication
    OpenApiSecurityScheme securityDefinition = new OpenApiSecurityScheme()
    {
        Name = "Bearer",
        BearerFormat = "JWT",
        Scheme = "bearer",
        Description = "Specify the authorization token.",
        In = ParameterLocation.Header,
        Type = SecuritySchemeType.Http,
    };
    c.AddSecurityDefinition("jwt_auth", securityDefinition);

    // Make sure swagger UI requires a Bearer token specified
    OpenApiSecurityScheme securityScheme = new OpenApiSecurityScheme()
    {
        Reference = new OpenApiReference()
        {
            Id = "jwt_auth",
            Type = ReferenceType.SecurityScheme
        }
    };
    OpenApiSecurityRequirement securityRequirements = new OpenApiSecurityRequirement()
{
    {securityScheme, new string[] { }},
};
    c.AddSecurityRequirement(securityRequirements);
});

// Configure SMTP pour l'envoi des emails
builder.Services.Configure<SmtpSettings>(builder.Configuration.GetSection("SmtpSettings"));
builder.Services.AddScoped<IEmailService, SmtpEmailService>();

var app = builder.Build();

// ?? Seed de donn�es de test (uniquement en d�veloppement)
if (builder.Environment.EnvironmentName.StartsWith("DEBUG", StringComparison.OrdinalIgnoreCase))
{
    using (var scope = app.Services.CreateScope())
    {
        var dbContext = scope.ServiceProvider.GetRequiredService<MESDbContext>();
        try
        {
            // V�rifier la connexion � la base de donn�es
            if (dbContext.Database.CanConnect())
            {
                Console.WriteLine("? Connexion � la base de donn�es r�ussie !");

                // Ins�rer les donn�es de test
                DbSeeder.SeedData(dbContext);
            }
            else
            {
                Console.WriteLine("? Impossible de se connecter � la base de donn�es.");
            }
        }
        catch (Exception ex)
        {
            Console.WriteLine($"? Erreur lors de la connexion ou du seed : {ex.Message}");
        }
    }
}

// Configure the HTTP request pipeline.
if (environment.EnableSwagger())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

if (builder.Environment.EnvironmentName == "DEBUG")
{
    app.UseDeveloperExceptionPage();
}

app.UseHttpsRedirection();

var options = app.Services.GetService<IOptions<RequestLocalizationOptions>>();
if (options != null)
{
    var headerProvider = options.Value.RequestCultureProviders.OfType<AcceptLanguageHeaderRequestCultureProvider>().First();
    if (headerProvider != null && headerProvider.Options != null)
    {
        headerProvider.Options.DefaultRequestCulture = (new RequestCulture(new CultureInfo("fr-FR"), new CultureInfo("fr-FR")));

        options.Value.RequestCultureProviders.Clear();
        options.Value.RequestCultureProviders.Add(headerProvider);

        app.UseRequestLocalization(options.Value);
    }
}

//app.UseHttpsRedirection();
//app.UseStaticFiles();
app.UseRouting();
app.UseCors("DefaultPolicy");

app.UseAuthentication();
app.UseAuthorization();

///TODO:If you need to hide some info from incoming or outgoing you can do so using EndpointOptions, uncomment and adapt the comments below
//List<EndpointOptions> endpointOptions = new List<EndpointOptions>();
//EndpointOptions option = new EndpointOptions("");
//option.LogIncomingHeader = false;
//endpointOptions.Add(option);

if (enableWindowsEventLog && !string.IsNullOrEmpty(logConnectionString))
{
    app.UseMiddleware<ApiMiddelware>(
            new MiddelwareSettings(
                logConnectionString,
                logScheme,
                logIncomingTableName,
                logOutgoingTableName,
                logFile,
                logSource
            //,endpointOptions
            )
    );
}
else
{
    app.Logger.LogWarning("Windows Event Log unavailable; ApiMiddelware disabled for this run.");
}

app.MapControllers();

app.Run();
