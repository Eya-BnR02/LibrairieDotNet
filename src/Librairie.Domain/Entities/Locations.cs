namespace Librairie.Domain.Entities;

// Cycle de vie / Lifecycle : Demandee → Validee → EnCours → Retournee (+ EnRetard, Annulee)
public enum StatutLocation { Demandee, Validee, EnCours, Retournee, EnRetard, Annulee }

/// <summary>Une location d'un livre par un client. EN: one book rental.</summary>
public class Location
{
    public int Id { get; set; }
    public string UtilisateurId { get; set; } = string.Empty;
    public ApplicationUser? Utilisateur { get; set; }

    public int LivreId { get; set; }                        // id du livre dans le catalogue
    public string Titre { get; set; } = string.Empty;       // copie du titre : l'historique ne change jamais
    public FormatLivre Format { get; set; }                 // Papier ou Numerique (enum du module Achats)
    public int DureeJours { get; set; }
    public StatutLocation Statut { get; set; } = StatutLocation.Demandee;

    // Toutes les dates sont en UTC. EN: all dates are stored in UTC.
    public DateTime DateDemande { get; set; } = DateTime.UtcNow;
    public DateTime? DateRetrait { get; set; }              // début réel de la location
    public DateTime? DateEcheance { get; set; }             // date de retour prévue
    public DateTime? DateRetour { get; set; }               // date de retour réelle

    public bool Prolongee { get; set; }                     // une seule prolongation
    public bool RappelEnvoye { get; set; }                  // évite d'envoyer deux fois le rappel

    public decimal Penalite { get; set; }                   // montant calculé en TND
    public bool PenaliteAnnulee { get; set; }               // annulée par l'admin
    public bool PenalitePayee { get; set; }                 // encaissée au magasin

    // Jeton de concurrence : empêche deux mises à jour simultanées (ex. employé + tâche automatique).
    public byte[] Version { get; set; } = Array.Empty<byte>();

    // Ce que le client doit encore payer. EN: amount still owed.
    public decimal PenaliteDue => PenaliteAnnulee || PenalitePayee ? 0 : Penalite;

    // Location "active" : elle compte dans le quota et occupe un exemplaire.
    public bool EstActive => Statut is not (StatutLocation.Retournee or StatutLocation.Annulee);
}

/// <summary>Un client dans la liste d'attente d'un livre papier. EN: waiting-list entry.</summary>
public class AttenteLivre
{
    public int Id { get; set; }
    public string UtilisateurId { get; set; } = string.Empty;
    public int LivreId { get; set; }
    public string Titre { get; set; } = string.Empty;
    public DateTime DateInscription { get; set; } = DateTime.UtcNow;   // ordre de la file (FIFO)
    public DateTime? DateNotification { get; set; }                    // null = pas encore prévenu
}
