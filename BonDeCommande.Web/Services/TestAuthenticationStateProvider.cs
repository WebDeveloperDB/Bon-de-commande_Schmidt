using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.JSInterop;
using System.Security.Claims;
using System.Threading.Tasks;

namespace BonDeCommande.Web.Services
{
    public class TestAuthenticationStateProvider : AuthenticationStateProvider
    {
        private readonly IJSRuntime _jsRuntime;

        public TestAuthenticationStateProvider(IJSRuntime jsRuntime)
        {
            _jsRuntime = jsRuntime;
        }

        public override async Task<AuthenticationState> GetAuthenticationStateAsync()
        {
            string name = "Pierre Bernard";
            string role = "Administrateur";
            string email = "pierre.bernard@bondecommande.fr";

            try
            {
                if (_jsRuntime is IJSInProcessRuntime)
                {
                    var storedName = await _jsRuntime.InvokeAsync<string>("localStorage.getItem", "SimulatedUserName");
                    var storedRole = await _jsRuntime.InvokeAsync<string>("localStorage.getItem", "SimulatedRole");

                    if (!string.IsNullOrEmpty(storedName))
                    {
                        name = storedName;
                        email = $"{name.ToLower().Replace(" ", ".")}@bondecommande.fr";
                    }

                    if (!string.IsNullOrEmpty(storedRole))
                    {
                        role = storedRole;
                    }
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Erreur lors de la récupération de l'utilisateur simulé : {ex.Message}");
            }

            var identity = new ClaimsIdentity(new[]
            {
                new Claim(ClaimTypes.Name, name),
                new Claim(ClaimTypes.Email, email),
                new Claim(ClaimTypes.Role, role)
            }, "Test Auth");

            var user = new ClaimsPrincipal(identity);

            return new AuthenticationState(user);
        }
    }
}
