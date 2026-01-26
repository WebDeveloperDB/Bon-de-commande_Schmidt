using BonDeCommande.Web;
using BonDeCommande.Web.Pages;
using BonDeCommande.Web.Pages.Admin;
using BonDeCommande.Web.Services;
using MES.Utilitaires.Model;
using MES.Utilitaires.Web.Auth;
using MES.Utilitaires.Web.Auth.Client;
using MES.Utilitaires.Web.Model;
using MES.Utilitaires.Web.Services;
using MES.WebComponent.Models;
using MES.WebComponent.Pages;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.AspNetCore.Components.WebAssembly.Hosting;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.JSInterop;
using Radzen;

public class Program
{
    public static async Task Main(string[] args)
    {

        var builder = WebAssemblyHostBuilder.CreateDefault(args);
        if (!builder.HostEnvironment.Environment.StartsWith("DEBUG"))
        {
            String configModel = "appsettings.{0}.json";
            //Load environment infos
            await LoadAppSettingsAsync(builder, String.Format(configModel, "variables"));

            //Load config for current environment
            await LoadAppSettingsAsync(builder, String.Format(configModel, builder.Configuration["variables:MES_ENVIRONMENT"] ?? throw new Exception("missing MES_ENVIRONMENT variable !")));
        }
        HostingEnvironment environment = new HostingEnvironment(
            builder.Configuration["variables:MES_ENVIRONMENT"] ?? throw new Exception("missing MES_ENVIRONMENT variable !"),
            builder.Configuration["variables:MES_SITE"] ?? throw new Exception("missing MES_SITE variable !"),
            builder.Configuration["variables:MES_LEVEL"] ?? throw new Exception("missing MES_LEVEL variable !"));

        ///TODO:Change var to match your need
        String? BaseUriSection = "BaseUri_" + environment.Site.ToString();
        Uri authUri = new Uri(builder.Configuration[BaseUriSection + ":Auth"] ?? throw new Exception("missing BaseUri:Auth settings !"));
        string appId = builder.Configuration["Auth:APP_ID"] ?? throw new Exception("missing Auth:APP_ID settings !");

        Uri baseUri = new Uri(builder.Configuration[BaseUriSection + ":Api"] ?? throw new Exception("missing BaseUri:Api settings !"));
        string envController = builder.Configuration["Api:EnvironmentController"] ?? throw new Exception("missing Api:EnvironmentController settings !");
        string logController = builder.Configuration["Api:LogController"] ?? throw new Exception("missing Api:LogController settings !");

        builder.Services.AddScoped(sp => new HttpClient { BaseAddress = baseUri });

        builder.RootComponents.Add<App>("#app");
        builder.RootComponents.Add<HeadOutlet>("head::after");

        builder.Services.AddApiAuthorization();
        builder.Services.AddAuthorizationCore();
        builder.Services.AddScoped<AuthenticationStateProvider, ServerAuthenticationStateProvider>();

        builder.Services.AddScoped<DialogService>();
        builder.Services.AddScoped<NotificationService>();

        String secret = builder.Configuration["JWTSettings:SecretKey"] ?? throw new NullReferenceException("Missing secret in settings !");

        builder.Services.AddScoped<MesClient>(x =>
            {
                ///TODO:adjust value to simulation auth API response
                ///specialy menu and submenu, the two more level are in MesFilledSimpleLayout
                Guid appGuid = Guid.Parse(appId);
                int appIdInt = 1;
                MesClient mc = new MesClient(new WebStorage(x.GetRequiredService<IJSRuntime>(), "JWT"), authUri, appId, mock:true);
                mc.InitMock(secret);
                mc.SetMockApp(new Application() { APP_ID = appGuid, Description = "Bon de commande", ShowEnv = false, ShowSite = false});

                List<SubMenu> subMenus = new List<SubMenu>();
                subMenus.Add(new SubMenu() { Id = 1, Order = 1, Description = "Catalogue", Link = "/catalogue", Icon = "inventory_2" });
                subMenus.Add(new SubMenu() { Id = 2, Order = 2, Description = "Panier", Link = "/panier", Icon = "shopping_cart" });
                subMenus.Add(new SubMenu() { Id = 3, Order = 3, Description = "Historique", Link = "/historique", Icon = "history" });
                subMenus.Add(new SubMenu() { Id = 4, Order = 4, Description = "Gestionnaire", Link = "/manager/orders", Icon = "view_list" });
                
                mc.AddMockMenus(new Menu() { ApplicationId = appIdInt, Order = 1, Description = "Commandes", SubMenus = subMenus });
                
                mc.AddMockRole("Administrateur");
                return mc;
            }
        );

        builder.Services.AddScoped<ServiceSettings>(
            x => new ServiceSettings(x.GetRequiredService<MesClient>(), baseUri, envController, logController)
        );

        builder.Services.AddScoped<BaseLogService>();

        builder.Services.AddRadzenComponents();
        builder.Services.AddScoped<CatalogService>();
        builder.Services.AddScoped<CartState>();
        builder.Services.AddScoped<OrderHistoryStore>();
        builder.Services.AddScoped<UserService>();
        builder.Services.AddScoped<RoleService>();
        builder.Services.AddScoped<OrderService>();


        ///TODO:Define all Pages PagesInfos
        ///Used for breadcrumb
        MESPage.SetPageInfos(typeof(Home), new PageInfos[] { new PageInfos("inventory_2", "Catalogue") });
        MESPage.SetPageInfos(typeof(Panier), new PageInfos[] { new PageInfos("shopping_cart", "Panier") }, typeof(Home));
        MESPage.SetPageInfos(typeof(Historique), new PageInfos[] { new PageInfos("history", "Historique") }, typeof(Home));
        MESPage.SetPageInfos(typeof(AdminDashboard), new PageInfos[] { new PageInfos("settings", "Administration") });
        MESPage.SetPageInfos(typeof(AdminArticles), new PageInfos[] { new PageInfos("inventory_2", "Articles") }, typeof(AdminDashboard));
        MESPage.SetPageInfos(typeof(AdminPosts), new PageInfos[] { new PageInfos("store", "Postes") }, typeof(AdminDashboard));

        MESPage.SetPageInfos(typeof(AdminUsers), new PageInfos[] { new PageInfos("group", "Utilisateurs") }, typeof(AdminDashboard));

        MESPage.SetPageInfos(typeof(ManagerOrders), new PageInfos[] { new PageInfos("view_list", "Gestionnaire") }, typeof(Home));

        builder.Services.AddScoped(sp => new HttpClient { BaseAddress = baseUri });

        // Maintenant, construisez et ex�cutez l'application
        await builder.Build().RunAsync();
    }

    /// <summary>
    /// Load appsettings.json from the  wwwroot folder
    /// </summary>
    /// <param name="builder"></param>
    /// <returns></returns>
    private static async Task LoadAppSettingsAsync(WebAssemblyHostBuilder builder, String appSettingsName)
    {
        // read JSON file as a stream for configuration
        var client = new HttpClient() { BaseAddress = new Uri(builder.HostEnvironment.BaseAddress) };
        // the appsettings file must be in 'wwwroot'
        using var response = await client.GetAsync(appSettingsName);
        using var stream = await response.Content.ReadAsStreamAsync();
        builder.Configuration.AddJsonStream(stream);
    }
}
