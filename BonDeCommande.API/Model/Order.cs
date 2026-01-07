using Microsoft.EntityFrameworkCore;

namespace BonDeCommande.API.Model
{
    public class Order
    {
        public int PK_NumCommande { get; set; }
        public String PK_Agence { get; set; }
        public String? TypeCommande { get; set; }
        public String? Flux { get; set; }
        public String? Agence { get; set; }
        public String? NumCommande { get; set; }
        public String? ID_AS400 { get; set; }
        public String? ID_EstEnProd { get; set; }
        public int? EtatCoherence { get; set; }
        public String? RangPDL { get; set; }
        public String? LivraisonContenantPDL { get; set; }
        public String? NumCommandeClient { get; set; }
        public String? CodeProjet { get; set; }
        public String? CodeConsommateur { get; set; }
        public String? RegroupementConsommateur { get; set; }

        public Order(int pK_NumCommande, string pK_Agence, string? typeCommande, string? flux, string? agence, string? numCommande, string? iD_AS400, string? iD_EstEnProd, int? etatCoherence, string? rangPDL, string? livraisonContenantPDL, string? numCommandeClient, string? codeProjet, string? codeConsommateur, string? regroupementConsommateur)
        {
            PK_NumCommande = pK_NumCommande;
            PK_Agence = pK_Agence;
            TypeCommande = typeCommande;
            Flux = flux;
            Agence = agence;
            NumCommande = numCommande;
            ID_AS400 = iD_AS400;
            ID_EstEnProd = iD_EstEnProd;
            EtatCoherence = etatCoherence;
            RangPDL = rangPDL;
            LivraisonContenantPDL = livraisonContenantPDL;
            NumCommandeClient = numCommandeClient;
            CodeProjet = codeProjet;
            CodeConsommateur = codeConsommateur;
            RegroupementConsommateur = regroupementConsommateur;
        }
    }
}
