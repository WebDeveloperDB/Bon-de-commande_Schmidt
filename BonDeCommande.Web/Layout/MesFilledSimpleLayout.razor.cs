using MES.Utilitaires.Model;
using MES.Utilitaires.Web.Auth.Client;
using MES.Utilitaires.Web.Services;
using MES.WebComponent.Models;
using Microsoft.AspNetCore.Components;
using System.Globalization;
using System.Reflection;
using System.Security.Claims;

namespace BonDeCommande.Web.Layout
{
    public partial class MesFilledSimpleLayout
    {
        #region Standard MES - DO NOT EDIT
        [Inject]
        public NavigationManager? Navigation { get; set; }
        [Inject]
        public required BaseLogService Logger { get; set; }
        [Inject]
        public required BonDeCommande.Web.Services.CartState CartState { get; set; }

        private bool _initialized = false;

        /// <summary>
        /// Retrieve authenticated user
        /// Used for the header to show user information
        /// (GivenName / Surname / AppRole)
        /// </summary>
        /// <returns></returns>
        protected async Task GetIdentity()
        {
            try
            {
                var authState = await AuthenticationStateProvider.GetAuthenticationStateAsync();
                ClaimsIdentity = (ClaimsIdentity?)authState.User.Identity ?? throw new NullReferenceException("Unable to get authenticated user");
                await CartState.InitializeAsync();
                Logger.SendDebugSynced("Identity OK");
            }
            catch (Exception ex)
            {
                Logger.SendErrorSynced(ex);
                throw;
            }
        }

        /// <summary>
        /// Retrieve current assembly version
        /// Used for the header to show the version
        /// Edit version in project config to update
        /// </summary>
        /// <returns></returns>
        protected void GetVersion()
        {
            try
            {
                Version = Version.Parse("0.0.0.0");
                Assembly assembly = Assembly.GetExecutingAssembly();
                if (assembly != null)
                {
                    AssemblyName assemblyName = assembly.GetName();
                    if (assemblyName != null && assemblyName.Version != null)
                    {
                        Version = assemblyName.Version;
                    }
                }
                Logger.SendDebugSynced("Version OK");
            }
            catch (Exception ex)
            {
                Logger.SendErrorSynced(ex);
                throw;
            }
        }

        /// <summary>
        /// Retrieve current culture
        /// Used for the header to show the flag
        /// </summary>
        /// <returns></returns>
        protected void GetCulture()
        {
            try
            {
                Culture = CultureInfo.CurrentCulture;
                Logger.SendDebugSynced("Culture OK");
            }
            catch (Exception ex)
            {
                Logger.SendErrorSynced(ex);
                throw;
            }
        }

        [Inject]
        private MesClient MesClient { get; set; } = default!;
        /// <summary>
        /// Retrieve menu from Auth API
        /// Convert it into SideBarMenu / PageInfos
        /// </summary>
        /// <returns></returns>
        protected async Task GetMenu()
        {
            try
            {
                List<Menu> menus = await MesClient.GetMenu();
                List<SideBarMenu> uiMenu = new List<SideBarMenu>();
                foreach (Menu menu in menus)
                {
                    SideBarMenu sbm = new SideBarMenu(String.Empty, "", String.Empty);
                    if (menu.SubMenus != null && menu.SubMenus.Count > 0)
                    {
                        List<PageInfos> pis = new List<PageInfos>();
                        foreach (SubMenu subMenu in menu.SubMenus)
                        {
                            pis.Add(new PageInfos(subMenu.Icon, subMenu.Description, subMenu.Link));
                        }
                        sbm.SubMenu = pis.ToArray();
                    }
                    uiMenu.Add(sbm);
                }


                // [AJOUT] Menu Administrateur (Simulé)
                if (ClaimsIdentity != null && ClaimsIdentity.Claims.Any(c => c.Value == "Administrateur"))
                {
                    SideBarMenu adminMenu = new SideBarMenu("settings", "", "");
                    var adminPages = new List<PageInfos>
                    {
                        new PageInfos("dashboard", "Vue d'ensemble", "admin"),
                        new PageInfos("inventory_2", "Articles", "admin/articles"),
                        new PageInfos("group", "Utilisateurs", "admin/users"),
                        new PageInfos("store", "Postes", "admin/posts"),
                        new PageInfos("location_on", "Sites", "admin/sites")
                    };
                    adminMenu.SubMenu = adminPages.ToArray();
                    uiMenu.Add(adminMenu);
                }


                Menus = uiMenu.ToArray();
                StateHasChanged();
                await Logger.SendDebug("Menus OK");
            }
            catch (Exception ex)
            {
                await Logger.SendError(ex);
                throw;
            }
        }
        /// <summary>
        /// Retrieve app from Auth API
        /// Used to display app name in the header
        /// </summary>
        /// <returns></returns>
        protected async Task GetApplication()
        {
            try
            {
                Application app = await MesClient.GetApplication();
                CurrentApplicationName = app.Description;
                StateHasChanged();
                await Logger.SendDebug("App OK");
            }
            catch (Exception ex)
            {
                await Logger.SendError(ex);
                throw;
            }
        }


        /// <summary>
        /// Used to refresh the layout with data of the page
        /// </summary>
        /// <param name="firstRender"></param>
        protected override void OnAfterRender(bool firstRender)
        {
            try
            {
                if (firstRender)
                {
                    (Navigation ?? throw new NullReferenceException("NagivationManager not initialized !")).LocationChanged += Navigation_LocationChanged;
                }
            }
            catch (Exception ex)
            {
                Logger.SendError(ex);
                throw;
            }
        }

        private void Navigation_LocationChanged(object? sender, Microsoft.AspNetCore.Components.Routing.LocationChangedEventArgs e)
        {
            StateHasChanged();
        }
        #endregion

        #region Custom - Edit depending your needs
        /// <summary>
        /// Retrieve the link to the help
        /// Used by the sidebar to show the link if any
        /// </summary>
        /// <returns></returns>
        protected void GetHelp()
        {
            //Call 112

            //TODO:Uncoment and update URI if needed
            //Help = new PageInfos("help_outline", "Aide", "help_uri");
        }

        /// <summary>
        /// Retrieve the list of MESSite this app exist
        /// Used by the sidebar to fast switch between them
        /// </summary>
        /// <returns></returns>
        protected void GetSites()
        {
            //TODO:Uncoment array, needed site and property assignation
            //TODO:adjust array lenght and sites URI
            //if multi site like SUMA or Etabli use CENT
            //SiteLink[] sites = new SiteLink[7];
            //sites[0] = new SiteLink(MESSites.CEN, "cent_uri");
            //sites[1] = new SiteLink(MESSites.CL1, "cl1_uri");
            //sites[2] = new SiteLink(MESSites.LVR, "lvr_uri");
            //sites[3] = new SiteLink(MESSites.SU1, "su1_uri");
            //sites[4] = new SiteLink(MESSites.SU2, "su2_uri");
            //sites[5] = new SiteLink(MESSites.SU3, "su3_uri");
            //sites[6] = new SiteLink(MESSites.TUR, "tur_uri");
            //SiteLinks = sites;
        }

        /// <summary>
        /// Retrieve the list of MESEnvironment this app use for her workflow
        /// Used by the sidebar to fast switch between them
        /// </summary>
        /// <returns></returns>
        protected void GetEnvironments()
        {
            //TODO:Uncoment array, needed site and property assignation
            //TODO:adjust array lenght and environment URI

            //EnvironmentLink[] envs = new EnvironmentLink[5];
            //envs[0] = new EnvironmentLink(MESEnvironments.DEV, "dev_uri");
            //envs[1] = new EnvironmentLink(MESEnvironments.QUA, "qua_uri");
            //envs[2] = new EnvironmentLink(MESEnvironments.SIM, "sim_uri");
            //envs[3] = new EnvironmentLink(MESEnvironments.PRE, "pre_uri");
            //envs[4] = new EnvironmentLink(MESEnvironments.PRO, "pro_uri");
            //EnvironmentLinks = envs;
        }

        protected async Task GetAndUpdateMenu()
        {
            await GetMenu();
        }

        //TODO:swap call between Asyns & Sync depending needs
        protected override async Task OnInitializedAsync()
        {
            await GetIdentity();
            await GetApplication();
            await GetAndUpdateMenu();
            await base.OnInitializedAsync();
            await Logger.SendDebug("Initialized Async OK");
            _initialized = true;
        }

        protected override void OnInitialized()
        {
            GetCulture();
            GetVersion();
            GetHelp();
            GetSites();
            GetEnvironments();

            base.OnInitialized();
            Logger.SendDebugSynced("Initialized OK");
        }
        #endregion
    }
}
