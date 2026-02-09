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
            string userId = "1006";

            try
            {
                var storedName = await _jsRuntime.InvokeAsync<string?>("localStorage.getItem", "SimulatedUserName");
                if (!string.IsNullOrEmpty(storedName))
                {
                    name = storedName;
                    email = $"{name.ToLower().Replace(" ", ".")}@bondecommande.fr";
                }

                var storedRole = await _jsRuntime.InvokeAsync<string?>("localStorage.getItem", "SimulatedRole");
                if (!string.IsNullOrEmpty(storedRole))
                {
                    role = storedRole;
                }

                var storedId = await _jsRuntime.InvokeAsync<string?>("localStorage.getItem", "SimulatedUserId");
                if (!string.IsNullOrEmpty(storedId))
                {
                    userId = storedId;
                }
                
                Console.WriteLine($"[TestAuth] Identité : {name} (ID: {userId}, Rôle: {role})");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[TestAuth] Erreur lors de la récupération de l'utilisateur simulé : {ex.Message}");
            }

            var identity = new ClaimsIdentity(new[]
            {
                new Claim(ClaimTypes.Name, name),
                new Claim(ClaimTypes.NameIdentifier, userId),
                new Claim(ClaimTypes.Email, email),
                new Claim(ClaimTypes.Role, role)
            }, "Test Auth");

            var user = new ClaimsPrincipal(identity);

            return new AuthenticationState(user);
        }
    }
}
