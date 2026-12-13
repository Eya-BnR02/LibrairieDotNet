using Librairie.Domain.Entities;

namespace Librairie.Application.Interfaces;

/// <summary>
/// Cycle de vie : Payée → Prête à retirer → Remise au client.
/// Avant la remise on peut annuler ; une commande livrée (ou numérique) se rembourse.
/// </summary>
public static class TransitionsCommande
{
    public static StatutCommande[] Possibles(Commande c) => c.Statut switch
    {
        StatutCommande.Payee when c.ContientPapier => new[] { StatutCommande.PreteARetirer, StatutCommande.Annulee },
        StatutCommande.Payee => new[] { StatutCommande.Remboursee },
        StatutCommande.PreteARetirer => new[] { StatutCommande.Remise, StatutCommande.Annulee },
        StatutCommande.Remise => new[] { StatutCommande.Remboursee },
        _ => Array.Empty<StatutCommande>()
    };
}
